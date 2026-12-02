# Graph Report - ByzWrite  (2026-12-03)

## Corpus Check
- 218 files · ~129,319 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 22 file(s) not represented in the graph (top: .axaml 6, .TTF 4, .props 4)

## Summary
- 2696 nodes · 6788 edges · 149 communities (139 shown, 10 thin omitted)
- Extraction: 85% EXTRACTED · 15% INFERRED · 0% AMBIGUOUS · INFERRED: 998 edges (avg confidence: 0.86)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `6dcd70c0`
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
- font-probe/Models/FontProfileModels.cs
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
- IssueSeverity
- DisplaySupportStatus
- CatalogModels.cs
- catalog-probe/Models/FontProfileModels.cs
- ByzWrite.Application.Editing
- InlineNode
- Diagnostic
- UndoRedoHistory
- SignCategory
- AnchorRole
- CatalogProbe.csproj
- App
- SubFontRole
- Diagnostic.Error
- Diagnostic
- EditorSession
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
- SemanticRole
- CatalogIssue
- FlowParagraph
- SpecimenRenderer.RenderMinimalSpecimen
- ByzWrite.Application.Services
- OperationId
- ClusterComposer.Compose
- ProbeDisplayList
- Task: S01.4 — CI Windows și macOS (build + teste headless)
- Status implementare — ByzWrite
- CatalogTypes.cs
- ImmutableArray
- ProbeTextInputMethodClient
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
- DocumentSelection
- IsonChange
- TranscriptionClusterProposal
- ArchitectureTests.cs
- ILayoutEngine.cs
- Result
- TranscriptionProposal
- TranscriptionRequest
- DocumentStyles
- ClipboardFragment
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
- EditorSession.NavigateLyricsSpace
- ShortcutHint
- TextAffinity
- PointPt
- ShapedTextResult
- ContextualVariantRule
- CmapMode
- ContextualCondition
- PlacementMode
- ChangeFlags
- RectPt
- LineLayout
- ByzWrite.IntegrationTests.csproj
- Task: S02.2 — Catalog și validatori
- EditingSupportStatus
- PlaybackSupportStatus
- CoordinatePoint
- ComponentUpdateKind
- Task: S02.6 — Clipboard intern
- ColorRole
- CompositionStrategy
- RasterizedPageResult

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
10. `NotationCatalog` - 46 edges

## Surprising Connections (you probably didn't know these)
- `Criterii de acceptare` --references--> `UiStrings`  [INFERRED]
  docs/tasks/S01.2.md → src/ByzWrite.Desktop/Resources/UiStrings.cs
