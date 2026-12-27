using System.Collections.Immutable;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Editing;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Infrastructure.Storage;
using ByzWrite.UnitTests.Catalog;
using ByzWrite.UnitTests.TestDoubles;
using Xunit;

namespace ByzWrite.UnitTests.Editing;

public sealed class ProjectSaveOpenSaveAsTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    [Fact]
    public void SessionId_is_distinct_from_DocumentId_and_unique_per_session()
    {
        var doc = BookDocument.CreateEmpty("Identity Check");
        using var ws1 = ProjectDocumentWorkspace.CreateForDocument(doc, Catalog);
        using var ws2 = ProjectDocumentWorkspace.CreateForDocument(doc, Catalog);

        Assert.Equal(doc.DocumentId, ws1.DocumentId);
        Assert.Equal(doc.DocumentId, ws2.DocumentId);
        Assert.NotEqual(ws1.SessionId, ws2.SessionId);
        Assert.NotEqual(ws1.DocumentId.Value, ws1.SessionId.Value);
        Assert.NotEqual(ws2.DocumentId.Value, ws2.SessionId.Value);
    }

    [Fact]
    public async Task SaveAs_creates_independent_package_copy_with_new_DocumentId_all_resources_and_stable_SessionId()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"byzwrite_s05_2_unit_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var fileA = Path.Combine(tempDir, "original.psbook");
        var fileB = Path.Combine(tempDir, "copy.psbook");

        try
        {
            var store = CreateRealStore();

            var assetId = new AssetId("ast_cross");
            var assetBytes = new byte[64];
            for (var i = 0; i < assetBytes.Length; i++)
            {
                assetBytes[i] = (byte)(i + 10);
            }

            var doc = BookDocument.CreateEmpty("Original Chant") with
            {
                Assets = [new AssetReference(assetId, AssetKind.Image, "assets/cross.png", "image/png", null, assetBytes.Length, "Cross")],
            };
            var payload = ProjectAssetPayload.Create(assetId, "assets/cross.png", "image/png", assetBytes);

            using var workspace = ProjectDocumentWorkspace.CreateForDocument(doc, Catalog, null, [payload]);
            var originalSessionId = workspace.SessionId;
            var originalDocId = workspace.DocumentId;
            Assert.NotEqual(originalDocId.Value, originalSessionId.Value);

            var saveAResult = await workspace.SaveAsAsync(fileA, store, TestContext.Current.CancellationToken);
            Assert.True(saveAResult.IsSuccess, saveAResult.IsFailure ? saveAResult.Error.Message : string.Empty);
            Assert.Equal(Path.GetFullPath(fileA), workspace.CurrentFilePath);
            Assert.Equal(originalDocId, workspace.DocumentId);
            Assert.Equal(originalSessionId, workspace.SessionId);
            Assert.False(workspace.IsDirty);

            // Make an edit so Undo history exists and workspace becomes dirty
            var controller = new EditorInputController(workspace.Session, isMacOs: false);
            Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
            Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
            Assert.True(workspace.IsDirty);
            Assert.True(workspace.Session.CanUndo);

            // Save As to fileB -> independent copy with fresh DocumentId and all assets
            var saveBResult = await workspace.SaveAsAsync(fileB, store, TestContext.Current.CancellationToken);
            Assert.True(saveBResult.IsSuccess, saveBResult.IsFailure ? saveBResult.Error.Message : string.Empty);

            var newDocId = workspace.DocumentId;
            Assert.NotEqual(originalDocId, newDocId);
            Assert.Equal(originalSessionId, workspace.SessionId);
            Assert.NotEqual(newDocId.Value, workspace.SessionId.Value);
            Assert.Equal(Path.GetFullPath(fileB), workspace.CurrentFilePath);
            Assert.False(workspace.IsDirty);

            // Undo after Save As must preserve the new DocumentId (not revert to originalDocId)
            Assert.True(workspace.Session.Undo().IsSuccess);
            Assert.Equal(newDocId, workspace.DocumentId);
            Assert.Equal(originalSessionId, workspace.SessionId);

            // fileA remains intact with originalDocId and 0 neumes
            var loadA = await store.LoadPackageAsync(fileA, TestContext.Current.CancellationToken);
            Assert.True(loadA.IsSuccess);
            Assert.Equal(originalDocId, loadA.Value.Document.DocumentId);
            Assert.Empty(Assert.IsType<FlowParagraph>(loadA.Value.Document.Blocks[0]).Inlines);

            // Delete fileA and verify fileB is completely independent and still contains the binary asset
            File.Delete(fileA);
            var loadB = await store.LoadPackageAsync(fileB, TestContext.Current.CancellationToken);
            Assert.True(loadB.IsSuccess);
            Assert.Equal(newDocId, loadB.Value.Document.DocumentId);
            Assert.Single(Assert.IsType<FlowParagraph>(loadB.Value.Document.Blocks[0]).Inlines);
            Assert.Single(loadB.Value.Assets);
            Assert.True(loadB.Value.Assets[0].Content.AsSpan().SequenceEqual(assetBytes));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task Failed_Save_and_SaveAs_preserve_workspace_identity_dirty_state_and_existing_file()
    {
        using var workspace = ProjectDocumentWorkspace.CreateNew("Failure Test", Catalog);
        var controller = new EditorInputController(workspace.Session, isMacOs: false);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
        Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);

        var initialDocId = workspace.DocumentId;
        var initialSessionId = workspace.SessionId;
        var failingStore = new FailingProjectStore();

        var saveNoPath = await workspace.SaveAsync(failingStore, TestContext.Current.CancellationToken);
        Assert.True(saveNoPath.IsFailure);
        Assert.Equal(DiagnosticCodes.PackageIoError, saveNoPath.Error.Code);

        var saveAsFail = await workspace.SaveAsAsync(
            Path.Combine(Path.GetTempPath(), "should-not-succeed.psbook"),
            failingStore,
            TestContext.Current.CancellationToken);
        Assert.True(saveAsFail.IsFailure);
        Assert.Equal(DiagnosticCodes.PackageIoError, saveAsFail.Error.Code);

        Assert.Null(workspace.CurrentFilePath);
        Assert.Equal(initialDocId, workspace.DocumentId);
        Assert.Equal(initialSessionId, workspace.SessionId);
        Assert.True(workspace.IsDirty);
    }

    private static PsbookProjectStore CreateRealStore()
    {
        var catalogProvider = new StubCatalogProvider(Catalog);
        var fontResolver = new DefaultFontResolver(FontResolverOptions.CreateDefault());
        return new PsbookProjectStore(catalogProvider, fontResolver, NullOperationLogger.Instance);
    }

    private sealed class StubCatalogProvider(NotationCatalog catalog) : ByzWrite.Application.Services.INotationCatalogProvider
    {
        public Result<NotationCatalog, Diagnostic> LoadCatalog() => Result.Ok(catalog);
    }

    private sealed class FailingProjectStore : IProjectStore
    {
        public Task<Result<BookDocument, Diagnostic>> LoadAsync(string filePath, CancellationToken cancellationToken = default)
            => Task.FromResult(Result.Fail<BookDocument>(DiagnosticCodes.PackageIoError, "Simulated load failure."));

        public Task<Result<Unit, Diagnostic>> SaveAsync(string filePath, BookDocument document, CancellationToken cancellationToken = default)
            => Task.FromResult(Result.Fail<Unit>(DiagnosticCodes.PackageIoError, "Simulated save failure."));

        public Task<Result<ProjectPackage, Diagnostic>> LoadPackageAsync(string filePath, CancellationToken cancellationToken = default)
            => Task.FromResult(Result.Fail<ProjectPackage>(DiagnosticCodes.PackageIoError, "Simulated load package failure."));

        public Task<Result<ProjectPackage, Diagnostic>> LoadPackageAsync(
            string filePath,
            ProjectLoadOptions options,
            CancellationToken cancellationToken = default)
            => Task.FromResult(Result.Fail<ProjectPackage>(DiagnosticCodes.PackageIoError, "Simulated load package failure."));

        public Task<Result<ProjectManifest, Diagnostic>> SavePackageAsync(
            string filePath,
            BookDocument document,
            ImmutableArray<ProjectAssetPayload> assets = default,
            ImmutableArray<byte> previewPng = default,
            CancellationToken cancellationToken = default)
            => Task.FromResult(Result.Fail<ProjectManifest>(DiagnosticCodes.PackageIoError, "Simulated write failure."));
    }
}
