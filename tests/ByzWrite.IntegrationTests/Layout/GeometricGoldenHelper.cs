using System.Text.Json;
using Xunit;

namespace ByzWrite.IntegrationTests.Layout;

internal static class GeometricGoldenHelper
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    public static double Round3(double value)
        => Math.Round(value, 3, MidpointRounding.AwayFromZero);

    public static object SerializeRect(ByzWrite.Layout.Contracts.RectPt r) => new
    {
        x = Round3(r.X),
        y = Round3(r.Y),
        width = Round3(r.Width),
        height = Round3(r.Height),
        right = Round3(r.Right),
        bottom = Round3(r.Bottom),
    };

    public static void AssertMatchesGolden(string stageFolder, string fixtureName, object payload)
    {
        var actualJson = JsonSerializer.Serialize(payload, JsonOptions).Replace("\r\n", "\n", StringComparison.Ordinal);
        var updateMode = string.Equals(Environment.GetEnvironmentVariable("BYZWRITE_UPDATE_GOLDENS"), "1", StringComparison.Ordinal);

        if (updateMode)
        {
            var sourcePath = ResolveSourceGoldenPath(stageFolder, $"{fixtureName}.json");
            Directory.CreateDirectory(Path.GetDirectoryName(sourcePath)!);
            File.WriteAllText(sourcePath, actualJson + "\n");

            var binPath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Golden", stageFolder, $"{fixtureName}.json");
            Directory.CreateDirectory(Path.GetDirectoryName(binPath)!);
            File.WriteAllText(binPath, actualJson + "\n");
            return;
        }

        var expectedPath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Golden", stageFolder, $"{fixtureName}.json");
        Assert.True(File.Exists(expectedPath), $"Missing golden file '{expectedPath}'. Run with BYZWRITE_UPDATE_GOLDENS=1 to generate.");

        var expectedJson = File.ReadAllText(expectedPath).Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd('\n');
        Assert.Equal(expectedJson, actualJson);
    }

    public static string ResolveSourceGoldenPath(string stageFolder, string fileName)
    {
        var dir = AppContext.BaseDirectory;
        for (var i = 0; i < 8 && dir is not null; i++)
        {
            if (File.Exists(Path.Combine(dir, "ByzWrite.sln")))
            {
                return Path.Combine(dir, "tests", "ByzWrite.IntegrationTests", "Fixtures", "Golden", stageFolder, fileName);
            }

            dir = Directory.GetParent(dir)?.FullName;
        }

        throw new DirectoryNotFoundException("Could not locate repository root containing ByzWrite.sln.");
    }
}
