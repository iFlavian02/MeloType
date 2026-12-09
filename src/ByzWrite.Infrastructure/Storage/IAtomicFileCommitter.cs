namespace ByzWrite.Infrastructure.Storage;

/// <summary>
/// Abstraction over temporary-file creation, stream opening, and atomic file replacement.
/// </summary>
public interface IAtomicFileCommitter
{
    Stream CreateTempWriteStream(string tempFilePath);

    Stream OpenReadStream(string filePath);

    void ReplaceFile(string tempFilePath, string targetFilePath);

    void DeleteIfExists(string filePath);
}

public sealed class LocalAtomicFileCommitter : IAtomicFileCommitter
{
    public static LocalAtomicFileCommitter Instance { get; } = new();

    public Stream CreateTempWriteStream(string tempFilePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tempFilePath);

        var directory = Path.GetDirectoryName(tempFilePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        return new FileStream(tempFilePath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    }

    public Stream OpenReadStream(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        return new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
    }

    public void ReplaceFile(string tempFilePath, string targetFilePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tempFilePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetFilePath);

        File.Move(tempFilePath, targetFilePath, overwrite: true);
    }

    public void DeleteIfExists(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return;
        }

        try
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