- `7. Evaluarea Porții Stage 00 (`M0`)` --references--> `ProbeDisplayList`  [INFERRED]
  docs/notation-catalog.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.6.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Obiectiv observabil` --references--> `TranscriptionImporter`  [INFERRED]
  docs/tasks/S02.3.md → src/ByzWrite.Application/Contracts/TranscriptionImporter.cs
- `Obiectiv observabil` --references--> `EditorSession`  [INFERRED]
  docs/tasks/S02.5.md → src/ByzWrite.Application/Editing/EditorSession.cs

## Import Cycles
- None detected.

## Communities (149 total, 10 thin omitted)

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
Cohesion: 0.07
Nodes (11): ByzWrite.Spikes.FontProbe.UI, ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe, Chosen Composition Strategy: `GeometricAnchors`, Commands, Observations for `S00.4` (Platform Dependencies), Platform Verification Status, DisplayListControl, DisplayList (+3 more)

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
Cohesion: 0.18
Nodes (4): OperationId, StubOperationLogger, NullOperationLogger, Instance

### Community 19 - "ByzWrite.Core.Documents"
Cohesion: 0.12
Nodes (14): ByzWrite.UnitTests.Editing, ByzWrite.Core.Catalog, ByzWrite.Core.Validation, ByzWrite.Core.Documents, ByzWrite.Application.Contracts, ByzWrite.UnitTests.Contracts, ByzWrite.UnitTests.Fixtures, ByzWrite.UnitTests.Documents (+6 more)

### Community 20 - "LoadedFont"
Cohesion: 0.12
Nodes (12): FontRegistry, TextFont, LoadedFont, CmapMode, FamilyName, FilePath, FontId, HbFace (+4 more)

### Community 21 - "EditorMode"
Cohesion: 0.11
Nodes (14): 1. Moduri de editare și comutare (`R02`, `R03`, `S00.5`), Reguli de paritate Toolbar ↔ Tastatură și `EC13`, Schema de scurtături remapabile (`ShortcutMap`), EditorMode, FreeText, Ison, Lyrics, Neume (+6 more)

### Community 22 - "DualToneAudioProbe.cs"
Cohesion: 0.11
Nodes (6): ByzWrite.Spikes.PlatformProbe, DualToneAudioProbe, DualToneAudioReport, PdfRasterProbe, PdfRasterReport, Program

### Community 23 - "ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio"
Cohesion: 0.20
Nodes (9): 1. Context, 2. Decision Summary, 3. Mandatory Invariant: Unified Shaping (Editor = PDF), 4. Exact APIs Consumed, 5. Native Assets & Supported Platforms Matrix, 6. Licensing Audit, 7. Rejected Alternatives, 8. Verification Evidence (+1 more)

### Community 24 - "font-probe/Models/FontProfileModels.cs"
Cohesion: 0.05
Nodes (42): Pași, AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, CmapMode, LegacyAscii, SymbolPua (+34 more)

### Community 25 - "ArchitectureTests.cs"
Cohesion: 0.12
Nodes (10): ByzWrite.Infrastructure, ByzWrite.IntegrationTests, ByzWrite.Playback, ByzWrite.Layout, ByzWrite.Application, ApplicationAssemblyMarker, InfrastructureAssemblyMarker, LayoutAssemblyMarker (+2 more)

### Community 26 - "Regex"
Cohesion: 0.23
Nodes (3): CatalogValidator, ProfileValidator, LogSanitizer

### Community 27 - "EditorInputSurface"
Cohesion: 0.12
Nodes (7): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.5 — Input și taste, EditorInputSurface

### Community 28 - "ByzWrite.sln"
Cohesion: 0.25
Nodes (6): Microsoft.NET.Sdk, Avalonia.Headless.XUnit, Microsoft.NET.Test.Sdk, xunit.runner.visualstudio, xunit.v3, Microsoft.NET.Sdk

### Community 29 - "NotationCatalog"
Cohesion: 0.11
Nodes (16): NotationCatalog, CatalogId, CatalogVersion, Description, DisplayName, OpenIssues, SchemaVersion, Signs (+8 more)

### Community 30 - "MixedDocumentFixture.Create"
Cohesion: 0.07
Nodes (23): ChapterBreakBlock, PagePolicy, StartsNewMusicSection, Title, TocBlock, IncludePageNumbers, MaxHeadingLevel, Title (+15 more)

### Community 31 - "BookDocumentJsonCodec.ParseInlines"
Cohesion: 0.20
Nodes (6): BookDocumentJsonCodec, DocumentId, Value, FontProfileId, DefaultEzPsaltica, Value

### Community 33 - "LoadedFont"
Cohesion: 0.11
Nodes (14): ValidationSummary, FontLoader, TextFont, LoadedFont, ActualSha256, CmapMode, FamilyName, FilePath (+6 more)

### Community 34 - "4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)"
Cohesion: 0.20
Nodes (9): 2. Arhitectura de input în Avalonia (`S3`, `S04.1`, `S04.5`), 3. Diferențe de platformă: Windows vs. macOS (`R01`, `S00.5`), 4.1 `Neume Mode` (`F9`), 4.2 `Ison Mode` (`F10`), 4.3 `Free Text Mode` (`F11` — confirmat), 4.4 `Lyrics Mode` (`F12`), 4.5 Scurtături globale și navigare, 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`) (+1 more)

### Community 35 - "Task: S01.1 — Soluție, reguli de build și teste de arhitectură"
Cohesion: 0.13
Nodes (12): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.1 — Soluție, reguli de build și teste de arhitectură, DiagnosticSeverity, Error (+4 more)

### Community 36 - "InputModels.cs"
Cohesion: 0.27
Nodes (5): IProbeNode, Id, ProbeNeumeNode, ProbeParagraph, ProbeTextNode

### Community 37 - "MainWindowShellTests.cs"
Cohesion: 0.18
Nodes (7): ByzWrite.Desktop.Views, ByzWrite.Desktop, ByzWrite.Desktop.ViewModels, ByzWrite.DesktopTests.Stubs, ByzWrite.DesktopTests, ByzWrite.Desktop.Composition, ByzWrite.IntegrationTests.Composition

