# Graph Report - ByzWrite  (2026-12-03)

## Corpus Check
- 280 files · ~160,725 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 22 file(s) not represented in the graph (top: .axaml 6, .TTF 4, .props 4)

## Summary
- 3672 nodes · 9644 edges · 204 communities (163 shown, 41 thin omitted)
- Extraction: 85% EXTRACTED · 15% INFERRED · 0% AMBIGUOUS · INFERRED: 1470 edges (avg confidence: 0.86)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `0288fa57`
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
- DisplayListControl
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
- ProbeDisplayList
- ArchitectureTests.cs
- Regex
- EditorInputSurface
- LinePreviewControl
- NotationCatalog
- MixedDocumentFixture.Create
- BookDocumentJsonCodec.ParseInlines
- MainWindow
- LoadedFont
- 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)
- Task: S01.1 — Soluție, reguli de build și teste de arhitectură
- InputModels.cs
- EditorKey
- Fact
- InputProbeController.HandleKeyDown
- PerformanceTimeline
- UiStrings
- FontProbe.csproj
- 3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)
- AssetReference
- ByzWrite — S00.5 Input, Modes & IME Probe
- EditorSession
- DocumentSelection
- TranscriptionRequest
- ComposedCluster
- CatalogModels.cs
- EditorPhysicalKey
- ClusterComposer.Compose
- ClusterPartKind
- UndoRedoHistory
- Diagnostic.Error
- SignMapping
- CatalogProbe.csproj
- HitTestKind
- NotationFontProfile
- ImmutableArray
- CaretPosition
- Diagnostic
- ByzWrite.Spikes.FontProbe.Models
- Result.Fail
- ByzWrite.Application.Services
- MusicSection
- TextRun
- ByzWrite — `CatalogProbe` (`S00.6`)
- DocumentRevision
- EditorSurfaceControlTests.cs
- CompositionRoot.BuildServiceProvider
- MainViewModel
- BackendRuntimeInfo
- CaretNavigator.Normalize
- DefaultFontResolver
- CatalogIssue
- BookDocument
- SpecimenRenderer.RenderMinimalSpecimen
- EditorShortcutMap
- OperationId
- ClusterComposer.Compose
- EditorSurfaceDrawOp
- Task: S01.4 — CI Windows și macOS (build + teste headless)
- ByzWrite.Application.Editing
- CatalogTypes.cs
- EditorTextInputMethodClient
- LineFragment
- MusicSectionId
- CaretPosition.AtBlockStart
- CatalogSignEntry
- ByzWrite.IntegrationTests.csproj
- Builder
- byzwrite_core_documents
- EditorSurfaceControl
- InputProbeController.HandleKeyDown
- SignCategory
- AnchorRole
- ChangeSet
- ShapedTextResult
- App
- TranscriptionClusterProposal
- EditorInputController
- NotationFontProfile
- Result
- TranscriptionProposal
- SignMapping
- TextStyle
- ImmutableArrayEquality.Normalize
- ILoadedFontProvider
- LinePreviewControl
- MartyriaNode
- DisplayGlyphRun
- PerformanceTimeline.cs
- Program.Main
- MinimalPlaybackHint
- ByzWrite.Infrastructure.csproj
- DocumentStyles
- Status implementare — ByzWrite
- EzReference
- PageLayout
- ClusterComposerTests
- NotationFontProfileTypes.cs
- ClusterGoldenTests.Cluster_composition_matches_geometric_golden_and_anti_collision_invariants
- CaretPosition
- RectPt
- ResolvedFontRef
- ProbeDisplayList
- SubFontDescriptor
- ResolvedNotationProfile
- ContractValidationTests
- SubFontRole
- TranscriptionImporter.PrepareImport
- LineLayout
- NotationFontProfile
- Task: S02.1 — Tipurile de document (strict imutabile)
- ArchitectureTests
- HarfBuzzTextShaper
- NotationFontProfileLoader.LoadFromJson
- BlockId
- ArchitectureTests
- ByzWrite.Desktop.csproj
- PlaybackSupportStatus
- SignCategory
- MusicStyle
- ParagraphStyle
- MeasuredClusterResult
- NotationFontPickerEntry
- SingleLineLayoutResult
- MusicContextNode
- ArchitectureTests.cs
- ReducerContext
- SingleLineLayoutEngineTests.CreateEngine
- DocumentMetadata
- LicensingMetadata
- HitTestIndex
- AvaloniaInputMapper
- ShortcutHint
- GraphemeHelper
- VisualOverrides
- Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0)
- InputProbe.csproj
- IssueSeverity
- SkiaDisplayListRenderer.DrawLine
- LoadedFontHandle
- ImmutableArrayEquality.Normalize
- SemanticRole
- ShapedTextMetrics.GetCaretXPt
- ByzWrite.UnitTests.csproj
- LinePreviewControlTests
- DisplaySupportStatus
- ContextualCondition
- IPdfExporter.cs
- Task: S01.3 — Composition root și servicii
- EditingSupportStatus
- MainWindow
- ParagraphAlignment
- PngImageComparer.cs
- IssueOwner
- IssueStatus
- LyricsNavigationOutcome

## God Nodes (most connected - your core abstractions)
1. `ByzWrite.Core.Documents` - 78 edges
2. `EditorSession` - 75 edges
3. `InputProbeController` - 70 edges
4. `Status implementare — ByzWrite` - 61 edges
5. `EditorKey` - 58 edges
6. `DefaultFontResolver` - 57 edges
7. `BlockId` - 56 edges
8. `BookDocument` - 56 edges
9. `UiStrings` - 55 edges
10. `NeumeCluster` - 54 edges

