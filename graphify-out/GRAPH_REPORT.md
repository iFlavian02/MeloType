# Graph Report - ByzWrite  (2026-12-03)

## Corpus Check
- 236 files · ~140,513 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 22 file(s) not represented in the graph (top: .axaml 6, .TTF 4, .props 4)

## Summary
- 3099 nodes · 7837 edges · 178 communities (154 shown, 24 thin omitted)
- Extraction: 86% EXTRACTED · 14% INFERRED · 0% AMBIGUOUS · INFERRED: 1103 edges (avg confidence: 0.86)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `259186b5`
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
- ProbeDisplayList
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
- Task: S01.1 — Soluție, reguli de build și teste de arhitectură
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
- HarfBuzzTextShaper.Shape
- DisplaySupportStatus
- CatalogModels.cs
- catalog-probe/Models/FontProfileModels.cs
- MainViewModel.cs
- InlineImage
- IBackendRuntimeRegistry
- UndoRedoHistory
- Diagnostic.Error
- AnchorRole
- CatalogProbe.csproj
- Program.BuildAvaloniaApp
- SubFontRole
- ImmutableArray
- CaretPosition
- Diagnostic
- ByzWrite.Spikes.FontProbe.Models
- Task: S02.6 — Clipboard intern
- MusicSection
- Fact
- ByzWrite — `CatalogProbe` (`S00.6`)
- DocumentRevision
- InputModels.cs
- MainWindowShellTests.MainWindow_renders_all_menus_empty_document_area_and_collapsible_side_panel
- MainViewModel
- BackendRuntimeInfo
- EditorShellController
- LoadedFontHandle
- CatalogIssue
- BookDocument
- SpecimenRenderer.RenderMinimalSpecimen
- OperationId
- ClusterComposer.Compose
- ByzWrite.Core.Results
- Task: S01.4 — CI Windows și macOS (build + teste headless)
- DocumentSelection
- CatalogTypes.cs
- NotationCatalogLoader.LoadFromJson
- InputProbeController.SetPreeditText
- MusicSectionId
- ImmutableArrayEquality.Normalize
- ByzWrite.Desktop.csproj
- CatalogSignEntry
- ByzWrite.IntegrationTests.csproj
- Builder
- system_collections_immutable
- BookDocument
- InputProbe.csproj
- SignCategory
- AnchorRole
- ChangeSet
- SignId
- Obiectiv observabil
- TranscriptionClusterProposal
- ArchitectureTests.cs
- ILayoutEngine.cs
- Result
- TranscriptionProposal
- SignMapping
- DocumentStyles
- ImmutableArrayEquality.Normalize
- ParagraphAlignment
- ParagraphStyle
- TextStyle
- DisplayGlyphRun
- PerformanceTimeline.cs
- Program.Main
- MinimalPlaybackHint
- MusicStyle
- MeasuredClusterResult
- EditorSession
- EzReference
- PageLayout
- LyricsNavigationOutcome
- MartyriaNode
- TextAffinity
- PointPt
- ShapedTextResult
- ProbeDisplayList
- SubFontDescriptor
- ResolvedSubFont
- FontResolverOptions
- ArchitectureTests
- RectPt
- LineLayout
- NotationFontProfile
- Task: S02.1 — Tipurile de document (strict imutabile)
- Diagnostic
- HarfBuzzTextShaper
- SubFontRole
- BlockId
- ContextualCondition
- ResolvedNotationProfile
- InsertionBookmark
- TranscriptionRequest
- SignCategory
- NotationFontProfile
- UndoData
- NotationFontPickerEntry
- ByzWrite.Application.Contracts
- InfrastructureServiceCollectionExtensions.cs
- ReducerContext
- GlyphRef
- DocumentBlock
- LicensingMetadata
- SKTypeface
- TranscriptionImporter.BuildImportTransaction
- ShortcutHint
- GraphemeHelper
- ViewLocator.cs
- ProfileMetrics
- Task: S00.5 — Input și taste
- ILoadedFontProvider
- ArchitectureRuleValidator.FindDisallowedCoreReferences
- ByzWrite.UnitTests.csproj
- SemanticRole
- MusicContextChangeKind
- ResolvedFontRef
- ContractValidationTests
- MainWindow
- EditingSupportStatus
- LyricsAttachment
- IssueStatus
- UndoTransition

## God Nodes (most connected - your core abstractions)
1. `InputProbeController` - 70 edges
2. `BookDocument` - 59 edges
3. `BlockId` - 58 edges
4. `UiStrings` - 55 edges
5. `NeumeCluster` - 53 edges
6. `InlineId` - 52 edges
7. `ByzWrite.Core.Documents` - 51 edges
8. `FlowParagraph` - 49 edges
9. `CaretPosition` - 47 edges
10. `DefaultFontResolver` - 47 edges

