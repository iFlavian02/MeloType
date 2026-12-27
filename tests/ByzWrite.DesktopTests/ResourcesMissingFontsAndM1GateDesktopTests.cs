using System.Collections.Immutable;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Editing;
using ByzWrite.Application.Services;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using ByzWrite.DesktopTests.Stubs;
using ByzWrite.Layout.Lines;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class ResourcesMissingFontsAndM1GateDesktopTests
{
    [AvaloniaFact]
    public async Task M1_Gate_full_page_4_modes_visual_adjustment_image_undo_save_move_and_reload()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"byzwrite_m1_gate_{Guid.NewGuid():N}");
        var sourceDir = Path.Combine(tempRoot, "source");
        var dirA = Path.Combine(tempRoot, "dirA");
        var dirB = Path.Combine(tempRoot, "dirB");
        Directory.CreateDirectory(sourceDir);
        Directory.CreateDirectory(dirA);
        Directory.CreateDirectory(dirB);

        var sourcePng = Path.Combine(sourceDir, "vignette.png");
        var pathA = Path.Combine(dirA, "m1-page.psbook");
        var pathB = Path.Combine(dirB, "moved-m1-page.psbook");

        try
        {
            var pngBytes = CreateRealPngBytes(80, 48, new SKColor(0x1E, 0x3A, 0x8A));
            await File.WriteAllBytesAsync(sourcePng, pngBytes, TestContext.Current.CancellationToken);

            var dialogStub1 = new QueuedProjectFileDialogService();
            using (var provider1 = CompositionRoot.BuildServiceProvider(services =>
            {
                StubServiceOverrides.ApplyAll(services);
                services.AddSingleton<IProjectFileDialogService>(dialogStub1);
            }))
            {
                var window1 = provider1.GetRequiredService<MainWindow>();
                var vm1 = Assert.IsType<MainViewModel>(window1.DataContext);
                window1.Show();

                try
                {
                    vm1.NewDocumentCommand.Execute(null);
                    Assert.True(vm1.HasOpenDocument);
                    var controller = vm1.ActiveInputController!;

                    // 1. Free Text Mode (F11): heading/rubric in RO + polytonic Greek + Enter paragraph break
                    vm1.SwitchModeCommand.Execute(EditorMode.FreeText);
                    vm1.ToggleBoldCommand.Execute(null);
                    vm1.SetTextColorCommand.Execute("#B3261E");
                    Assert.True(controller.HandleTextInput(new EditorTextInputEvent("Slavă Κύριε")).Handled);
                    Assert.True(controller.HandleKeyDown(
                        new EditorKeyEvent(EditorKey.Enter, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);

                    // 2. Neume Mode (F9): insert 3 neumes + component
                    vm1.SwitchModeCommand.Execute(EditorMode.Neume);
                    Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
                    Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
                    Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.P, EditorPhysicalKey.KeyP, EditorKeyModifiers.None)).Handled);
                    Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.P, EditorPhysicalKey.KeyP, EditorKeyModifiers.None)).Handled);
                    Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.A, EditorPhysicalKey.KeyA, EditorKeyModifiers.None)).Handled);
                    Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.A, EditorPhysicalKey.KeyA, EditorKeyModifiers.None)).Handled);

                    // 3. Ison Mode (F10): set ison on first cluster, advance, stop on third
                    vm1.SwitchModeCommand.Execute(EditorMode.Ison);
                    vm1.MoveToPreviousIsonClusterCommand.Execute(null);
                    vm1.MoveToPreviousIsonClusterCommand.Execute(null);
                    Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D1, EditorPhysicalKey.Digit1, EditorKeyModifiers.None)).Handled);
                    vm1.MoveToNextIsonClusterCommand.Execute(null);
                    vm1.MoveToNextIsonClusterCommand.Execute(null);
                    Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.D0, EditorPhysicalKey.Digit0, EditorKeyModifiers.None)).Handled);

                    // 4. Lyrics Mode (F12): syllable on cluster 1, skip cluster 2 via Space, syllable on cluster 3
                    vm1.SwitchModeCommand.Execute(EditorMode.Lyrics);
                    vm1.ActiveSession!.MoveCaret(CaretPosition.AfterInline(
                        vm1.ActiveSession.CurrentSnapshot.Document.Blocks[1].Id,
                        Assert.IsType<FlowParagraph>(vm1.ActiveSession.CurrentSnapshot.Document.Blocks[1]).Inlines[0].Id));
                    Assert.True(controller.HandleTextInput(new EditorTextInputEvent("Doam")).Handled);
                    Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Space, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
                    Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.Space, EditorPhysicalKey.None, EditorKeyModifiers.None)).Handled);
                    Assert.True(controller.HandleTextInput(new EditorTextInputEvent("ne")).Handled);
                    vm1.CommitLyricsCommand.Execute(null);

                    // 5. Inline Free Text -> Neume on same row
                    vm1.SwitchModeCommand.Execute(EditorMode.FreeText);
                    Assert.True(controller.HandleTextInput(new EditorTextInputEvent(" amin ")).Handled);
                    vm1.SwitchModeCommand.Execute(EditorMode.Neume);
                    Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
                    Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);

                    // 6. Visual adjustment commit on active cluster
                    var activeCluster = vm1.ActiveSession.ActiveCluster!;
                    var para2Id = vm1.ActiveSession.CurrentSnapshot.Document.Blocks[1].Id;
                    var dragStart = vm1.ActiveSession.BeginVisualDrag(
                        new VisualAdjustmentTarget(para2Id, activeCluster.Id, VisualAdjustmentTargetKind.ClusterBase),
                        24.0);
                    Assert.True(dragStart.IsSuccess);
                    Assert.True(vm1.ActiveSession.UpdateVisualDragDeltaEm(0.15, -0.05).IsSuccess);
                    Assert.True(vm1.ActiveSession.CommitVisualDrag().IsSuccess);

                    // 7. Insert embedded image via Tools -> Insert Image...
                    dialogStub1.EnqueueOpenImageResult(sourcePng);
                    await vm1.InsertImageCommand.ExecuteAsync(null);
                    Assert.Equal(1, vm1.EmbeddedImageCount);

                    // 8. Undo / Redo verification
                    var countBeforeExtra = Assert.IsType<FlowParagraph>(vm1.ActiveSession.CurrentSnapshot.Document.Blocks[1]).Inlines.Length;
                    Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
                    Assert.True(controller.HandleKeyDown(new EditorKeyEvent(EditorKey.O, EditorPhysicalKey.KeyO, EditorKeyModifiers.None)).Handled);
                    var countBeforeUndo = Assert.IsType<FlowParagraph>(vm1.ActiveSession.CurrentSnapshot.Document.Blocks[1]).Inlines.Length;
                    Assert.Equal(countBeforeExtra + 1, countBeforeUndo);
                    vm1.UndoCommand.Execute(null);
                    var countAfterUndo = Assert.IsType<FlowParagraph>(vm1.ActiveSession.CurrentSnapshot.Document.Blocks[1]).Inlines.Length;
                    Assert.Equal(countBeforeExtra, countAfterUndo);
                    Assert.Equal(1, vm1.EmbeddedImageCount);
                    Assert.True(vm1.CanRedo);

                    // 9. Save to dirA, delete source PNG, move .psbook to dirB
                    Assert.Single(vm1.ActiveSession.CurrentSnapshot.Document.Assets);
                    Assert.Single(vm1.ActiveWorkspace!.PackageAssets);
                    dialogStub1.EnqueueSaveResult(pathA);
                    await vm1.SaveDocumentCommand.ExecuteAsync(null);
                    Assert.False(vm1.IsDirty);
                }
                finally
                {
                    window1.Close();
                }
            }

            File.Delete(sourcePng);
            Directory.Delete(sourceDir, recursive: true);
            File.Move(pathA, pathB);
            Directory.Delete(dirA, recursive: true);

            // 10. Reload moved .psbook in fresh window and verify all 4 modes + image + layout
            var dialogStub2 = new QueuedProjectFileDialogService();
            using var provider2 = CompositionRoot.BuildServiceProvider(services =>
            {
                StubServiceOverrides.ApplyAll(services);
                services.AddSingleton<IProjectFileDialogService>(dialogStub2);
            });

            var window2 = provider2.GetRequiredService<MainWindow>();
            var vm2 = Assert.IsType<MainViewModel>(window2.DataContext);
            window2.Show();

            try
            {
                dialogStub2.EnqueueOpenResult(pathB);
                await vm2.OpenDocumentCommand.ExecuteAsync(null);

                Assert.True(vm2.HasOpenDocument);
                Assert.False(vm2.HasFeedback);
                Assert.Single(vm2.ActiveSession!.CurrentSnapshot.Document.Assets);
                Assert.Single(vm2.ActiveWorkspace!.PackageAssets);
                Assert.Equal(1, vm2.EmbeddedImageCount);
                Assert.NotNull(vm2.ActiveLineLayout);

                var doc = vm2.ActiveSession!.CurrentSnapshot.Document;
                Assert.Equal(2, doc.Blocks.Length);
                var para1 = Assert.IsType<FlowParagraph>(doc.Blocks[0]);
                var para2 = Assert.IsType<FlowParagraph>(doc.Blocks[1]);

                Assert.Contains(para1.Inlines, static i => i is TextRun tr && tr.Text.Contains("Slavă", StringComparison.Ordinal));
                var clusters = para2.Inlines.OfType<NeumeCluster>().ToArray();
                Assert.Equal(4, clusters.Length);
                Assert.Equal("Doam", clusters[0].Lyrics?.Text);
                Assert.Null(clusters[1].Lyrics);
                Assert.Equal("ne", clusters[2].Lyrics?.Text);
                Assert.NotNull(clusters[0].IsonChange);
                Assert.Equal(IsonChangeKind.Stop, clusters[2].IsonChange?.Kind);
                Assert.True(clusters[3].VisualOverrides.BaseOffsetEm.X > 0.1);
                Assert.Contains(para2.Inlines, static i => i is InlineImage);
            }
            finally
            {
                window2.Close();
            }
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    [AvaloniaFact]
    public async Task Opening_package_with_unavailable_fonts_shows_warning_banner_and_blocks_identical_export()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"byzwrite_s05_5_desktop_missing_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var filePath = Path.Combine(tempDir, "missing-fonts.psbook");

        try
        {
            var dialogStub = new QueuedProjectFileDialogService();
            using var provider = CompositionRoot.BuildServiceProvider(services =>
            {
                StubServiceOverrides.ApplyAll(services);
                services.AddSingleton<IProjectFileDialogService>(dialogStub);
            });

            var projectStore = provider.GetRequiredService<IProjectStore>();
            var baseDoc = BookDocument.CreateEmpty("Missing Font Desktop");
            var missingProfile = new FontProfileId("missing-chant-profile");
            var missingTextStyleId = new StyleId("text.missing_desktop");

            var doc = baseDoc with
            {
                Styles = baseDoc.Styles with
                {
                    MusicStyles = [new MusicStyle(DocumentStyles.BuiltinMusicStyleId, "Missing", missingProfile, 24.0)],
                    TextStyles = baseDoc.Styles.TextStyles.Add(
                        new TextStyle(missingTextStyleId, "MissingFont", "NonExistentFont_S055", 12.0)),
                },
                Blocks =
                [
                    new FlowParagraph(
                        baseDoc.Blocks[0].Id,
                        DocumentStyles.BuiltinParagraphStyleId,
                        inlines:
                        [
                            new NeumeCluster(InlineId.New(), baseDoc.MusicSections[0].Id, new SignId("neume.oligon"), musicFontProfileId: missingProfile),
                            new TextRun(InlineId.New(), "Text", missingTextStyleId),
                        ]),
                ],
            };

            var saved = await projectStore.SavePackageAsync(
                filePath,
                doc,
                ImmutableArray<ProjectAssetPayload>.Empty,
                ImmutableArray<byte>.Empty,
                TestContext.Current.CancellationToken);
            Assert.True(saved.IsSuccess);

            var window = provider.GetRequiredService<MainWindow>();
            var vm = Assert.IsType<MainViewModel>(window.DataContext);
            window.Show();

            try
            {
                dialogStub.EnqueueOpenResult(filePath);
                await vm.OpenDocumentCommand.ExecuteAsync(null);

                Assert.True(vm.HasOpenDocument);
                Assert.True(vm.HasResourceWarnings);
                Assert.True(vm.HasMissingFonts);
                Assert.Contains("missing-chant-profile", vm.ResourceWarningSummary, StringComparison.Ordinal);
                Assert.Contains("NonExistentFont_S055", vm.ResourceWarningSummary, StringComparison.Ordinal);

                var banner = window.FindControl<Border>("ResourceWarningBanner");
                Assert.NotNull(banner);
                Assert.True(banner.IsVisible);

                // Attempting Export PDF (identical export) must block before export with EXPORT_BLOCKED_MISSING_FONT
                vm.ExportPdfCommand.Execute(null);
                Assert.True(vm.HasFeedback);
                Assert.Contains(DiagnosticCodes.ExportBlockedMissingFont, vm.FeedbackMessage, StringComparison.Ordinal);
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    private static byte[] CreateRealPngBytes(int width, int height, SKColor fill)
    {
        var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        surface.Canvas.Clear(fill);
        using var image = surface.Snapshot();
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        return encoded.ToArray();
    }

    private sealed class QueuedProjectFileDialogService : IProjectFileDialogService
    {
        private readonly Queue<string?> _openResults = new();
        private readonly Queue<string?> _saveResults = new();
        private readonly Queue<string?> _openImageResults = new();

        public void EnqueueOpenResult(string? path) => _openResults.Enqueue(path);
        public void EnqueueSaveResult(string? path) => _saveResults.Enqueue(path);
        public void EnqueueOpenImageResult(string? path) => _openImageResults.Enqueue(path);

        public Task<string?> PickOpenProjectFileAsync(ProjectFileDialogRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(_openResults.Count > 0 ? _openResults.Dequeue() : null);

        public Task<string?> PickSaveProjectFileAsync(ProjectFileDialogRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(_saveResults.Count > 0 ? _saveResults.Dequeue() : null);

        public Task<string?> PickOpenImageFileAsync(ProjectFileDialogRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(_openImageResults.Count > 0 ? _openImageResults.Dequeue() : null);
    }
}
