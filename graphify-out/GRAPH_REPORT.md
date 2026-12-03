# Graph Report - ByzWrite  (2026-12-03)

## Corpus Check
- 229 files · ~138,033 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 22 file(s) not represented in the graph (top: .axaml 6, .TTF 4, .props 4)

## Summary
- 3032 nodes · 7649 edges · 174 communities (149 shown, 25 thin omitted)
- Extraction: 86% EXTRACTED · 14% INFERRED · 0% AMBIGUOUS · INFERRED: 1055 edges (avg confidence: 0.86)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `03e0bc84`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Stage 11 — Recunoaștere AI: evaluare și alegerea abordării
- Stage 05 — Salvare, recuperare și proiecte portabile
- steps
- Stage 04 — Editor interactiv și cele patru moduri
- InputProbeController
- Stage 02 — Model semantic, contracte și Undo/Redo
- inspect_ez_fonts.py
- Stage 08 — Audiție instrumentală de bază
- Stage 13 — Performanță, robustețe și consistență
- 3. Politici și algoritmi
- DisplayListDrawOp
- GEMINI.md — ByzWrite Project Instructions
- Cerințe, jaloane și criterii de acceptare — ByzWrite
- Stage 00 — Exemple, riscuri și decizii verificabile
- 2. Reguli anti-drift și protocol de implementare
- Arhitectură — ByzWrite
- Modelul documentului — ByzWrite
- edge-cases.md
- OperationId
- ByzWrite.Core.Documents
- LoadedFont
- EditorMode
- DualToneAudioProbe.cs
- ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio
- NotationFontProfile
- ArchitectureTests.cs
- Regex
- EditorInputSurface
- ByzWrite.sln
- NotationCatalog
- MixedDocumentFixture.Create
- BookDocumentJsonCodec.ParseInlines
- MainWindow
- LoadedFont
- 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)
- ByzWrite.Core.Results
- InputModels.cs
- MainWindowShellTests.cs
- DocumentReducer.Apply
- InputProbeController.HandleKeyDown
- LayoutSnapshot
- UiStrings
- FontProbe.csproj
- 3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)
- AssetReference
- ByzWrite — S00.5 Input, Modes & IME Probe
- PlatformProbe.csproj
- CatalogIssue
- DefaultFontResolver
- DisplaySupportStatus
- CatalogModels.cs
- catalog-probe/Models/FontProfileModels.cs
- ByzWrite.Application.Editing
- InlineNode
- BackendRuntimeInfo
- UndoRedoHistory
- Diagnostic.Error
- AnchorRole
- CatalogProbe.csproj
- Program.BuildAvaloniaApp
- SubFontRole
- ImmutableArray
- Diagnostic
- DocumentSnapshot
- ByzWrite.Spikes.FontProbe.Models
- NeumeCluster
- MusicSection
- Fact
- ByzWrite — `CatalogProbe` (`S00.6`)
- DocumentRevision
- EditorInputSurface.cs
- MainWindowShellTests.MainWindow_renders_all_menus_empty_document_area_and_collapsible_side_panel
- MainViewModel
- Obiectiv observabil
- EditorShellController
- LoadedFontHandle
- CatalogIssue
- BookDocument
- SpecimenRenderer.RenderMinimalSpecimen
- ViewModelBase.cs
- OperationId
- ClusterComposer.Compose
- Program.Main
- Task: S01.4 — CI Windows și macOS (build + teste headless)
- EditorSession
- CatalogTypes.cs
- Fact
- IReadOnlyList
- MusicSectionId
- ImmutableArrayEquality.GetHashCode
- ByzWrite.Desktop.csproj
- CatalogSignEntry
- ByzWrite.IntegrationTests.csproj
- Builder
- system_collections_immutable
- Task: S02.5 — Istoric Undo/Redo
- InputProbe.csproj
- SignCategory
- TranscriptionJsonCodec.ParseLines
- ChangeSet
- NotationFontProfileTypes.cs
- Obiectiv observabil
- TranscriptionClusterProposal
- ArchitectureTests.cs
- ILayoutEngine.cs
- Result
- TranscriptionProposal
- SignMapping
- DocumentStyles
- ImmutableArrayEquality.Normalize
- DecorationBlock
- ParagraphStyle
- TextStyle
- DisplayGlyphRun
- PerformanceTimeline.cs
- Program.Main
- MinimalPlaybackHint
- MusicStyle
- MeasuredClusterResult
- NotationCatalog
- EzReference
- PageLayout
- LyricsNavigationOutcome
- ContextualVariantRule
- CaretPosition
- PointPt
- ShapedTextResult
- ProbeDisplayList
- SubFontDescriptor
- ResolvedSubFont
- FontResolverOptions
- ChangeFlags
- RectPt
- LineLayout
- NotationFontProfile
- Task: S02.2 — Catalog și validatori
- Diagnostic
- SubFontRole
- BlockId
- ContextualCondition
- ResolvedNotationProfile
- IFileSystemService
- PositionedGlyphRun
- EditorMode
- UndoData
- NotationFontPickerEntry
- NotationFontProfileLoader.LoadFromJson
- DisplayListControl.cs
- InfrastructureServiceCollectionExtensions.cs
- ReducerContext
- GlyphRef
- DocumentBlocks.cs
- LicensingMetadata
- avalonia
- TranscriptionImporter.BuildImportTransaction
- ReflowRange
- GraphemeHelper
- ViewLocator.cs
- ProfileMetrics
- SubFontRole
- Task: S01.2 — Fereastra aplicației
- InMemoryLogger
- ByzWrite.UnitTests.csproj
- UndoHistoryOptions
- Task: S00.4 — Alegerea dependențelor și probe PDF / Audio
- ITextShaper.Shape
- MainWindow

## God Nodes (most connected - your core abstractions)
1. `InputProbeController` - 70 edges
2. `BookDocument` - 59 edges
3. `BlockId` - 58 edges
4. `UiStrings` - 55 edges
5. `NeumeCluster` - 53 edges
6. `InlineId` - 52 edges
7. `ByzWrite.Core.Documents` - 51 edges
8. `FlowParagraph` - 49 edges
9. `DefaultFontResolver` - 48 edges
10. `CaretPosition` - 47 edges

