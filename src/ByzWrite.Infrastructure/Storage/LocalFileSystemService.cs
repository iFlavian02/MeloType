using ByzWrite.Application.Services;
using ByzWrite.Core.Results;

namespace ByzWrite.Infrastructure.Storage;

/// <summary>
/// Local file system service resolving platform application data storage.
/// </summary>
public sealed class LocalFileSystemService : IFileSystemService
{
    public Result<string, Diagnostic> GetAppDataDirectory()
    {
        var baseDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(baseDir))
        {
            return Result.Fail<string>("STORAGE_APPDATA_UNAVAILABLE", "LocalApplicationData directory is unavailable.");
        }

        return Result.Ok(Path.Combine(baseDir, "ByzWrite"));
    }

    public bool FileExists(string path)
        => !string.IsNullOrWhiteSpace(path) && File.Exists(path);

    public BackendRuntimeInfo GetBackendInfo()
    {
        var appData = GetAppDataDirectory();
        var version = typeof(File).Assembly.GetName().Version?.ToString() ?? "unknown";
        return new BackendRuntimeInfo(
            Subsystem: "Storage",
            BackendName: "LocalFileSystem",
            Version: version,
            IsAvailable: appData.IsSuccess,
            StatusSummary: appData.IsSuccess ? "Ready" : "Unavailable");
    }
}
