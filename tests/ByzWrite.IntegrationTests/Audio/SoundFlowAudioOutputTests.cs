using System.Diagnostics;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Composition;
using ByzWrite.Infrastructure.Audio;
using ByzWrite.Playback.Contracts;
using ByzWrite.Playback.Synthesis;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.IntegrationTests.Audio;

public sealed class SoundFlowAudioOutputTests
{
    private static readonly MusicSectionId SectionId = new("sec_audio_int");

    private static PerformanceTimeline CreateTestTimeline(double durationSeconds, double tempoBpm = 120.0)
    {
        var totalBeats = new RationalBeat((long)Math.Round(durationSeconds * (tempoBpm / 60.0) * 100), 100);
        var events = new[]
        {
            new PerformanceEvent(
                new InlineId("n1"),
                0,
                PerformanceVoice.Ison,
                RationalBeat.Zero,
                totalBeats,
                293.66,
                0.60,
                SectionId,
                tempoBpm),
            new PerformanceEvent(
                new InlineId("n1"),
                1,
                PerformanceVoice.Melody,
                RationalBeat.Zero,
                totalBeats,
                349.23,
                0.70,
                SectionId,
                tempoBpm),
        };

        return new PerformanceTimeline(DocumentRevision.Initial, SectionId, [.. events]);
    }

    [Fact]
    public async Task SoundFlowAudioOutput_rejects_invalid_stream_and_config()
    {
        var ct = TestContext.Current.CancellationToken;
        using var output = new SoundFlowAudioOutput();

        var nullStreamResult = await output.StartAsync(null!, new AudioDeviceConfig(), ct);
        Assert.False(nullStreamResult.IsSuccess);
        Assert.Equal(DiagnosticCodes.AudioInvalidConfig, nullStreamResult.Error.Code);

        using var nonReadable = new WriteOnlyTestStream();
        var nonReadableResult = await output.StartAsync(nonReadable, new AudioDeviceConfig(), ct);
        Assert.False(nonReadableResult.IsSuccess);
        Assert.Equal(DiagnosticCodes.AudioInvalidConfig, nonReadableResult.Error.Code);

        using var validStream = new MemoryStream([0, 0, 0, 0, 0, 0, 0, 0]);
        var badRateResult = await output.StartAsync(validStream, new AudioDeviceConfig(SampleRateHz: 100), ct);
        Assert.False(badRateResult.IsSuccess);
        Assert.Equal(DiagnosticCodes.AudioInvalidConfig, badRateResult.Error.Code);

        var badChannelsResult = await output.StartAsync(validStream, new AudioDeviceConfig(Channels: 0), ct);
        Assert.False(badChannelsResult.IsSuccess);
        Assert.Equal(DiagnosticCodes.AudioInvalidConfig, badChannelsResult.Error.Code);

        Assert.False(output.IsPlaying);
        Assert.Equal(0, output.CurrentSamplePosition);
    }