## Surprising Connections (you probably didn't know these)
- `Status implementare — ByzWrite` --references--> `DiagnosticCodes`  [INFERRED]
  PLAN/status.md → src/ByzWrite.Core/Validation/DiagnosticCodes.cs
- `7. Evaluarea Porții Stage 00 (`M0`)` --references--> `ProbeDisplayList`  [INFERRED]
  docs/notation-catalog.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.2.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.6.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Obiectiv observabil` --references--> `ShapingCacheStatistics`  [INFERRED]
  docs/tasks/S03.2.md → src/ByzWrite.Infrastructure/Fonts/ShapingCacheStatistics.cs

## Import Cycles
- None detected.

## Communities (178 total, 24 thin omitted)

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

### Community 10 - "ProbeDisplayList"
Cohesion: 0.06
Nodes (18): Context verificat, Criterii de acceptare, Obiectiv observabil, Task: S00.4 — Alegerea dependențelor și probe PDF / Audio, App, GeometryReportWriter, GuideLine, ProbeDisplayList (+10 more)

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
Nodes (4): OperationId, StubOperationLogger, NullOperationLogger, Instance

### Community 19 - "ByzWrite.Core.Documents"
Cohesion: 0.12
Nodes (14): ByzWrite.UnitTests.Editing, ByzWrite.Core.Catalog, ByzWrite.Core.Documents, ByzWrite.UnitTests.Contracts, ByzWrite.Application.Editing, ByzWrite.UnitTests.Fixtures, ByzWrite.UnitTests.Documents, ByzWrite.Core.Contracts (+6 more)

### Community 20 - "LoadedFont"
Cohesion: 0.13
Nodes (12): FontRegistry, TextFont, LoadedFont, CmapMode, FamilyName, FilePath, FontId, HbFace (+4 more)

### Community 21 - "EditorMode"
Cohesion: 0.10
Nodes (14): 1. Moduri de editare și comutare (`R02`, `R03`, `S00.5`), Reguli de paritate Toolbar ↔ Tastatură și `EC13`, Schema de scurtături remapabile (`ShortcutMap`), EditorMode, FreeText, Ison, Lyrics, Neume (+6 more)

### Community 22 - "DualToneAudioProbe.cs"
Cohesion: 0.10
Nodes (7): ByzWrite.Infrastructure.Pdf, ByzWrite.Spikes.PlatformProbe, DualToneAudioProbe, DualToneAudioReport, PdfRasterProbe, PdfRasterReport, Program

### Community 23 - "ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio"
Cohesion: 0.20
Nodes (9): 1. Context, 2. Decision Summary, 3. Mandatory Invariant: Unified Shaping (Editor = PDF), 4. Exact APIs Consumed, 5. Native Assets & Supported Platforms Matrix, 6. Licensing Audit, 7. Rejected Alternatives, 8. Verification Evidence (+1 more)

### Community 24 - "NotationFontProfile"
Cohesion: 0.10
Nodes (17): Comenzi de verificare, Constrângeri tehnice critice (din `ez-glyph-dump.json`), Context verificat, Criterii de acceptare, Obiectiv observabil, Pași, Raport final, Scop (+9 more)

### Community 25 - "ArchitectureTests.cs"
Cohesion: 0.12
Nodes (10): ByzWrite.Infrastructure, ByzWrite.IntegrationTests, ByzWrite.Playback, ByzWrite.Layout, ByzWrite.Application, ApplicationAssemblyMarker, InfrastructureAssemblyMarker, LayoutAssemblyMarker (+2 more)

### Community 26 - "Regex"
Cohesion: 0.18
Nodes (3): CatalogValidator, ProfileValidator, LogSanitizer

### Community 27 - "EditorInputSurface"
Cohesion: 0.09
Nodes (8): EditorInputSurface, Controller, ProbeTextInputMethodClient, CursorRectangle, Selection, SupportsPreedit, SupportsSurroundingText, TextViewVisual

### Community 28 - "ByzWrite.sln"
Cohesion: 0.25
Nodes (6): Microsoft.NET.Sdk, Avalonia.Headless.XUnit, Microsoft.NET.Test.Sdk, xunit.runner.visualstudio, xunit.v3, Microsoft.NET.Sdk

### Community 29 - "NotationCatalog"
Cohesion: 0.15
Nodes (13): NotationCatalog, CatalogId, CatalogVersion, Description, DisplayName, OpenIssues, SchemaVersion, Signs (+5 more)

### Community 30 - "MixedDocumentFixture.Create"
Cohesion: 0.08
Nodes (18): ComponentId, Value, SoftLineBreak, ComponentVisualOverride, ColorHexOverride, ComponentId, OffsetEm, OffsetEm (+10 more)

### Community 31 - "BookDocumentJsonCodec.ParseInlines"
Cohesion: 0.22
Nodes (4): BookDocumentJsonCodec, FontProfileId, DefaultEzPsaltica, Value

### Community 33 - "LoadedFont"
Cohesion: 0.09
Nodes (15): Program, ValidationSummary, FontLoader, TextFont, LoadedFont, ActualSha256, CmapMode, FamilyName (+7 more)

### Community 34 - "4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)"
Cohesion: 0.20
Nodes (9): 2. Arhitectura de input în Avalonia (`S3`, `S04.1`, `S04.5`), 3. Diferențe de platformă: Windows vs. macOS (`R01`, `S00.5`), 4.1 `Neume Mode` (`F9`), 4.2 `Ison Mode` (`F10`), 4.3 `Free Text Mode` (`F11` — confirmat), 4.4 `Lyrics Mode` (`F12`), 4.5 Scurtături globale și navigare, 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`) (+1 more)

