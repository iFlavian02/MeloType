using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Avalonia.Fonts.Inter;
using Avalonia.Headless.XUnit;
using ByzWrite.Application.Editing;
using ByzWrite.Application.Services;
using ByzWrite.Core.Documents;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using ByzWrite.DesktopTests.Stubs;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Infrastructure.Storage;
using ByzWrite.Layout.Contracts;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed partial class BookAuthoringAndM2GateDesktopTests
{
    private static readonly FontProfileId LicensedProfileId = new("licensed-fixture-chant");
    private static readonly JsonSerializerOptions IndentedJson = new() { WriteIndented = true };

    [AvaloniaFact]
    public async Task M2_Gate_20_plus_page_book_authoring_reopen_toc_images_offsets_and_vector_pdf_export()
    {
        var ct = TestContext.Current.CancellationToken;
        var tempRoot = Path.Combine(Path.GetTempPath(), $"byzwrite-s075-m2-{Guid.NewGuid():N}");
        var fontsDir = Path.Combine(tempRoot, "fonts");
        var profilesDir = Path.Combine(tempRoot, "profiles");
        var sourceDir = Path.Combine(tempRoot, "source");
        var dirA = Path.Combine(tempRoot, "dirA");
        var dirB = Path.Combine(tempRoot, "dirB");
        var recoveryDir = Path.Combine(tempRoot, "recovery");
        Directory.CreateDirectory(fontsDir);
        Directory.CreateDirectory(profilesDir);
        Directory.CreateDirectory(sourceDir);
        Directory.CreateDirectory(dirA);
        Directory.CreateDirectory(dirB);
        Directory.CreateDirectory(recoveryDir);

        try
        {
            var regularBytes = ExtractInterRegularBytes();
            var regularPath = Path.Combine(fontsDir, "Inter-Regular.ttf");
            await File.WriteAllBytesAsync(regularPath, regularBytes, ct);
            var regularSha = Convert.ToHexStringLower(SHA256.HashData(regularBytes));
            WriteLicensedProfile(Path.Combine(profilesDir, "licensed-fixture-chant.json"), regularSha);

            var vignettePath = Path.Combine(sourceDir, "vignette.png");
            var crossPath = Path.Combine(sourceDir, "cross.png");
            await File.WriteAllBytesAsync(vignettePath, CreatePngBytes(240, 80, new SKColor(0x99, 0x1B, 0x1B)), ct);
            await File.WriteAllBytesAsync(crossPath, CreatePngBytes(48, 48, new SKColor(0x1E, 0x3A, 0x8A)), ct);

            var bookPathA = Path.Combine(dirA, "m2-authored-book.psbook");
            var bookPathB = Path.Combine(dirB, "m2-authored-book-moved.psbook");
            var pdfPath = Path.Combine(dirB, "m2-authored-book.pdf");

            void ConfigureFixtureServices(IServiceCollection services)
            {
                StubServiceOverrides.ApplyAll(services);
                services.AddSingleton(new FontResolverOptions
                {
                    ProfilesDirectory = profilesDir,
                    FontsDirectory = fontsDir,
                    DefaultFallbackNotationProfileId = LicensedProfileId,
                    ExplicitTextFontFiles = ImmutableArray.Create(regularPath),
                    FallbackTextFontFamilies = ImmutableArray.Create("Inter"),
                });
                services.AddSingleton(new RecoveryStoreOptions(recoveryDir));
            }

            int authoredPageCount;
            int authoredTocCount;
            BlockId manualClusterBlockId;
            InlineId manualClusterId;
            string selectedTextFont;

            // --- Window 1: Author 20–30 page book with permitted profile, TOC, images, offsets, chants ---
            var dialogStub1 = new QueuedDialogService();
            using (var provider1 = CompositionRoot.BuildServiceProvider(services =>
            {
                ConfigureFixtureServices(services);
                services.AddSingleton<IProjectFileDialogService>(dialogStub1);
            }))
            {
                var resolver = provider1.GetRequiredService<IFontResolver>();
                selectedTextFont = FindPermittedTextFont(resolver) ?? "Inter";

                var window1 = provider1.GetRequiredService<MainWindow>();
                var vm1 = Assert.IsType<MainViewModel>(window1.DataContext);
                window1.Show();

                try
                {
                    vm1.NewProjectIncludeToc = true;
                    vm1.NewDocumentCommand.Execute(null);
                    Assert.True(vm1.HasOpenDocument);
                    Assert.True(vm1.IsTocEnabled);

                    var session = vm1.ActiveSession!;
                    Assert.True(vm1.UpdateTextStyleDefinition(DocumentStyles.BuiltinTextStyleId, fontFamily: selectedTextFont).IsSuccess);
                    Assert.True(vm1.UpdateTextStyleDefinition(DocumentStyles.BuiltinHeadingTextStyleId, fontFamily: selectedTextFont).IsSuccess);
                    Assert.True(vm1.UpdateTextStyleDefinition(DocumentStyles.BuiltinHeading1TextStyleId, fontFamily: selectedTextFont).IsSuccess);
                    Assert.True(vm1.UpdateTextStyleDefinition(DocumentStyles.BuiltinHeading2TextStyleId, fontFamily: selectedTextFont).IsSuccess);
                    Assert.True(vm1.UpdateTextStyleDefinition(DocumentStyles.BuiltinRubricTextStyleId, fontFamily: selectedTextFont).IsSuccess);
                    Assert.True(vm1.UpdateTextStyleDefinition(DocumentStyles.BuiltinLyricsTextStyleId, fontFamily: selectedTextFont).IsSuccess);

                    // Configure mirrored odd/even A4 margins and running furniture.
                    vm1.MirrorMargins = true;
                    vm1.InnerMarginPt = 64.0;
                    vm1.OuterMarginPt = 40.0;
                    vm1.TopMarginPt = 56.69;
                    vm1.BottomMarginPt = 56.69;
                    vm1.PageHeaderTemplate = "{title} — {chapter}";
                    vm1.PageFooterTemplate = "ByzWrite M2 Desktop Gate";
                    vm1.ShowPageNumbers = true;
                    vm1.ApplyPageSettingsCommand.Execute(null);

                    // Insert inline image and decoration block on Chapter 1.
                    dialogStub1.EnqueueImagePath(crossPath);
                    await vm1.InsertImageCommand.ExecuteAsync(null);
                    dialogStub1.EnqueueImagePath(vignettePath);
                    await vm1.InsertDecorationCommand.ExecuteAsync(null);
                    Assert.Equal(2, vm1.EmbeddedImageCount);

                    // Author 12 chapters x multiple paragraphs with mixed Romanian/Greek, compound signs, lyrics, ison, and a manual offset.
                    manualClusterBlockId = default;
                    manualClusterId = default;

                    for (var ch = 1; ch <= 12; ch++)
                    {
                        vm1.NewChapterTitle = $"Chapter {ch}: Tone {ch}";
                        vm1.SelectedChapterPagePolicy = ChapterPagePolicy.NextPage;
                        vm1.InsertChapterBreakCommand.Execute(null);

                        Assert.True(session.InsertParagraphBreak().IsSuccess);
                        vm1.ApplyParagraphStyleCommand.Execute(DocumentStyles.BuiltinHeading1ParagraphStyleId);
                        Assert.True(session.InsertText($"Slujba {ch} — Κύριε ἐλέησον").IsSuccess);

                        Assert.True(session.InsertParagraphBreak().IsSuccess);
                        vm1.ApplyParagraphStyleCommand.Execute(DocumentStyles.BuiltinHeading2ParagraphStyleId);
                        Assert.True(session.InsertText($"Stihira {ch}.1 — ăâîșț").IsSuccess);

                        if (ch == 4)
                        {
                            vm1.NewChantName = "Doxastikon";
                            vm1.StartNewChantCommand.Execute(null);
                        }

                        for (var p = 1; p <= 5; p++)
                        {
                            Assert.True(session.InsertParagraphBreak().IsSuccess);
                            vm1.ApplyParagraphStyleCommand.Execute(DocumentStyles.BuiltinMusicParagraphStyleId);
                            Assert.True(session.InsertText($"Cântarea {ch}.{p} (ăâîșț) Κύριε ἐλέησον, ψυχῶν ἡμῶν ").IsSuccess);

                            if (p == 1)
                            {
                                Assert.True(session.InsertMartyria(new SignId("martyria.pa_note")).IsSuccess);
                            }

                            for (var n = 0; n < 4; n++)
                            {
                                var sign = n % 2 == 0
                                    ? new SignId("neume.oligon_kentima_below")
                                    : new SignId("neume.oligon_hypsili");
                                Assert.True(session.InsertNeumeCluster(sign).IsSuccess);
                                Assert.True(session.AddComponentToActiveCluster(new SignId("time.klasma")).IsSuccess);
                                if (n == 0)
                                {
                                    Assert.True(session.AddComponentToActiveCluster(new SignId("fthora.diatonic_pa")).IsSuccess);
                                    Assert.True(session.SetIsonOnActiveCluster(PitchDescriptor.Pa, new SignId("ison.pa")).IsSuccess);
                                }
                                else if (n == 3)
                                {
                                    Assert.True(session.StopIsonOnActiveCluster(new SignId("ison.stop")).IsSuccess);
                                }

                                if (ch == 1 && p == 1 && n == 1)
                                {
                                    var cluster = session.ActiveCluster!;
                                    manualClusterId = cluster.Id;
                                    manualClusterBlockId = session.ActiveParagraph!.Id;
                                    Assert.True(session.BeginVisualDrag(
                                        new VisualAdjustmentTarget(manualClusterBlockId, manualClusterId, VisualAdjustmentTargetKind.ClusterBase),
                                        24.0).IsSuccess);
                                    Assert.True(session.UpdateVisualDragDeltaEm(0.22, -0.14).IsSuccess);
                                    Assert.True(session.CommitVisualDrag().IsSuccess);
                                }
                            }
                        }

                        // Ensure each chapter comfortably spans 2-3 pages so total lands in [20, 30].
                        vm1.InsertPageBreakCommand.Execute(null);
                        Assert.True(session.InsertParagraphBreak().IsSuccess);
                        Assert.True(session.InsertText($"Continuare capitol {ch} — Slavă lui Dumnezeu în ceruri.").IsSuccess);
                    }

                    // Wait for paged layout + TOC stabilization.
                    await vm1.ActivePagedLayoutCoordinator!.WaitForIdleAsync(ct);
                    Assert.NotNull(vm1.ActivePagedLayout);
                    Assert.True(vm1.ActivePagedLayout.TocConverged);
                    Assert.False(vm1.HasTocConvergenceWarning);
                    Assert.False(vm1.HasResourceWarnings);
                    Assert.InRange(vm1.ActivePagedLayout.Pages.Length, 20, 30);
                    Assert.Equal(24, vm1.ActivePagedLayout.TocEntries.Length);

                    // Verify newly authored neumes picked up the licensed compatible profile, never hardcoded ez-psaltica.
                    var allClusters = session.CurrentSnapshot.Document.Blocks
                        .OfType<FlowParagraph>()
                        .SelectMany(static p => p.Inlines)
                        .OfType<NeumeCluster>()
                        .ToArray();
                    Assert.NotEmpty(allClusters);
                    Assert.All(allClusters, c => Assert.Equal(LicensedProfileId, c.MusicFontProfileId));

                    authoredPageCount = vm1.ActivePagedLayout.Pages.Length;
                    authoredTocCount = vm1.ActivePagedLayout.TocEntries.Length;

                    dialogStub1.EnqueueSavePath(bookPathA);
                    await vm1.SaveDocumentCommand.ExecuteAsync(null);
                    Assert.False(vm1.IsDirty);
                    Assert.True(File.Exists(bookPathA));
                }
                finally
                {
                    window1.Close();
                }
            }

            // Delete original source PNGs and move .psbook to a new directory.
            Directory.Delete(sourceDir, recursive: true);
            File.Move(bookPathA, bookPathB);
            Directory.Delete(dirA, recursive: true);

            // --- Window 2: Reopen moved .psbook, verify layout/assets/offsets, and export vector PDF ---
            var dialogStub2 = new QueuedDialogService();
            using (var provider2 = CompositionRoot.BuildServiceProvider(services =>
            {
                ConfigureFixtureServices(services);
                services.AddSingleton<IProjectFileDialogService>(dialogStub2);
            }))
            {
                var window2 = provider2.GetRequiredService<MainWindow>();
                var vm2 = Assert.IsType<MainViewModel>(window2.DataContext);
                window2.Show();

                try
                {
                    dialogStub2.EnqueueOpenPath(bookPathB);
                    await vm2.OpenDocumentCommand.ExecuteAsync(null);
                    await vm2.ActivePagedLayoutCoordinator!.WaitForIdleAsync(ct);

                    Assert.True(vm2.HasOpenDocument);
                    Assert.False(vm2.HasResourceWarnings);
                    Assert.Equal(2, vm2.EmbeddedImageCount);
                    Assert.NotNull(vm2.ActivePagedLayout);
                    Assert.True(vm2.ActivePagedLayout.TocConverged);
                    Assert.Equal(authoredPageCount, vm2.ActivePagedLayout.Pages.Length);
                    Assert.Equal(authoredTocCount, vm2.ActivePagedLayout.TocEntries.Length);

                    var reopenedManual = vm2.ActiveSession!.CurrentSnapshot.Document.Blocks
                        .OfType<FlowParagraph>()
                        .Single(b => b.Id == manualClusterBlockId)
                        .Inlines.OfType<NeumeCluster>()
                        .Single(c => c.Id == manualClusterId);
                    Assert.Equal(0.22, reopenedManual.VisualOverrides.BaseOffsetEm.X, 4);
                    Assert.Equal(-0.14, reopenedManual.VisualOverrides.BaseOffsetEm.Y, 4);

                    // Confirm editor PNG surface renders cleanly.
                    var editorPng = vm2.PagedSurfacePainter!.RenderPageToPng(
                        vm2.ActivePagedLayout,
                        vm2.ActivePagedLayout.Pages[0],
                        dpi: 72.0);
                    Assert.True(editorPng.IsSuccess);
                    Assert.NotEmpty(editorPng.Value);

                    // Export vector PDF from the reopened book.
                    dialogStub2.EnqueuePdfPath(pdfPath);
                    await vm2.ExportPdfCommand.ExecuteAsync(null);

                    Assert.False(vm2.IsPdfExportInProgress);
                    Assert.True(File.Exists(pdfPath), $"Expected PDF to be written. Feedback: {vm2.FeedbackMessage}");
                    Assert.Empty(Directory.GetFiles(dirB, "*.tmp"));
                    Assert.Contains("m2-authored-book.pdf", vm2.FeedbackMessage, StringComparison.Ordinal);
                    Assert.Contains(authoredPageCount.ToString(System.Globalization.CultureInfo.InvariantCulture), vm2.FeedbackMessage, StringComparison.Ordinal);

                    var pdfBytes = await File.ReadAllBytesAsync(pdfPath, ct);
                    var latin1 = Encoding.Latin1.GetString(pdfBytes);
                    Assert.StartsWith("%PDF-", latin1, StringComparison.Ordinal);
                    Assert.EndsWith("%%EOF", latin1.TrimEnd(), StringComparison.Ordinal);
                    Assert.Contains("/FontFile2", latin1, StringComparison.Ordinal);
                    Assert.Equal(authoredPageCount, MediaBoxRegex().Count(latin1));
                }
                finally
                {
                    window2.Close();
                }
            }
        }
        finally
        {
            try
            {
                if (Directory.Exists(tempRoot))
                {
                    Directory.Delete(tempRoot, recursive: true);
                }
            }
            catch (IOException)
            {
            }
        }
    }

    private static string? FindPermittedTextFont(IFontResolver resolver)
    {
        string[] candidates = ["Times New Roman", "Palatino Linotype", "Noto Serif", "DejaVu Serif", "Liberation Serif", "Arial"];
        foreach (var candidate in candidates)
        {
            var regular = resolver.ResolveTextFont(candidate, 11.0, isBold: false, isItalic: false);
            var bold = resolver.ResolveTextFont(candidate, 11.0, isBold: true, isItalic: false);
            var italic = resolver.ResolveTextFont(candidate, 11.0, isBold: false, isItalic: true);
            if (regular.IsSuccess && !regular.Value.IsFallback && !regular.Value.Identity.IsPdfEmbeddingRestrictedByOs2 &&
                bold.IsSuccess && !bold.Value.IsFallback && !bold.Value.Identity.IsPdfEmbeddingRestrictedByOs2 &&
                italic.IsSuccess && !italic.Value.IsFallback && !italic.Value.Identity.IsPdfEmbeddingRestrictedByOs2)
            {
                return candidate;
            }
        }

        return null;
    }

    private static byte[] ExtractInterRegularBytes()
    {
        var assembly = typeof(InterFontCollection).Assembly;
        using var stream = assembly.GetManifestResourceStream("!AvaloniaResources")
            ?? throw new InvalidOperationException("Avalonia.Fonts.Inter does not contain !AvaloniaResources.");
        using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
        var indexLength = reader.ReadInt32();
        var version = reader.ReadInt32();
        if (version != 2)
        {
            throw new InvalidOperationException($"Unexpected AvaloniaResources version {version}.");
        }

        var entryCount = reader.ReadInt32();
        var payloadBase = 4L + indexLength;
        for (var i = 0; i < entryCount; i++)
        {
            var path = reader.ReadString();
            var offset = reader.ReadInt32();
            var size = reader.ReadInt32();
            if (string.Equals(path, "/Assets/Inter-Regular.ttf", StringComparison.OrdinalIgnoreCase))
            {
                stream.Seek(payloadBase + offset, SeekOrigin.Begin);
                var data = new byte[size];
                var read = 0;
                while (read < size)
                {
                    var n = stream.Read(data, read, size - read);
                    if (n <= 0)
                    {
                        throw new EndOfStreamException("Unexpected EOF extracting Inter-Regular.ttf.");
                    }

                    read += n;
                }

                return data;
            }
        }

        throw new FileNotFoundException("Inter-Regular.ttf not found in Avalonia.Fonts.Inter.");
    }

    private static void WriteLicensedProfile(string outputPath, string sha256)
    {
        const string subFontId = "lic_main";
        var profile = new
        {
            schemaVersion = "1.0.0",
            profileId = LicensedProfileId.Value,
            profileVersion = "1.0.0",
            displayName = "Licensed Fixture Chant (Inter Regular, OFL-1.1)",
            compositionStrategy = "GeometricAnchors",
            licensing = new
            {
                licenseName = "SIL Open Font License 1.1 (Fixture)",
                allowRedistribution = true,
                allowDocumentEmbedding = true,
                allowPdfEmbedding = true,
                allowPdfOutlines = false,
            },
            subFonts = new[]
            {
                new
                {
                    subFontId,
                    fileName = "Inter-Regular.ttf",
                    familyName = "Inter",
                    role = "PrimaryNotation",
                    unitsPerEm = 2048,
                    ascenderUnits = 1984,
                    descenderUnits = -494,
                    cmapMode = "Unicode",
                    scaleFactor = 1.0,
                    baselineShiftEm = 0.0,
                    sha256,
                },
            },
            metrics = new
            {
                defaultFontSizePt = 18.0,
                defaultClusterGapEm = 0.25,
                lyricsBaselineOffsetEm = -0.35,
                isonBaselineOffsetEm = 0.0,
                martyriaBaselineOffsetEm = 0.0,
            },
            signs = new Dictionary<string, object>
            {
                ["neume.ison"] = new { defaultGlyph = new { subFontId, charCode = 0x0399 }, placementMode = "Advance", widthClass = "Medium" },
                ["neume.oligon"] = new { defaultGlyph = new { subFontId, charCode = 0x039F }, placementMode = "Advance", widthClass = "Wide" },
                ["neume.petaste"] = new { defaultGlyph = new { subFontId, charCode = 0x03A0 }, placementMode = "Advance", widthClass = "Medium" },
                ["neume.oligon_kentima_below"] = new { defaultGlyph = new { subFontId, charCode = 0x0042 }, placementMode = "Advance", widthClass = "Wide" },
                ["neume.oligon_hypsili"] = new { defaultGlyph = new { subFontId, charCode = 0x0048 }, placementMode = "Advance", widthClass = "Wide" },
                ["time.klasma"] = new { defaultGlyph = new { subFontId, charCode = 0x0027 }, placementMode = "BackstrikeFromBaseEnd", advancePolicy = "ZeroAdvance" },
                ["fthora.diatonic_pa"] = new { defaultGlyph = new { subFontId, charCode = 0x03C6 }, placementMode = "BackstrikeFromBaseEnd", advancePolicy = "ZeroAdvance", defaultColorRole = "RubricRed" },
                ["martyria.pa_note"] = new { defaultGlyph = new { subFontId, charCode = 0x03C0 }, placementMode = "Advance", widthClass = "Narrow", defaultColorRole = "RubricRed" },
                ["martyria.pa_sign"] = new { defaultGlyph = new { subFontId, charCode = 0x0031 }, placementMode = "Advance", widthClass = "Narrow", defaultColorRole = "RubricRed" },
                ["ison.pa"] = new { defaultGlyph = new { subFontId, charCode = 0x0070 }, placementMode = "BackstrikeFromBaseEnd", advancePolicy = "ZeroAdvance", defaultColorRole = "RubricRed" },
                ["ison.stop"] = new { defaultGlyph = new { subFontId, charCode = 0x00D7 }, placementMode = "BackstrikeFromBaseEnd", advancePolicy = "ZeroAdvance", defaultColorRole = "RubricRed" },
            },
        };

        File.WriteAllText(outputPath, JsonSerializer.Serialize(profile, IndentedJson), Encoding.UTF8);
    }

    private static byte[] CreatePngBytes(int width, int height, SKColor fill)
    {
        var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        surface.Canvas.Clear(fill);
        using var image = surface.Snapshot();
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        return encoded.ToArray();
    }

    [GeneratedRegex(@"/MediaBox\s+\[\s*[-\d.]+\s+[-\d.]+\s+[-\d.]+\s+[-\d.]+\s*\]", RegexOptions.CultureInvariant)]
    private static partial Regex MediaBoxRegex();

    private sealed class QueuedDialogService : IProjectFileDialogService
    {
        private readonly Queue<string?> _openPaths = new();
        private readonly Queue<string?> _savePaths = new();
        private readonly Queue<string?> _imagePaths = new();
        private readonly Queue<string?> _pdfPaths = new();

        public void EnqueueOpenPath(string? path) => _openPaths.Enqueue(path);
        public void EnqueueSavePath(string? path) => _savePaths.Enqueue(path);
        public void EnqueueImagePath(string? path) => _imagePaths.Enqueue(path);
        public void EnqueuePdfPath(string? path) => _pdfPaths.Enqueue(path);

        public Task<string?> PickOpenProjectFileAsync(ProjectFileDialogRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(_openPaths.Count > 0 ? _openPaths.Dequeue() : null);

        public Task<string?> PickSaveProjectFileAsync(ProjectFileDialogRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(_savePaths.Count > 0 ? _savePaths.Dequeue() : null);

        public Task<string?> PickOpenImageFileAsync(ProjectFileDialogRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(_imagePaths.Count > 0 ? _imagePaths.Dequeue() : null);

        public Task<string?> PickExportPdfFileAsync(ProjectFileDialogRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(_pdfPaths.Count > 0 ? _pdfPaths.Dequeue() : null);
    }
}