### Community 38 - "DocumentReducer.Apply"
Cohesion: 0.17
Nodes (12): TextRun, Text, TextStyleId, DeleteBackwardOperation, DeleteSelectionOperation, EditTransaction, Description, IsTypingCoalesceable (+4 more)

### Community 39 - "InputProbeController.HandleKeyDown"
Cohesion: 0.41
Nodes (3): HeadlessProbeRunner, InputProbeReport, ScenarioResult

### Community 40 - "LayoutSnapshot"
Cohesion: 0.05
Nodes (23): Context verificat, Criterii de acceptare, Scop, Task: S02.1 — Tipurile de document (strict imutabile), Context verificat, Criterii de acceptare, Obiectiv observabil, Scop (+15 more)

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
Cohesion: 0.20
Nodes (9): CatalogIssue, IssueOwner, Author, Engineering, Joint, IssueStatus, Deferred, Open (+1 more)

### Community 48 - "IssueSeverity"
Cohesion: 0.29
Nodes (7): IssueSeverity, BlockerForM0, Info, RequiredBeforeM5, RequiredBeforeS03, RequiredBeforeS09, RequiredBeforeS11

### Community 49 - "DisplaySupportStatus"
Cohesion: 0.18
Nodes (10): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, DisplaySupportStatus, MappedUnverified, Planned, Unsupported (+2 more)

### Community 50 - "CatalogModels.cs"
Cohesion: 0.18
Nodes (8): CatalogSignEntry, CatalogTier, ExtendedPlanned, MinimalVertical, CompatibilityRules, EzReference, MinimalPlaybackHint, ShortcutHint

### Community 51 - "catalog-probe/Models/FontProfileModels.cs"
Cohesion: 0.24
Nodes (5): GlyphRef, LicensingMetadata, NotationFontProfile, ProfileMetrics, SignMapping

### Community 52 - "ByzWrite.Application.Editing"
Cohesion: 0.16
Nodes (3): ByzWrite.Desktop.Resources, ByzWrite.Application.Editing, ByzWrite.UnitTests.TestDoubles

### Community 53 - "InlineNode"
Cohesion: 0.07
Nodes (28): InlineImage, Alignment, AltText, AssetId, HeightPt, WidthPt, InlineNode, Id (+20 more)

### Community 54 - "Diagnostic"
Cohesion: 0.09
Nodes (11): ByzWrite.Infrastructure.Storage, BackendRuntimeInfo, IFileSystemService, Diagnostic, Code, Message, Severity, SourceId (+3 more)

### Community 55 - "UndoRedoHistory"
Cohesion: 0.10
Nodes (20): UndoEntry, UndoHistoryOptions, MaxCoalescedCharacters, MaxEntries, MaxEstimatedMemoryBytes, TypingCoalesceWindow, UndoRedoHistory, CanRedo (+12 more)

### Community 56 - "SignCategory"
Cohesion: 0.18
Nodes (11): SignCategory, Accidental, Fthora, IntervalBase, IntervalCompound, IsonIndicator, Martyria, MeasureAndBreath (+3 more)

### Community 57 - "AnchorRole"
Cohesion: 0.20
Nodes (10): AnchorRole, Above, Below, BottomRight, Center, Ison, Left, Lyrics (+2 more)

### Community 58 - "CatalogProbe.csproj"
Cohesion: 0.40
Nodes (4): net10.0, HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 59 - "App"
Cohesion: 0.16
Nodes (4): App, Services, Program, TestAppBuilder

### Community 60 - "SubFontRole"
Cohesion: 0.29
Nodes (7): SubFontRole, Fthora, Ison, LyricsText, Martyria, PrimaryNotation, Special

### Community 61 - "Diagnostic.Error"
Cohesion: 0.13
Nodes (11): BoundingBox, TranscriptionMartyriaProposal, TranscriptionOptions, TranscriptionRegion, TranscriptionUnknown, TranscriptionJsonCodec, MartyriaRole, Cadence (+3 more)

### Community 62 - "Diagnostic"
Cohesion: 0.05
Nodes (48): IPdfRasterizer, IProjectStore, ITranscriptionImporter, TranscriptionImportTransactionResult, ITranscriptionProvider, CaretPosition, Affinity, BlockId (+40 more)