### Community 35 - "Task: S01.1 — Soluție, reguli de build și teste de arhitectură"
Cohesion: 0.13
Nodes (12): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.1 — Soluție, reguli de build și teste de arhitectură, DiagnosticSeverity, Error (+4 more)

### Community 36 - "InputModels.cs"
Cohesion: 0.25
Nodes (5): IProbeNode, Id, ProbeNeumeNode, ProbeParagraph, ProbeTextNode

### Community 37 - "MainWindowShellTests.cs"
Cohesion: 0.18
Nodes (8): ByzWrite.Application.Services, ByzWrite.Desktop.Views, ByzWrite.Desktop, ByzWrite.Desktop.ViewModels, ByzWrite.DesktopTests.Stubs, ByzWrite.DesktopTests, ByzWrite.Desktop.Composition, ByzWrite.IntegrationTests.Composition

### Community 38 - "DocumentReducer.Apply"
Cohesion: 0.22
Nodes (12): TextRun, Text, TextStyleId, DeleteBackwardOperation, DeleteSelectionOperation, EditTransaction, Description, IsTypingCoalesceable (+4 more)

### Community 39 - "InputProbeController.HandleKeyDown"
Cohesion: 0.41
Nodes (3): HeadlessProbeRunner, InputProbeReport, ScenarioResult

### Community 40 - "LayoutSnapshot"
Cohesion: 0.13
Nodes (16): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.3 — Contracte C#/JSON, LayoutSnapshot, Diagnostics, FontProfileVersions (+8 more)

### Community 41 - "UiStrings"
Cohesion: 0.07
Nodes (53): Context verificat, Criterii de acceptare, Scop, Task: S01.2 — Fereastra aplicației, UiStrings, AppTitle, DocumentStatusNone, EmptyDocumentModeHintPrefix (+45 more)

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
Cohesion: 0.09
Nodes (19): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0), CatalogIssue, IssueOwner (+11 more)

### Community 48 - "HarfBuzzTextShaper.Shape"
Cohesion: 0.17
Nodes (6): CachedTextFontEntry, TextFontCacheKey, ShapingCacheKey, TextShaperOptions, MaxCacheEntries, HarfBuzzTextShaperTests

### Community 49 - "DisplaySupportStatus"
Cohesion: 0.40
Nodes (5): DisplaySupportStatus, MappedUnverified, Planned, Unsupported, Validated

### Community 50 - "CatalogModels.cs"
Cohesion: 0.11
Nodes (18): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, CatalogSignEntry, CatalogTier, ExtendedPlanned, MinimalVertical (+10 more)

### Community 51 - "catalog-probe/Models/FontProfileModels.cs"
Cohesion: 0.09
Nodes (26): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, ColorRole, Accent, PrimaryInk, RubricRed (+18 more)

### Community 53 - "InlineImage"
Cohesion: 0.18
Nodes (11): InlineImage, Alignment, AltText, AssetId, HeightPt, WidthPt, InlineVerticalAlignment, Baseline (+3 more)

### Community 54 - "IBackendRuntimeRegistry"
Cohesion: 0.24
Nodes (4): IBackendRuntimeRegistry, CompositionRootTests, StubAudioBackendService, StubBackendRuntimeRegistry

### Community 55 - "UndoRedoHistory"
Cohesion: 0.22
Nodes (7): UndoEntry, UndoRedoHistory, CanRedo, CanUndo, RedoCount, TotalEstimatedMemoryBytes, UndoCount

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
Cohesion: 0.15
Nodes (12): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, SubFontRole, Fthora, Ison (+4 more)

### Community 61 - "ImmutableArray"
Cohesion: 0.10
Nodes (7): DocumentContractValidator, BoundingBox, TranscriptionMartyriaProposal, TranscriptionOptions, TranscriptionRegion, TranscriptionContractValidator, TranscriptionJsonCodec