    [Fact]
    public async Task SoundFlowAudioOutput_rejects_unknown_device_id()
    {
        using var output = new SoundFlowAudioOutput();
        using var stream = new MemoryStream(new byte[1024]);

        var result = await output.StartAsync(
            stream,
            new AudioDeviceConfig(DeviceId: "__byzwrite_nonexistent_device__"),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(DiagnosticCodes.AudioDeviceUnavailable, result.Error.Code);
        Assert.False(output.IsPlaying);
        Assert.Equal(0, output.CurrentSamplePosition);
    }

    [Fact]
    public async Task SoundFlowAudioOutput_stop_and_dispose_are_idempotent_and_block_start_after_dispose()
    {
        var ct = TestContext.Current.CancellationToken;
        var output = new SoundFlowAudioOutput();

        Assert.True((await output.StopAsync(ct)).IsSuccess);
        Assert.True((await output.StopAsync(ct)).IsSuccess);

        output.Dispose();
        output.Dispose();

        using var stream = new MemoryStream(new byte[1024]);
        var startAfterDispose = await output.StartAsync(stream, new AudioDeviceConfig(), ct);
        Assert.False(startAfterDispose.IsSuccess);
        Assert.Equal(DiagnosticCodes.AudioOutputDisposed, startAfterDispose.Error.Code);
        Assert.False(output.IsPlaying);
    }

    [Fact]
    public async Task SoundFlowAudioOutput_smoke_plays_two_voice_timeline_counts_samples_and_stops_cleanly()
    {
        var ct = TestContext.Current.CancellationToken;
        var synthesizer = new TwoVoicePcmSynthesizer();
        using var shortStream = synthesizer.CreatePcmStream(
            CreateTestTimeline(durationSeconds: 0.20),
            new SynthesisOptions(SampleRateHz: 48000, Channels: 2),
            new VoiceMixSettings(MelodyVolume: 0.80, IsonVolume: 0.50, MasterGain: 0.25)).Value;

        using var output = new SoundFlowAudioOutput();
        var startResult = await output.StartAsync(shortStream, shortStream.ToAudioDeviceConfig(), ct);

        if (!startResult.IsSuccess)
        {
            Assert.Equal(DiagnosticCodes.AudioDeviceUnavailable, startResult.Error.Code);
            Assert.False(output.IsPlaying);
            Assert.Equal(0, output.CurrentSamplePosition);
            return;
        }

        var sw = Stopwatch.StartNew();
        while (sw.Elapsed < TimeSpan.FromSeconds(2) && output.IsPlaying)
        {
            await Task.Delay(15, ct);
        }

        Assert.True(output.CurrentSamplePosition > 0, "Expected audio callback to render frames.");
        Assert.True((await output.StopAsync(ct)).IsSuccess);
        Assert.False(output.IsPlaying);

        // Verify mid-stream stop freezes sample position and leaves no stuck note.
        using var longStream = synthesizer.CreatePcmStream(
            CreateTestTimeline(durationSeconds: 1.50),
            new SynthesisOptions(SampleRateHz: 48000, Channels: 2),
            new VoiceMixSettings(MelodyVolume: 0.80, IsonVolume: 0.50, MasterGain: 0.20)).Value;

        var restartResult = await output.StartAsync(longStream, longStream.ToAudioDeviceConfig(), ct);
        Assert.True(restartResult.IsSuccess);

        sw.Restart();
        while (sw.Elapsed < TimeSpan.FromSeconds(1) && output.CurrentSamplePosition == 0)
        {
            await Task.Delay(10, ct);
        }

        Assert.True(output.CurrentSamplePosition > 0);
        Assert.True((await output.StopAsync(ct)).IsSuccess);
        Assert.False(output.IsPlaying);

        var positionAtStop = output.CurrentSamplePosition;
        await Task.Delay(60, ct);
        Assert.Equal(positionAtStop, output.CurrentSamplePosition);
    }

    [Fact]
    public async Task SoundFlowAudioOutput_reports_stream_fault_and_recovers_on_subsequent_start()
    {
        var ct = TestContext.Current.CancellationToken;
        using var output = new SoundFlowAudioOutput();
        var faultTcs = new TaskCompletionSource<Diagnostic>(TaskCreationOptions.RunContinuationsAsynchronously);
        output.DeviceFaulted += (_, diag) => faultTcs.TrySetResult(diag);

        using var faultingStream = new FaultingTestStream(framesBeforeFault: 2048, channels: 2);
        var startResult = await output.StartAsync(
            faultingStream,
            new AudioDeviceConfig(SampleRateHz: 48000, Channels: 2),
            ct);

        if (!startResult.IsSuccess)
        {
            Assert.Equal(DiagnosticCodes.AudioDeviceUnavailable, startResult.Error.Code);
            Assert.False(output.IsPlaying);
            return;
        }

        var fault = await faultTcs.Task.WaitAsync(TimeSpan.FromSeconds(2), ct);
        Assert.Equal(DiagnosticCodes.AudioOutputFailed, fault.Code);
        Assert.Equal(DiagnosticCodes.AudioOutputFailed, output.LastDeviceFault?.Code);
        Assert.False(output.IsPlaying);

        // Wait briefly for background fault teardown to release the failed device handle.
        await Task.Delay(50, ct);

        // Verify a healthy subsequent StartAsync clears LastDeviceFault and plays cleanly.
        var synthesizer = new TwoVoicePcmSynthesizer();
        using var healthyStream = synthesizer.CreatePcmStream(
            CreateTestTimeline(durationSeconds: 0.20),
            new SynthesisOptions(SampleRateHz: 48000, Channels: 2),
            new VoiceMixSettings(MelodyVolume: 0.50, IsonVolume: 0.40, MasterGain: 0.20)).Value;

        var recoverResult = await output.StartAsync(healthyStream, healthyStream.ToAudioDeviceConfig(), ct);
        Assert.True(recoverResult.IsSuccess);
        Assert.Null(output.LastDeviceFault);

        Assert.True((await output.StopAsync(ct)).IsSuccess);
        Assert.False(output.IsPlaying);
    }

    [Fact]
    public void CompositionRoot_resolves_synthesizer_and_audio_output_and_disposes_cleanly()
    {
        using var provider = CompositionRoot.BuildServiceProvider();

        var synthesizer = provider.GetRequiredService<ITimelineSynthesizer>();
        var audioOutput = provider.GetRequiredService<IAudioOutput>();

        Assert.IsType<TwoVoicePcmSynthesizer>(synthesizer);
        Assert.IsType<SoundFlowAudioOutput>(audioOutput);
        Assert.False(audioOutput.IsPlaying);
        Assert.Equal(0, audioOutput.CurrentSamplePosition);
    }

    private sealed class WriteOnlyTestStream : Stream
    {
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => 0;
        public override long Position { get => 0; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) { }
    }

    private sealed class FaultingTestStream : Stream
    {
        private readonly long _bytesBeforeFault;
        private long _bytesRead;

        public FaultingTestStream(int framesBeforeFault, int channels)
        {
            _bytesBeforeFault = checked((long)framesBeforeFault * AudioPcmFormat.GetBytesPerFrame(channels));
        }

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => _bytesRead; set => throw new NotSupportedException(); }
        public override void Flush() { }

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (_bytesRead >= _bytesBeforeFault)
            {
                throw new IOException("Simulated stream read fault.");
            }

            var remaining = _bytesBeforeFault - _bytesRead;
            var toWrite = (int)Math.Min(count, remaining);
            Array.Clear(buffer, offset, toWrite);
            _bytesRead += toWrite;
            return toWrite;
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