### Community 63 - "EditorSession"
Cohesion: 0.12
Nodes (12): EditorSession, ActiveMode, CanRedo, CanUndo, CurrentSnapshot, History, IsEndOfSectionIndicatorVisible, Selection (+4 more)

### Community 65 - "ByzWrite.Spikes.FontProbe.Models"
Cohesion: 0.13
Nodes (8): ByzWrite.Spikes.FontProbe, ByzWrite.Spikes.FontProbe.Models, ByzWrite.Spikes.FontProbe.Rendering, ByzWrite.Spikes.FontProbe.Export, ByzWrite.Spikes.FontProbe.Services, GeometryReportWriter, MainWindow, Program

### Community 67 - "NeumeCluster"
Cohesion: 0.08
Nodes (22): Criterii de acceptare, NeumeCluster, BaseSignId, Components, IsonChange, Lyrics, MusicFontProfileId, MusicSectionId (+14 more)

### Community 69 - "MusicSection"
Cohesion: 0.07
Nodes (29): IsonPolicy, AllowImplicitStart, Default, InitialIsonPitch, IsEnabled, MusicSection, DefaultFontProfileId, DefaultMusicStyleId (+21 more)

### Community 70 - "Fact"
Cohesion: 0.23
Nodes (5): InlineId, Value, SignId, Value, DocumentValidatorTests

### Community 72 - "DocumentRevision"
Cohesion: 0.08
Nodes (19): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.4 — Tranzacții de editare (`DocumentReducer` + `EC01–EC09`), InsertionBookmark, Affinity, BlockId (+11 more)

### Community 73 - "EditorInputSurface.cs"
Cohesion: 0.13
Nodes (6): ByzWrite.Spikes.InputProbe, ByzWrite.Spikes.InputProbe.UI, ByzWrite.Spikes.InputProbe.Services, ByzWrite.Spikes.InputProbe.Models, App, Program

### Community 74 - "MainWindowShellTests.MainWindow_renders_all_menus_empty_document_area_and_collapsible_side_panel"
Cohesion: 0.12
Nodes (9): Criterii de acceptare, IBackendRuntimeRegistry, CompositionRoot, MainWindow, CompositionStartupTests, DesktopSmokeTests, MainWindowShellTests, CompositionRootTests (+1 more)

### Community 75 - "MainViewModel"
Cohesion: 0.09
Nodes (21): EditorMode, FreeText, Ison, Lyrics, Neume, MainViewModel, ActiveMode, ActiveModeDescription (+13 more)

### Community 76 - "Obiectiv observabil"
Cohesion: 0.09
Nodes (21): ByzWrite.Infrastructure.Pdf, ByzWrite.Infrastructure.Recognition, Context verificat, Obiectiv observabil, Scop, Task: S01.3 — Composition root și servicii, BackendRuntimeRegistry, IAudioBackendService (+13 more)

### Community 77 - "EditorShellController"
Cohesion: 0.10
Nodes (13): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.2 — Fereastra aplicației, EditorShellController, CurrentState, EditorShellState (+5 more)

### Community 78 - "SemanticRole"
Cohesion: 0.29
Nodes (7): SemanticRole, AttachedComponent, BaseNeume, IsonIndicator, MartyriaBase, MartyriaComponent, StandaloneMark

### Community 79 - "CatalogIssue"
Cohesion: 0.08
Nodes (24): CatalogIssue, AffectedSignIds, Description, IssueId, Owner, ResolutionCriteria, Severity, Status (+16 more)

### Community 80 - "FlowParagraph"
Cohesion: 0.17
Nodes (10): DocumentBlock, Id, FlowParagraph, HeadingLevel, Inlines, KeepWithNext, ParagraphStyleId, PageBreakBlock (+2 more)

### Community 81 - "SpecimenRenderer.RenderMinimalSpecimen"
Cohesion: 0.16
Nodes (6): ByzWrite.Spikes.CatalogProbe.Models, ByzWrite.Spikes.CatalogProbe, ByzWrite.Spikes.CatalogProbe.Services, SpecimenGlyphRun, SpecimenRenderer, SpecimenRenderResult