### Community 62 - "CaretPosition"
Cohesion: 0.14
Nodes (12): CaretPosition, Affinity, BlockId, Boundary, GraphemeOffset, InlineId, InlineNode, Id (+4 more)

### Community 63 - "Diagnostic"
Cohesion: 0.09
Nodes (15): Obiectiv observabil, Status implementare — ByzWrite, IProjectStore, IInternalClipboard, CurrentPayload, DocumentSnapshot, Document, Revision (+7 more)

### Community 65 - "ByzWrite.Spikes.FontProbe.Models"
Cohesion: 0.10
Nodes (10): ByzWrite.Spikes.FontProbe, ByzWrite.Spikes.FontProbe.UI, ByzWrite.Spikes.FontProbe.Models, ByzWrite.Spikes.FontProbe.Rendering, ByzWrite.Spikes.CatalogProbe.Models, ByzWrite.Spikes.FontProbe.Export, ByzWrite.Spikes.CatalogProbe, ByzWrite.Spikes.FontProbe.Services (+2 more)

### Community 67 - "Task: S02.6 — Clipboard intern"
Cohesion: 0.50
Nodes (3): Context verificat, Scop, Task: S02.6 — Clipboard intern

### Community 69 - "MusicSection"
Cohesion: 0.07
Nodes (29): IsonPolicy, AllowImplicitStart, Default, InitialIsonPitch, IsEnabled, MusicSection, DefaultFontProfileId, DefaultMusicStyleId (+21 more)

### Community 70 - "Fact"
Cohesion: 0.13
Nodes (21): Criterii de acceptare, FlowParagraph, HeadingLevel, Inlines, KeepWithNext, ParagraphStyleId, NeumeCluster, BaseSignId (+13 more)

### Community 72 - "DocumentRevision"
Cohesion: 0.12
Nodes (7): Obiectiv observabil, DocumentRevision, Initial, Value, SelectionRemap, SelectionAfter, SplitRightInlineIds

### Community 73 - "InputModels.cs"
Cohesion: 0.13
Nodes (6): ByzWrite.Spikes.InputProbe, ByzWrite.Spikes.InputProbe.UI, ByzWrite.Spikes.InputProbe.Services, ByzWrite.Spikes.InputProbe.Models, App, Program

### Community 74 - "MainWindowShellTests.MainWindow_renders_all_menus_empty_document_area_and_collapsible_side_panel"
Cohesion: 0.12
Nodes (6): App, Services, MainWindow, CompositionStartupTests, DesktopSmokeTests, MainWindowShellTests

### Community 75 - "MainViewModel"
Cohesion: 0.08
Nodes (21): EditorMode, FreeText, Ison, Lyrics, Neume, MainViewModel, ActiveMode, ActiveModeDescription (+13 more)

### Community 76 - "BackendRuntimeInfo"
Cohesion: 0.06
Nodes (25): ByzWrite.Infrastructure.Storage, ByzWrite.Infrastructure.Audio, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.3 — Composition root și servicii, BackendRuntimeInfo (+17 more)

### Community 77 - "EditorShellController"
Cohesion: 0.15
Nodes (9): Obiectiv observabil, EditorShellController, CurrentState, EditorShellState, Empty, IEditorShellController, CurrentState, IOperationLogger (+1 more)

### Community 78 - "LoadedFontHandle"
Cohesion: 0.13
Nodes (10): LoadedFontHandle, CacheKey, CmapMode, HbFace, HbFont, Identity, ScaleFactor, SkTypeface (+2 more)

### Community 79 - "CatalogIssue"
Cohesion: 0.07
Nodes (24): CatalogIssue, AffectedSignIds, Description, IssueId, Owner, ResolutionCriteria, Severity, Status (+16 more)

### Community 80 - "BookDocument"
Cohesion: 0.19
Nodes (7): ClipboardPlanner, InsertBlockOperation, InsertInlinesAtCaretOperation, Caret, Inlines, RemapMusicalSectionToContext, UpdateDocumentStylesOperation

### Community 81 - "SpecimenRenderer.RenderMinimalSpecimen"
Cohesion: 0.27
Nodes (3): SpecimenGlyphRun, SpecimenRenderer, SpecimenRenderResult

### Community 83 - "OperationId"
Cohesion: 0.22
Nodes (3): StructuredOperationLogger, InMemoryLogger, Entries

### Community 84 - "ClusterComposer.Compose"
Cohesion: 0.06
Nodes (38): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+30 more)

