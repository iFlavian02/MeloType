using System.Collections.Immutable;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using ByzWrite.Application.Services;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Desktop.Services;

/// <summary>
/// Avalonia 12 <see cref="IClipboard"/> implementation of <see cref="IClipboardImageService"/>.
/// Prefers copied PNG/JPEG files so original encoded bytes and EXIF orientation are preserved;
/// falls back to reading a clipboard <see cref="Bitmap"/> as PNG.
/// </summary>
public sealed class AvaloniaClipboardImageService : IClipboardImageService
{
    private const string ClipboardSnippetFileName = "clipboard-snippet.png";
    private const long MaxClipboardBytes = ProjectArchiveLimits.DefaultMaxSingleAssetBytes;

    private TopLevel? _attachedTopLevel;

    public void AttachTopLevel(TopLevel topLevel)
    {
        ArgumentNullException.ThrowIfNull(topLevel);
        _attachedTopLevel = topLevel;
    }

    public void DetachTopLevel(TopLevel topLevel)
    {
        if (ReferenceEquals(_attachedTopLevel, topLevel))
        {
            _attachedTopLevel = null;
        }
    }

    public async Task<Result<ClipboardImageData, Diagnostic>> TryReadImageAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var clipboard = ResolveClipboard();
        if (clipboard is null)
        {
            return Result.Fail<ClipboardImageData>(
                DiagnosticCodes.ImageClipboardUnavailable,
                "System clipboard is not available.");
        }

        IAsyncDataTransfer? data;
        try
        {
            data = await clipboard.TryGetDataAsync().ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Result.Fail<ClipboardImageData>(
                DiagnosticCodes.ImageClipboardUnavailable,
                $"Failed to read from the system clipboard: {ex.Message}");
        }

        if (data is null)
        {
            return Result.Fail<ClipboardImageData>(
                DiagnosticCodes.ImageClipboardEmpty,
                "The clipboard does not contain an image.");
        }

        using (data)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var fileResult = await TryReadImageFileAsync(data, cancellationToken).ConfigureAwait(true);
            if (fileResult is not null)
            {
                return fileResult.Value;
            }

            var bitmapResult = await TryReadBitmapAsync(data, cancellationToken).ConfigureAwait(true);
            if (bitmapResult is not null)
            {
                return bitmapResult.Value;
            }
        }

        return Result.Fail<ClipboardImageData>(
            DiagnosticCodes.ImageClipboardEmpty,
            "The clipboard does not contain a PNG/JPEG image.");
    }

    private static async Task<Result<ClipboardImageData, Diagnostic>?> TryReadImageFileAsync(
        IAsyncDataTransfer data,
        CancellationToken cancellationToken)
    {
        if (!data.Formats.Contains(DataFormat.File))
        {
            return null;
        }

        var item = await data.TryGetValueAsync(DataFormat.File).ConfigureAwait(true);
        var localPath = item?.TryGetLocalPath();
        if (string.IsNullOrWhiteSpace(localPath) || !IsSupportedImageExtension(localPath))
        {
            return null;
        }

        try
        {
            var info = new FileInfo(localPath);
            if (!info.Exists || info.Length <= 0)
            {
                return null;
            }

            if (info.Length > MaxClipboardBytes)
            {
                return Result.Fail<ClipboardImageData>(
                    DiagnosticCodes.ImageTooLarge,
                    $"Clipboard image file '{info.Name}' ({info.Length} bytes) exceeds maximum allowed size ({MaxClipboardBytes} bytes).",
                    localPath);
            }

            var bytes = await File.ReadAllBytesAsync(localPath, cancellationToken).ConfigureAwait(true);
            return Result.Ok(new ClipboardImageData(
                ImmutableArray.Create(bytes),
                info.Name,
                localPath));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Result.Fail<ClipboardImageData>(
                DiagnosticCodes.ImageAccessDenied,
                $"Access denied reading clipboard image file: {ex.Message}",
                localPath);
        }
        catch (IOException ex)
        {
            return Result.Fail<ClipboardImageData>(
                DiagnosticCodes.ImageDecodeFailed,
                $"Failed to read clipboard image file: {ex.Message}",
                localPath);
        }
    }

    private static async Task<Result<ClipboardImageData, Diagnostic>?> TryReadBitmapAsync(
        IAsyncDataTransfer data,
        CancellationToken cancellationToken)
    {
        if (!data.Formats.Contains(DataFormat.Bitmap))
        {
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();

        Bitmap? bitmap;
        try
        {
            bitmap = await data.TryGetValueAsync(DataFormat.Bitmap).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Result.Fail<ClipboardImageData>(
                DiagnosticCodes.ImageDecodeFailed,
                $"Failed to read clipboard bitmap: {ex.Message}");
        }

        if (bitmap is null)
        {
            return null;
        }

        using (bitmap)
        {
            using var memoryStream = new MemoryStream();
            try
            {
                bitmap.Save(memoryStream, PngBitmapEncoderOptions.Default);
            }
            catch (Exception ex) when (ex is NotSupportedException or NotImplementedException or InvalidOperationException)
            {
                return Result.Fail<ClipboardImageData>(
                    DiagnosticCodes.ImageDecodeFailed,
                    $"Failed to encode clipboard bitmap as PNG: {ex.Message}");
            }

            if (memoryStream.Length <= 0)
            {
                return Result.Fail<ClipboardImageData>(
                    DiagnosticCodes.ImageDecodeFailed,
                    "Clipboard bitmap produced empty image data.");
            }

            if (memoryStream.Length > MaxClipboardBytes)
            {
                return Result.Fail<ClipboardImageData>(
                    DiagnosticCodes.ImageTooLarge,
                    $"Clipboard image ({memoryStream.Length} bytes) exceeds maximum allowed size ({MaxClipboardBytes} bytes).");
            }

            return Result.Ok(new ClipboardImageData(
                ImmutableArray.Create(memoryStream.ToArray()),
                ClipboardSnippetFileName));
        }
    }

    private static bool IsSupportedImageExtension(string path)
    {
        var ext = Path.GetExtension(path);
        return string.Equals(ext, ".png", StringComparison.OrdinalIgnoreCase)
            || string.Equals(ext, ".jpg", StringComparison.OrdinalIgnoreCase)
            || string.Equals(ext, ".jpeg", StringComparison.OrdinalIgnoreCase);
    }

    private IClipboard? ResolveClipboard()
    {
        if (_attachedTopLevel is not null)
        {
            return _attachedTopLevel.Clipboard;
        }

        if (Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            return desktop.MainWindow?.Clipboard;
        }

        return null;
    }
}
