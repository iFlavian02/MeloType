using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.InteropServices;
using ByzWrite.Application.Logging;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Playback.Contracts;
using SoundFlow.Abstracts;
using SoundFlow.Abstracts.Devices;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Enums;
using SoundFlow.Structs;
using SoundFlow.Structs.Events;
using Result = ByzWrite.Core.Results.Result;

namespace ByzWrite.Infrastructure.Audio;

/// <summary>
/// Cross-platform <see cref="IAudioOutput"/> backed by SoundFlow's <see cref="MiniAudioEngine"/>.
/// Initializes the native engine lazily on the first <see cref="StartAsync"/> call so DI composition
/// and headless startup never touch audio hardware.
/// </summary>
public sealed class SoundFlowAudioOutput : IAudioOutput
{
    private const string StartOperationName = "Audio.Start";
    private const string StopOperationName = "Audio.Stop";
    private const string DeviceFaultOperationName = "Audio.DeviceLost";

    private readonly IOperationLogger? _operationLogger;
    private readonly SemaphoreSlim _lifecycleLock = new(1, 1);

    private MiniAudioEngine? _engine;
    private AudioPlaybackDevice? _activeDevice;
    private PcmStreamSoundComponent? _activeComponent;
    private EventHandler? _activeDeviceDisposedHandler;
    private Diagnostic? _lastDeviceFault;
    private long _sessionSequence;
    private long _lastSamplePosition;
    private int _stoppingIntentionally;
    private int _faultRaisedForSession;
    private int _disposed;

    public SoundFlowAudioOutput(IOperationLogger? operationLogger = null)
    {
        _operationLogger = operationLogger;
    }

    public long CurrentSamplePosition
    {
        get
        {
            var active = Volatile.Read(ref _activeComponent);
            return active is not null ? active.FramesPlayed : Interlocked.Read(ref _lastSamplePosition);
        }
    }

    public bool IsPlaying
    {
        get
        {
            var active = Volatile.Read(ref _activeComponent);
            if (active is null || !active.IsActive)
            {
                return false;
            }

            var device = Volatile.Read(ref _activeDevice);
            if (device is null || device.IsDisposed || !device.IsRunning)
            {
                if (!active.HasReachedEof && Volatile.Read(ref _stoppingIntentionally) == 0)
                {
                    ReportUnexpectedDeviceLoss(
                        Volatile.Read(ref _sessionSequence),
                        Diagnostic.Error(
                            DiagnosticCodes.AudioDeviceLost,
                            "The active audio playback device was disconnected or stopped unexpectedly."));
                }

                return false;
            }

            return true;
        }
    }

    public Diagnostic? LastDeviceFault => Volatile.Read(ref _lastDeviceFault);

