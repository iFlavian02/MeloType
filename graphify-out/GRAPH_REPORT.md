# Graph Report - ByzWrite  (2026-12-03)

## Corpus Check
- 270 files · ~153,290 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 22 file(s) not represented in the graph (top: .axaml 6, .TTF 4, .props 4)

## Summary
- 3407 nodes · 8816 edges · 159 communities (144 shown, 15 thin omitted)
- Extraction: 86% EXTRACTED · 14% INFERRED · 0% AMBIGUOUS · INFERRED: 1274 edges (avg confidence: 0.86)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `2193c005`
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
- Fact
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
- ImmutableArray
- EditorMode
- ClusterComposer.Compose
- InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure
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
- ResultTests
- ByzWrite.Application.Services
- MusicSection
- NeumeCluster
- ByzWrite — `CatalogProbe` (`S00.6`)
- DocumentRevision
- InputModels.cs
- CompositionRoot.BuildServiceProvider
- MainViewModel
- BackendRuntimeInfo
- EditorShellController
- DefaultFontResolver
- CatalogIssue
- BookDocument
- SpecimenRenderer.RenderMinimalSpecimen
- IssueSeverity
- OperationId
- ClusterComposer.Compose
- ByzWrite.Application.Logging
- Task: S01.4 — CI Windows și macOS (build + teste headless)
- xunit
- CatalogTypes.cs
- ProbeTextInputMethodClient
- LineFragment
- MusicSectionId
- ImmutableArrayEquality.Normalize
- App
- CatalogSignEntry
- ByzWrite.Desktop.csproj
- Builder
- byzwrite_core_documents
- Task: S01.2 — Fereastra aplicației
- PlacementMode
- SignCategory
- AnchorRole
- ChangeSet
- ShapedTextResult
- Task: S03.3 — Compoziție de cluster + Golden Tests geometrice
- TranscriptionClusterProposal
- Task: S02.6 — Clipboard intern
- CompositionStrategy
- Result
- TranscriptionProposal
- SignMapping
- StyleId
- ImmutableArrayEquality.Normalize
- DocumentSnapshot
- DisplayGlyphRun
- PerformanceTimeline.cs
- NotationCatalog
- MinimalPlaybackHint
- Status implementare — ByzWrite
- EzReference
- PageLayout
- ClusterComposerTests
- ContextualVariantRule
- ClusterGoldenTests.Cluster_composition_matches_geometric_golden_and_anti_collision_invariants
- TextAffinity
- RectPt
- ITextShaper.Shape
- ProbeDisplayList
- SubFontDescriptor
- ResolvedNotationProfile
- SubFontRole
- CompositionStrategy
- NotationFontProfile
- Task: S02.1 — Tipurile de document (strict imutabile)
- Diagnostic
- HarfBuzzTextShaper
- NotationFontProfileLoader.LoadFromJson
- BlockId
- ArchitectureTests
- SubFontRole
- NotationFontPickerEntry
- IsonChange
- InfrastructureServiceCollectionExtensions.cs
- ReducerContext
- GlyphRef
- DecorationBlock
- LicensingMetadata
- ShortcutHint
- GraphemeHelper
- VisualOverrides
- ProfileMetrics
- SkiaDisplayListRenderer.DrawLine
- SKTypeface
- NotationColorRole
- ContextualCondition
- IPdfExporter.cs
- Obiectiv observabil

## God Nodes (most connected - your core abstractions)
1. `InputProbeController` - 70 edges
2. `NeumeCluster` - 59 edges
3. `BookDocument` - 59 edges
4. `BlockId` - 58 edges
5. `UiStrings` - 55 edges
6. `Status implementare — ByzWrite` - 54 edges
7. `InlineId` - 52 edges
8. `ByzWrite.Core.Documents` - 51 edges
9. `FlowParagraph` - 50 edges
10. `DefaultFontResolver` - 47 edges