### Community 85 - "ByzWrite.Core.Results"
Cohesion: 0.11
Nodes (9): ByzWrite.Core.Results, ByzWrite.Application.Logging, ByzWrite.Infrastructure.Recognition, ByzWrite.Infrastructure.Logging, ByzWrite.UnitTests.Logging, ByzWrite.UnitTests.Results, DefaultRecognitionBackendService, LogSanitizerTests (+1 more)

### Community 86 - "Task: S01.4 — CI Windows și macOS (build + teste headless)"
Cohesion: 0.33
Nodes (5): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.4 — CI Windows și macOS (build + teste headless)

### Community 87 - "DocumentSelection"
Cohesion: 0.19
Nodes (9): InMemoryClipboard, CurrentPayload, DocumentSelection, Active, Anchor, IsCollapsed, ClipboardPayload, IsEmpty (+1 more)

### Community 88 - "CatalogTypes.cs"
Cohesion: 0.11
Nodes (20): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, DisplaySupportStatus, MappedUnverified, Planned, Unsupported (+12 more)

### Community 91 - "MusicSectionId"
Cohesion: 0.15
Nodes (5): DocumentId, Value, IdFactory, MusicSectionId, Value

### Community 92 - "ImmutableArrayEquality.Normalize"
Cohesion: 0.11
Nodes (3): ImmutableArrayEquality, ImportAssetsOperation, Assets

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
Cohesion: 0.09
Nodes (9): ByzWrite.UnitTests.Fonts, ByzWrite.Core.Validation, ByzWrite.Infrastructure.Fonts, ByzWrite.Core.Fonts, ByzWrite.Layout.Contracts, DiagnosticCodes, INotationMetrics, IPdfExporter (+1 more)

### Community 98 - "BookDocument"
Cohesion: 0.14
Nodes (13): Context verificat, Criterii de acceptare, Scop, Task: S02.5 — Istoric Undo/Redo, BookDocument, Assets, Blocks, DocumentId (+5 more)

### Community 99 - "InputProbe.csproj"
Cohesion: 0.29
Nodes (6): Avalonia.Fonts.Inter, net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4), Avalonia.Themes.Fluent (12.1.4), Microsoft.NET.Sdk

### Community 100 - "SignCategory"
Cohesion: 0.10
Nodes (17): CompatibilityRules, CanBeClusterBase, CanBeComponent, MaxPerCluster, MutuallyExclusiveWith, RequiredBaseCategories, SignCategory, Accidental (+9 more)

### Community 101 - "AnchorRole"
Cohesion: 0.11
Nodes (18): TranscriptionComponentProposal, AnchorRole, Above, Below, BottomRight, Center, Ison, Left (+10 more)

### Community 102 - "ChangeSet"
Cohesion: 0.09
Nodes (19): ChangeFlags, Assets, Layout, None, Semantic, Styles, ChangeSet, AffectedAssetIds (+11 more)

### Community 103 - "SignId"
Cohesion: 0.10
Nodes (17): SignId, Value, MusicContextNode, ChangeKind, IsonChange, MusicSectionId, Pitch, ScaleProfile (+9 more)

### Community 104 - "Obiectiv observabil"
Cohesion: 0.14
Nodes (13): Obiectiv observabil, FontIdentity, HashVerificationStatus, FileMissing, Mismatch, NotDeclared, Verified, ResolvedTextFont (+5 more)

### Community 105 - "TranscriptionClusterProposal"
Cohesion: 0.11
Nodes (12): TranscriptionClusterProposal, BaseSignId, Bounds, Components, Confidence, IsonChange, Lyrics, OrderIndex (+4 more)

### Community 107 - "ILayoutEngine.cs"
Cohesion: 0.40
Nodes (3): HitTestIndex, Targets, HitTestTarget

### Community 108 - "Result"
Cohesion: 0.16
Nodes (5): Result, Error, IsFailure, IsSuccess, Value

### Community 109 - "TranscriptionProposal"
Cohesion: 0.14
Nodes (11): TranscriptionProposal, Confidence, ContractVersion, Diagnostics, HasLeadingContext, Lines, ModelId, NotationCatalogVersion (+3 more)

### Community 110 - "SignMapping"
Cohesion: 0.05
Nodes (38): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, ContextualVariantRule, AdvancePolicy, Description, Glyph (+30 more)

### Community 111 - "DocumentStyles"
Cohesion: 0.13
Nodes (11): DocumentStyles, BuiltinLyricsTextStyleId, BuiltinMusicStyleId, BuiltinParagraphStyleId, BuiltinTextStyleId, DefaultMusicStyleId, DefaultParagraphStyleId, DefaultTextStyleId (+3 more)

### Community 112 - "ImmutableArrayEquality.Normalize"
Cohesion: 0.17
Nodes (9): ClipboardFragment, Blocks, FormatVersion, PlainTextFallback, ReferencedAssets, ReferencedMusicStyles, ReferencedParagraphStyles, ReferencedTextStyles (+1 more)