## Surprising Connections (you probably didn't know these)
- `Criterii de acceptare` --references--> `ShortcutMap`  [INFERRED]
  docs/tasks/S04.1.md → spikes/input-probe/Models/InputModels.cs
- `Obiectiv observabil` --references--> `NotationCatalog`  [INFERRED]
  docs/tasks/S00.6.md → spikes/catalog-probe/Models/CatalogModels.cs
- `7. Evaluarea Porții Stage 00 (`M0`)` --references--> `ProbeDisplayList`  [INFERRED]
  docs/notation-catalog.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.2.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.6.md → spikes/font-probe/Models/ProbeDisplayList.cs

## Import Cycles
- None detected.

## Communities (204 total, 41 thin omitted)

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
Cohesion: 0.09
Nodes (17): App, InputProbeController, ActiveNodeIndex, ActiveParagraphIndex, DocumentRevision, EventLog, IsComposing, Mode (+9 more)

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

### Community 10 - "DisplayListControl"
Cohesion: 0.12
Nodes (8): ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe, Chosen Composition Strategy: `GeometricAnchors`, Commands, Observations for `S00.4` (Platform Dependencies), Platform Verification Status, DisplayListControl, DisplayList, ViewLocator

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
Cohesion: 0.13
Nodes (9): Obiectiv observabil, EditorShellController, CurrentState, IOperationLogger, OperationId, StubOperationLogger, EditorShellControllerTests, NullOperationLogger (+1 more)

### Community 19 - "ByzWrite.Core.Documents"
Cohesion: 0.07
Nodes (22): ByzWrite.Core.Catalog, ByzWrite.Core.Validation, ByzWrite.Playback.Contracts, ByzWrite.Core.Documents, ByzWrite.Application.Contracts, ByzWrite.UnitTests.Contracts, ByzWrite.UnitTests.Fixtures, ByzWrite.UnitTests.Documents (+14 more)

### Community 20 - "LoadedFont"
Cohesion: 0.13
Nodes (12): FontRegistry, TextFont, LoadedFont, CmapMode, FamilyName, FilePath, FontId, HbFace (+4 more)

### Community 21 - "EditorMode"
Cohesion: 0.11
Nodes (14): 1. Moduri de editare și comutare (`R02`, `R03`, `S00.5`), Reguli de paritate Toolbar ↔ Tastatură și `EC13`, Schema de scurtături remapabile (`ShortcutMap`), EditorMode, FreeText, Ison, Lyrics, Neume (+6 more)

### Community 22 - "DualToneAudioProbe.cs"
Cohesion: 0.13
Nodes (5): DualToneAudioProbe, DualToneAudioReport, PdfRasterProbe, PdfRasterReport, Program

### Community 23 - "ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio"
Cohesion: 0.20
Nodes (9): 1. Context, 2. Decision Summary, 3. Mandatory Invariant: Unified Shaping (Editor = PDF), 4. Exact APIs Consumed, 5. Native Assets & Supported Platforms Matrix, 6. Licensing Audit, 7. Rejected Alternatives, 8. Verification Evidence (+1 more)

### Community 24 - "ProbeDisplayList"
Cohesion: 0.13
Nodes (9): Context verificat, Criterii de acceptare, Obiectiv observabil, Task: S00.4 — Alegerea dependențelor și probe PDF / Audio, App, GeometryReportWriter, GuideLine, ProbeDisplayList (+1 more)

### Community 25 - "ArchitectureTests.cs"
Cohesion: 0.12
Nodes (10): ByzWrite.Infrastructure, ByzWrite.IntegrationTests, ByzWrite.Playback, ByzWrite.Layout, ByzWrite.Application, ApplicationAssemblyMarker, InfrastructureAssemblyMarker, LayoutAssemblyMarker (+2 more)

### Community 26 - "Regex"
Cohesion: 0.18
Nodes (3): CatalogValidator, ProfileValidator, LogSanitizer

### Community 27 - "EditorInputSurface"
Cohesion: 0.08
Nodes (15): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.5 — Input și taste, GraphemeHelper, EditorInputSurface (+7 more)

### Community 28 - "LinePreviewControl"
Cohesion: 0.19
Nodes (3): LineHitTester, LineHitTestResult, ViewportCoordinateTransform

### Community 29 - "NotationCatalog"
Cohesion: 0.12
Nodes (14): Obiectiv observabil, NotationCatalog, CatalogId, CatalogVersion, Description, DisplayName, OpenIssues, SchemaVersion (+6 more)

### Community 30 - "MixedDocumentFixture.Create"
Cohesion: 0.06
Nodes (35): ChapterBreakBlock, PagePolicy, StartsNewMusicSection, Title, ChapterPagePolicy, Inline, NextOddPage, NextPage (+27 more)

### Community 31 - "BookDocumentJsonCodec.ParseInlines"
Cohesion: 0.21
Nodes (6): BookDocumentJsonCodec, ComponentId, Value, FontProfileId, DefaultEzPsaltica, Value

### Community 33 - "LoadedFont"
Cohesion: 0.09
Nodes (14): GlyphRef, FontLoader, TextFont, LoadedFont, ActualSha256, CmapMode, FamilyName, FilePath (+6 more)