## Surprising Connections (you probably didn't know these)
- `7. Evaluarea Porții Stage 00 (`M0`)` --references--> `ProbeDisplayList`  [INFERRED]
  docs/notation-catalog.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.6.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Criterii de acceptare` --references--> `ILoadedFontProvider`  [INFERRED]
  docs/tasks/S03.2.md → src/ByzWrite.Infrastructure/Fonts/ILoadedFontProvider.cs
- `Criterii de acceptare` --references--> `UiStrings`  [INFERRED]
  docs/tasks/S01.2.md → src/ByzWrite.Desktop/Resources/UiStrings.cs
- `Status implementare — ByzWrite` --references--> `CompositionRoot`  [INFERRED]
  PLAN/status.md → src/ByzWrite.Desktop/Composition/CompositionRoot.cs

## Import Cycles
- None detected.

## Communities (159 total, 15 thin omitted)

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
Nodes (16): GraphemeHelper, InputProbeController, ActiveNodeIndex, ActiveParagraphIndex, DocumentRevision, EventLog, IsComposing, Mode (+8 more)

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
Cohesion: 0.06
Nodes (16): ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe, Chosen Composition Strategy: `GeometricAnchors`, Commands, Observations for `S00.4` (Platform Dependencies), Platform Verification Status, DisplayListControl, DisplayList, DisplayListDrawOp (+8 more)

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
Nodes (5): IOperationLogger, OperationId, StubOperationLogger, NullOperationLogger, Instance

### Community 19 - "ByzWrite.Core.Documents"
Cohesion: 0.08
Nodes (21): ByzWrite.UnitTests.Editing, ByzWrite.Core.Catalog, ByzWrite.Core.Validation, ByzWrite.Playback.Contracts, ByzWrite.Core.Documents, ByzWrite.Application.Contracts, ByzWrite.UnitTests.Contracts, ByzWrite.UnitTests.Fixtures (+13 more)

### Community 20 - "LoadedFont"
Cohesion: 0.12
Nodes (12): FontRegistry, TextFont, LoadedFont, CmapMode, FamilyName, FilePath, FontId, HbFace (+4 more)

### Community 21 - "EditorMode"
Cohesion: 0.11
Nodes (15): 1. Moduri de editare și comutare (`R02`, `R03`, `S00.5`), Reguli de paritate Toolbar ↔ Tastatură și `EC13`, Schema de scurtături remapabile (`ShortcutMap`), EditorMode, FreeText, Ison, Lyrics, Neume (+7 more)

### Community 22 - "DualToneAudioProbe.cs"
Cohesion: 0.12
Nodes (6): ByzWrite.Spikes.PlatformProbe, DualToneAudioProbe, DualToneAudioReport, PdfRasterProbe, PdfRasterReport, Program

### Community 23 - "ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio"
Cohesion: 0.20
Nodes (9): 1. Context, 2. Decision Summary, 3. Mandatory Invariant: Unified Shaping (Editor = PDF), 4. Exact APIs Consumed, 5. Native Assets & Supported Platforms Matrix, 6. Licensing Audit, 7. Rejected Alternatives, 8. Verification Evidence (+1 more)

### Community 24 - "ProbeDisplayList"
Cohesion: 0.07
Nodes (21): Comenzi de verificare, Constrângeri tehnice critice (din `ez-glyph-dump.json`), Context verificat, Criterii de acceptare, Obiectiv observabil, Pași, Raport final, Scop (+13 more)

### Community 25 - "ArchitectureTests.cs"
Cohesion: 0.12
Nodes (10): ByzWrite.Infrastructure, ByzWrite.IntegrationTests, ByzWrite.Playback, ByzWrite.Layout, ByzWrite.Application, ApplicationAssemblyMarker, InfrastructureAssemblyMarker, LayoutAssemblyMarker (+2 more)

### Community 26 - "Regex"
Cohesion: 0.15
Nodes (3): CatalogValidator, ProfileValidator, LogSanitizer

### Community 27 - "EditorInputSurface"
Cohesion: 0.13
Nodes (7): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.5 — Input și taste, EditorInputSurface

### Community 28 - "LinePreviewControl"
Cohesion: 0.10
Nodes (15): Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.5 — Preview, hit-test și randare headless PNG, LinePreviewControl, LastHitResult, LayoutResult, PaddingPt (+7 more)

### Community 29 - "NotationCatalog"
Cohesion: 0.12
Nodes (12): NotationCatalog, CatalogId, CatalogVersion, Description, DisplayName, OpenIssues, SchemaVersion, Signs (+4 more)

### Community 30 - "MixedDocumentFixture.Create"
Cohesion: 0.05
Nodes (46): PageBreakBlock, ComponentId, Value, InlineImage, Alignment, AltText, AssetId, HeightPt (+38 more)

### Community 31 - "BookDocumentJsonCodec.ParseInlines"
Cohesion: 0.26
Nodes (4): BookDocumentJsonCodec, FontProfileId, DefaultEzPsaltica, Value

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
Cohesion: 0.25
Nodes (5): IProbeNode, Id, ProbeNeumeNode, ProbeParagraph, ProbeTextNode

### Community 37 - "Fact"
Cohesion: 0.22
Nodes (7): FlowParagraph, HeadingLevel, Inlines, KeepWithNext, ParagraphStyleId, DocumentModelTests, DocumentValidatorTests

### Community 38 - "Fact"
Cohesion: 0.24
Nodes (12): InlineId, Value, TextRun, Text, TextStyleId, DeleteBackwardOperation, EditTransaction, Description (+4 more)

### Community 39 - "InputProbeController.HandleKeyDown"
Cohesion: 0.41
Nodes (3): HeadlessProbeRunner, InputProbeReport, ScenarioResult

### Community 40 - "PerformanceTimeline"
Cohesion: 0.13
Nodes (16): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.3 — Contracte C#/JSON, LayoutSnapshot, Diagnostics, FontProfileVersions (+8 more)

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

### Community 46 - "EditorSession"
Cohesion: 0.12
Nodes (14): Obiectiv observabil, EditorSession, ActiveMode, CanRedo, CanUndo, CurrentSnapshot, History, IsEndOfSectionIndicatorVisible (+6 more)

### Community 47 - "DocumentSelection"
Cohesion: 0.28
Nodes (6): DocumentSelection, Active, Anchor, IsCollapsed, EditorSessionTests, InternalClipboardTests

### Community 48 - "TranscriptionRequest"
Cohesion: 0.15
Nodes (10): TranscriptionRequest, ContractVersion, Hints, ImageBase64, ImageMediaType, Languages, NotationCatalogVersion, Region (+2 more)

### Community 49 - "ComposedCluster"
Cohesion: 0.09
Nodes (20): ComposedCluster, AdvanceWidthPt, BaseAdvancePt, BaseBoundsPt, ClusterId, CombinedBoundsPt, Diagnostics, IsonAnchorPt (+12 more)

### Community 50 - "ImmutableArray"
Cohesion: 0.04
Nodes (62): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, CatalogIssue, CatalogSignEntry, CatalogTier, ExtendedPlanned (+54 more)

### Community 51 - "EditorMode"
Cohesion: 0.24
Nodes (6): EditorMode, FreeText, Ison, Lyrics, Neume, MainViewModelTests

### Community 52 - "ClusterComposer.Compose"
Cohesion: 0.10
Nodes (5): Obiectiv observabil, ClusterComposer, ComposedClusterPart, ComposedLyrics, INotationGlyphMetricsProvider

### Community 53 - "InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure"
Cohesion: 0.09
Nodes (5): SingleLineLayoutEngineTests, FakeFontResolver, LoadDiagnostics, FakeGlyphMetrics, FakeTextShaper

### Community 54 - "ClusterPartKind"
Cohesion: 0.50
Nodes (4): ClusterPartKind, Base, Component, Ison

### Community 55 - "UndoRedoHistory"
Cohesion: 0.09
Nodes (20): UndoEntry, UndoHistoryOptions, MaxCoalescedCharacters, MaxEntries, MaxEstimatedMemoryBytes, TypingCoalesceWindow, UndoRedoHistory, CanRedo (+12 more)

### Community 56 - "Diagnostic.Error"
Cohesion: 0.20
Nodes (9): NotationFontProfileLoader, CoordinatePoint, CoordinateUnit, Em, Pt, WidthClass, Medium, Narrow (+1 more)

### Community 57 - "SignMapping"
Cohesion: 0.06
Nodes (36): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+28 more)

### Community 58 - "CatalogProbe.csproj"
Cohesion: 0.40
Nodes (4): net10.0, HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 59 - "HitTestKind"
Cohesion: 0.25
Nodes (8): HitTestKind, Ison, Lyrics, Martyria, NeumeCluster, NeumeComponent, None, TextRun

### Community 60 - "NotationFontProfile"
Cohesion: 0.09
Nodes (19): CmapMode, LegacyAscii, SymbolPua, Unicode, CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos (+11 more)

### Community 61 - "ImmutableArray"
Cohesion: 0.09
Nodes (6): DocumentContractValidator, TranscriptionOptions, TranscriptionRegion, TranscriptionContractValidator, TranscriptionJsonCodec, ContractValidationTests

### Community 62 - "CaretPosition"
Cohesion: 0.14
Nodes (11): CaretPosition, Affinity, BlockId, Boundary, GraphemeOffset, InlineId, DocumentReducer, DeleteBlockOperation (+3 more)

### Community 63 - "Diagnostic"
Cohesion: 0.09
Nodes (10): IProjectStore, TranscriptionImportTransactionResult, ILoadedFontProvider, IFontResolver, LoadDiagnostics, NotationGlyphMetrics, ShapedGlyph, IAudioOutput (+2 more)

### Community 65 - "ByzWrite.Spikes.FontProbe.Models"
Cohesion: 0.09
Nodes (11): ByzWrite.Spikes.FontProbe.Models, ByzWrite.Spikes.FontProbe.Rendering, ByzWrite.Spikes.CatalogProbe.Models, ByzWrite.Spikes.FontProbe.Export, ByzWrite.Spikes.CatalogProbe, ByzWrite.Spikes.FontProbe.Services, ByzWrite.Spikes.CatalogProbe.Services, CatalogLoader (+3 more)

### Community 67 - "ByzWrite.Application.Services"
Cohesion: 0.10
Nodes (16): ByzWrite.Application.Services, ByzWrite.Core.Results, ByzWrite.Infrastructure.Recognition, ByzWrite.Infrastructure.Storage, ByzWrite.Infrastructure.Audio, BackendRuntimeRegistry, IAudioBackendService, IFileSystemService (+8 more)

### Community 69 - "MusicSection"
Cohesion: 0.06
Nodes (35): TranscriptionMartyriaProposal, MartyriaRole, Cadence, ScaleReset, SectionOpening, Verification, IsonPolicy, AllowImplicitStart (+27 more)

### Community 70 - "NeumeCluster"
Cohesion: 0.11
Nodes (21): Criterii de acceptare, Obiectiv observabil, NeumeCluster, BaseSignId, Components, IsonChange, Lyrics, MusicFontProfileId (+13 more)

### Community 72 - "DocumentRevision"
Cohesion: 0.08
Nodes (15): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.4 — Tranzacții de editare (`DocumentReducer` + `EC01–EC09`), Context verificat, Criterii de acceptare, Scop (+7 more)

### Community 73 - "InputModels.cs"
Cohesion: 0.11
Nodes (7): ByzWrite.Spikes.FontProbe, ByzWrite.Spikes.InputProbe, ByzWrite.Spikes.FontProbe.UI, ByzWrite.Spikes.InputProbe.UI, ByzWrite.Spikes.InputProbe.Services, ByzWrite.Spikes.InputProbe.Models, Program

### Community 74 - "CompositionRoot.BuildServiceProvider"
Cohesion: 0.06
Nodes (9): MainWindow, App, Services, Program, MainWindow, CompositionStartupTests, DesktopSmokeTests, MainWindowShellTests (+1 more)

### Community 75 - "MainViewModel"
Cohesion: 0.10
Nodes (16): MainViewModel, ActiveMode, ActiveModeDescription, ActiveModeLabel, ActiveModeStatusText, DocumentRevision, DocumentStatusText, HasOpenDocument (+8 more)

### Community 76 - "BackendRuntimeInfo"
Cohesion: 0.14
Nodes (8): ByzWrite.Infrastructure.Pdf, BackendRuntimeInfo, IFontAssetDiscoveryService, IPdfRuntimeService, HarfBuzzFontAssetDiscoveryService, SkiaPdfRuntimeService, StubFontAssetDiscoveryService, StubPdfRuntimeService

### Community 77 - "EditorShellController"
Cohesion: 0.16
Nodes (7): EditorShellController, CurrentState, EditorShellState, Empty, IEditorShellController, CurrentState, EditorShellControllerTests

### Community 78 - "DefaultFontResolver"
Cohesion: 0.07
Nodes (21): DefaultFontResolver, CachedTextFontEntry, LoadDiagnostics, TextFontCacheKey, FontResolverOptions, AdditionalFontSearchDirectories, DefaultFallbackNotationProfileId, FallbackTextFontFamilies (+13 more)

### Community 79 - "CatalogIssue"
Cohesion: 0.10
Nodes (17): CatalogIssue, AffectedSignIds, Description, IssueId, Owner, ResolutionCriteria, Severity, Status (+9 more)

### Community 80 - "BookDocument"
Cohesion: 0.14
Nodes (12): BookDocument, Assets, Blocks, DocumentId, Metadata, MusicSections, PageSettings, SchemaVersion (+4 more)

### Community 81 - "SpecimenRenderer.RenderMinimalSpecimen"
Cohesion: 0.25
Nodes (3): SpecimenGlyphRun, SpecimenRenderer, SpecimenRenderResult

### Community 82 - "IssueSeverity"
Cohesion: 0.29
Nodes (7): IssueSeverity, BlockerForM0, Info, RequiredBeforeM5, RequiredBeforeS03, RequiredBeforeS09, RequiredBeforeS11

### Community 83 - "OperationId"
Cohesion: 0.20
Nodes (4): StructuredOperationLogger, StructuredOperationLoggerTests, InMemoryLogger, Entries

### Community 84 - "ClusterComposer.Compose"
Cohesion: 0.06
Nodes (37): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+29 more)

### Community 85 - "ByzWrite.Application.Logging"
Cohesion: 0.24
Nodes (4): ByzWrite.Application.Logging, ByzWrite.Infrastructure.Logging, ByzWrite.UnitTests.Logging, LogSanitizerTests

### Community 86 - "Task: S01.4 — CI Windows și macOS (build + teste headless)"
Cohesion: 0.33
Nodes (5): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.4 — CI Windows și macOS (build + teste headless)

### Community 87 - "xunit"
Cohesion: 0.08
Nodes (12): ByzWrite.Desktop.Views, ByzWrite.Desktop.Resources, ByzWrite.Application.Editing, ByzWrite.Desktop, ByzWrite.UnitTests.Documents, ByzWrite.Desktop.ViewModels, ByzWrite.DesktopTests.Stubs, ByzWrite.DesktopTests (+4 more)

### Community 88 - "CatalogTypes.cs"
Cohesion: 0.10
Nodes (20): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, DisplaySupportStatus, MappedUnverified, Planned, Unsupported (+12 more)

### Community 89 - "ProbeTextInputMethodClient"
Cohesion: 0.11
Nodes (8): Controller, ProbeTextInputMethodClient, CursorRectangle, Selection, SupportsPreedit, SupportsSurroundingText, SurroundingText, TextViewVisual

### Community 90 - "LineFragment"
Cohesion: 0.08
Nodes (27): Criterii de acceptare, Scop, Task: S03.4 — Rând mixt și spațiere + Golden Tests, HitTestTarget, SingleLineLayoutEngine, ComponentHitBox, LineFragment, AdvanceWidthPt (+19 more)

### Community 91 - "MusicSectionId"
Cohesion: 0.10
Nodes (16): ITranscriptionImporter, TranscriptionImportResult, TranscriptionImporter, InsertionBookmark, Affinity, BlockId, DocumentId, InitialRevision (+8 more)

### Community 92 - "ImmutableArrayEquality.Normalize"
Cohesion: 0.10
Nodes (3): ImmutableArrayEquality, ImportAssetsOperation, Assets

### Community 94 - "CatalogSignEntry"
Cohesion: 0.10
Nodes (20): CatalogSignEntry, AllowedAnchorRoles, Category, Compatibility, DefaultShortcut, EzReference, MinimalPlaybackHint, NameEl (+12 more)

### Community 95 - "ByzWrite.Desktop.csproj"
Cohesion: 0.06
Nodes (42): Avalonia, Avalonia.Desktop, Avalonia.Fonts.Inter, Avalonia.Headless.XUnit, Avalonia.Themes.Fluent, AvaloniaUI.DiagnosticsSupport, CommunityToolkit.Mvvm, HarfBuzzSharp (+34 more)

### Community 97 - "byzwrite_core_documents"
Cohesion: 0.07
Nodes (12): ByzWrite.UnitTests.Fonts, ByzWrite.Infrastructure.Fonts, ByzWrite.Layout.Text, ByzWrite.IntegrationTests.Layout, ByzWrite.IntegrationTests.Fonts, ByzWrite.Layout.Lines, ByzWrite.Core.Fonts, ByzWrite.UnitTests.Architecture (+4 more)

### Community 98 - "Task: S01.2 — Fereastra aplicației"
Cohesion: 0.33
Nodes (5): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.2 — Fereastra aplicației

### Community 99 - "PlacementMode"
Cohesion: 0.33
Nodes (6): PlacementMode, Advance, AnchorToBase, BackstrikeFromBaseEnd, BackstrikeFromBaseOrigin, OpenTypeMark

### Community 100 - "SignCategory"
Cohesion: 0.10
Nodes (17): CompatibilityRules, CanBeClusterBase, CanBeComponent, MaxPerCluster, MutuallyExclusiveWith, RequiredBaseCategories, SignCategory, Accidental (+9 more)

### Community 101 - "AnchorRole"
Cohesion: 0.11
Nodes (17): AnchorRole, Above, Below, BottomRight, Center, Ison, Left, Lyrics (+9 more)

### Community 102 - "ChangeSet"
Cohesion: 0.09
Nodes (19): ChangeFlags, Assets, Layout, None, Semantic, Styles, ChangeSet, AffectedAssetIds (+11 more)

### Community 103 - "ShapedTextResult"
Cohesion: 0.33
Nodes (5): ShapedTextResult, BoundingBoxPt, Glyphs, GraphemeToFirstGlyphIndex, TotalAdvancePt

### Community 104 - "Task: S03.3 — Compoziție de cluster + Golden Tests geometrice"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S03.3 — Compoziție de cluster + Golden Tests geometrice

### Community 105 - "TranscriptionClusterProposal"
Cohesion: 0.12
Nodes (11): BoundingBox, TranscriptionClusterProposal, BaseSignId, Bounds, Components, Confidence, IsonChange, Lyrics (+3 more)

### Community 106 - "Task: S02.6 — Clipboard intern"
Cohesion: 0.50
Nodes (3): Context verificat, Scop, Task: S02.6 — Clipboard intern

### Community 107 - "CompositionStrategy"
Cohesion: 0.50
Nodes (4): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos

### Community 108 - "Result"
Cohesion: 0.16
Nodes (5): Result, Error, IsFailure, IsSuccess, Value

### Community 109 - "TranscriptionProposal"
Cohesion: 0.10
Nodes (15): TranscriptionLineProposal, Clusters, LineIndex, Martyrias, TranscriptionProposal, Confidence, ContractVersion, Diagnostics (+7 more)

### Community 110 - "SignMapping"
Cohesion: 0.15
Nodes (12): SignMapping, AdvancePolicy, Anchors, AttachPoint, ContextualVariants, DefaultColorRole, DefaultGlyph, ExplicitAdvanceEm (+4 more)

### Community 111 - "StyleId"
Cohesion: 0.05
Nodes (47): StyleId, Value, DocumentStyles, BuiltinLyricsTextStyleId, BuiltinMusicStyleId, BuiltinParagraphStyleId, BuiltinTextStyleId, DefaultMusicStyleId (+39 more)

### Community 112 - "ImmutableArrayEquality.Normalize"
Cohesion: 0.15
Nodes (9): ClipboardFragment, Blocks, FormatVersion, PlainTextFallback, ReferencedAssets, ReferencedMusicStyles, ReferencedParagraphStyles, ReferencedTextStyles (+1 more)

### Community 113 - "DocumentSnapshot"
Cohesion: 0.50
Nodes (3): DocumentSnapshot, Document, Revision

### Community 116 - "DisplayGlyphRun"
Cohesion: 0.10
Nodes (18): Context verificat, Context verificat, DisplayGlyph, DisplayGlyphRun, BlockId, BoundsPt, ColorHex, Font (+10 more)

### Community 117 - "PerformanceTimeline.cs"
Cohesion: 0.20
Nodes (7): PerformanceEvent, PerformanceVoice, Ison, Melody, RationalBeat, Denominator, Numerator

### Community 118 - "NotationCatalog"
Cohesion: 0.14
Nodes (8): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0), NotationCatalog, Program

### Community 119 - "MinimalPlaybackHint"
Cohesion: 0.20
Nodes (7): MinimalPlaybackHint, BeatsDelta, DurationDivisor, IsonPitch, Notes, StepDelta, StepSequence

### Community 122 - "Status implementare — ByzWrite"
Cohesion: 0.16
Nodes (11): Obiectiv observabil, Status implementare — ByzWrite, IInternalClipboard, CurrentPayload, InMemoryClipboard, CurrentPayload, ClipboardCodec, ClipboardPayload (+3 more)

### Community 123 - "EzReference"
Cohesion: 0.22
Nodes (6): EzReference, Character, CharCode, ContextualChars, SubFontId, VerifiedInProbe

### Community 124 - "PageLayout"
Cohesion: 0.22
Nodes (6): SizePt, Empty, PageLayout, Lines, PageIndex, SizePt

### Community 125 - "ClusterComposerTests"
Cohesion: 0.18
Nodes (6): ClusterGoldenTests, ClusterComposerTests, FakeFontResolver, LoadDiagnostics, FakeGlyphMetrics, FakeTextShaper

### Community 126 - "ContextualVariantRule"
Cohesion: 0.15
Nodes (12): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, ContextualVariantRule, AdvancePolicy, Description, Glyph (+4 more)

### Community 127 - "ClusterGoldenTests.Cluster_composition_matches_geometric_golden_and_anti_collision_invariants"
Cohesion: 0.15
Nodes (4): HarfBuzzNotationGlyphMetricsProvider, GeometricGoldenHelper, PngComparisonReport, PngImageComparer

### Community 128 - "TextAffinity"
Cohesion: 0.25
Nodes (7): InlineBoundary, After, Before, TextOffset, TextAffinity, Leading, Trailing

### Community 129 - "RectPt"
Cohesion: 0.10
Nodes (17): PointPt, Zero, RectPt, Bottom, Left, Right, Top, MeasuredClusterResult (+9 more)

### Community 130 - "ITextShaper.Shape"
Cohesion: 0.16
Nodes (10): Context verificat, Criterii de acceptare, Scop, Task: S03.1 — Resolver de fonturi, Context verificat, Criterii de acceptare, Scop, Task: S03.2 — Text shaping (HarfBuzz) (+2 more)

### Community 131 - "ProbeDisplayList"
Cohesion: 0.15
Nodes (9): LicensingMetadata, NotationFontProfile, ProfileMetrics, PositionedGlyphRun, ComponentSpec, ComposedCluster, ProbeClusterSpec, ProbeSceneBuilder (+1 more)

### Community 132 - "SubFontDescriptor"
Cohesion: 0.11
Nodes (16): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, AscenderUnits, BaselineShiftEm, CmapMode (+8 more)

### Community 133 - "ResolvedNotationProfile"
Cohesion: 0.06
Nodes (32): Obiectiv observabil, LoadedProfileEntry, FontIdentity, HashVerificationStatus, FileMissing, Mismatch, NotDeclared, Verified (+24 more)

### Community 135 - "SubFontRole"
Cohesion: 0.15
Nodes (12): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, SubFontRole, Fthora, Ison (+4 more)

### Community 136 - "CompositionStrategy"
Cohesion: 0.50
Nodes (4): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos

### Community 138 - "NotationFontProfile"
Cohesion: 0.15
Nodes (10): NotationFontProfile, CompositionStrategy, DisplayName, Licensing, Metrics, ProfileId, ProfileVersion, SchemaVersion (+2 more)

### Community 139 - "Task: S02.1 — Tipurile de document (strict imutabile)"
Cohesion: 0.15
Nodes (11): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.1 — Tipurile de document (strict imutabile), Context verificat, Criterii de acceptare, Obiectiv observabil (+3 more)

### Community 140 - "Diagnostic"
Cohesion: 0.23
Nodes (6): Diagnostic, Code, Message, Severity, SourceId, Result

### Community 141 - "HarfBuzzTextShaper"
Cohesion: 0.09
Nodes (10): Obiectiv observabil, HarfBuzzTextShaper, CacheEntry, ShapingCacheKey, ShapingCacheStatistics, TextShaperOptions, MaxCacheEntries, ShapedTextMetrics (+2 more)

### Community 143 - "BlockId"
Cohesion: 0.07
Nodes (29): BlockId, Value, ComponentUpdateKind, Add, Remove, Replace, UpdateVisualOverrides, DeleteForwardOperation (+21 more)

### Community 147 - "SubFontRole"
Cohesion: 0.29
Nodes (7): SubFontRole, Fthora, Ison, LyricsText, Martyria, PrimaryNotation, Special

### Community 151 - "NotationFontPickerEntry"
Cohesion: 0.22
Nodes (7): NotationFontPickerEntry, CompositionStrategy, Diagnostics, DisplayName, IsComplete, ProfileId, ProfileVersion

### Community 153 - "IsonChange"
Cohesion: 0.18
Nodes (9): SignId, Value, IsonChange, Kind, Pitch, SignId, IsonChangeKind, Set (+1 more)

### Community 154 - "InfrastructureServiceCollectionExtensions.cs"
Cohesion: 0.13
Nodes (4): ByzWrite.Desktop.Controls, ByzWrite.Infrastructure.Rendering, ByzWrite.Infrastructure.DependencyInjection, InfrastructureServiceCollectionExtensions

### Community 155 - "ReducerContext"
Cohesion: 0.20
Nodes (8): ReducerContext, AddedSectionIds, Document, Flags, ForceFullReflow, SectionsPotentiallyEmptied, SelectionAfter, SplitRightInlineIds

### Community 156 - "GlyphRef"
Cohesion: 0.20
Nodes (6): GlyphRef, CharCode, CharHex, GlyphId, Sequence, SubFontId

### Community 157 - "DecorationBlock"
Cohesion: 0.09
Nodes (18): ChapterBreakBlock, PagePolicy, StartsNewMusicSection, Title, ChapterPagePolicy, Inline, NextOddPage, NextPage (+10 more)

### Community 158 - "LicensingMetadata"
Cohesion: 0.22
Nodes (8): LicensingMetadata, AllowDocumentEmbedding, AllowPdfEmbedding, AllowRedistribution, AttributionNotice, LicenseName, LicenseUrl, Notes

### Community 161 - "ShortcutHint"
Cohesion: 0.25
Nodes (5): ShortcutHint, Mode, Modifiers, PhysicalKey, Provisional

### Community 163 - "VisualOverrides"
Cohesion: 0.18
Nodes (8): VisualOverrides, BaseOffsetEm, ComponentOverrides, ExtraSpaceAfterEm, ExtraSpaceBeforeEm, IsonOffsetEm, LyricsOffsetEm, None

### Community 164 - "ProfileMetrics"
Cohesion: 0.29
Nodes (6): ProfileMetrics, DefaultClusterGapEm, DefaultFontSizePt, IsonBaselineOffsetEm, LyricsBaselineOffsetEm, MartyriaBaselineOffsetEm

### Community 168 - "SkiaDisplayListRenderer.DrawLine"
Cohesion: 0.18
Nodes (9): SkiaLinePreviewPainter, ILinePreviewPainter, LineRenderOptions, SkiaDisplayListRenderer, SingleLineLayoutResult, Diagnostics, Fragments, HitTestIndex (+1 more)

### Community 175 - "NotationColorRole"
Cohesion: 0.50
Nodes (4): NotationColorRole, Accent, PrimaryInk, RubricRed

### Community 176 - "ContextualCondition"
Cohesion: 0.22
Nodes (6): ContextualCondition, AnchorRole, BaseSignIds, BaseWidthClass, PresentComponentSignIds, PreviousSignIds

### Community 178 - "Obiectiv observabil"
Cohesion: 0.13
Nodes (10): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.3 — Composition root și servicii, IBackendRuntimeRegistry, CompositionRoot, CompositionRootTests (+2 more)

## Knowledge Gaps
- **923 isolated node(s):** `Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent`, `AvaloniaUI.DiagnosticsSupport`, `CommunityToolkit.Mvvm` (+918 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1415 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **15 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Status implementare — ByzWrite` connect `Status implementare — ByzWrite` to `Task: S02.1 — Tipurile de document (strict imutabile)`, `HarfBuzzTextShaper`, `ArchitectureTests`, `OperationId`, `ProbeDisplayList`, `Regex`, `LinePreviewControl`, `NotationCatalog`, `Fact`, `SkiaDisplayListRenderer.DrawLine`, `UiStrings`, `SKTypeface`, `PerformanceTimeline`, `EditorSession`, `DocumentSelection`, `Obiectiv observabil`, `ClusterComposer.Compose`, `UndoRedoHistory`, `Diagnostic.Error`, `CaretPosition`, `Diagnostic`, `DocumentRevision`, `DefaultFontResolver`, `BookDocument`, `LineFragment`, `Builder`, `ChangeSet`, `ImmutableArrayEquality.Normalize`, `DisplayGlyphRun`, `ClusterGoldenTests.Cluster_composition_matches_geometric_golden_and_anti_collision_invariants`?**
  _High betweenness centrality (0.124) - this node is a cross-community bridge._