### Community 113 - "ParagraphAlignment"
Cohesion: 0.40
Nodes (5): ParagraphAlignment, Center, Justify, Left, Right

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

### Community 119 - "MinimalPlaybackHint"
Cohesion: 0.20
Nodes (7): MinimalPlaybackHint, BeatsDelta, DurationDivisor, IsonPitch, Notes, StepDelta, StepSequence

### Community 120 - "MusicStyle"
Cohesion: 0.15
Nodes (9): MusicStyle, ClusterGapEm, FontProfileId, FontSizePt, Id, LyricsTextStyleId, Name, PrimaryColorHex (+1 more)

### Community 121 - "MeasuredClusterResult"
Cohesion: 0.20
Nodes (9): MeasuredClusterResult, AdvanceWidthPt, CombinedBoundsPt, Glyphs, IsonAnchorPt, LeftOverhangPt, LyricsAnchorPt, NeumeBoundsPt (+1 more)

### Community 122 - "EditorSession"
Cohesion: 0.13
Nodes (11): Obiectiv observabil, EditorSession, ActiveMode, CanRedo, CanUndo, CurrentSnapshot, History, IsEndOfSectionIndicatorVisible (+3 more)

### Community 123 - "EzReference"
Cohesion: 0.22
Nodes (6): EzReference, Character, CharCode, ContextualChars, SubFontId, VerifiedInProbe

### Community 124 - "PageLayout"
Cohesion: 0.22
Nodes (6): SizePt, Empty, PageLayout, Lines, PageIndex, SizePt

### Community 125 - "LyricsNavigationOutcome"
Cohesion: 0.50
Nodes (4): LyricsNavigationOutcome, Moved, NoClusterInSection, ReachedEndOfSection

### Community 127 - "MartyriaNode"
Cohesion: 0.14
Nodes (14): MartyriaNode, ModeSignId, MusicalRole, MusicFontProfileId, MusicSectionId, MusicStyleId, NoteSignId, TargetPitch (+6 more)

### Community 128 - "TextAffinity"
Cohesion: 0.25
Nodes (7): InlineBoundary, After, Before, TextOffset, TextAffinity, Leading, Trailing

### Community 129 - "PointPt"
Cohesion: 0.25
Nodes (4): PointPt, Zero, DisplayGlyph, MeasuredNotationGlyph

### Community 130 - "ShapedTextResult"
Cohesion: 0.25
Nodes (6): ShapedGlyph, ShapedTextResult, BoundingBoxPt, Glyphs, GraphemeToFirstGlyphIndex, TotalAdvancePt

### Community 131 - "ProbeDisplayList"
Cohesion: 0.18
Nodes (8): MeasuredInlineItem, PositionedGlyphRun, ProbeSummary, ComponentSpec, ComposedCluster, ProbeClusterSpec, ProbeSceneBuilder, ShapedTextResult

### Community 132 - "SubFontDescriptor"
Cohesion: 0.08
Nodes (23): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, AscenderUnits, BaselineShiftEm, CmapMode (+15 more)

### Community 133 - "ResolvedSubFont"
Cohesion: 0.18
Nodes (7): LoadedProfileEntry, ResolvedSubFont, ActualIdentity, Descriptor, Diagnostics, HashStatus, IsLoaded

### Community 134 - "FontResolverOptions"
Cohesion: 0.14
Nodes (9): DefaultFontResolver, LoadDiagnostics, FontResolverOptions, AdditionalFontSearchDirectories, DefaultFallbackNotationProfileId, FallbackTextFontFamilies, FontsDirectory, ProfilesDirectory (+1 more)

### Community 136 - "RectPt"
Cohesion: 0.33
Nodes (5): RectPt, Bottom, Left, Right, Top

### Community 137 - "LineLayout"
Cohesion: 0.33
Nodes (5): LineLayout, BaselineYPt, BoundsPt, GlyphRuns, LineIndex

### Community 138 - "NotationFontProfile"
Cohesion: 0.11
Nodes (11): NotationFontProfile, CompositionStrategy, DisplayName, Licensing, Metrics, ProfileId, ProfileVersion, SchemaVersion (+3 more)

### Community 139 - "Task: S02.1 — Tipurile de document (strict imutabile)"
Cohesion: 0.15
Nodes (11): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.1 — Tipurile de document (strict imutabile), Context verificat, Criterii de acceptare, Obiectiv observabil (+3 more)

### Community 140 - "Diagnostic"
Cohesion: 0.15
Nodes (7): Diagnostic, Code, Message, Severity, SourceId, Result, ResultTests

### Community 141 - "HarfBuzzTextShaper"
Cohesion: 0.06
Nodes (5): HarfBuzzTextShaper, CacheEntry, ShapingCacheStatistics, ShapedTextMetrics, ShapedTextMetricsTests