### Community 82 - "ByzWrite.Application.Services"
Cohesion: 0.11
Nodes (11): ByzWrite.Application.Services, ByzWrite.Core.Results, ByzWrite.Application.Logging, ByzWrite.Infrastructure.Fonts, ByzWrite.Infrastructure.Logging, ByzWrite.Infrastructure.DependencyInjection, ByzWrite.UnitTests.Logging, ByzWrite.Infrastructure.Audio (+3 more)

### Community 83 - "OperationId"
Cohesion: 0.20
Nodes (4): StructuredOperationLogger, StructuredOperationLoggerTests, InMemoryLogger, Entries

### Community 84 - "ClusterComposer.Compose"
Cohesion: 0.09
Nodes (23): AnchorRole, Above, Below, BottomRight, Center, Ison, Left, Lyrics (+15 more)

### Community 85 - "ProbeDisplayList"
Cohesion: 0.08
Nodes (18): Comenzi de verificare, Constrângeri tehnice critice (din `ez-glyph-dump.json`), Context verificat, Criterii de acceptare, Obiectiv observabil, Raport final, Scop, Task: S00.2 — Probă de fonturi, compunere psaltică și text (+10 more)

### Community 86 - "Task: S01.4 — CI Windows și macOS (build + teste headless)"
Cohesion: 0.33
Nodes (5): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.4 — CI Windows și macOS (build + teste headless)

### Community 87 - "Status implementare — ByzWrite"
Cohesion: 0.15
Nodes (13): Obiectiv observabil, Criterii de acceptare, Obiectiv observabil, Status implementare — ByzWrite, IInternalClipboard, CurrentPayload, InMemoryClipboard, CurrentPayload (+5 more)

### Community 88 - "CatalogTypes.cs"
Cohesion: 0.10
Nodes (20): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, DisplaySupportStatus, MappedUnverified, Planned, Unsupported (+12 more)

### Community 89 - "ImmutableArray"
Cohesion: 0.14
Nodes (4): TranscriptionImportResult, DocumentContractValidator, TranscriptionContractValidator, NotationCatalogLoaderTests

### Community 90 - "ProbeTextInputMethodClient"
Cohesion: 0.11
Nodes (8): GraphemeHelper, Controller, ProbeTextInputMethodClient, CursorRectangle, Selection, SupportsPreedit, SupportsSurroundingText, TextViewVisual

### Community 91 - "MusicSectionId"
Cohesion: 0.12
Nodes (12): TranscriptionImporter, MusicSectionId, Value, MartyriaNode, ModeSignId, MusicalRole, MusicFontProfileId, MusicSectionId (+4 more)

### Community 92 - "ImmutableArrayEquality.Normalize"
Cohesion: 0.10
Nodes (3): ImmutableArrayEquality, ImportAssetsOperation, Assets

### Community 93 - "ByzWrite.Desktop.csproj"
Cohesion: 0.18
Nodes (10): Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, AvaloniaUI.DiagnosticsSupport, CommunityToolkit.Mvvm, Microsoft.Extensions.DependencyInjection, Microsoft.Extensions.Logging, Microsoft.Extensions.Logging.Console (+2 more)

### Community 94 - "CatalogSignEntry"
Cohesion: 0.10
Nodes (20): CatalogSignEntry, AllowedAnchorRoles, Category, Compatibility, DefaultShortcut, EzReference, MinimalPlaybackHint, NameEl (+12 more)

### Community 95 - "ByzWrite.IntegrationTests.csproj"
Cohesion: 0.18
Nodes (8): Microsoft.NET.Test.Sdk, NetArchTest.Rules, xunit.runner.visualstudio, xunit.v3, Microsoft.NET.Sdk, Microsoft.NET.Sdk, Microsoft.NET.Sdk, Microsoft.NET.Sdk

### Community 97 - "system_collections_immutable"
Cohesion: 0.12
Nodes (5): ByzWrite.UnitTests.Results, ChapterPagePolicy, Inline, NextOddPage, NextPage

### Community 98 - "BookDocument"
Cohesion: 0.12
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
Cohesion: 0.12
Nodes (13): ChangeSet, AffectedAssetIds, AffectedBlockIds, AffectedInlineIds, AffectedSectionIds, AffectedStyleIds, Flags, ReflowRange (+5 more)

### Community 103 - "DocumentSelection"
Cohesion: 0.24
Nodes (7): Obiectiv observabil, DocumentSelection, Active, Anchor, IsCollapsed, EditorSessionTests, InternalClipboardTests