    public event EventHandler<Diagnostic>? DeviceFaulted;

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "Native MiniAudio/SoundFlow initialization errors must be translated into diagnostics at the infrastructure boundary.")]
    public async Task<Result<Unit, Diagnostic>> StartAsync(
        Stream pcmStream,
        AudioDeviceConfig config,
        CancellationToken cancellationToken = default)
    {
        var operationId = _operationLogger?.BeginOperation(StartOperationName) ?? OperationId.New();

        if (Volatile.Read(ref _disposed) != 0)
        {
            var diag = Diagnostic.Error(
                DiagnosticCodes.AudioOutputDisposed,
                "Audio output has been disposed and cannot start playback.");
            _operationLogger?.LogDiagnostic(operationId, StartOperationName, diag);
            return Result.Fail<Unit>(diag);
        }

        if (pcmStream is null || !pcmStream.CanRead)
        {
            var diag = Diagnostic.Error(
                DiagnosticCodes.AudioInvalidConfig,
                "PCM stream must be non-null and readable.");
            _operationLogger?.LogDiagnostic(operationId, StartOperationName, diag);
            return Result.Fail<Unit>(diag);
        }

        if (config is null
            || !AudioPcmFormat.IsValidSampleRate(config.SampleRateHz)
            || !AudioPcmFormat.IsValidChannelCount(config.Channels))
        {
            var diag = Diagnostic.Error(
                DiagnosticCodes.AudioInvalidConfig,
                $"Audio device configuration must specify a sample rate in [{AudioPcmFormat.MinSampleRateHz}, {AudioPcmFormat.MaxSampleRateHz}] Hz and channels in [{AudioPcmFormat.MinChannels}, {AudioPcmFormat.MaxChannels}].");
            _operationLogger?.LogDiagnostic(operationId, StartOperationName, diag);
            return Result.Fail<Unit>(diag);
        }

        cancellationToken.ThrowIfCancellationRequested();

        await _lifecycleLock.WaitAsync(cancellationToken);
        AudioPlaybackDevice? createdDevice = null;
        PcmStreamSoundComponent? createdComponent = null;
        try
        {
            if (Volatile.Read(ref _disposed) != 0)
            {
                var diag = Diagnostic.Error(
                    DiagnosticCodes.AudioOutputDisposed,
                    "Audio output has been disposed and cannot start playback.");
                _operationLogger?.LogDiagnostic(operationId, StartOperationName, diag);
                return Result.Fail<Unit>(diag);
            }

            StopActiveSessionLocked();
            Interlocked.Exchange(ref _lastSamplePosition, 0);
            Interlocked.Exchange(ref _lastDeviceFault, null);
            Interlocked.Exchange(ref _faultRaisedForSession, 0);
            var sessionSequence = Interlocked.Increment(ref _sessionSequence);

            if (_engine is null)
            {
                _engine = new MiniAudioEngine();
                _engine.DeviceStopped += OnEngineDeviceStopped;
            }

            _engine.UpdateAudioDevicesInfo();

            var devices = _engine.PlaybackDevices;
            if (devices.Length == 0)
            {
                var diag = Diagnostic.Error(
                    DiagnosticCodes.AudioDeviceUnavailable,
                    "No audio playback devices are available on this system.");
                _operationLogger?.LogDiagnostic(operationId, StartOperationName, diag);
                return Result.Fail<Unit>(diag);
            }

            if (!TrySelectDevice(devices, config.DeviceId, out var selectedDevice))
            {
                var diag = Diagnostic.Error(
                    DiagnosticCodes.AudioDeviceUnavailable,
                    config.DeviceId is null
                        ? "Default audio playback device is unavailable."
                        : "The requested audio playback device could not be found.");
                _operationLogger?.LogDiagnostic(operationId, StartOperationName, diag);
                return Result.Fail<Unit>(diag);
            }

            var format = new AudioFormat
            {
                Format = SampleFormat.F32,
                SampleRate = config.SampleRateHz,
                Channels = config.Channels,
                Layout = AudioFormat.GetLayoutFromChannels(config.Channels),
            };

            createdDevice = _engine.InitializePlaybackDevice(selectedDevice, format);
            createdComponent = new PcmStreamSoundComponent(
                _engine,
                format,
                pcmStream,
                diag => ReportUnexpectedDeviceLoss(sessionSequence, diag));

            EventHandler disposedHandler = (_, _) => OnActiveDeviceDisposed(sessionSequence);
            createdDevice.OnDisposed += disposedHandler;

            createdDevice.MasterMixer.AddComponent(createdComponent);
            Volatile.Write(ref _activeComponent, createdComponent);
            Volatile.Write(ref _activeDevice, createdDevice);
            _activeDeviceDisposedHandler = disposedHandler;

            createdDevice.Start();
            createdDevice = null;
            createdComponent = null;

            _operationLogger?.CompleteOperation(operationId, StartOperationName);
            return Result.Ok(Unit.Value);
        }
        catch (OperationCanceledException)
        {
            CleanupFailedStart(createdDevice, createdComponent);
            throw;
        }
        catch (Exception ex)
        {
            CleanupFailedStart(createdDevice, createdComponent);
            DisposeEngineLocked();
            _operationLogger?.LogError(operationId, StartOperationName, DiagnosticCodes.AudioOutputFailed, ex);
            return Result.Fail<Unit>(
                DiagnosticCodes.AudioOutputFailed,
                "Failed to initialize or start SoundFlow audio playback.");
        }
        finally
        {
            _lifecycleLock.Release();
        }
    }

    public async Task<Result<Unit, Diagnostic>> StopAsync(CancellationToken cancellationToken = default)
    {
        var operationId = _operationLogger?.BeginOperation(StopOperationName) ?? OperationId.New();

        if (Volatile.Read(ref _disposed) != 0)
        {
            _operationLogger?.CompleteOperation(operationId, StopOperationName);
            return Result.Ok(Unit.Value);
        }

        await _lifecycleLock.WaitAsync(cancellationToken);
        try
        {
            StopActiveSessionLocked();
            _operationLogger?.CompleteOperation(operationId, StopOperationName);
            return Result.Ok(Unit.Value);
        }
        finally
        {
            _lifecycleLock.Release();
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _lifecycleLock.Wait();
        try
        {
            StopActiveSessionLocked();
            DisposeEngineLocked();
        }
        finally
        {
            _lifecycleLock.Release();
        }

        _lifecycleLock.Dispose();
    }

    private void DisposeEngineLocked()
    {
        var engine = _engine;
        _engine = null;
        if (engine is null)
        {
            return;
        }

        engine.DeviceStopped -= OnEngineDeviceStopped;
        engine.Dispose();
    }

    private void OnEngineDeviceStopped(object? sender, DeviceEventArgs e)
    {
        if (Volatile.Read(ref _disposed) != 0 || Volatile.Read(ref _stoppingIntentionally) != 0)
        {
            return;
        }

        var activeDevice = Volatile.Read(ref _activeDevice);
        if (activeDevice is null || !ReferenceEquals(e.Device, activeDevice))
        {
            return;
        }

        var activeComponent = Volatile.Read(ref _activeComponent);
        if (activeComponent is null || !activeComponent.IsActive || activeComponent.HasReachedEof)
        {
            return;
        }

        ReportUnexpectedDeviceLoss(
            Volatile.Read(ref _sessionSequence),
            Diagnostic.Error(
                DiagnosticCodes.AudioDeviceLost,
                "The active audio playback device was disconnected or stopped unexpectedly."));
    }

    private void OnActiveDeviceDisposed(long expectedSessionSequence)
    {
        if (Volatile.Read(ref _disposed) != 0
            || Volatile.Read(ref _stoppingIntentionally) != 0
            || Volatile.Read(ref _sessionSequence) != expectedSessionSequence)
        {
            return;
        }

        var activeComponent = Volatile.Read(ref _activeComponent);
        if (activeComponent is null || !activeComponent.IsActive || activeComponent.HasReachedEof)
        {
            return;
        }

        ReportUnexpectedDeviceLoss(
            expectedSessionSequence,
            Diagnostic.Error(
                DiagnosticCodes.AudioDeviceLost,
                "The active audio playback device was disconnected or stopped unexpectedly."));
    }

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "Device fault notifications may originate on native/audio threads and must never throw back into MiniAudio.")]
    private void ReportUnexpectedDeviceLoss(long expectedSessionSequence, Diagnostic diagnostic)
    {
        if (Volatile.Read(ref _disposed) != 0
            || Volatile.Read(ref _stoppingIntentionally) != 0
            || Volatile.Read(ref _sessionSequence) != expectedSessionSequence)
        {
            return;
        }

        if (Interlocked.Exchange(ref _faultRaisedForSession, 1) != 0)
        {
            return;
        }

        Interlocked.Exchange(ref _lastDeviceFault, diagnostic);
        Volatile.Read(ref _activeComponent)?.RequestStop();

        var operationId = _operationLogger?.BeginOperation(DeviceFaultOperationName) ?? OperationId.New();
        _operationLogger?.LogDiagnostic(operationId, DeviceFaultOperationName, diagnostic);

        _ = Task.Run(() => TeardownFaultedSessionAsync(expectedSessionSequence));

        try
        {
            DeviceFaulted?.Invoke(this, diagnostic);
        }
        catch (Exception)
        {
            // Keep real-time/native callbacks isolated from subscriber exceptions.
        }
    }

    private async Task TeardownFaultedSessionAsync(long expectedSessionSequence)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        try
        {
            await _lifecycleLock.WaitAsync();
        }
        catch (ObjectDisposedException)
        {
            return;
        }

        try
        {
            if (Volatile.Read(ref _disposed) != 0 || Volatile.Read(ref _sessionSequence) != expectedSessionSequence)
            {
                return;
            }

            StopActiveSessionLocked();
        }
        finally
        {
            if (Volatile.Read(ref _disposed) == 0)
            {
                _lifecycleLock.Release();
            }
        }
    }

    private void CleanupFailedStart(AudioPlaybackDevice? createdDevice, PcmStreamSoundComponent? createdComponent)
    {
        if (createdDevice is not null || createdComponent is not null)
        {
            createdComponent?.RequestStop();
            if (createdDevice is not null && createdComponent is not null)
            {
                TryDetachAndStopDevice(createdDevice, createdComponent);
            }
            else
            {
                createdDevice?.Dispose();
            }

            createdComponent?.Dispose();
        }

        StopActiveSessionLocked();
    }

    private void StopActiveSessionLocked()
    {
        Interlocked.Exchange(ref _stoppingIntentionally, 1);
        try
        {
            var component = Interlocked.Exchange(ref _activeComponent, null);
            var device = Interlocked.Exchange(ref _activeDevice, null);
            var disposedHandler = _activeDeviceDisposedHandler;
            _activeDeviceDisposedHandler = null;

            if (device is not null && disposedHandler is not null)
            {
                device.OnDisposed -= disposedHandler;
            }

            if (component is not null)
            {
                component.RequestStop();
            }

            if (device is not null)
            {
                TryDetachAndStopDevice(device, component);
            }

            if (component is not null)
            {
                Interlocked.Exchange(ref _lastSamplePosition, component.FramesPlayed);
                component.Dispose();
            }
        }
        finally
        {
            Interlocked.Exchange(ref _stoppingIntentionally, 0);
        }
    }

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "Best-effort teardown must release native audio handles even if the device was detached.")]
    private static void TryDetachAndStopDevice(AudioPlaybackDevice device, PcmStreamSoundComponent? component)
    {
        try
        {
            if (component is not null)
            {
                device.MasterMixer.RemoveComponent(component);
            }
        }
        catch (Exception)
        {
            // Ignore detachment errors when shutting down a lost or disposed device.
        }

        try
        {
            if (device.IsRunning)
            {
                device.Stop();
            }
        }
        catch (Exception)
        {
            // Ignore stop errors during teardown.
        }
        finally
        {
            device.Dispose();
        }
    }

    private static bool TrySelectDevice(DeviceInfo[] devices, string? deviceId, out DeviceInfo selected)
    {
        if (!string.IsNullOrWhiteSpace(deviceId))
        {
            for (var i = 0; i < devices.Length; i++)
            {
                var candidate = devices[i];
                if (candidate.Id != IntPtr.Zero
                    && (string.Equals(candidate.Name, deviceId, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(candidate.Id.ToString(CultureInfo.InvariantCulture), deviceId, StringComparison.Ordinal)))
                {
                    selected = candidate;
                    return true;
                }
            }

            selected = default;
            return false;
        }

        for (var i = 0; i < devices.Length; i++)
        {
            if (devices[i].IsDefault && devices[i].Id != IntPtr.Zero)
            {
                selected = devices[i];
                return true;
            }
        }

        for (var i = 0; i < devices.Length; i++)
        {
            if (devices[i].Id != IntPtr.Zero)
            {
                selected = devices[i];
                return true;
            }
        }

        selected = default;
        return false;
    }

    private sealed class PcmStreamSoundComponent : SoundComponent
    {
        private readonly Stream _pcmStream;
        private readonly int _channels;
        private readonly int _bytesPerFrame;
        private readonly Action<Diagnostic>? _onStreamFault;

        private byte[] _readBuffer;
        private int _carryBytes;
        private long _framesPlayed;
        private int _stopRequested;
        private int _eofReached;
        private int _isActive = 1;

        public PcmStreamSoundComponent(
            AudioEngine engine,
            AudioFormat format,
            Stream pcmStream,
            Action<Diagnostic>? onStreamFault = null)
            : base(engine, format)
        {
            _pcmStream = pcmStream;
            _channels = format.Channels;
            _bytesPerFrame = AudioPcmFormat.GetBytesPerFrame(_channels);
            _onStreamFault = onStreamFault;
            _readBuffer = new byte[Math.Max(4096, _bytesPerFrame * 1024)];
        }

        public override string Name { get; set; } = "ByzWritePcmStream";

        public long FramesPlayed => Interlocked.Read(ref _framesPlayed);

        public bool IsActive => Volatile.Read(ref _isActive) != 0;

        public bool HasReachedEof => Volatile.Read(ref _eofReached) != 0;

        public void RequestStop()
        {
            Volatile.Write(ref _stopRequested, 1);
            Volatile.Write(ref _isActive, 0);
        }

        [SuppressMessage(
            "Design",
            "CA1031:Do not catch general exception types",
            Justification = "Audio callback runs on MiniAudio's real-time native thread and must never propagate managed exceptions.")]
        protected override void GenerateAudio(Span<float> buffer, int channels)
        {
            // Always clear first so stopping, EOF, or read failure can never leave a stuck note.
            buffer.Clear();

            if (Volatile.Read(ref _stopRequested) != 0 || Volatile.Read(ref _eofReached) != 0)
            {
                return;
            }

            if (channels != _channels || _bytesPerFrame <= 0)
            {
                RequestStop();
                return;
            }

            var requestedFrames = buffer.Length / channels;
            if (requestedFrames <= 0)
            {
                return;
            }

            var bytesNeeded = checked(requestedFrames * _bytesPerFrame);
            if (_readBuffer.Length < bytesNeeded)
            {
                _readBuffer = new byte[bytesNeeded];
            }

            var totalBytes = _carryBytes;
            var hitEof = false;

            try
            {
                while (totalBytes < bytesNeeded)
                {
                    if (Volatile.Read(ref _stopRequested) != 0)
                    {
                        return;
                    }

                    var read = _pcmStream.Read(_readBuffer, totalBytes, bytesNeeded - totalBytes);
                    if (read <= 0)
                    {
                        hitEof = true;
                        break;
                    }

                    totalBytes += read;
                }
            }
            catch (Exception)
            {
                var wasStopping = Volatile.Read(ref _stopRequested) != 0;
                RequestStop();
                if (!wasStopping)
                {
                    _onStreamFault?.Invoke(Diagnostic.Error(
                        DiagnosticCodes.AudioOutputFailed,
                        "Audio stream read failed unexpectedly during playback."));
                }

                return;
            }

            var completeFrames = totalBytes / _bytesPerFrame;
            var consumedBytes = completeFrames * _bytesPerFrame;

            if (completeFrames > 0)
            {
                var sampleCount = completeFrames * _channels;
                if (BitConverter.IsLittleEndian)
                {
                    MemoryMarshal.Cast<byte, float>(_readBuffer.AsSpan(0, consumedBytes))
                        .CopyTo(buffer[..sampleCount]);
                }
                else
                {
                    for (var s = 0; s < sampleCount; s++)
                    {
                        buffer[s] = BinaryPrimitives.ReadSingleLittleEndian(
                            _readBuffer.AsSpan(s * sizeof(float), sizeof(float)));
                    }
                }

                Interlocked.Add(ref _framesPlayed, completeFrames);
            }

            _carryBytes = totalBytes - consumedBytes;
            if (_carryBytes > 0)
            {
                Buffer.BlockCopy(_readBuffer, consumedBytes, _readBuffer, 0, _carryBytes);
            }

            if (hitEof)
            {
                Volatile.Write(ref _eofReached, 1);
                Volatile.Write(ref _isActive, 0);
            }
        }
    }
}
