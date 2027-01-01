using System.Collections;
using System.Reflection;
using ByzWrite.Application;
using ByzWrite.Application.Contracts;
using ByzWrite.Application.Pdf;
using ByzWrite.Application.Selection;
using ByzWrite.Application.Services;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Fonts;
using ByzWrite.Core.Results;
using ByzWrite.Desktop;
using ByzWrite.Infrastructure;
using ByzWrite.Layout;
using ByzWrite.Layout.Composition;
using ByzWrite.Layout.Contracts;
using ByzWrite.Layout.HitTesting;
using ByzWrite.Layout.Lines;
using ByzWrite.Playback;
using ByzWrite.Playback.Contracts;
using NetArchTest.Rules;
using Xunit;

namespace ByzWrite.UnitTests.Architecture;

public sealed class ArchitectureTests
{
    private static readonly Assembly CoreAssembly = typeof(Diagnostic).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(ApplicationAssemblyMarker).Assembly;
    private static readonly Assembly LayoutAssembly = typeof(LayoutAssemblyMarker).Assembly;
    private static readonly Assembly PlaybackAssembly = typeof(PlaybackAssemblyMarker).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(InfrastructureAssemblyMarker).Assembly;
    private static readonly Assembly DesktopAssembly = typeof(ViewLocator).Assembly;

    private static readonly string[] CoreForbiddenNamespaces =
    [
        "ByzWrite.Application",
        "ByzWrite.Layout",
        "ByzWrite.Playback",
        "ByzWrite.Infrastructure",
        "ByzWrite.Desktop",
        "Avalonia",
        "SkiaSharp",
        "HarfBuzzSharp",
        "PDFtoImage",
        "SoundFlow",
        "System.Net.Http",
        "Microsoft.Extensions",
    ];

