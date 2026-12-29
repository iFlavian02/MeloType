using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using ByzWrite.Application.Services;
using ByzWrite.Core.Contracts;

namespace ByzWrite.Desktop.Services;

/// <summary>
/// Avalonia <see cref="IStorageProvider"/> implementation of <see cref="IProjectFileDialogService"/>.
/// </summary>
public sealed class AvaloniaProjectFileDialogService : IProjectFileDialogService
{
    private static readonly FilePickerFileType PsbookFileType = new("ByzWrite Project")
    {
        Patterns = [$"*{ProjectPackagePath.FileExtension}"],
        MimeTypes = ["application/vnd.byzwrite.psbook+zip", "application/zip"],
    };

    private static readonly FilePickerFileType ImageFileType = new("Image Files")
    {
        Patterns = ["*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp", "*.gif"],
        MimeTypes = ["image/png", "image/jpeg", "image/webp", "image/bmp", "image/gif"],
    };

    private static readonly FilePickerFileType SourceImageFileType = new("PNG and JPEG Images")
    {
        Patterns = ["*.png", "*.jpg", "*.jpeg"],
        MimeTypes = ["image/png", "image/jpeg"],
    };

    private static readonly FilePickerFileType PdfFileType = new("PDF Document")
    {
        Patterns = ["*.pdf"],
        MimeTypes = ["application/pdf"],
    };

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

    public async Task<string?> PickOpenProjectFileAsync(
        ProjectFileDialogRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        var storageProvider = ResolveStorageProvider();
        if (storageProvider is null || !storageProvider.CanOpen)
        {
            return null;
        }

        var startLocation = await TryResolveFolderAsync(storageProvider, request.InitialDirectory).ConfigureAwait(true);
        var files = await storageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = request.Title,
            AllowMultiple = false,
            FileTypeFilter = [PsbookFileType],
            SuggestedStartLocation = startLocation,
        }).ConfigureAwait(true);

        if (files.Count == 0)
        {
            return null;
        }

        return files[0].TryGetLocalPath();
    }

    public async Task<string?> PickSaveProjectFileAsync(
        ProjectFileDialogRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        var storageProvider = ResolveStorageProvider();
        if (storageProvider is null || !storageProvider.CanSave)
        {
            return null;
        }

        var startLocation = await TryResolveFolderAsync(storageProvider, request.InitialDirectory).ConfigureAwait(true);
        var file = await storageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = request.Title,
            DefaultExtension = "psbook",
            ShowOverwritePrompt = true,
            FileTypeChoices = [PsbookFileType],
            SuggestedFileName = request.SuggestedFileName,
            SuggestedStartLocation = startLocation,
        }).ConfigureAwait(true);

        var path = file?.TryGetLocalPath();
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        if (!path.EndsWith(ProjectPackagePath.FileExtension, StringComparison.OrdinalIgnoreCase))
        {
            path += ProjectPackagePath.FileExtension;
        }

        return path;
    }

    public async Task<string?> PickOpenImageFileAsync(
        ProjectFileDialogRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        var storageProvider = ResolveStorageProvider();
        if (storageProvider is null || !storageProvider.CanOpen)
        {
            return null;
        }

        var startLocation = await TryResolveFolderAsync(storageProvider, request.InitialDirectory).ConfigureAwait(true);
        var files = await storageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = request.Title,
            AllowMultiple = false,
            FileTypeFilter = [ImageFileType],
            SuggestedStartLocation = startLocation,
        }).ConfigureAwait(true);

        if (files.Count == 0)
        {
            return null;
        }

        return files[0].TryGetLocalPath();
    }

    public async Task<string?> PickOpenSourceImageFileAsync(
        ProjectFileDialogRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        var storageProvider = ResolveStorageProvider();
        if (storageProvider is null || !storageProvider.CanOpen)
        {
            return null;
        }

        var startLocation = await TryResolveFolderAsync(storageProvider, request.InitialDirectory).ConfigureAwait(true);
        var files = await storageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = request.Title,
            AllowMultiple = false,
            FileTypeFilter = [SourceImageFileType],
            SuggestedStartLocation = startLocation,
        }).ConfigureAwait(true);

        if (files.Count == 0)
        {
            return null;
        }

        return files[0].TryGetLocalPath();
    }

    public async Task<string?> PickExportPdfFileAsync(
        ProjectFileDialogRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        var storageProvider = ResolveStorageProvider();
        if (storageProvider is null || !storageProvider.CanSave)
        {
            return null;
        }

        var startLocation = await TryResolveFolderAsync(storageProvider, request.InitialDirectory).ConfigureAwait(true);
        var file = await storageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = request.Title,
            DefaultExtension = "pdf",
            ShowOverwritePrompt = true,
            FileTypeChoices = [PdfFileType],
            SuggestedFileName = request.SuggestedFileName,
            SuggestedStartLocation = startLocation,
        }).ConfigureAwait(true);

        var path = file?.TryGetLocalPath();
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        if (!path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            path += ".pdf";
        }

        return path;
    }

    public async Task<string?> PickOpenPdfFileAsync(
        ProjectFileDialogRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        var storageProvider = ResolveStorageProvider();
        if (storageProvider is null || !storageProvider.CanOpen)
        {
            return null;
        }

        var startLocation = await TryResolveFolderAsync(storageProvider, request.InitialDirectory).ConfigureAwait(true);
        var files = await storageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = request.Title,
            AllowMultiple = false,
            FileTypeFilter = [PdfFileType],
            SuggestedStartLocation = startLocation,
        }).ConfigureAwait(true);

        if (files.Count == 0)
        {
            return null;
        }

        return files[0].TryGetLocalPath();
    }

    private IStorageProvider? ResolveStorageProvider()
    {
        if (_attachedTopLevel is not null)
        {
            return _attachedTopLevel.StorageProvider;
        }

        if (Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            return desktop.MainWindow?.StorageProvider;
        }

        return null;
    }

    private static async Task<IStorageFolder?> TryResolveFolderAsync(
        IStorageProvider storageProvider,
        string? initialDirectory)
    {
        if (string.IsNullOrWhiteSpace(initialDirectory) || !Directory.Exists(initialDirectory))
        {
            return null;
        }

        return await storageProvider.TryGetFolderFromPathAsync(initialDirectory).ConfigureAwait(true);
    }
}
