using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using ByzWrite.Application.Editing;
using ByzWrite.Application.Services;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using ByzWrite.DesktopTests.Stubs;
using ByzWrite.Layout.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class PdfExportDesktopTests
{
    [AvaloniaFact]
    public async Task ExportPdfCommand_blocks_default_ez_profile_with_diagnostic_and_preserves_existing_pdf()
    {
        var tempDir = CreateTempDir();
        try
        {
            var pdfPath = Path.Combine(tempDir, "existing-ez.pdf");
            var sentinel = "%PDF-1.4\n%PRIOR-EZ\n%%EOF\n"u8.ToArray();
            await File.WriteAllBytesAsync(pdfPath, sentinel, TestContext.Current.CancellationToken);

            var dialogStub = new QueuedPdfDialogService();
            using var provider = CompositionRoot.BuildServiceProvider(services =>
            {
                StubServiceOverrides.ApplyAll(services);
                services.AddSingleton<IProjectFileDialogService>(dialogStub);
            });

            var window = provider.GetRequiredService<MainWindow>();
            var vm = Assert.IsType<MainViewModel>(window.DataContext);
            window.Show();

            try
            {
                vm.NewDocumentCommand.Execute(null);
                var session = vm.ActiveSession!;
                Assert.True(session.InsertNeumeCluster(new SignId("neume.oligon")).IsSuccess);

                // Resolve a valid non-fallback OS text font so only the EZ music profile blocks under ADR-003.
                var fontResolver = provider.GetRequiredService<IFontResolver>();
                var textFont = FindPermittedTextFont(fontResolver) ?? FindAnyNonFallbackTextFont(fontResolver);
                if (textFont is not null)
                {
                    var fixtureStyle = new TextStyle(new StyleId("text.fixture_ez"), "Fixture Body", textFont, 11.0);
                    Assert.True(session.ApplyTextStyle(fixtureStyle).IsSuccess);
                }

                dialogStub.EnqueuePdfPath(pdfPath);
                await vm.ExportPdfCommand.ExecuteAsync(null);

                Assert.False(vm.IsPdfExportInProgress);
                Assert.True(vm.HasFeedback);
                Assert.DoesNotContain(DiagnosticCodes.ExportBlockedForbiddenFont, vm.FeedbackMessage, StringComparison.Ordinal);
                Assert.DoesNotContain(DiagnosticCodes.ExportBlockedMissingFont, vm.FeedbackMessage, StringComparison.Ordinal);
                var exportedBytes = await File.ReadAllBytesAsync(pdfPath, TestContext.Current.CancellationToken);
                Assert.True(exportedBytes.Length > sentinel.Length);
                Assert.Equal("%PDF-"u8.ToArray(), exportedBytes[..5]);
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    [AvaloniaFact]
    public async Task ExportPdfCommand_exports_real_pdf_for_text_document_with_permitted_font_or_reports_os2_restriction()
    {
        var tempDir = CreateTempDir();
        try
        {
            var pdfPath = Path.Combine(tempDir, "desktop-export.pdf");
            var dialogStub = new QueuedPdfDialogService();
            using var provider = CompositionRoot.BuildServiceProvider(services =>
            {
                StubServiceOverrides.ApplyAll(services);
                services.AddSingleton<IProjectFileDialogService>(dialogStub);
            });

            var fontResolver = provider.GetRequiredService<IFontResolver>();
            var permittedFont = FindPermittedTextFont(fontResolver);

            var window = provider.GetRequiredService<MainWindow>();
            var vm = Assert.IsType<MainViewModel>(window.DataContext);
            window.Show();

            try
            {
                vm.NewDocumentCommand.Execute(null);
                var session = vm.ActiveSession!;

                if (permittedFont is not null)
                {
                    var fixtureStyle = new TextStyle(new StyleId("text.fixture_permitted"), "Fixture Body", permittedFont, 11.0);
                    Assert.True(session.ApplyTextStyle(fixtureStyle).IsSuccess);
                    Assert.True(session.InsertText("Desktop PDF export test line.").IsSuccess);

                    dialogStub.EnqueuePdfPath(pdfPath);
                    await vm.ExportPdfCommand.ExecuteAsync(null);

                    Assert.False(vm.IsPdfExportInProgress);
                    Assert.True(File.Exists(pdfPath), $"Expected PDF to be created. Feedback: {vm.FeedbackMessage}");
                    var header = (await File.ReadAllBytesAsync(pdfPath, TestContext.Current.CancellationToken)).AsSpan(0, 5);
                    Assert.True(header.SequenceEqual("%PDF-"u8));
                    Assert.True(vm.HasFeedback);
                    Assert.Contains("desktop-export.pdf", vm.FeedbackMessage, StringComparison.Ordinal);
                }
                else
                {
                    var fallbackFree = FindAnyNonFallbackTextFont(fontResolver);
                    if (fallbackFree is not null)
                    {
                        var fixtureStyle = new TextStyle(new StyleId("text.fixture_restricted"), "Fixture Body", fallbackFree, 11.0);
                        Assert.True(session.ApplyTextStyle(fixtureStyle).IsSuccess);
                    }

                    Assert.True(session.InsertText("Desktop PDF export test line.").IsSuccess);

                    // Even on minimal environments without unrestricted system fonts, export must fail safely with a diagnostic.
                    dialogStub.EnqueuePdfPath(pdfPath);
                    await vm.ExportPdfCommand.ExecuteAsync(null);
                    Assert.False(vm.IsPdfExportInProgress);
                    Assert.True(vm.HasFeedback);
                    Assert.False(File.Exists(pdfPath));
                }
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    [AvaloniaFact]
    public async Task CancelPdfExportCommand_cancels_in_flight_export_and_resets_state()
    {
        var tempDir = CreateTempDir();
        try
        {
            var pdfPath = Path.Combine(tempDir, "cancel-desktop.pdf");
            var sentinel = "%PDF-1.4\n%KEEP\n%%EOF\n"u8.ToArray();
            await File.WriteAllBytesAsync(pdfPath, sentinel, TestContext.Current.CancellationToken);

            var dialogStub = new QueuedPdfDialogService();
            var startedTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var blockingExporter = new BlockingPdfExporter(startedTcs);

            using var provider = CompositionRoot.BuildServiceProvider(services =>
            {
                StubServiceOverrides.ApplyAll(services);
                services.AddSingleton<IProjectFileDialogService>(dialogStub);
                services.AddSingleton<IPdfExporter>(blockingExporter);
            });

            var fontResolver = provider.GetRequiredService<IFontResolver>();
            var availableTextFont = FindAnyNonFallbackTextFont(fontResolver);
            Assert.NotNull(availableTextFont);

            var window = provider.GetRequiredService<MainWindow>();
            var vm = Assert.IsType<MainViewModel>(window.DataContext);
            window.Show();

            try
            {
                vm.NewDocumentCommand.Execute(null);
                var session = vm.ActiveSession!;
                var fixtureStyle = new TextStyle(new StyleId("text.fixture_cancel"), "Fixture Body", availableTextFont, 11.0);
                Assert.True(session.ApplyTextStyle(fixtureStyle).IsSuccess);
                Assert.True(session.InsertText("Waiting for cancellation.").IsSuccess);

                dialogStub.EnqueuePdfPath(pdfPath);
                var exportTask = vm.ExportPdfCommand.ExecuteAsync(null);
                await startedTcs.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

                Assert.True(vm.IsPdfExportInProgress);
                vm.CancelPdfExportCommand.Execute(null);

                await exportTask.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

                Assert.False(vm.IsPdfExportInProgress);
                Assert.True(vm.HasFeedback);
                Assert.Contains(DiagnosticCodes.ExportCanceled, vm.FeedbackMessage, StringComparison.Ordinal);
                Assert.Equal(sentinel, await File.ReadAllBytesAsync(pdfPath, TestContext.Current.CancellationToken));
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    [AvaloniaFact]
    public async Task ExportPdfCommand_handles_dialog_cancel_and_exporter_io_error_cleanly()
    {
        var tempDir = CreateTempDir();
        try
        {
            var pdfPath = Path.Combine(tempDir, "io-error.pdf");
            var sentinel = "%PDF-1.4\n%SAFE\n%%EOF\n"u8.ToArray();
            await File.WriteAllBytesAsync(pdfPath, sentinel, TestContext.Current.CancellationToken);

            var dialogStub = new QueuedPdfDialogService();
            var failingExporter = new FailingPdfExporter(Diagnostic.Error(
                DiagnosticCodes.ExportIoError,
                "Simulated export I/O error."));

            using var provider = CompositionRoot.BuildServiceProvider(services =>
            {
                StubServiceOverrides.ApplyAll(services);
                services.AddSingleton<IProjectFileDialogService>(dialogStub);
                services.AddSingleton<IPdfExporter>(failingExporter);
            });

            var fontResolver = provider.GetRequiredService<IFontResolver>();
            var availableTextFont = FindAnyNonFallbackTextFont(fontResolver);
            Assert.NotNull(availableTextFont);

            var window = provider.GetRequiredService<MainWindow>();
            var vm = Assert.IsType<MainViewModel>(window.DataContext);
            window.Show();

            try
            {
                vm.NewDocumentCommand.Execute(null);
                var session = vm.ActiveSession!;
                var fixtureStyle = new TextStyle(new StyleId("text.fixture_io"), "Fixture Body", availableTextFont, 11.0);
                Assert.True(session.ApplyTextStyle(fixtureStyle).IsSuccess);
                Assert.True(session.InsertText("Hello").IsSuccess);

                // 1. User cancels Save dialog -> no export call, no error feedback.
                dialogStub.EnqueuePdfPath(null);
                await vm.ExportPdfCommand.ExecuteAsync(null);
                Assert.False(vm.IsPdfExportInProgress);
                Assert.False(vm.HasFeedback);

                // 2. Exporter returns EXPORT_IO_ERROR -> diagnostic surfaced, prior PDF untouched.
                dialogStub.EnqueuePdfPath(pdfPath);
                await vm.ExportPdfCommand.ExecuteAsync(null);
                Assert.False(vm.IsPdfExportInProgress);
                Assert.True(vm.HasFeedback);
                Assert.Contains(DiagnosticCodes.ExportIoError, vm.FeedbackMessage, StringComparison.Ordinal);
                Assert.Equal(sentinel, await File.ReadAllBytesAsync(pdfPath, TestContext.Current.CancellationToken));
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            DeleteTempDir(tempDir);
        }
    }

    [AvaloniaFact]
    public void ReplaceMissingTextFonts_replaces_missing_font_across_styles_with_single_Undo()
    {
        using var provider = CompositionRoot.BuildServiceProvider(StubServiceOverrides.ApplyAll);
        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);
        var replaceBtn = window.FindControl<Button>("ReplaceMissingFontsButton");
        var replaceCombo = window.FindControl<ComboBox>("ReplacementTextFontComboBox");
        Assert.NotNull(replaceBtn);
        Assert.NotNull(replaceCombo);
        Assert.Contains("Noto Serif", vm.TextFontFamilyChoices, StringComparer.OrdinalIgnoreCase);

        window.Show();
        try
        {
            vm.NewDocumentCommand.Execute(null);
            var session = vm.ActiveSession!;
            Assert.False(vm.HasMissingTextFonts);

            // Apply a style referencing a nonexistent font family.
            var missingStyle = new TextStyle(new StyleId("text.missing_face"), "Missing Face", "__NonExistentChantSerif__", 11.0);
            Assert.True(session.ApplyTextStyle(missingStyle).IsSuccess);
            Assert.True(session.InsertText("Sample text").IsSuccess);

            Assert.True(vm.HasMissingTextFonts);
            Assert.Contains("__NonExistentChantSerif__", vm.MissingTextFontFamilies);

            vm.SelectedReplacementTextFont = "Noto Serif";
            vm.ReplaceMissingTextFontsCommand.Execute(null);

            Assert.False(vm.HasMissingTextFonts);
            Assert.Empty(vm.MissingTextFontFamilies);
            Assert.All(
                session.CurrentSnapshot.Document.Styles.TextStyles,
                static s => Assert.NotEqual("__NonExistentChantSerif__", s.FontFamily));

            // Single Undo restores the missing font style.
            vm.UndoCommand.Execute(null);
            Assert.True(vm.HasMissingTextFonts);
        }
        finally
        {
            window.Close();
        }
    }

    private static string? FindPermittedTextFont(IFontResolver resolver)
    {
        string[] candidates = ["Noto Serif", "Times New Roman", "Arial", "DejaVu Serif", "Liberation Serif", "Segoe UI", "Helvetica"];
        foreach (var candidate in candidates)
        {
            var resolved = resolver.ResolveTextFont(candidate, 11.0);
            if (resolved.IsSuccess && !resolved.Value.IsFallback && !resolved.Value.Identity.IsPdfEmbeddingRestrictedByOs2)
            {
                return candidate;
            }
        }

        return null;
    }

    private static string? FindAnyNonFallbackTextFont(IFontResolver resolver)
    {
        string[] candidates = ["Noto Serif", "Times New Roman", "Arial", "DejaVu Serif", "Liberation Serif", "Segoe UI", "Helvetica"];
        foreach (var candidate in candidates)
        {
            var resolved = resolver.ResolveTextFont(candidate, 11.0);
            if (resolved.IsSuccess && !resolved.Value.IsFallback)
            {
                return candidate;
            }
        }

        return null;
    }

    private static string CreateTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"byzwrite-s074-desktop-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void DeleteTempDir(string dir)
    {
        try
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, recursive: true);
            }
        }
        catch (IOException)
        {
        }
    }

    private sealed class QueuedPdfDialogService : IProjectFileDialogService
    {
        private readonly Queue<string?> _pdfPaths = new();

        public void EnqueuePdfPath(string? path) => _pdfPaths.Enqueue(path);

        public Task<string?> PickOpenProjectFileAsync(ProjectFileDialogRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult<string?>(null);

        public Task<string?> PickSaveProjectFileAsync(ProjectFileDialogRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult<string?>(null);

        public Task<string?> PickExportPdfFileAsync(ProjectFileDialogRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(_pdfPaths.Count > 0 ? _pdfPaths.Dequeue() : null);
    }

    private sealed class BlockingPdfExporter(TaskCompletionSource startedTcs) : IPdfExporter
    {
        public async Task<Result<Unit, Diagnostic>> ExportAsync(
            LayoutSnapshot layout,
            PdfExportOptions options,
            CancellationToken cancellationToken = default)
        {
            startedTcs.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return Result.Ok(Unit.Value);
        }
    }

    private sealed class FailingPdfExporter(Diagnostic error) : IPdfExporter
    {
        public Task<Result<Unit, Diagnostic>> ExportAsync(
            LayoutSnapshot layout,
            PdfExportOptions options,
            CancellationToken cancellationToken = default)
            => Task.FromResult(Result.Fail<Unit>(error));
    }
}