### Community 104 - "IsonChange"
Cohesion: 0.18
Nodes (7): IsonChange, Kind, Pitch, SignId, IsonChangeKind, Set, Stop

### Community 105 - "TranscriptionClusterProposal"
Cohesion: 0.11
Nodes (12): TranscriptionClusterProposal, BaseSignId, Bounds, Components, Confidence, IsonChange, Lyrics, OrderIndex (+4 more)

### Community 106 - "ArchitectureTests.cs"
Cohesion: 0.13
Nodes (5): ByzWrite.Playback.Contracts, ByzWrite.UnitTests.Architecture, AudioDeviceConfig, IScoreInterpreter, ScoreInterpretationOptions

### Community 107 - "ILayoutEngine.cs"
Cohesion: 0.14
Nodes (8): ByzWrite.Layout.Contracts, HitTestIndex, Targets, HitTestTarget, INotationMetrics, IPdfExporter, PdfExportOptions, ITextShaper

### Community 108 - "Result"
Cohesion: 0.16
Nodes (5): Result, Error, IsFailure, IsSuccess, Value

### Community 109 - "TranscriptionProposal"
Cohesion: 0.15
Nodes (11): TranscriptionProposal, Confidence, ContractVersion, Diagnostics, HasLeadingContext, Lines, ModelId, NotationCatalogVersion (+3 more)

### Community 110 - "TranscriptionRequest"
Cohesion: 0.15
Nodes (10): TranscriptionRequest, ContractVersion, Hints, ImageBase64, ImageMediaType, Languages, NotationCatalogVersion, Region (+2 more)

### Community 111 - "DocumentStyles"
Cohesion: 0.17
Nodes (11): DocumentStyles, BuiltinLyricsTextStyleId, BuiltinMusicStyleId, BuiltinParagraphStyleId, BuiltinTextStyleId, DefaultMusicStyleId, DefaultParagraphStyleId, DefaultTextStyleId (+3 more)

### Community 112 - "ClipboardFragment"
Cohesion: 0.17
Nodes (9): ClipboardFragment, Blocks, FormatVersion, PlainTextFallback, ReferencedAssets, ReferencedMusicStyles, ReferencedParagraphStyles, ReferencedTextStyles (+1 more)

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
Cohesion: 0.18
Nodes (9): DisplayGlyphRun, BlockId, BoundsPt, ColorHex, Font, Glyphs, InlineId, OriginPt (+1 more)

### Community 117 - "PerformanceTimeline.cs"
Cohesion: 0.22
Nodes (7): PerformanceEvent, PerformanceVoice, Ison, Melody, RationalBeat, Denominator, Numerator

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

### Community 125 - "EditorSession.NavigateLyricsSpace"
Cohesion: 0.29
Nodes (5): LyricsNavigationOutcome, Moved, NoClusterInSection, ReachedEndOfSection, LyricsNavigationResult

### Community 127 - "ShortcutHint"
Cohesion: 0.25
Nodes (5): ShortcutHint, Mode, Modifiers, PhysicalKey, Provisional

### Community 128 - "TextAffinity"
Cohesion: 0.25
Nodes (7): InlineBoundary, After, Before, TextOffset, TextAffinity, Leading, Trailing

### Community 129 - "PointPt"
Cohesion: 0.25
Nodes (4): PointPt, Zero, DisplayGlyph, MeasuredNotationGlyph

### Community 130 - "ShapedTextResult"
Cohesion: 0.25
Nodes (6): ShapedGlyph, ShapedTextResult, BoundingBoxPt, Glyphs, GraphemeToFirstGlyphIndex, TotalAdvancePt

### Community 131 - "ContextualVariantRule"
Cohesion: 0.33
Nodes (5): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, ContextualVariantRule

### Community 132 - "CmapMode"
Cohesion: 0.33
Nodes (5): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor

### Community 133 - "ContextualCondition"
Cohesion: 0.33
Nodes (5): ContextualCondition, WidthClass, Medium, Narrow, Wide

### Community 134 - "PlacementMode"
Cohesion: 0.33
Nodes (6): PlacementMode, Advance, AnchorToBase, BackstrikeFromBaseEnd, BackstrikeFromBaseOrigin, OpenTypeMark

### Community 135 - "ChangeFlags"
Cohesion: 0.33
Nodes (6): ChangeFlags, Assets, Layout, None, Semantic, Styles

