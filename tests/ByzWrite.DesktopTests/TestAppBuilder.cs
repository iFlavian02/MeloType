using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using ByzWrite.Desktop;

[assembly: AvaloniaTestApplication(typeof(ByzWrite.DesktopTests.TestAppBuilder))]

namespace ByzWrite.DesktopTests;

public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions
        {
            UseHeadlessDrawing = true,
        });
}