### Community 142 - "SubFontRole"
Cohesion: 0.15
Nodes (12): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, SubFontRole, Fthora, Ison (+4 more)

### Community 143 - "BlockId"
Cohesion: 0.10
Nodes (24): BlockId, Value, InlineId, Value, ComponentUpdateKind, Add, Remove, Replace (+16 more)

### Community 144 - "ContextualCondition"
Cohesion: 0.22
Nodes (6): ContextualCondition, AnchorRole, BaseSignIds, BaseWidthClass, PresentComponentSignIds, PreviousSignIds

### Community 145 - "ResolvedNotationProfile"
Cohesion: 0.15
Nodes (12): NotationFallbackMode, DiagnosticPlaceholder, None, ProfileFallback, ResolvedNotationProfile, Diagnostics, EffectiveCompositionStrategy, FallbackMode (+4 more)

### Community 146 - "InsertionBookmark"
Cohesion: 0.17
Nodes (12): Context verificat, Criterii de acceptare, Scop, Task: S02.4 — Tranzacții de editare (`DocumentReducer` + `EC01–EC09`), InsertionBookmark, Affinity, BlockId, DocumentId (+4 more)

### Community 147 - "TranscriptionRequest"
Cohesion: 0.15
Nodes (10): TranscriptionRequest, ContractVersion, Hints, ImageBase64, ImageMediaType, Languages, NotationCatalogVersion, Region (+2 more)

### Community 148 - "SignCategory"
Cohesion: 0.18
Nodes (11): SignCategory, Accidental, Fthora, IntervalBase, IntervalCompound, IsonIndicator, Martyria, MeasureAndBreath (+3 more)

### Community 149 - "NotationFontProfile"
Cohesion: 0.20
Nodes (7): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos, LicensingMetadata, NotationFontProfile, ProfileMetrics

### Community 150 - "UndoData"
Cohesion: 0.18
Nodes (12): UndoHistoryOptions, MaxCoalescedCharacters, MaxEntries, MaxEstimatedMemoryBytes, TypingCoalesceWindow, UndoData, Description, IsTypingCoalesceable (+4 more)

### Community 151 - "NotationFontPickerEntry"
Cohesion: 0.17
Nodes (11): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos, NotationFontPickerEntry, CompositionStrategy, Diagnostics, DisplayName (+3 more)

### Community 153 - "ByzWrite.Application.Contracts"
Cohesion: 0.25
Nodes (4): ByzWrite.Application.Contracts, IPdfRasterizer, RasterizedPageResult, ITranscriptionProvider

### Community 154 - "InfrastructureServiceCollectionExtensions.cs"
Cohesion: 0.11
Nodes (5): ByzWrite.Layout.Text, ByzWrite.IntegrationTests.Fonts, ByzWrite.Infrastructure.DependencyInjection, ByzWrite.UnitTests.Layout, InfrastructureServiceCollectionExtensions

### Community 155 - "ReducerContext"
Cohesion: 0.20
Nodes (8): ReducerContext, AddedSectionIds, Document, Flags, ForceFullReflow, SectionsPotentiallyEmptied, SelectionAfter, SplitRightInlineIds

### Community 156 - "GlyphRef"
Cohesion: 0.20
Nodes (6): GlyphRef, CharCode, CharHex, GlyphId, Sequence, SubFontId

### Community 157 - "DocumentBlock"
Cohesion: 0.10
Nodes (21): ChapterBreakBlock, PagePolicy, StartsNewMusicSection, Title, ChapterPagePolicy, Inline, NextOddPage, NextPage (+13 more)

### Community 158 - "LicensingMetadata"
Cohesion: 0.22
Nodes (8): LicensingMetadata, AllowDocumentEmbedding, AllowPdfEmbedding, AllowRedistribution, AttributionNotice, LicenseName, LicenseUrl, Notes

### Community 160 - "TranscriptionImporter.BuildImportTransaction"
Cohesion: 0.26
Nodes (5): ITranscriptionImporter, TranscriptionImportResult, TranscriptionImportTransactionResult, TranscriptionImporter, TranscriptionUnknown

### Community 161 - "ShortcutHint"
Cohesion: 0.25
Nodes (5): ShortcutHint, Mode, Modifiers, PhysicalKey, Provisional

### Community 164 - "ProfileMetrics"
Cohesion: 0.29
Nodes (6): ProfileMetrics, DefaultClusterGapEm, DefaultFontSizePt, IsonBaselineOffsetEm, LyricsBaselineOffsetEm, MartyriaBaselineOffsetEm

### Community 165 - "Task: S00.5 — Input și taste"
Cohesion: 0.29
Nodes (6): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.5 — Input și taste