### Community 136 - "RectPt"
Cohesion: 0.33
Nodes (5): RectPt, Bottom, Left, Right, Top

### Community 137 - "LineLayout"
Cohesion: 0.33
Nodes (5): LineLayout, BaselineYPt, BoundsPt, GlyphRuns, LineIndex

### Community 138 - "ByzWrite.IntegrationTests.csproj"
Cohesion: 0.33
Nodes (5): Avalonia.Headless.XUnit, Microsoft.NET.Test.Sdk, xunit.runner.visualstudio, xunit.v3, Microsoft.NET.Sdk

### Community 139 - "Task: S02.2 — Catalog și validatori"
Cohesion: 0.40
Nodes (4): Context verificat, Obiectiv observabil, Scop, Task: S02.2 — Catalog și validatori

### Community 140 - "EditingSupportStatus"
Cohesion: 0.40
Nodes (5): EditingSupportStatus, PendingSpec, Planned, Supported, Unsupported

### Community 141 - "PlaybackSupportStatus"
Cohesion: 0.40
Nodes (5): PlaybackSupportStatus, MinimalProfile, NotApplicable, PendingSpec, PlannedS09

### Community 142 - "CoordinatePoint"
Cohesion: 0.40
Nodes (4): CoordinatePoint, CoordinateUnit, Em, Pt

### Community 143 - "ComponentUpdateKind"
Cohesion: 0.40
Nodes (5): ComponentUpdateKind, Add, Remove, Replace, UpdateVisualOverrides

### Community 144 - "Task: S02.6 — Clipboard intern"
Cohesion: 0.50
Nodes (3): Context verificat, Scop, Task: S02.6 — Clipboard intern

### Community 145 - "ColorRole"
Cohesion: 0.50
Nodes (4): ColorRole, Accent, PrimaryInk, RubricRed

### Community 146 - "CompositionStrategy"
Cohesion: 0.50
Nodes (4): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos

## Knowledge Gaps
- **734 isolated node(s):** `Moved`, `ReachedEndOfSection`, `NoClusterInSection`, `CurrentSnapshot`, `Selection` (+729 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1150 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **10 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Status implementare — ByzWrite` connect `Status implementare — ByzWrite` to `Builder`, `ChangeSet`, `DocumentSelection`, `DocumentRevision`, `DocumentReducer.Apply`, `MainWindowShellTests.MainWindow_renders_all_menus_empty_document_area_and_collapsible_side_panel`, `UiStrings`, `LayoutSnapshot`, `EditorShellController`, `ClipboardFragment`, `FlowParagraph`, `OperationId`, `ProbeDisplayList`, `UndoRedoHistory`, `Regex`, `NotationCatalog`, `Diagnostic`, `EditorSession`?**
  _High betweenness centrality (0.092) - this node is a cross-community bridge._
- **Are the 14 inferred relationships involving `InputProbeController` (e.g. with `Obiectiv observabil` and `App.App()`) actually correct?**
  _`InputProbeController` has 14 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Moved`, `ReachedEndOfSection`, `NoClusterInSection` to the rest of the system?**
  _734 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Stage 11 — Recunoaștere AI: evaluare și alegerea abordării` be split into smaller, more focused modules?**
  _Cohesion score 0.09090909090909091 - nodes in this community are weakly interconnected._
- **Why does `ProbeDisplayList` connect `ProbeDisplayList` to `ByzWrite.Spikes.FontProbe.Models`, `DisplayListDrawOp`, `3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)`, `ClusterComposer.Compose`, `Status implementare — ByzWrite`, `ImmutableArray`, `NotationCatalog`?**
  _High betweenness centrality (0.069) - this node is a cross-community bridge._
- **Should `Stage 05 — Salvare, recuperare și proiecte portabile` be split into smaller, more focused modules?**
  _Cohesion score 0.1 - nodes in this community are weakly interconnected._
- **Why does `InputProbeController` connect `InputProbeController` to `MainWindow`, `InputModels.cs`, `InputProbeController.HandleKeyDown`, `LayoutSnapshot`, `EditorInputSurface.cs`, `SpecimenRenderer.RenderMinimalSpecimen`, `EditorMode`, `ProbeTextInputMethodClient`, `EditorInputSurface`?**
  _High betweenness centrality (0.062) - this node is a cross-community bridge._