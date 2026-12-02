using ByzWrite.Core.Results;

namespace ByzWrite.Application.Services;

/// <summary>
/// Abstraction over local project and application data storage paths.
/// </summary>
public interface IFileSystemService
{
    Result<string, Diagnostic> GetAppDataDirectory();

    bool FileExists(string path);

    BackendRuntimeInfo GetBackendInfo();
}
