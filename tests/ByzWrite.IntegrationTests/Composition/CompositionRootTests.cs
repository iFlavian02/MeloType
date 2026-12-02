using ByzWrite.Application.Services;
using ByzWrite.Desktop.Composition;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.IntegrationTests.Composition;

public sealed class CompositionRootTests
{
    [Fact]
    public void BuildServiceProvider_resolves_real_production_backends()
    {
        using var provider = CompositionRoot.BuildServiceProvider();
        var registry = provider.GetRequiredService<IBackendRuntimeRegistry>();

        var backends = registry.GetAllBackends();

        Assert.Equal(5, backends.Length);
        Assert.Contains(backends, static b => b.Subsystem == "Storage" && b.BackendName == "LocalFileSystem" && b.IsAvailable);
        Assert.Contains(backends, static b => b.Subsystem == "Fonts" && b.BackendName == "HarfBuzzSharp" && b.IsAvailable);
        Assert.Contains(backends, static b => b.Subsystem == "Pdf" && b.BackendName == "SkiaSharp + PDFtoImage" && b.IsAvailable);
        Assert.Contains(backends, static b => b.Subsystem == "Audio" && b.BackendName == "SoundFlow.MiniAudio" && b.IsAvailable);
        Assert.Contains(backends, static b => b.Subsystem == "Recognition" && !b.IsAvailable && b.StatusSummary.Contains("REC_PROVIDER_NOT_CONFIGURED", StringComparison.Ordinal));
    }

    [Fact]
    public void BuildServiceProvider_supports_replacing_backends_with_test_stubs()
    {
        using var provider = CompositionRoot.BuildServiceProvider(services =>
        {
            services.AddSingleton<IAudioBackendService, StubAudioBackendService>();
        });

        var registry = provider.GetRequiredService<IBackendRuntimeRegistry>();
        var audio = Assert.Single(registry.GetAllBackends(), static b => b.Subsystem == "Audio");
        Assert.Equal("TestStubAudio", audio.BackendName);
    }

    private sealed class StubAudioBackendService : IAudioBackendService
    {
        public BackendRuntimeInfo GetBackendInfo()
            => new("Audio", "TestStubAudio", "0.0.1-test", true, "Injected test stub");
    }
}
