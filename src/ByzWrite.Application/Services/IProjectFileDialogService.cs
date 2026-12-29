namespace ByzWrite.Application.Services;

public sealed record ProjectFileDialogRequest(
    string Title,
    string? SuggestedFileName = null,
    string? InitialDirectory = null);

public interface IProjectFileDialogService
{
    Task<string?> PickOpenProjectFileAsync(
        ProjectFileDialogRequest request,
        CancellationToken cancellationToken = default);

    Task<string?> PickSaveProjectFileAsync(
        ProjectFileDialogRequest request,
        CancellationToken cancellationToken = default);

    Task<string?> PickOpenImageFileAsync(
        ProjectFileDialogRequest request,
        CancellationToken cancellationToken = default)
        => Task.FromResult<string?>(null);

    Task<string?> PickOpenSourceImageFileAsync(
        ProjectFileDialogRequest request,
        CancellationToken cancellationToken = default)
        => PickOpenImageFileAsync(request, cancellationToken);

    Task<string?> PickExportPdfFileAsync(
        ProjectFileDialogRequest request,
        CancellationToken cancellationToken = default)
        => Task.FromResult<string?>(null);

    Task<string?> PickOpenPdfFileAsync(
        ProjectFileDialogRequest request,
        CancellationToken cancellationToken = default)
        => Task.FromResult<string?>(null);
}