    [Fact]
    public void Core_must_only_reference_dotnet_bcl()
    {
        var assemblyViolations = ArchitectureRuleValidator.FindDisallowedCoreReferences(CoreAssembly);
        Assert.Empty(assemblyViolations);

        var netArchResult = Types.InAssembly(CoreAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(CoreForbiddenNamespaces)
            .GetResult();

        Assert.True(
            netArchResult.IsSuccessful,
            $"Core has forbidden dependencies: {string.Join(", ", netArchResult.FailingTypeNames ?? [])}");
    }

    [Fact]
    public void Middle_layers_must_only_reference_core_among_project_assemblies()
    {
        var allowed = new HashSet<string>(StringComparer.Ordinal) { "ByzWrite.Core" };
        string[] forbidden = ["Avalonia", "SkiaSharp", "HarfBuzzSharp", "PDFtoImage", "SoundFlow"];

        foreach (var assembly in new[] { ApplicationAssembly, LayoutAssembly, PlaybackAssembly })
        {
            var violations = ArchitectureRuleValidator.FindDisallowedProjectReferences(assembly, allowed, forbidden);
            Assert.True(
                violations.Count == 0,
                $"{assembly.GetName().Name} has forbidden references: {string.Join(", ", violations)}");
        }
    }

    [Fact]
    public void Infrastructure_must_not_reference_desktop_or_avalonia()
    {
        var allowed = new HashSet<string>(StringComparer.Ordinal)
        {
            "ByzWrite.Core",
            "ByzWrite.Application",
            "ByzWrite.Layout",
            "ByzWrite.Playback",
        };
        string[] forbidden = ["Avalonia"];

        var violations = ArchitectureRuleValidator.FindDisallowedProjectReferences(InfrastructureAssembly, allowed, forbidden);
        Assert.Empty(violations);

        var netArchResult = Types.InAssembly(InfrastructureAssembly)
            .ShouldNot()
            .HaveDependencyOnAny("ByzWrite.Desktop", "Avalonia")
            .GetResult();

        Assert.True(netArchResult.IsSuccessful);
    }

    [Fact]
    public void Desktop_views_and_viewmodels_must_not_depend_on_infrastructure_or_di_container()
    {
        var result = Types.InAssembly(DesktopAssembly)
            .That()
            .ResideInNamespace("ByzWrite.Desktop.Views")
            .Or()
            .ResideInNamespace("ByzWrite.Desktop.ViewModels")
            .ShouldNot()
            .HaveDependencyOnAny("ByzWrite.Infrastructure", "Microsoft.Extensions.DependencyInjection")
            .GetResult();

        Assert.True(
            result.IsSuccessful,
            $"Desktop Views/ViewModels have forbidden dependencies: {string.Join(", ", result.FailingTypeNames ?? [])}");

        var vmResult = Types.InAssembly(DesktopAssembly)
            .That()
            .ResideInNamespace("ByzWrite.Desktop.ViewModels")
            .ShouldNot()
            .HaveDependencyOn("System.IServiceProvider")
            .GetResult();

        Assert.True(
            vmResult.IsSuccessful,
            $"Desktop ViewModels depend on IServiceProvider: {string.Join(", ", vmResult.FailingTypeNames ?? [])}");
    }

    [Fact]
    public void Core_must_not_reference_service_provider()
    {
        var netArchResult = Types.InAssembly(CoreAssembly)
            .ShouldNot()
            .HaveDependencyOnAny("System.IServiceProvider", "Microsoft.Extensions.DependencyInjection")
            .GetResult();

        Assert.True(netArchResult.IsSuccessful);
    }

    [Fact]
    public void Core_public_types_must_not_expose_mutable_setters_or_mutable_collections()
    {
        var publicTypes = CoreAssembly.GetExportedTypes()
            .Where(static t => !(t.IsAbstract && t.IsSealed) && !t.IsEnum);

        AssertTypesAreStrictlyImmutable(publicTypes);
    }

    [Fact]
    public void LayoutSnapshot_and_PerformanceTimeline_types_must_be_strictly_immutable()
    {
        Type[] derivedModelTypes =
        [
            typeof(LayoutSnapshot),
            typeof(PageLayout),
            typeof(LineLayout),
            typeof(DisplayImageCommand),
            typeof(PageFurnitureElement),
            typeof(TocEntryLayout),
            typeof(PageAnchor),
            typeof(WrappedRowLayout),
            typeof(ParagraphLayoutResult),
            typeof(DisplayGlyphRun),
            typeof(DisplayGlyph),
            typeof(HitTestIndex),
            typeof(HitTestTarget),
            typeof(NotationFontProfile),
            typeof(ResolvedNotationProfile),
            typeof(ResolvedTextFont),
            typeof(FontIdentity),
            typeof(ShapedTextResult),
            typeof(ShapedGlyph),
            typeof(ComposedCluster),
            typeof(ComposedClusterPart),
            typeof(ComposedLyrics),
            typeof(SingleLineLayoutResult),
            typeof(LineFragment),
            typeof(ComponentHitBox),
            typeof(LineHitTestResult),
            typeof(PageViewportLayoutOptions),
            typeof(PageViewportSlot),
            typeof(VisiblePageRange),
            typeof(ViewportPointDip),
            typeof(ViewportRectDip),
            typeof(PagePointHit),
            typeof(PagedHitTestResult),
            typeof(PagedCaretLocation),
            typeof(PdfExportOptions),
            typeof(PdfExportPreflightResult),
            typeof(PdfFontRenderPlanEntry),
            typeof(PerformanceTimeline),
            typeof(PerformanceEvent),
            typeof(RationalBeat),
            typeof(ScoreInterpretationOptions),
            typeof(ScaleDefinition),
            typeof(ScaleProfileRegistry),
            typeof(MusicalInterpretationState),
            typeof(FthoraRule),
            typeof(AccidentalRule),
            typeof(ExtendedIsonIndicatorRule),
            typeof(ProlongationRule),
            typeof(TemporalModifierRule),
            typeof(CompoundIntervalRule),
            typeof(SignCoverageEntry),
            typeof(CategoryCoverageSummary),
            typeof(PlaybackCoverageReport),
            typeof(AudioDeviceConfig),
            typeof(VoiceMixSettings),
            typeof(SynthesisOptions),
            typeof(TimelineSampleSpan),
            typeof(PlaybackPositionSnapshot),
            typeof(TimelineSampleMap),
            typeof(PdfBoxPt),
            typeof(PdfPageMetrics),
            typeof(PdfDocumentInfo),
            typeof(RasterizedPageResult),
            typeof(PdfPageCacheKey),
            typeof(PdfPageCacheMetrics),
            typeof(ImageSourceTransform),
            typeof(OriginalImagePayload),
            typeof(DecodedSourceImage),
            typeof(ClipboardImageData),
            typeof(SelectionRectD),
            typeof(PixelCropRect),
            typeof(ViewportMappingContext),
            typeof(PdfPixelProjection),
            typeof(PdfSelectionMapping),
            typeof(ImageSelectionMapping),
            typeof(NormalizedPointD),
            typeof(PerspectiveQuad),
            typeof(CropCorrectionParameters),
            typeof(PdfCropPreparationRecipe),
            typeof(ImageCropPreparationRecipe),
            typeof(PreparedCropResult),
            typeof(DeskewEstimateResult),
            typeof(ProjectiveHomography2D),
            typeof(TranscriptionRequestCaptureOptions),
            typeof(TranscriptionRequestSubmission),
            typeof(BookmarkResolutionResult),
            typeof(OnlineMultimodalProviderOptions),
            typeof(SpecializedPipelineOptions),
        ];

        AssertTypesAreStrictlyImmutable(derivedModelTypes);
    }

    private static void AssertTypesAreStrictlyImmutable(IEnumerable<Type> publicTypes)
    {
        foreach (var type in publicTypes)
        {
            foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (prop.SetMethod is not null && prop.SetMethod.IsPublic)
                {
                    var isInitOnly = prop.SetMethod.ReturnParameter
                        .GetRequiredCustomModifiers()
                        .Any(static m => m.FullName == "System.Runtime.CompilerServices.IsExternalInit");

                    Assert.True(isInitOnly, $"{type.FullName}.{prop.Name} exposes a mutable public setter.");
                }

                var propType = prop.PropertyType;
                Assert.False(propType.IsArray, $"{type.FullName}.{prop.Name} exposes a mutable array.");

                if (propType.IsGenericType)
                {
                    var genericDef = propType.GetGenericTypeDefinition();
                    Assert.NotEqual(typeof(List<>), genericDef);
                    Assert.NotEqual(typeof(Dictionary<,>), genericDef);
                    Assert.NotEqual(typeof(HashSet<>), genericDef);
                    Assert.NotEqual(typeof(IList<>), genericDef);
                    Assert.NotEqual(typeof(ICollection<>), genericDef);
                }

                Assert.NotEqual(typeof(IList), propType);
            }
        }
    }

    [Theory]
    [InlineData("Avalonia.Base")]
    [InlineData("SkiaSharp")]
    [InlineData("System.Net.Http")]
    [InlineData("ByzWrite.Application")]
    [InlineData("Microsoft.Extensions.DependencyInjection")]
    public void Validator_rejects_illegal_reference_in_core(string illegalAssembly)
    {
        var violations = ArchitectureRuleValidator.FindDisallowedCoreReferences(["System.Runtime", illegalAssembly]);
        Assert.Contains(illegalAssembly, violations);
    }
}