### Community 166 - "ILoadedFontProvider"
Cohesion: 0.33
Nodes (5): Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.2 — Text shaping (HarfBuzz), ILoadedFontProvider

### Community 168 - "ByzWrite.UnitTests.csproj"
Cohesion: 0.33
Nodes (5): NetArchTest.Rules, Microsoft.NET.Test.Sdk, xunit.runner.visualstudio, xunit.v3, Microsoft.NET.Sdk

### Community 169 - "SemanticRole"
Cohesion: 0.29
Nodes (7): SemanticRole, AttachedComponent, BaseNeume, IsonIndicator, MartyriaBase, MartyriaComponent, StandaloneMark

### Community 170 - "MusicContextChangeKind"
Cohesion: 0.33
Nodes (6): MusicContextChangeKind, ExplicitContext, PitchReset, ScaleChange, SectionStart, TempoChange

### Community 171 - "ResolvedFontRef"
Cohesion: 0.22
Nodes (7): Context verificat, Criterii de acceptare, Scop, Task: S03.1 — Resolver de fonturi, Context verificat, ITextShaper, ResolvedFontRef

### Community 174 - "EditingSupportStatus"
Cohesion: 0.40
Nodes (5): EditingSupportStatus, PendingSpec, Planned, Supported, Unsupported

### Community 175 - "LyricsAttachment"
Cohesion: 0.40
Nodes (4): LyricsAttachment, Language, Text, TextStyleId

### Community 176 - "IssueStatus"
Cohesion: 0.50
Nodes (4): IssueStatus, Deferred, Open, Resolved

## Knowledge Gaps
- **869 isolated node(s):** `MaxCacheEntries`, `DisplayList`, `Bounds`, `CanBeClusterBase`, `CanBeComponent` (+864 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1338 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **24 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Status implementare — ByzWrite` connect `Diagnostic` to `FontResolverOptions`, `ArchitectureTests`, `ProbeDisplayList`, `Task: S02.1 — Tipurile de document (strict imutabile)`, `HarfBuzzTextShaper`, `OperationId`, `UndoData`, `Regex`, `NotationCatalog`, `SKTypeface`, `TranscriptionImporter.BuildImportTransaction`, `DocumentReducer.Apply`, `ILoadedFontProvider`, `LayoutSnapshot`, `UiStrings`, `HarfBuzzTextShaper.Shape`, `UndoRedoHistory`, `Diagnostic.Error`, `CaretPosition`, `DocumentRevision`, `BackendRuntimeInfo`, `EditorShellController`, `LoadedFontHandle`, `BookDocument`, `DocumentSelection`, `Builder`, `system_collections_immutable`, `ChangeSet`, `ImmutableArrayEquality.Normalize`, `EditorSession`?**
  _High betweenness centrality (0.102) - this node is a cross-community bridge._
- **What connects `MaxCacheEntries`, `DisplayList`, `Bounds` to the rest of the system?**
  _869 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Stage 11 — Recunoaștere AI: evaluare și alegerea abordării` be split into smaller, more focused modules?**
  _Cohesion score 0.09090909090909091 - nodes in this community are weakly interconnected._
- **Why does `InputProbeController` connect `InputProbeController` to `MainWindow`, `InputModels.cs`, `Task: S00.5 — Input și taste`, `InputProbeController.HandleKeyDown`, `InputModels.cs`, `SpecimenRenderer.RenderMinimalSpecimen`, `EditorMode`, `InputProbeController.SetPreeditText`, `EditorInputSurface`?**
  _High betweenness centrality (0.077) - this node is a cross-community bridge._
- **Should `Stage 05 — Salvare, recuperare și proiecte portabile` be split into smaller, more focused modules?**
  _Cohesion score 0.1 - nodes in this community are weakly interconnected._
- **Why does `BookDocument` connect `BookDocument` to `UndoData`, `Utf8JsonWriter`, `ReducerContext`, `DocumentBlock`, `MixedDocumentFixture.Create`, `BookDocumentJsonCodec.ParseInlines`, `NotationCatalog`, `DocumentReducer.Apply`, `ContractValidationTests`, `AssetReference`, `UndoTransition`, `UndoRedoHistory`, `ImmutableArray`, `CaretPosition`, `Diagnostic`, `MusicSection`, `DocumentRevision`, `BookDocument`, `Result.Fail`, `MusicSectionId`, `system_collections_immutable`, `DocumentStyles`, `EditorSession`, `ImmutableArrayEquality.SequenceEqual`?**
  _High betweenness centrality (0.046) - this node is a cross-community bridge._
- **Should `steps` be split into smaller, more focused modules?**
  _Cohesion score 0.06451612903225806 - nodes in this community are weakly interconnected._