### Community 34 - "4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)"
Cohesion: 0.20
Nodes (9): 2. Arhitectura de input în Avalonia (`S3`, `S04.1`, `S04.5`), 3. Diferențe de platformă: Windows vs. macOS (`R01`, `S00.5`), 4.1 `Neume Mode` (`F9`), 4.2 `Ison Mode` (`F10`), 4.3 `Free Text Mode` (`F11` — confirmat), 4.4 `Lyrics Mode` (`F12`), 4.5 Scurtături globale și navigare, 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`) (+1 more)

### Community 35 - "Task: S01.1 — Soluție, reguli de build și teste de arhitectură"
Cohesion: 0.08
Nodes (19): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.1 — Soluție, reguli de build și teste de arhitectură, IRecognitionBackendService, Diagnostic (+11 more)

### Community 36 - "InputModels.cs"
Cohesion: 0.26
Nodes (5): IProbeNode, Id, ProbeNeumeNode, ProbeParagraph, ProbeTextNode

### Community 37 - "EditorKey"
Cohesion: 0.04
Nodes (54): EditorKey, A, B, Backspace, C, D, D0, D1 (+46 more)

### Community 38 - "Fact"
Cohesion: 0.14
Nodes (25): Criterii de acceptare, FlowParagraph, HeadingLevel, Inlines, KeepWithNext, ParagraphStyleId, SignId, Value (+17 more)

### Community 39 - "InputProbeController.HandleKeyDown"
Cohesion: 0.39
Nodes (3): HeadlessProbeRunner, InputProbeReport, ScenarioResult

### Community 40 - "PerformanceTimeline"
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
Cohesion: 0.08
Nodes (24): AssetKind, Font, Image, SourceScan, AssetReference, ByteLength, DisplayName, Id (+16 more)

### Community 45 - "ByzWrite — S00.5 Input, Modes & IME Probe"
Cohesion: 0.40
Nodes (4): ByzWrite — S00.5 Input, Modes & IME Probe, Checklist verificare manuală (Windows / macOS), Rulare Headless (verificare automată), Rulare Interactivă (Desktop)

### Community 46 - "EditorSession"
Cohesion: 0.10
Nodes (16): Obiectiv observabil, EditorSession, ActiveMode, CanRedo, CanUndo, Caret, CurrentSnapshot, DocumentRevision (+8 more)

### Community 47 - "DocumentSelection"
Cohesion: 0.28
Nodes (6): DocumentSelection, Active, Anchor, IsCollapsed, EditorSessionTests, InternalClipboardTests

### Community 48 - "TranscriptionRequest"
Cohesion: 0.15
Nodes (10): TranscriptionRequest, ContractVersion, Hints, ImageBase64, ImageMediaType, Languages, NotationCatalogVersion, Region (+2 more)

### Community 49 - "ComposedCluster"
Cohesion: 0.08
Nodes (24): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos, ComposedCluster, AdvanceWidthPt, BaseAdvancePt, BaseBoundsPt (+16 more)

### Community 50 - "CatalogModels.cs"
Cohesion: 0.18
Nodes (8): CatalogSignEntry, CatalogTier, ExtendedPlanned, MinimalVertical, CompatibilityRules, EzReference, MinimalPlaybackHint, ShortcutHint

### Community 51 - "EditorPhysicalKey"
Cohesion: 0.05
Nodes (42): EditorPhysicalKey, Digit0, Digit1, Digit2, Digit3, Digit4, Digit5, Digit6 (+34 more)

### Community 52 - "ClusterComposer.Compose"
Cohesion: 0.16
Nodes (4): ClusterComposer, ComposedClusterPart, ComposedLyrics, ComponentHitBox

### Community 54 - "ClusterPartKind"
Cohesion: 0.50
Nodes (4): ClusterPartKind, Base, Component, Ison

### Community 55 - "UndoRedoHistory"
Cohesion: 0.10
Nodes (20): UndoEntry, UndoHistoryOptions, MaxCoalescedCharacters, MaxEntries, MaxEstimatedMemoryBytes, TypingCoalesceWindow, UndoRedoHistory, CanRedo (+12 more)

### Community 57 - "SignMapping"
Cohesion: 0.04
Nodes (52): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+44 more)

### Community 58 - "CatalogProbe.csproj"
Cohesion: 0.40
Nodes (4): net10.0, HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 59 - "HitTestKind"
Cohesion: 0.25
Nodes (8): HitTestKind, Ison, Lyrics, Martyria, NeumeCluster, NeumeComponent, None, TextRun

### Community 60 - "NotationFontProfile"
Cohesion: 0.19
Nodes (5): CatalogIssue, NotationCatalog, NotationFontProfile, SignMapping, ValidationSummary

### Community 61 - "ImmutableArray"
Cohesion: 0.13
Nodes (6): BoundingBox, TranscriptionMartyriaProposal, TranscriptionOptions, TranscriptionRegion, TranscriptionContractValidator, TranscriptionJsonCodec

### Community 63 - "Diagnostic"
Cohesion: 0.14
Nodes (5): IProjectStore, NotationGlyphMetrics, IAudioOutput, CurrentSamplePosition, IsPlaying

### Community 65 - "ByzWrite.Spikes.FontProbe.Models"
Cohesion: 0.09
Nodes (11): ByzWrite.Infrastructure.Pdf, ByzWrite.Spikes.FontProbe, ByzWrite.Spikes.FontProbe.Models, ByzWrite.Spikes.FontProbe.Rendering, ByzWrite.Spikes.CatalogProbe.Models, ByzWrite.Spikes.PlatformProbe, ByzWrite.Spikes.FontProbe.Export, ByzWrite.Spikes.CatalogProbe (+3 more)

### Community 66 - "Result.Fail"
Cohesion: 0.13
Nodes (4): Result, CachedTextFontEntry, TextFontCacheKey, ResultTests

### Community 67 - "ByzWrite.Application.Services"
Cohesion: 0.09
Nodes (9): ByzWrite.Application.Services, ByzWrite.Core.Results, ByzWrite.Application.Logging, ByzWrite.Infrastructure.Recognition, ByzWrite.Infrastructure.Logging, ByzWrite.UnitTests.Logging, ByzWrite.UnitTests.Results, DefaultRecognitionBackendService (+1 more)

### Community 69 - "MusicSection"
Cohesion: 0.07
Nodes (29): IsonPolicy, AllowImplicitStart, Default, InitialIsonPitch, IsEnabled, MusicSection, DefaultFontProfileId, DefaultMusicStyleId (+21 more)

### Community 70 - "TextRun"
Cohesion: 0.11
Nodes (21): Obiectiv observabil, InlineVerticalAlignment, Baseline, Bottom, Middle, Top, SignComponent, AnchorRole (+13 more)

### Community 72 - "DocumentRevision"
Cohesion: 0.05
Nodes (27): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.4 — Tranzacții de editare (`DocumentReducer` + `EC01–EC09`), Context verificat, Criterii de acceptare, Scop (+19 more)

### Community 73 - "EditorSurfaceControlTests.cs"
Cohesion: 0.08
Nodes (15): ByzWrite.Spikes.InputProbe, ByzWrite.Desktop.Input, ByzWrite.Spikes.FontProbe.UI, ByzWrite.Desktop.Controls, ByzWrite.Desktop.Views, ByzWrite.Desktop, ByzWrite.Spikes.InputProbe.UI, ByzWrite.DesktopTests.Stubs (+7 more)

### Community 74 - "CompositionRoot.BuildServiceProvider"
Cohesion: 0.13
Nodes (4): MainWindow, CompositionStartupTests, DesktopSmokeTests, MainWindowShellTests

### Community 75 - "MainViewModel"
Cohesion: 0.07
Nodes (26): Obiectiv observabil, EditorMode, FreeText, Ison, Lyrics, Neume, EditorShellState, Empty (+18 more)

### Community 76 - "BackendRuntimeInfo"
Cohesion: 0.07
Nodes (21): ByzWrite.Infrastructure.Storage, ByzWrite.Infrastructure.Audio, BackendRuntimeInfo, BackendRuntimeRegistry, IAudioBackendService, IBackendRuntimeRegistry, IFileSystemService, IFontAssetDiscoveryService (+13 more)

### Community 77 - "CaretNavigator.Normalize"
Cohesion: 0.21
Nodes (3): CaretNavigator, ParagraphStopTable, LineHitTesterTests

### Community 78 - "DefaultFontResolver"
Cohesion: 0.15
Nodes (9): DefaultFontResolver, LoadDiagnostics, FontResolverOptions, AdditionalFontSearchDirectories, DefaultFallbackNotationProfileId, FallbackTextFontFamilies, FontsDirectory, ProfilesDirectory (+1 more)

### Community 79 - "CatalogIssue"
Cohesion: 0.07
Nodes (24): CatalogIssue, AffectedSignIds, Description, IssueId, Owner, ResolutionCriteria, Severity, Status (+16 more)

### Community 80 - "BookDocument"
Cohesion: 0.12
Nodes (16): BookDocument, Assets, Blocks, DocumentId, Metadata, MusicSections, PageSettings, SchemaVersion (+8 more)

### Community 81 - "SpecimenRenderer.RenderMinimalSpecimen"
Cohesion: 0.25
Nodes (3): SpecimenGlyphRun, SpecimenRenderer, SpecimenRenderResult

### Community 82 - "EditorShortcutMap"
Cohesion: 0.10
Nodes (19): EditorInputDispatchOutcome, DeferredAltGr, DeferredToIme, Handled, RejectedWithDiagnostic, Unhandled, EditorInputDispatchResult, EditorKeyChord (+11 more)

### Community 83 - "OperationId"
Cohesion: 0.21
Nodes (4): StructuredOperationLogger, StructuredOperationLoggerTests, InMemoryLogger, Entries

### Community 84 - "ClusterComposer.Compose"
Cohesion: 0.07
Nodes (37): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+29 more)

### Community 85 - "EditorSurfaceDrawOp"
Cohesion: 0.09
Nodes (8): DisplayListDrawOp, Bounds, EditorSurfaceDrawOp, Bounds, Line, PaddingPt, Painter, ZoomFactor

### Community 86 - "Task: S01.4 — CI Windows și macOS (build + teste headless)"
Cohesion: 0.33
Nodes (5): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.4 — CI Windows și macOS (build + teste headless)

### Community 87 - "ByzWrite.Application.Editing"
Cohesion: 0.10
Nodes (6): ByzWrite.UnitTests.Editing, ByzWrite.Desktop.Resources, ByzWrite.Application.Editing, ByzWrite.Desktop.ViewModels, ByzWrite.UnitTests.TestDoubles, ViewModelBase

### Community 88 - "CatalogTypes.cs"
Cohesion: 0.10
Nodes (20): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, DisplaySupportStatus, MappedUnverified, Planned, Unsupported (+12 more)

### Community 89 - "EditorTextInputMethodClient"
Cohesion: 0.14
Nodes (8): InputController, EditorTextInputMethodClient, CursorRectangle, Selection, SupportsPreedit, SupportsSurroundingText, SurroundingText, TextViewVisual

### Community 90 - "LineFragment"
Cohesion: 0.08
Nodes (25): Criterii de acceptare, Scop, Task: S03.4 — Rând mixt și spațiere + Golden Tests, HitTestTarget, SingleLineLayoutEngine, LineFragment, AdvanceWidthPt, BaseSignId (+17 more)

### Community 91 - "MusicSectionId"
Cohesion: 0.13
Nodes (5): DocumentId, Value, IdFactory, MusicSectionId, Value

### Community 93 - "CaretPosition.AtBlockStart"
Cohesion: 0.24
Nodes (4): DeleteBlockOperation, DeleteInlineOperation, DeleteTextOperation, MergeParagraphOperation

### Community 94 - "CatalogSignEntry"
Cohesion: 0.09
Nodes (20): CatalogSignEntry, AllowedAnchorRoles, Category, Compatibility, DefaultShortcut, EzReference, MinimalPlaybackHint, NameEl (+12 more)

### Community 95 - "ByzWrite.IntegrationTests.csproj"
Cohesion: 0.19
Nodes (10): Avalonia.Headless.XUnit, Microsoft.NET.Test.Sdk, xunit.runner.visualstudio, xunit.v3, Microsoft.NET.Sdk, Microsoft.NET.Sdk, Microsoft.NET.Sdk, Microsoft.NET.Sdk (+2 more)

### Community 97 - "byzwrite_core_documents"
Cohesion: 0.13
Nodes (12): ByzWrite.UnitTests.Fonts, ByzWrite.Infrastructure.Rendering, ByzWrite.Infrastructure.Fonts, ByzWrite.Layout.Text, ByzWrite.IntegrationTests.Layout, ByzWrite.IntegrationTests.Fonts, ByzWrite.Layout.Lines, ByzWrite.Core.Fonts (+4 more)

### Community 98 - "EditorSurfaceControl"
Cohesion: 0.18
Nodes (9): EditorSurfaceControl, CaretRectDip, LastDispatchResult, LayoutResult, PaddingPt, Painter, ZoomFactor, ILinePreviewPainter (+1 more)

### Community 100 - "SignCategory"
Cohesion: 0.10
Nodes (17): CompatibilityRules, CanBeClusterBase, CanBeComponent, MaxPerCluster, MutuallyExclusiveWith, RequiredBaseCategories, SignCategory, Accidental (+9 more)

### Community 101 - "AnchorRole"
Cohesion: 0.11
Nodes (18): TranscriptionComponentProposal, AnchorRole, Above, Below, BottomRight, Center, Ison, Left (+10 more)

### Community 102 - "ChangeSet"
Cohesion: 0.09
Nodes (19): ChangeFlags, Assets, Layout, None, Semantic, Styles, ChangeSet, AffectedAssetIds (+11 more)

### Community 103 - "ShapedTextResult"
Cohesion: 0.33
Nodes (5): ShapedTextResult, BoundingBoxPt, Glyphs, GraphemeToFirstGlyphIndex, TotalAdvancePt

### Community 104 - "App"
Cohesion: 0.15
Nodes (4): App, Services, Program, TestAppBuilder

### Community 105 - "TranscriptionClusterProposal"
Cohesion: 0.11
Nodes (12): TranscriptionClusterProposal, BaseSignId, Bounds, Components, Confidence, IsonChange, Lyrics, OrderIndex (+4 more)

### Community 106 - "EditorInputController"
Cohesion: 0.30
Nodes (6): EditorInputController, Session, Shortcuts, EditorKeyEvent, EditorTextInputEvent, EditorInputControllerTests

### Community 107 - "NotationFontProfile"
Cohesion: 0.09
Nodes (18): Comenzi de verificare, Constrângeri tehnice critice (din `ez-glyph-dump.json`), Context verificat, Criterii de acceptare, Obiectiv observabil, Pași, Raport final, Scop (+10 more)

### Community 108 - "Result"
Cohesion: 0.16
Nodes (5): Result, Error, IsFailure, IsSuccess, Value

### Community 109 - "TranscriptionProposal"
Cohesion: 0.14
Nodes (11): TranscriptionProposal, Confidence, ContractVersion, Diagnostics, HasLeadingContext, Lines, ModelId, NotationCatalogVersion (+3 more)

### Community 110 - "SignMapping"
Cohesion: 0.12
Nodes (16): NotationColorRole, Accent, PrimaryInk, RubricRed, SignMapping, AdvancePolicy, Anchors, AttachPoint (+8 more)

### Community 111 - "TextStyle"
Cohesion: 0.17
Nodes (10): TextStyle, ColorHex, FontFamily, FontSizePt, Id, IsBold, IsItalic, IsUnderline (+2 more)

### Community 112 - "ImmutableArrayEquality.Normalize"
Cohesion: 0.15
Nodes (9): ClipboardFragment, Blocks, FormatVersion, PlainTextFallback, ReferencedAssets, ReferencedMusicStyles, ReferencedParagraphStyles, ReferencedTextStyles (+1 more)

### Community 113 - "ILoadedFontProvider"
Cohesion: 0.15
Nodes (8): Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.2 — Text shaping (HarfBuzz), ILoadedFontProvider, ShapingCacheStatistics, TextShaperOptions, MaxCacheEntries

### Community 114 - "LinePreviewControl"
Cohesion: 0.15
Nodes (12): LinePreviewControl, LastHitResult, LayoutResult, LinePreviewDrawOp, Bounds, Line, PaddingPt, Painter (+4 more)

### Community 115 - "MartyriaNode"
Cohesion: 0.14
Nodes (14): MartyriaNode, ModeSignId, MusicalRole, MusicFontProfileId, MusicSectionId, MusicStyleId, NoteSignId, TargetPitch (+6 more)

### Community 116 - "DisplayGlyphRun"
Cohesion: 0.18
Nodes (10): Context verificat, DisplayGlyph, DisplayGlyphRun, BlockId, BoundsPt, ColorHex, Font, Glyphs (+2 more)

### Community 117 - "PerformanceTimeline.cs"
Cohesion: 0.20
Nodes (7): PerformanceEvent, PerformanceVoice, Ison, Melody, RationalBeat, Denominator, Numerator

### Community 118 - "Program.Main"
Cohesion: 0.27
Nodes (3): CatalogLoader, FontProfileLoader, Program

### Community 119 - "MinimalPlaybackHint"
Cohesion: 0.20
Nodes (7): MinimalPlaybackHint, BeatsDelta, DurationDivisor, IsonPitch, Notes, StepDelta, StepSequence

### Community 120 - "ByzWrite.Infrastructure.csproj"
Cohesion: 0.17
Nodes (11): HarfBuzzSharp, Microsoft.Extensions.DependencyInjection.Abstractions, Microsoft.Extensions.Logging.Abstractions, PDFtoImage, SkiaSharp, SoundFlow, net10.0, HarfBuzzSharp (8.3.1.3) (+3 more)

### Community 121 - "DocumentStyles"
Cohesion: 0.15
Nodes (11): DocumentStyles, BuiltinLyricsTextStyleId, BuiltinMusicStyleId, BuiltinParagraphStyleId, BuiltinTextStyleId, DefaultMusicStyleId, DefaultParagraphStyleId, DefaultTextStyleId (+3 more)

### Community 122 - "Status implementare — ByzWrite"
Cohesion: 0.10
Nodes (15): Context verificat, Obiectiv observabil, Scop, Task: S02.6 — Clipboard intern, Obiectiv observabil, Status implementare — ByzWrite, IInternalClipboard, CurrentPayload (+7 more)

### Community 123 - "EzReference"
Cohesion: 0.22
Nodes (6): EzReference, Character, CharCode, ContextualChars, SubFontId, VerifiedInProbe

### Community 124 - "PageLayout"
Cohesion: 0.40
Nodes (4): PageLayout, Lines, PageIndex, SizePt

### Community 125 - "ClusterComposerTests"
Cohesion: 0.12
Nodes (14): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.3 — Compoziție de cluster + Golden Tests geometrice, INotationGlyphMetricsProvider, ClusterGoldenTests, ClusterComposerTests (+6 more)

### Community 126 - "NotationFontProfileTypes.cs"
Cohesion: 0.09
Nodes (22): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, ContextualVariantRule, AdvancePolicy, Description, Glyph (+14 more)

### Community 127 - "ClusterGoldenTests.Cluster_composition_matches_geometric_golden_and_anti_collision_invariants"
Cohesion: 0.28
Nodes (3): HarfBuzzNotationGlyphMetricsProvider, GeometricGoldenHelper, HeadlessPngRenderTests

### Community 128 - "CaretPosition"
Cohesion: 0.13
Nodes (13): CaretPosition, Affinity, BlockId, Boundary, GraphemeOffset, InlineId, InlineBoundary, After (+5 more)

### Community 129 - "RectPt"
Cohesion: 0.14
Nodes (10): PointPt, Zero, RectPt, Bottom, Left, Right, Top, SizePt (+2 more)

### Community 130 - "ResolvedFontRef"
Cohesion: 0.29
Nodes (5): Context verificat, Context verificat, ITextShaper, ResolvedFontRef, ShapedGlyph

### Community 131 - "ProbeDisplayList"
Cohesion: 0.20
Nodes (8): MeasuredInlineItem, PositionedGlyphRun, ProbeSummary, ComponentSpec, ComposedCluster, ProbeClusterSpec, ProbeSceneBuilder, ShapedTextResult

### Community 132 - "SubFontDescriptor"
Cohesion: 0.08
Nodes (23): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, AscenderUnits, BaselineShiftEm, CmapMode (+15 more)

### Community 133 - "ResolvedNotationProfile"
Cohesion: 0.07
Nodes (27): Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.1 — Resolver de fonturi, HashVerificationStatus, FileMissing, Mismatch, NotDeclared (+19 more)

### Community 135 - "SubFontRole"
Cohesion: 0.15
Nodes (12): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, SubFontRole, Fthora, Ison (+4 more)

### Community 136 - "TranscriptionImporter.PrepareImport"
Cohesion: 0.26
Nodes (5): ITranscriptionImporter, TranscriptionImportResult, TranscriptionImportTransactionResult, TranscriptionImporter, TranscriptionUnknown

### Community 137 - "LineLayout"
Cohesion: 0.18
Nodes (9): Context verificat, Criterii de acceptare, Scop, Task: S04.1 — Controller de input și caret, LineLayout, BaselineYPt, BoundsPt, GlyphRuns (+1 more)

### Community 138 - "NotationFontProfile"
Cohesion: 0.13
Nodes (10): NotationFontProfile, CompositionStrategy, DisplayName, Licensing, Metrics, ProfileId, ProfileVersion, SchemaVersion (+2 more)

### Community 139 - "Task: S02.1 — Tipurile de document (strict imutabile)"
Cohesion: 0.17
Nodes (10): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.1 — Tipurile de document (strict imutabile), Context verificat, Criterii de acceptare, Scop (+2 more)

### Community 141 - "HarfBuzzTextShaper"
Cohesion: 0.18
Nodes (4): HarfBuzzTextShaper, CacheEntry, ShapingCacheKey, HarfBuzzTextShaperTests

### Community 143 - "BlockId"
Cohesion: 0.11
Nodes (23): BlockId, Value, InlineId, Value, ComponentUpdateKind, Add, Remove, Replace (+15 more)

### Community 145 - "ByzWrite.Desktop.csproj"
Cohesion: 0.18
Nodes (10): Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, AvaloniaUI.DiagnosticsSupport, CommunityToolkit.Mvvm, Microsoft.Extensions.DependencyInjection, Microsoft.Extensions.Logging, Microsoft.Extensions.Logging.Console (+2 more)

### Community 146 - "PlaybackSupportStatus"
Cohesion: 0.18
Nodes (10): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, PlaybackSupportStatus, MinimalProfile, NotApplicable, PendingSpec (+2 more)

### Community 147 - "SignCategory"
Cohesion: 0.18
Nodes (11): SignCategory, Accidental, Fthora, IntervalBase, IntervalCompound, IsonIndicator, Martyria, MeasureAndBreath (+3 more)

### Community 148 - "MusicStyle"
Cohesion: 0.18
Nodes (9): MusicStyle, ClusterGapEm, FontProfileId, FontSizePt, Id, LyricsTextStyleId, Name, PrimaryColorHex (+1 more)

### Community 149 - "ParagraphStyle"
Cohesion: 0.18
Nodes (10): ParagraphStyle, Alignment, DefaultMusicStyleId, DefaultTextStyleId, FirstLineIndentPt, Id, LineHeightMultiplier, Name (+2 more)

### Community 150 - "MeasuredClusterResult"
Cohesion: 0.20
Nodes (9): MeasuredClusterResult, AdvanceWidthPt, CombinedBoundsPt, Glyphs, IsonAnchorPt, LeftOverhangPt, LyricsAnchorPt, NeumeBoundsPt (+1 more)

### Community 151 - "NotationFontPickerEntry"
Cohesion: 0.10
Nodes (18): FontIdentity, IFontResolver, LoadDiagnostics, NotationFontPickerEntry, CompositionStrategy, Diagnostics, DisplayName, IsComplete (+10 more)

### Community 152 - "SingleLineLayoutResult"
Cohesion: 0.28
Nodes (5): SingleLineLayoutResult, Diagnostics, Fragments, HitTestIndex, Line

### Community 153 - "MusicContextNode"
Cohesion: 0.08
Nodes (21): MusicContextChangeKind, ExplicitContext, PitchReset, ScaleChange, SectionStart, TempoChange, MusicContextNode, ChangeKind (+13 more)

### Community 155 - "ReducerContext"
Cohesion: 0.20
Nodes (8): ReducerContext, AddedSectionIds, Document, Flags, ForceFullReflow, SectionsPotentiallyEmptied, SelectionAfter, SplitRightInlineIds

### Community 156 - "SingleLineLayoutEngineTests.CreateEngine"
Cohesion: 0.10
Nodes (12): GlyphRef, CharCode, CharHex, GlyphId, Sequence, SubFontId, ProfileMetrics, DefaultClusterGapEm (+4 more)

### Community 157 - "DocumentMetadata"
Cohesion: 0.22
Nodes (8): DocumentMetadata, Author, Composer, Empty, Notes, PrimaryLanguage, Subtitle, Title

### Community 158 - "LicensingMetadata"
Cohesion: 0.22
Nodes (8): LicensingMetadata, AllowDocumentEmbedding, AllowPdfEmbedding, AllowRedistribution, AttributionNotice, LicenseName, LicenseUrl, Notes

### Community 159 - "HitTestIndex"
Cohesion: 0.25
Nodes (6): Context verificat, Criterii de acceptare, Scop, Task: S03.5 — Preview, hit-test și randare headless PNG, HitTestIndex, Targets

### Community 161 - "ShortcutHint"
Cohesion: 0.25
Nodes (5): ShortcutHint, Mode, Modifiers, PhysicalKey, Provisional

### Community 162 - "GraphemeHelper"
Cohesion: 0.20
Nodes (4): GraphemeHelper, InlineNode, Id, GraphemeHelperTests

### Community 163 - "VisualOverrides"
Cohesion: 0.18
Nodes (8): VisualOverrides, BaseOffsetEm, ComponentOverrides, ExtraSpaceAfterEm, ExtraSpaceBeforeEm, IsonOffsetEm, LyricsOffsetEm, None

### Community 164 - "Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0)"
Cohesion: 0.29
Nodes (6): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0)

### Community 165 - "InputProbe.csproj"
Cohesion: 0.29
Nodes (6): Avalonia.Fonts.Inter, net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4), Avalonia.Themes.Fluent (12.1.4), Microsoft.NET.Sdk

### Community 166 - "IssueSeverity"
Cohesion: 0.29
Nodes (7): IssueSeverity, BlockerForM0, Info, RequiredBeforeM5, RequiredBeforeS03, RequiredBeforeS09, RequiredBeforeS11

### Community 168 - "SkiaDisplayListRenderer.DrawLine"
Cohesion: 0.31
Nodes (4): Obiectiv observabil, SkiaLinePreviewPainter, LineRenderOptions, SkiaDisplayListRenderer

### Community 169 - "LoadedFontHandle"
Cohesion: 0.11
Nodes (11): FontBinaryInspector, LoadedFontHandle, CacheKey, CmapMode, HbFace, HbFont, Identity, ScaleFactor (+3 more)

### Community 170 - "ImmutableArrayEquality.Normalize"
Cohesion: 0.15
Nodes (3): ImmutableArrayEquality, ImportAssetsOperation, Assets

### Community 171 - "SemanticRole"
Cohesion: 0.29
Nodes (7): SemanticRole, AttachedComponent, BaseNeume, IsonIndicator, MartyriaBase, MartyriaComponent, StandaloneMark

### Community 173 - "ByzWrite.UnitTests.csproj"
Cohesion: 0.33
Nodes (5): NetArchTest.Rules, Microsoft.NET.Test.Sdk, xunit.runner.visualstudio, xunit.v3, Microsoft.NET.Sdk

### Community 175 - "DisplaySupportStatus"
Cohesion: 0.40
Nodes (5): DisplaySupportStatus, MappedUnverified, Planned, Unsupported, Validated

### Community 176 - "ContextualCondition"
Cohesion: 0.15
Nodes (10): ContextualCondition, AnchorRole, BaseSignIds, BaseWidthClass, PresentComponentSignIds, PreviousSignIds, WidthClass, Medium (+2 more)

### Community 178 - "Task: S01.3 — Composition root și servicii"
Cohesion: 0.33
Nodes (5): Context verificat, Criterii de acceptare, Scop, Task: S01.3 — Composition root și servicii, CompositionRoot

### Community 179 - "EditingSupportStatus"
Cohesion: 0.40
Nodes (5): EditingSupportStatus, PendingSpec, Planned, Supported, Unsupported

### Community 181 - "ParagraphAlignment"
Cohesion: 0.40
Nodes (5): ParagraphAlignment, Center, Justify, Left, Right

### Community 183 - "IssueOwner"
Cohesion: 0.50
Nodes (4): IssueOwner, Author, Engineering, Joint

### Community 184 - "IssueStatus"
Cohesion: 0.50
Nodes (4): IssueStatus, Deferred, Open, Resolved

### Community 185 - "LyricsNavigationOutcome"
Cohesion: 0.50
Nodes (4): LyricsNavigationOutcome, Moved, NoClusterInSection, ReachedEndOfSection

## Knowledge Gaps
- **1049 isolated node(s):** `Session`, `Shortcuts`, `None`, `F9`, `F10` (+1044 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1555 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **41 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Status implementare — ByzWrite` connect `Status implementare — ByzWrite` to `CaretPosition`, `TranscriptionImporter.PrepareImport`, `Task: S02.1 — Tipurile de document (strict imutabile)`, `ArchitectureTests`, `OperationId`, `NotationFontPickerEntry`, `ProbeDisplayList`, `SingleLineLayoutResult`, `Regex`, `LinePreviewControl`, `NotationCatalog`, `HitTestIndex`, `AvaloniaInputMapper`, `Fact`, `SkiaDisplayListRenderer.DrawLine`, `UiStrings`, `LoadedFontHandle`, `PerformanceTimeline`, `ShapedTextMetrics.GetCaretXPt`, `EditorSession`, `DocumentSelection`, `Task: S01.3 — Composition root și servicii`, `ClusterComposer.Compose`, `UndoRedoHistory`, `Diagnostic.Error`, `DocumentRevision`, `CaretNavigator.Normalize`, `DefaultFontResolver`, `BookDocument`, `EditorShortcutMap`, `EditorTextInputMethodClient`, `LineFragment`, `Builder`, `EditorSurfaceControl`, `ChangeSet`, `EditorInputController`, `ImmutableArrayEquality.Normalize`, `ILoadedFontProvider`, `LinePreviewControl`, `ClusterGoldenTests.Cluster_composition_matches_geometric_golden_and_anti_collision_invariants`?**
  _High betweenness centrality (0.120) - this node is a cross-community bridge._