## Surprising Connections (you probably didn't know these)
- `Status implementare — ByzWrite` --references--> `DiagnosticCodes`  [INFERRED]
  PLAN/status.md → src/ByzWrite.Core/Validation/DiagnosticCodes.cs
- `Criterii de acceptare` --references--> `UiStrings`  [INFERRED]
  docs/tasks/S01.2.md → src/ByzWrite.Desktop/Resources/UiStrings.cs
- `7. Evaluarea Porții Stage 00 (`M0`)` --references--> `ProbeDisplayList`  [INFERRED]
  docs/notation-catalog.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.2.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.4.md → spikes/font-probe/Models/ProbeDisplayList.cs

## Import Cycles
- None detected.

## Communities (174 total, 25 thin omitted)

### Community 0 - "Stage 11 — Recunoaștere AI: evaluare și alegerea abordării"
Cohesion: 0.09
Nodes (21): S10.1 — Vizualizator PDF, S10.2 — Fotografii și snip-uri, S10.3 — Coordonatele selecției, S10.4 — Pregătirea imaginii, S10.5 — Cererea și bookmarkul, S11.1 — Dataset și protocol, S11.2 — Ground truth structurat, S11.3 — Baseline multimodal (+13 more)

### Community 1 - "Stage 05 — Salvare, recuperare și proiecte portabile"
Cohesion: 0.10
Nodes (19): S05.1 — Serializare versionată, S05.2 — Save/Open/Save As, S05.3 — Migrații și validarea arhivei, S05.4 — Autosave și recovery, S05.5 — Resurse și fonturi lipsă, S06.1 — Ruperea rândurilor, S06.2 — Paginare A4, S06.3 — Pagini virtualizate (+11 more)

### Community 2 - "steps"
Cohesion: 0.06
Nodes (30): name, runs-on, steps, strategy, concurrency, cancel-in-progress, group, artifact (+22 more)

### Community 3 - "Stage 04 — Editor interactiv și cele patru moduri"
Cohesion: 0.13
Nodes (14): S03.1 — Resolver de fonturi, S03.2 — Text shaping (HarfBuzz), S03.3 — Compoziție de cluster + Golden Tests geometrice, S03.4 — Rând mixt și spațiere + Golden Tests, S03.5 — Preview, hit-test și randare headless PNG, S04.1 — Controller de input și caret, S04.2 — Neume Mode, S04.3 — Lyrics Mode (+6 more)

### Community 4 - "InputProbeController"
Cohesion: 0.10
Nodes (17): ProbeEventLogEntry, InputProbeController, ActiveNodeIndex, ActiveParagraphIndex, DocumentRevision, EventLog, IsComposing, Mode (+9 more)

### Community 5 - "Stage 02 — Model semantic, contracte și Undo/Redo"
Cohesion: 0.14
Nodes (13): S01.1 — Soluție, reguli de build și teste de arhitectură, S01.2 — Fereastra aplicației, S01.3 — Composition root și servicii, S01.4 — CI Windows și macOS (build + teste headless), S02.1 — Tipurile de document (strict imutabile), S02.2 — Catalog și validatori, S02.3 — Contracte C#/JSON, S02.4 — Tranzacții de editare (+5 more)

### Community 6 - "inspect_ez_fonts.py"
Cohesion: 0.13
Nodes (11): 1.1 Fonturi EZ (`Assets/fonts/`), 1.2 Documentație EZ, 1. Materiale de referință EZ disponibile în repository, 2. Fixtures reale necesare de la autor (`S00.1`), 3. Date sintetice (etichetate separat), ByzWrite — Corpus și Fixtures (`S00.1`), extract_cmap(), get_glyph_bbox() (+3 more)

### Community 7 - "Stage 08 — Audiție instrumentală de bază"
Cohesion: 0.14
Nodes (13): S08.1 — Interpretare minimă, S08.2 — Sinteză PCM și două voci, S08.3 — Transport și highlight, S08.4 — Play from neume, S08.5 — Dispozitive și editare în timpul audiției, S09.1 — Specificația muzicală, S09.2 — Profiluri de scară și stare, S09.3 — Mărturii și ftorale (+5 more)

### Community 8 - "Stage 13 — Performanță, robustețe și consistență"
Cohesion: 0.14
Nodes (13): S13.1 — Benchmark reprezentativ, S13.2 — Optimizări măsurate, S13.3 — Recuperare și concurență, S13.4 — Platforme, tastatură și accesibilitate, S13.5 — Pilot cu cărți reale, S14.1 — Pachete desktop, S14.2 — Semnare și distribuire, S14.3 — Testul final înghețat (+5 more)

### Community 9 - "3. Politici și algoritmi"
Cohesion: 0.22
Nodes (8): 1. Contracte între module, 2. Tipuri comune, 3.1 Layout, 3.2 Audiție și pornire din mijloc, 3.3 AI, 3.4 Persistență, 3. Politici și algoritmi, Contracte și politici de execuție — ByzWrite

### Community 10 - "DisplayListDrawOp"
Cohesion: 0.10
Nodes (9): ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe, Chosen Composition Strategy: `GeometricAnchors`, Commands, Observations for `S00.4` (Platform Dependencies), Platform Verification Status, DisplayListControl, DisplayList, DisplayListDrawOp (+1 more)

### Community 11 - "GEMINI.md — ByzWrite Project Instructions"
Cohesion: 0.25
Nodes (7): 1. Identity & Stack, 2. Context Routing (Token-Efficient), 3. `agy` Orchestrator Routing (`Neon` vs `Hydrogen`), 4. Hard Architectural Invariants, 5. Anti-Drift & Execution Rules, 6. Standard Verification Commands, GEMINI.md — ByzWrite Project Instructions

