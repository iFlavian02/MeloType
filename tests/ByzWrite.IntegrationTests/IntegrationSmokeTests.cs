using ByzWrite.Application;
using ByzWrite.Core.Results;
using ByzWrite.Infrastructure;
using ByzWrite.Layout;
using ByzWrite.Playback;
using Xunit;

namespace ByzWrite.IntegrationTests;

public sealed class IntegrationSmokeTests
{
    [Fact]
    public void Solution_assemblies_load_and_core_result_works()
    {
        Assert.NotNull(typeof(ApplicationAssemblyMarker).Assembly);
        Assert.NotNull(typeof(LayoutAssemblyMarker).Assembly);
        Assert.NotNull(typeof(PlaybackAssemblyMarker).Assembly);
        Assert.NotNull(typeof(InfrastructureAssemblyMarker).Assembly);

        var ok = Result.Ok("ready");
        Assert.True(ok.IsSuccess);
        Assert.Equal("ready", ok.Value);
    }
}