- **What connects `Session`, `Shortcuts`, `None` to the rest of the system?**
  _1049 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Stage 11 — Recunoaștere AI: evaluare și alegerea abordării` be split into smaller, more focused modules?**
  _Cohesion score 0.09090909090909091 - nodes in this community are weakly interconnected._
- **Why does `InputProbeController` connect `InputProbeController` to `MainWindow`, `InputProbeController.HandleKeyDown`, `InputModels.cs`, `InputProbeController.HandleKeyDown`, `EditorSurfaceControlTests.cs`, `ArchitectureTests`, `SpecimenRenderer.RenderMinimalSpecimen`, `EditorMode`, `EditorInputSurface`?**
  _High betweenness centrality (0.045) - this node is a cross-community bridge._
- **Should `Stage 05 — Salvare, recuperare și proiecte portabile` be split into smaller, more focused modules?**
  _Cohesion score 0.1 - nodes in this community are weakly interconnected._
- **Why does `MainViewModel` connect `MainViewModel` to `LoadedFont`, `CompositionRoot.BuildServiceProvider`, `BackendRuntimeInfo`, `OperationId`, `ByzWrite.Application.Editing`, `ImmutableArray`?**
  _High betweenness centrality (0.045) - this node is a cross-community bridge._
- **Should `steps` be split into smaller, more focused modules?**
  _Cohesion score 0.06451612903225806 - nodes in this community are weakly interconnected._