### Community 12 - "Cerințe, jaloane și criterii de acceptare — ByzWrite"
Cohesion: 0.25
Nodes (7): 1. Cerințe confirmate și limite, 2. Ordine de lucru, jaloane și calendar orientativ, 3. Criterii de acceptare și trasabilitate, 4. Puncte deschise, 5. Extensii după versiunea de licență, 6. Surse tehnice, Cerințe, jaloane și criterii de acceptare — ByzWrite

### Community 13 - "Stage 00 — Exemple, riscuri și decizii verificabile"
Cohesion: 0.25
Nodes (7): S00.1 — Corpus și inventar, S00.2 — Probă de fonturi, compunere psaltică și text, S00.3 — Probă AI timpurie, S00.4 — Alegerea dependențelor, S00.5 — Input și taste, S00.6 — Înghețarea primului catalog, Stage 00 — Exemple, riscuri și decizii verificabile

### Community 14 - "2. Reguli anti-drift și protocol de implementare"
Cohesion: 0.29
Nodes (6): 1. Ghid de rutare pentru agentul de cod, 2. Reguli anti-drift și protocol de implementare, Harta fișierelor, PLAN — ByzWrite (Editor de documente și muzică psaltică), Reguli stricte (valabile în toate stage-urile), Template de task (`docs/tasks/<ID>.md`)

### Community 15 - "Arhitectură — ByzWrite"
Cohesion: 0.33
Nodes (5): 1. Decizii de arhitectură, 2. Convenții obligatorii de cod (înghețate din Stage 01), 3. Proiecte și dependențe, 4. Cele trei reprezentări, Arhitectură — ByzWrite

### Community 16 - "Modelul documentului — ByzWrite"
Cohesion: 0.33
Nodes (5): 1. Structură semantică (tipuri imutabile), 2. Paragraf mixt și secțiune muzicală, 3. Ancore, selecție și editare, 4. Fonturi și poziționare, Modelul documentului — ByzWrite

### Community 18 - "OperationId"
Cohesion: 0.20
Nodes (5): IOperationLogger, OperationId, StubOperationLogger, NullOperationLogger, Instance

### Community 19 - "ByzWrite.Core.Documents"
Cohesion: 0.12
Nodes (14): ByzWrite.UnitTests.Editing, ByzWrite.Core.Catalog, ByzWrite.Core.Documents, ByzWrite.Application.Contracts, ByzWrite.UnitTests.Contracts, ByzWrite.UnitTests.Fixtures, ByzWrite.UnitTests.Documents, ByzWrite.Core.Contracts (+6 more)

### Community 20 - "LoadedFont"
Cohesion: 0.13
Nodes (12): FontRegistry, TextFont, LoadedFont, CmapMode, FamilyName, FilePath, FontId, HbFace (+4 more)

### Community 21 - "EditorMode"
Cohesion: 0.11
Nodes (14): 1. Moduri de editare și comutare (`R02`, `R03`, `S00.5`), Reguli de paritate Toolbar ↔ Tastatură și `EC13`, Schema de scurtături remapabile (`ShortcutMap`), EditorMode, FreeText, Ison, Lyrics, Neume (+6 more)

### Community 22 - "DualToneAudioProbe.cs"
Cohesion: 0.11
Nodes (6): ByzWrite.Spikes.PlatformProbe, DualToneAudioProbe, DualToneAudioReport, PdfRasterProbe, PdfRasterReport, Program

### Community 23 - "ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio"
Cohesion: 0.22
Nodes (8): 1. Context, 2. Decision Summary, 4. Exact APIs Consumed, 5. Native Assets & Supported Platforms Matrix, 6. Licensing Audit, 7. Rejected Alternatives, 8. Verification Evidence, ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio

### Community 24 - "NotationFontProfile"
Cohesion: 0.09
Nodes (18): Comenzi de verificare, Constrângeri tehnice critice (din `ez-glyph-dump.json`), Context verificat, Criterii de acceptare, Obiectiv observabil, Pași, Raport final, Scop (+10 more)

### Community 25 - "ArchitectureTests.cs"
Cohesion: 0.12
Nodes (10): ByzWrite.Infrastructure, ByzWrite.IntegrationTests, ByzWrite.Playback, ByzWrite.Layout, ByzWrite.Application, ApplicationAssemblyMarker, InfrastructureAssemblyMarker, LayoutAssemblyMarker (+2 more)

### Community 26 - "Regex"
Cohesion: 0.18
Nodes (3): CatalogValidator, ProfileValidator, LogSanitizer

### Community 27 - "EditorInputSurface"
Cohesion: 0.07
Nodes (14): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.5 — Input și taste, EditorInputSurface, Controller (+6 more)

### Community 28 - "ByzWrite.sln"
Cohesion: 0.25
Nodes (6): Microsoft.NET.Sdk, Avalonia.Headless.XUnit, Microsoft.NET.Test.Sdk, xunit.runner.visualstudio, xunit.v3, Microsoft.NET.Sdk

### Community 29 - "NotationCatalog"
Cohesion: 0.17
Nodes (10): GlyphRef, NotationCatalog, CatalogId, CatalogVersion, Description, DisplayName, OpenIssues, SchemaVersion (+2 more)

### Community 30 - "MixedDocumentFixture.Create"
Cohesion: 0.06
Nodes (29): PageBreakBlock, TocBlock, IncludePageNumbers, MaxHeadingLevel, Title, MartyriaNode, ModeSignId, MusicalRole (+21 more)

### Community 31 - "BookDocumentJsonCodec.ParseInlines"
Cohesion: 0.11
Nodes (10): BookDocumentJsonCodec, AssetId, Value, ComponentId, Value, FontProfileId, DefaultEzPsaltica, Value (+2 more)

### Community 33 - "LoadedFont"
Cohesion: 0.11
Nodes (14): ValidationSummary, FontLoader, TextFont, LoadedFont, ActualSha256, CmapMode, FamilyName, FilePath (+6 more)