- **What connects `Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent` to the rest of the system?**
  _923 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Stage 11 — Recunoaștere AI: evaluare și alegerea abordării` be split into smaller, more focused modules?**
  _Cohesion score 0.09090909090909091 - nodes in this community are weakly interconnected._
- **Why does `ProbeDisplayList` connect `ProbeDisplayList` to `ByzWrite.Spikes.FontProbe.Models`, `ProbeDisplayList`, `DisplayListDrawOp`, `3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)`, `NotationCatalog`, `Status implementare — ByzWrite`, `ImmutableArray`?**
  _High betweenness centrality (0.067) - this node is a cross-community bridge._
- **Should `Stage 05 — Salvare, recuperare și proiecte portabile` be split into smaller, more focused modules?**
  _Cohesion score 0.1 - nodes in this community are weakly interconnected._
- **Why does `InputProbeController` connect `InputProbeController` to `MainWindow`, `InputModels.cs`, `InputProbeController.HandleKeyDown`, `InputModels.cs`, `SpecimenRenderer.RenderMinimalSpecimen`, `EditorMode`, `ProbeTextInputMethodClient`, `EditorInputSurface`, `App`?**
  _High betweenness centrality (0.055) - this node is a cross-community bridge._
- **Should `steps` be split into smaller, more focused modules?**
  _Cohesion score 0.06451612903225806 - nodes in this community are weakly interconnected._