### Community 34 - "4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)"
Cohesion: 0.20
Nodes (9): 2. Arhitectura de input în Avalonia (`S3`, `S04.1`, `S04.5`), 3. Diferențe de platformă: Windows vs. macOS (`R01`, `S00.5`), 4.1 `Neume Mode` (`F9`), 4.2 `Ison Mode` (`F10`), 4.3 `Free Text Mode` (`F11` — confirmat), 4.4 `Lyrics Mode` (`F12`), 4.5 Scurtături globale și navigare, 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`) (+1 more)

### Community 35 - "ByzWrite.Core.Results"
Cohesion: 0.08
Nodes (18): ByzWrite.Core.Results, ByzWrite.Application.Logging, ByzWrite.Infrastructure.Logging, ByzWrite.UnitTests.Logging, Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil (+10 more)

### Community 36 - "InputModels.cs"
Cohesion: 0.20
Nodes (6): ByzWrite.Spikes.InputProbe.Models, IProbeNode, Id, ProbeNeumeNode, ProbeParagraph, ProbeTextNode

### Community 37 - "MainWindowShellTests.cs"
Cohesion: 0.27
Nodes (6): ByzWrite.Desktop.Views, ByzWrite.Desktop.ViewModels, ByzWrite.DesktopTests.Stubs, ByzWrite.DesktopTests, ByzWrite.Desktop.Composition, ByzWrite.IntegrationTests.Composition

### Community 38 - "DocumentReducer.Apply"
Cohesion: 0.22
Nodes (12): InlineId, Value, TextRun, Text, TextStyleId, DeleteBackwardOperation, EditTransaction, Description (+4 more)

### Community 39 - "InputProbeController.HandleKeyDown"
Cohesion: 0.41
Nodes (3): HeadlessProbeRunner, InputProbeReport, ScenarioResult

### Community 40 - "LayoutSnapshot"
Cohesion: 0.06
Nodes (22): Context verificat, Criterii de acceptare, Scop, Task: S02.1 — Tipurile de document (strict imutabile), Context verificat, Criterii de acceptare, Obiectiv observabil, Scop (+14 more)

### Community 41 - "UiStrings"
Cohesion: 0.08
Nodes (49): UiStrings, AppTitle, DocumentStatusNone, EmptyDocumentModeHintPrefix, EmptyDocumentShortcutHint, EmptyDocumentSubtitle, EmptyDocumentTitle, MenuEdit (+41 more)

### Community 42 - "FontProbe.csproj"
Cohesion: 0.25
Nodes (7): net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4), Avalonia.Themes.Fluent (12.1.4), HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 43 - "3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)"
Cohesion: 0.12
Nodes (16): 1. Legenda statusului pe 4 axe, 2. Corecturi de denumire față de proba experimentală `S00.2`, 3.1 Semne de interval de bază (`IntervalBase` — 10 semne), 3.2 Semne de interval compuse (`IntervalCompound` — 6 semne), 3.3 Semne temporale (`TimeSign` — 7 semne), 3.4 Semne calitative (`QualitySign` — 5 semne), 3.5 Ftorale (`Fthora` — 4 semne), 3.6 Mărturii (`Martyria` — 7 semne) (+8 more)

### Community 44 - "AssetReference"
Cohesion: 0.06
Nodes (32): AssetKind, Font, Image, SourceScan, AssetReference, ByteLength, DisplayName, Id (+24 more)

### Community 45 - "ByzWrite — S00.5 Input, Modes & IME Probe"
Cohesion: 0.40
Nodes (4): ByzWrite — S00.5 Input, Modes & IME Probe, Checklist verificare manuală (Windows / macOS), Rulare Headless (verificare automată), Rulare Interactivă (Desktop)

### Community 46 - "PlatformProbe.csproj"
Cohesion: 0.17
Nodes (11): HarfBuzzSharp, Microsoft.Extensions.DependencyInjection.Abstractions, Microsoft.Extensions.Logging.Abstractions, PDFtoImage, SkiaSharp, SoundFlow, net10.0, HarfBuzzSharp (8.3.1.3) (+3 more)

### Community 47 - "CatalogIssue"
Cohesion: 0.12
Nodes (16): CatalogIssue, IssueOwner, Author, Engineering, Joint, IssueSeverity, BlockerForM0, Info (+8 more)

### Community 48 - "DefaultFontResolver"
Cohesion: 0.10
Nodes (7): DefaultFontResolver, CachedTextFontEntry, LoadDiagnostics, TextFontCacheKey, ILoadedFontProvider, IFontResolver, LoadDiagnostics

### Community 49 - "DisplaySupportStatus"
Cohesion: 0.10
Nodes (20): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, DisplaySupportStatus, MappedUnverified, Planned, Unsupported (+12 more)

### Community 50 - "CatalogModels.cs"
Cohesion: 0.08
Nodes (26): CatalogSignEntry, CatalogTier, ExtendedPlanned, MinimalVertical, CompatibilityRules, EzReference, MinimalPlaybackHint, SemanticRole (+18 more)

### Community 51 - "catalog-probe/Models/FontProfileModels.cs"
Cohesion: 0.06
Nodes (38): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, CmapMode, LegacyAscii, SymbolPua, Unicode (+30 more)

### Community 52 - "ByzWrite.Application.Editing"
Cohesion: 0.19
Nodes (3): ByzWrite.Desktop.Resources, ByzWrite.Application.Editing, ByzWrite.UnitTests.TestDoubles

### Community 53 - "InlineNode"
Cohesion: 0.08
Nodes (25): InlineImage, Alignment, AltText, AssetId, HeightPt, WidthPt, InlineVerticalAlignment, Baseline (+17 more)

### Community 55 - "UndoRedoHistory"
Cohesion: 0.18
Nodes (8): UndoEntry, UndoRedoHistory, CanRedo, CanUndo, RedoCount, TotalEstimatedMemoryBytes, UndoCount, UndoTransition

### Community 56 - "Diagnostic.Error"
Cohesion: 0.23
Nodes (5): NotationFontProfileLoader, CoordinatePoint, CoordinateUnit, Em, Pt

### Community 57 - "AnchorRole"
Cohesion: 0.20
Nodes (10): AnchorRole, Above, Below, BottomRight, Center, Ison, Left, Lyrics (+2 more)

### Community 58 - "CatalogProbe.csproj"
Cohesion: 0.40
Nodes (4): net10.0, HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 60 - "SubFontRole"
Cohesion: 0.29
Nodes (7): SubFontRole, Fthora, Ison, LyricsText, Martyria, PrimaryNotation, Special

### Community 61 - "ImmutableArray"
Cohesion: 0.07
Nodes (17): BoundingBox, TranscriptionOptions, TranscriptionRegion, TranscriptionRequest, ContractVersion, Hints, ImageBase64, ImageMediaType (+9 more)

### Community 62 - "Diagnostic"
Cohesion: 0.15
Nodes (8): FlowParagraph, HeadingLevel, Inlines, KeepWithNext, ParagraphStyleId, InlineNode, Id, DocumentReducer

### Community 63 - "DocumentSnapshot"
Cohesion: 0.17
Nodes (7): IProjectStore, DocumentSnapshot, Document, Revision, IAudioOutput, CurrentSamplePosition, IsPlaying

### Community 65 - "ByzWrite.Spikes.FontProbe.Models"
Cohesion: 0.11
Nodes (8): ByzWrite.Spikes.FontProbe.Models, ByzWrite.Spikes.FontProbe.Rendering, ByzWrite.Spikes.CatalogProbe.Models, ByzWrite.Spikes.FontProbe.Export, ByzWrite.Spikes.CatalogProbe, ByzWrite.Spikes.FontProbe.Services, ByzWrite.Spikes.CatalogProbe.Services, GeometryReportWriter

### Community 67 - "NeumeCluster"
Cohesion: 0.14
Nodes (13): Context verificat, Criterii de acceptare, Scop, Task: S02.6 — Clipboard intern, NeumeCluster, BaseSignId, Components, IsonChange (+5 more)

### Community 69 - "MusicSection"
Cohesion: 0.10
Nodes (18): IsonPolicy, AllowImplicitStart, Default, InitialIsonPitch, IsEnabled, MusicSection, DefaultFontProfileId, DefaultMusicStyleId (+10 more)

### Community 70 - "Fact"
Cohesion: 0.22
Nodes (8): SignId, Value, SignComponent, AnchorRole, Id, SemanticRole, SignId, DocumentValidatorTests

### Community 72 - "DocumentRevision"
Cohesion: 0.11
Nodes (8): DocumentRevision, Initial, Value, InsertClusterOperation, SelectionRemap, SelectionAfter, SplitRightInlineIds, DocumentReducerTests

### Community 73 - "EditorInputSurface.cs"
Cohesion: 0.25
Nodes (4): ByzWrite.Spikes.InputProbe, ByzWrite.Spikes.InputProbe.UI, ByzWrite.Spikes.InputProbe.Services, Program

### Community 74 - "MainWindowShellTests.MainWindow_renders_all_menus_empty_document_area_and_collapsible_side_panel"
Cohesion: 0.11
Nodes (8): Criterii de acceptare, App, Services, CompositionRoot, MainWindow, CompositionStartupTests, DesktopSmokeTests, MainWindowShellTests

### Community 75 - "MainViewModel"
Cohesion: 0.11
Nodes (16): MainViewModel, ActiveMode, ActiveModeDescription, ActiveModeLabel, ActiveModeStatusText, DocumentRevision, DocumentStatusText, HasOpenDocument (+8 more)

### Community 76 - "Obiectiv observabil"
Cohesion: 0.08
Nodes (22): ByzWrite.Application.Services, ByzWrite.Infrastructure.Pdf, ByzWrite.Infrastructure.Recognition, ByzWrite.Infrastructure.Audio, Context verificat, Obiectiv observabil, Scop, Task: S01.3 — Composition root și servicii (+14 more)

### Community 77 - "EditorShellController"
Cohesion: 0.15
Nodes (7): EditorShellController, CurrentState, EditorShellState, Empty, IEditorShellController, CurrentState, EditorShellControllerTests

### Community 78 - "LoadedFontHandle"
Cohesion: 0.13
Nodes (11): FontBinaryInspector, LoadedFontHandle, CacheKey, CmapMode, HbFace, HbFont, Identity, ScaleFactor (+3 more)

### Community 79 - "CatalogIssue"
Cohesion: 0.07
Nodes (24): CatalogIssue, AffectedSignIds, Description, IssueId, Owner, ResolutionCriteria, Severity, Status (+16 more)

### Community 80 - "BookDocument"
Cohesion: 0.10
Nodes (19): BookDocument, Assets, Blocks, DocumentId, Metadata, MusicSections, PageSettings, SchemaVersion (+11 more)

### Community 81 - "SpecimenRenderer.RenderMinimalSpecimen"
Cohesion: 0.25
Nodes (3): SpecimenGlyphRun, SpecimenRenderer, SpecimenRenderResult

### Community 84 - "ClusterComposer.Compose"
Cohesion: 0.07
Nodes (36): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+28 more)

### Community 85 - "Program.Main"
Cohesion: 0.21
Nodes (4): 3. Mandatory Invariant: Unified Shaping (Editor = PDF), App, Program, DisplayListRenderer

### Community 86 - "Task: S01.4 — CI Windows și macOS (build + teste headless)"
Cohesion: 0.33
Nodes (5): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.4 — CI Windows și macOS (build + teste headless)

### Community 87 - "EditorSession"
Cohesion: 0.07
Nodes (28): Obiectiv observabil, Criterii de acceptare, Obiectiv observabil, Obiectiv observabil, Status implementare — ByzWrite, EditorSession, ActiveMode, CanRedo (+20 more)

### Community 88 - "CatalogTypes.cs"
Cohesion: 0.10
Nodes (20): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, DisplaySupportStatus, MappedUnverified, Planned, Unsupported (+12 more)

### Community 89 - "Fact"
Cohesion: 0.20
Nodes (3): NotationCatalogLoaderTests, DocumentModelTests, ResultTests

### Community 91 - "MusicSectionId"
Cohesion: 0.09
Nodes (18): TranscriptionImporter, InsertionBookmark, Affinity, BlockId, DocumentId, InitialRevision, LeftInlineId, MusicSectionId (+10 more)

### Community 92 - "ImmutableArrayEquality.GetHashCode"
Cohesion: 0.11
Nodes (5): ShortcutHint, Mode, Modifiers, PhysicalKey, Provisional

### Community 93 - "ByzWrite.Desktop.csproj"
Cohesion: 0.18
Nodes (10): Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, AvaloniaUI.DiagnosticsSupport, CommunityToolkit.Mvvm, Microsoft.Extensions.DependencyInjection, Microsoft.Extensions.Logging, Microsoft.Extensions.Logging.Console (+2 more)

### Community 94 - "CatalogSignEntry"
Cohesion: 0.10
Nodes (20): CatalogSignEntry, AllowedAnchorRoles, Category, Compatibility, DefaultShortcut, EzReference, MinimalPlaybackHint, NameEl (+12 more)

### Community 95 - "ByzWrite.IntegrationTests.csproj"
Cohesion: 0.18
Nodes (8): Avalonia.Headless.XUnit, Microsoft.NET.Sdk, Microsoft.NET.Sdk, Microsoft.NET.Sdk, Microsoft.NET.Test.Sdk, xunit.runner.visualstudio, xunit.v3, Microsoft.NET.Sdk

### Community 97 - "system_collections_immutable"
Cohesion: 0.13
Nodes (6): ByzWrite.Core.Validation, ByzWrite.UnitTests.Results, IPdfRasterizer, RasterizedPageResult, DiagnosticCodes, INotationMetrics

### Community 98 - "Task: S02.5 — Istoric Undo/Redo"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S02.5 — Istoric Undo/Redo

### Community 99 - "InputProbe.csproj"
Cohesion: 0.29
Nodes (6): Avalonia.Fonts.Inter, net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4), Avalonia.Themes.Fluent (12.1.4), Microsoft.NET.Sdk

### Community 100 - "SignCategory"
Cohesion: 0.10
Nodes (17): CompatibilityRules, CanBeClusterBase, CanBeComponent, MaxPerCluster, MutuallyExclusiveWith, RequiredBaseCategories, SignCategory, Accidental (+9 more)

### Community 101 - "TranscriptionJsonCodec.ParseLines"
Cohesion: 0.05
Nodes (42): TranscriptionComponentProposal, TranscriptionMartyriaProposal, MartyriaRole, Cadence, ScaleReset, SectionOpening, Verification, PitchDescriptor (+34 more)

### Community 102 - "ChangeSet"
Cohesion: 0.13
Nodes (12): Context verificat, Obiectiv observabil, Scop, Task: S02.4 — Tranzacții de editare (`DocumentReducer` + `EC01–EC09`), ChangeSet, AffectedAssetIds, AffectedBlockIds, AffectedInlineIds (+4 more)

### Community 103 - "NotationFontProfileTypes.cs"
Cohesion: 0.16
Nodes (7): ByzWrite.UnitTests.Fonts, ByzWrite.Infrastructure.Fonts, ByzWrite.IntegrationTests.Fonts, ByzWrite.Core.Fonts, ByzWrite.Layout.Contracts, IPdfExporter, PdfExportOptions

### Community 104 - "Obiectiv observabil"
Cohesion: 0.11
Nodes (16): Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.1 — Resolver de fonturi, FontIdentity, HashVerificationStatus, FileMissing, Mismatch (+8 more)

### Community 105 - "TranscriptionClusterProposal"
Cohesion: 0.11
Nodes (12): TranscriptionClusterProposal, BaseSignId, Bounds, Components, Confidence, IsonChange, Lyrics, OrderIndex (+4 more)

### Community 107 - "ILayoutEngine.cs"
Cohesion: 0.33
Nodes (4): HitTestIndex, Targets, HitTestTarget, ILayoutEngine

### Community 108 - "Result"
Cohesion: 0.16
Nodes (6): Result, Result, Error, IsFailure, IsSuccess, Value

### Community 109 - "TranscriptionProposal"
Cohesion: 0.14
Nodes (11): TranscriptionProposal, Confidence, ContractVersion, Diagnostics, HasLeadingContext, Lines, ModelId, NotationCatalogVersion (+3 more)

### Community 110 - "SignMapping"
Cohesion: 0.12
Nodes (16): NotationColorRole, Accent, PrimaryInk, RubricRed, SignMapping, AdvancePolicy, Anchors, AttachPoint (+8 more)

### Community 111 - "DocumentStyles"
Cohesion: 0.15
Nodes (11): DocumentStyles, BuiltinLyricsTextStyleId, BuiltinMusicStyleId, BuiltinParagraphStyleId, BuiltinTextStyleId, DefaultMusicStyleId, DefaultParagraphStyleId, DefaultTextStyleId (+3 more)

### Community 112 - "ImmutableArrayEquality.Normalize"
Cohesion: 0.10
Nodes (10): ImmutableArrayEquality, ClipboardFragment, Blocks, FormatVersion, PlainTextFallback, ReferencedAssets, ReferencedMusicStyles, ReferencedParagraphStyles (+2 more)

### Community 113 - "DecorationBlock"
Cohesion: 0.18
Nodes (11): DecorationBlock, Alignment, AltText, AssetId, HeightPt, WidthPt, ParagraphAlignment, Center (+3 more)

### Community 114 - "ParagraphStyle"
Cohesion: 0.18
Nodes (10): ParagraphStyle, Alignment, DefaultMusicStyleId, DefaultTextStyleId, FirstLineIndentPt, Id, LineHeightMultiplier, Name (+2 more)

### Community 115 - "TextStyle"
Cohesion: 0.18
Nodes (10): TextStyle, ColorHex, FontFamily, FontSizePt, Id, IsBold, IsItalic, IsUnderline (+2 more)

### Community 116 - "DisplayGlyphRun"
Cohesion: 0.22
Nodes (8): DisplayGlyphRun, BlockId, BoundsPt, ColorHex, Font, Glyphs, InlineId, OriginPt

### Community 117 - "PerformanceTimeline.cs"
Cohesion: 0.12
Nodes (11): ByzWrite.Playback.Contracts, AudioDeviceConfig, IScoreInterpreter, ScoreInterpretationOptions, PerformanceEvent, PerformanceVoice, Ison, Melody (+3 more)

### Community 118 - "Program.Main"
Cohesion: 0.27
Nodes (3): CatalogLoader, FontProfileLoader, Program

### Community 119 - "MinimalPlaybackHint"
Cohesion: 0.20
Nodes (7): MinimalPlaybackHint, BeatsDelta, DurationDivisor, IsonPitch, Notes, StepDelta, StepSequence

### Community 120 - "MusicStyle"
Cohesion: 0.20
Nodes (9): MusicStyle, ClusterGapEm, FontProfileId, FontSizePt, Id, LyricsTextStyleId, Name, PrimaryColorHex (+1 more)

### Community 121 - "MeasuredClusterResult"
Cohesion: 0.20
Nodes (9): MeasuredClusterResult, AdvanceWidthPt, CombinedBoundsPt, Glyphs, IsonAnchorPt, LeftOverhangPt, LyricsAnchorPt, NeumeBoundsPt (+1 more)

### Community 122 - "NotationCatalog"
Cohesion: 0.22
Nodes (7): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0), NotationCatalog

### Community 123 - "EzReference"
Cohesion: 0.22
Nodes (6): EzReference, Character, CharCode, ContextualChars, SubFontId, VerifiedInProbe

### Community 124 - "PageLayout"
Cohesion: 0.22
Nodes (6): SizePt, Empty, PageLayout, Lines, PageIndex, SizePt

### Community 125 - "LyricsNavigationOutcome"
Cohesion: 0.50
Nodes (4): LyricsNavigationOutcome, Moved, NoClusterInSection, ReachedEndOfSection

### Community 127 - "ContextualVariantRule"
Cohesion: 0.11
Nodes (18): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, ContextualVariantRule, AdvancePolicy, Description, Glyph (+10 more)

### Community 128 - "CaretPosition"
Cohesion: 0.11
Nodes (14): LyricsNavigationResult, CaretPosition, Affinity, BlockId, Boundary, GraphemeOffset, InlineId, InlineBoundary (+6 more)

### Community 129 - "PointPt"
Cohesion: 0.25
Nodes (4): PointPt, Zero, DisplayGlyph, MeasuredNotationGlyph

### Community 130 - "ShapedTextResult"
Cohesion: 0.25
Nodes (6): ShapedGlyph, ShapedTextResult, BoundingBoxPt, Glyphs, GraphemeToFirstGlyphIndex, TotalAdvancePt

### Community 131 - "ProbeDisplayList"
Cohesion: 0.22
Nodes (7): GuideLine, MeasuredInlineItem, ProbeDisplayList, ProbeSummary, ComponentSpec, ProbeClusterSpec, ProbeSceneBuilder

### Community 132 - "SubFontDescriptor"
Cohesion: 0.11
Nodes (16): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, AscenderUnits, BaselineShiftEm, CmapMode (+8 more)

### Community 133 - "ResolvedSubFont"
Cohesion: 0.14
Nodes (7): LoadedProfileEntry, ResolvedSubFont, ActualIdentity, Descriptor, Diagnostics, HashStatus, IsLoaded

### Community 134 - "FontResolverOptions"
Cohesion: 0.19
Nodes (7): FontResolverOptions, AdditionalFontSearchDirectories, DefaultFallbackNotationProfileId, FallbackTextFontFamilies, FontsDirectory, ProfilesDirectory, FontResolverTests

### Community 135 - "ChangeFlags"
Cohesion: 0.33
Nodes (6): ChangeFlags, Assets, Layout, None, Semantic, Styles

### Community 136 - "RectPt"
Cohesion: 0.33
Nodes (5): RectPt, Bottom, Left, Right, Top

### Community 137 - "LineLayout"
Cohesion: 0.33
Nodes (5): LineLayout, BaselineYPt, BoundsPt, GlyphRuns, LineIndex

### Community 138 - "NotationFontProfile"
Cohesion: 0.15
Nodes (10): NotationFontProfile, CompositionStrategy, DisplayName, Licensing, Metrics, ProfileId, ProfileVersion, SchemaVersion (+2 more)

### Community 139 - "Task: S02.2 — Catalog și validatori"
Cohesion: 0.33
Nodes (5): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.2 — Catalog și validatori

### Community 140 - "Diagnostic"
Cohesion: 0.20
Nodes (8): IFontAssetDiscoveryService, Diagnostic, Code, Message, Severity, SourceId, HarfBuzzFontAssetDiscoveryService, StubFontAssetDiscoveryService

### Community 142 - "SubFontRole"
Cohesion: 0.15
Nodes (12): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, SubFontRole, Fthora, Ison (+4 more)

### Community 143 - "BlockId"
Cohesion: 0.08
Nodes (26): BlockId, Value, ComponentUpdateKind, Add, Remove, Replace, UpdateVisualOverrides, DeleteBlockOperation (+18 more)

### Community 144 - "ContextualCondition"
Cohesion: 0.15
Nodes (10): ContextualCondition, AnchorRole, BaseSignIds, BaseWidthClass, PresentComponentSignIds, PreviousSignIds, WidthClass, Medium (+2 more)

### Community 145 - "ResolvedNotationProfile"
Cohesion: 0.15
Nodes (12): NotationFallbackMode, DiagnosticPlaceholder, None, ProfileFallback, ResolvedNotationProfile, Diagnostics, EffectiveCompositionStrategy, FallbackMode (+4 more)

### Community 146 - "IFileSystemService"
Cohesion: 0.24
Nodes (4): ByzWrite.Infrastructure.Storage, IFileSystemService, LocalFileSystemService, StubFileSystemService

### Community 148 - "PositionedGlyphRun"
Cohesion: 0.27
Nodes (3): PositionedGlyphRun, ComposedCluster, ShapedTextResult

### Community 149 - "EditorMode"
Cohesion: 0.21
Nodes (6): EditorMode, FreeText, Ison, Lyrics, Neume, MainViewModelTests

### Community 150 - "UndoData"
Cohesion: 0.27
Nodes (7): UndoData, Description, IsTypingCoalesceable, PreviousDocument, SelectionAfter, SelectionBefore, UndoRedoHistoryTests

### Community 151 - "NotationFontPickerEntry"
Cohesion: 0.17
Nodes (11): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos, NotationFontPickerEntry, CompositionStrategy, Diagnostics, DisplayName (+3 more)

### Community 155 - "ReducerContext"
Cohesion: 0.20
Nodes (8): ReducerContext, AddedSectionIds, Document, Flags, ForceFullReflow, SectionsPotentiallyEmptied, SelectionAfter, SplitRightInlineIds

### Community 156 - "GlyphRef"
Cohesion: 0.20
Nodes (6): GlyphRef, CharCode, CharHex, GlyphId, Sequence, SubFontId

### Community 157 - "DocumentBlocks.cs"
Cohesion: 0.25
Nodes (8): ChapterBreakBlock, PagePolicy, StartsNewMusicSection, Title, ChapterPagePolicy, Inline, NextOddPage, NextPage

### Community 158 - "LicensingMetadata"
Cohesion: 0.22
Nodes (8): LicensingMetadata, AllowDocumentEmbedding, AllowPdfEmbedding, AllowRedistribution, AttributionNotice, LicenseName, LicenseUrl, Notes

### Community 160 - "TranscriptionImporter.BuildImportTransaction"
Cohesion: 0.29
Nodes (3): ITranscriptionImporter, TranscriptionImportResult, TranscriptionImportTransactionResult

### Community 161 - "ReflowRange"
Cohesion: 0.29
Nodes (5): ReflowRange, EndBlockId, Full, FullDocument, StartBlockId

### Community 164 - "ProfileMetrics"
Cohesion: 0.29
Nodes (6): ProfileMetrics, DefaultClusterGapEm, DefaultFontSizePt, IsonBaselineOffsetEm, LyricsBaselineOffsetEm, MartyriaBaselineOffsetEm

### Community 165 - "SubFontRole"
Cohesion: 0.29
Nodes (7): SubFontRole, Fthora, Ison, LyricsText, Martyria, PrimaryNotation, Special

### Community 166 - "Task: S01.2 — Fereastra aplicației"
Cohesion: 0.33
Nodes (5): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.2 — Fereastra aplicației

### Community 168 - "ByzWrite.UnitTests.csproj"
Cohesion: 0.33
Nodes (5): NetArchTest.Rules, Microsoft.NET.Test.Sdk, xunit.runner.visualstudio, xunit.v3, Microsoft.NET.Sdk

### Community 169 - "UndoHistoryOptions"
Cohesion: 0.33
Nodes (5): UndoHistoryOptions, MaxCoalescedCharacters, MaxEntries, MaxEstimatedMemoryBytes, TypingCoalesceWindow

### Community 170 - "Task: S00.4 — Alegerea dependențelor și probe PDF / Audio"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Obiectiv observabil, Task: S00.4 — Alegerea dependențelor și probe PDF / Audio

### Community 171 - "ITextShaper.Shape"
Cohesion: 0.50
Nodes (3): Context verificat, ITextShaper, ResolvedFontRef

## Knowledge Gaps
- **868 isolated node(s):** `GeometricAnchors`, `OpenTypeGpos`, `Hybrid`, `PrimaryNotation`, `Fthora` (+863 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1324 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **25 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Status implementare — ByzWrite` connect `EditorSession` to `CaretPosition`, `ProbeDisplayList`, `OperationId`, `UndoData`, `Regex`, `NotationCatalog`, `TranscriptionImporter.BuildImportTransaction`, `DocumentReducer.Apply`, `LayoutSnapshot`, `UiStrings`, `DefaultFontResolver`, `UndoRedoHistory`, `Diagnostic.Error`, `DocumentRevision`, `MainWindowShellTests.MainWindow_renders_all_menus_empty_document_area_and_collapsible_side_panel`, `LoadedFontHandle`, `BookDocument`, `Builder`, `system_collections_immutable`, `ChangeSet`, `ImmutableArrayEquality.Normalize`?**
  _High betweenness centrality (0.085) - this node is a cross-community bridge._
- **What connects `GeometricAnchors`, `OpenTypeGpos`, `Hybrid` to the rest of the system?**
  _868 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Stage 11 — Recunoaștere AI: evaluare și alegerea abordării` be split into smaller, more focused modules?**
  _Cohesion score 0.09090909090909091 - nodes in this community are weakly interconnected._
- **Why does `InputProbeController` connect `InputProbeController` to `MainWindow`, `InputModels.cs`, `InputProbeController.HandleKeyDown`, `SpecimenRenderer.RenderMinimalSpecimen`, `EditorMode`, `IReadOnlyList`, `EditorInputSurface`?**
  _High betweenness centrality (0.066) - this node is a cross-community bridge._
- **Should `Stage 05 — Salvare, recuperare și proiecte portabile` be split into smaller, more focused modules?**
  _Cohesion score 0.1 - nodes in this community are weakly interconnected._
- **Why does `ProbeDisplayList` connect `ProbeDisplayList` to `ByzWrite.Spikes.FontProbe.Models`, `Task: S00.4 — Alegerea dependențelor și probe PDF / Audio`, `3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)`, `DisplayListDrawOp`, `PositionedGlyphRun`, `Program.Main`, `EditorSession`, `NotationFontProfile`, `NotationCatalog`, `ImmutableArray`?**
  _High betweenness centrality (0.055) - this node is a cross-community bridge._
- **Should `steps` be split into smaller, more focused modules?**
  _Cohesion score 0.06451612903225806 - nodes in this community are weakly interconnected._