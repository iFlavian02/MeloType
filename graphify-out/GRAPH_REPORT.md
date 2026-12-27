# Graph Report - ByzWrite  (2026-12-27)

## Corpus Check
- 503 files · ~289,612 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 22 file(s) not represented in the graph (top: .axaml 6, .TTF 4, .props 4)

## Summary
- 6722 nodes · 20802 edges · 326 communities (260 shown, 66 thin omitted)
- Extraction: 85% EXTRACTED · 15% INFERRED · 0% AMBIGUOUS · INFERRED: 3150 edges (avg confidence: 0.87)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `c18533e7`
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
- ParagraphStyle
- UiStrings
- Cerințe, jaloane și criterii de acceptare — ByzWrite
- Result
- 2. Reguli anti-drift și protocol de implementare
- Arhitectură — ByzWrite
- MartyriaNode
- migration-report.md
- RecoverySnapshotMetadata
- system_globalization
- LoadedFont
- EditorMode
- DocumentStyles
- PageViewportIndex
- ProbeDisplayList
- LineLayout
- Regex
- ProbeTextInputMethodClient
- MixedDocumentFixture.Create
- Status implementare — ByzWrite
- DocumentSnapshot.CreateInitial
- PagedDocumentSurfaceControl
- MainWindow
- LoadedFont
- 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)
- Task: S01.1 — Soluție, reguli de build și teste de arhitectură
- InputModels.cs
- EditorKey
- MixedDocumentFixture.Create
- InputProbeController.HandleKeyDown
- AssetReference
- EditorInputController
- FontProbe.csproj
- MainWindow
- EditorInputController.EditorInputController
- S00.md
- PsbookProjectStore
- NeumeKeyMap
- HarfBuzzTextShaper
- ComposedCluster
- CatalogModels.cs
- EditorPhysicalKey
- ClusterComposer.Compose
- InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure
- SkiaPagePictureCache
- ProjectAssetPayload
- Diagnostic.Error
- SignMapping
- CatalogProbe.csproj
- ChantSectionSummary
- PagedLayoutCoordinator
- TranscriptionJsonCodec.ParseLines
- DocumentSelection.Collapsed
- Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0)
- MusicSection
- ByzWrite.Layout.Contracts
- IsonKeyMap
- ByzWrite.Application.Services
- MainViewModel
- JsonElement
- byzwrite_core_results
- ByzWrite — `CatalogProbe` (`S00.6`)
- Fact
- microsoft_extensions_dependencyinjection
- StyleId
- EditorShellController
- DefaultFontResolver
- CaretPosition
- LoadedFontHandle
- NotationCatalogLoader
- SingleLineLayoutResult
- NotationFontProfile
- EditorShortcutMap
- MainWindow
- ClusterComposer.Compose
- EditorSurfaceDrawOp
- Architecture
- DocumentLayoutEngine.PrepareToc
- LocalRecoveryStore.SaveSnapshotAsync
- Diagnostic
- OperationId
- ResultTests
- Task: S05.4 — Autosave și recovery
- NeumeCluster
- DecorationBlock
- ByzWrite.Desktop.csproj
- LyricsEditState
- ByzWrite.Layout.Lines
- EditorSurfaceControl
- ImageAssetImportData
- CompositionRoot.BuildServiceProvider
- PageLayout
- PagedCaretNavigator
- LyricsOverlayRenderer
- LineHitTester.ResolveCaretRectPt
- DocumentLayoutEngine.Layout
- NotationCatalog
- PageSettings
- CaretPosition
- MusicStyle
- SignMapping
- DocumentLayoutEngine
- PageBreakBlock
- ProjectDocumentWorkspace
- ProjectManifest
- UndoRedoHistory
- PageAnchorKind
- HitTestKind
- DualToneAudioProbe.cs
- Observed evidence
- Result.Ok
- Diagnostic
- NotationFontProfile
- MainViewModel.MainViewModel
- BookDocument.CreateBook
- CaretNavigatorTests.ResolveCaretRectPt_returns_monotonically_increasing_x_across_graphemes_and_cluster
- ClipboardFragment
- FontResolverOptions
- IFontResolver
- IAudioBackendService
- TextStyleProperty
- ClusterComposer.Compose
- SemanticVersion
- CatalogSignEntry
- BackendRuntimeInfo
- LayoutFullFallbackReason
- TextBreakScanner
- ParagraphStyleProperty
- EditorInputSurface
- PdfRasterProbe.cs
- CaretNavigatorTests.ResolveCaretRectPt_returns_monotonically_increasing_x_across_graphemes_and_cluster
- App
- BookDocument.CreateEmpty
- BlockId
- Decisions
- ChangeSet
- PageViewportLayoutOptions
- NotationCatalog
- FlowParagraph
- ShapedTextResult
- 3. Politici și algoritmi
- ResolvedNotationProfile
- SpecimenRenderer.RenderMinimalSpecimen
- Acceptance and requirement coverage
- MusicStyleProperty
- LyricsAttachment
- Contracts
- FileDialogsAndPersistenceDesktopTests.Legacy_migration_and_future_incomplete_archive_errors_work_safely_in_MainWindow
- Diagnostic
- S04 — Four editor modes and interactions
- DocumentRevision
- EditorSurfaceControl.RenderPaged
- Edge cases
- VisualOverrides
- ByzWrite planning migration report
- IsonPaletteModel.cs
- Result.Fail
- DocumentLayoutEngine.PaginateBlocksPass
- ByzWrite
- Obiectiv observabil
- VisualAdjustmentTarget
- BookStyleModel.GetMusicStyleOptions
- REM.8 — Expose compatible music and text font selection
- ImmutableArrayEquality.Normalize
- S06.1 — Break mixed paragraphs into deterministic visual rows
- EditorInputDispatchOutcome
- TestHarness
- UndoData
- PageSettings
- PerformanceEvent
- Modelul documentului — ByzWrite
- S07.4 — Export the editor’s vector page display list
- decisions.md
- ArchitectureTests.cs
- 3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)
- ActiveIsonStatus
- S12.5 — Distribute the experimentally selected provider
- LineFragment
- LayoutSnapshot
- S14.5 — Verify and freeze the release candidate
- PagedLayoutPublicationDesktopTests.MainViewModel_publishes_only_latest_result_handles_same_revision_race_session_replace_and_current_failure
- SelectionRemap
- LayoutSnapshot
- ByzWrite.Core.Documents
- ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio
- ViewModelBase.cs
- Task: S04.3 — Lyrics Mode
- S03 — Font resolution and mixed rows
- SingleLineLayoutEngine
- DecorationsAndPageFurnitureDesktopTests.Decorations_odd_even_margins_and_running_furniture_survive_save_move_reopen_and_render_image
- S05 — Portable persistence and recovery
- DocumentLayoutEngine.CaptureResourceFingerprint
- NeumePaletteGroup
- REM.3 — Stabilize the S05 recovery freshness regression
- PerformanceTimeline.cs
- Task: S01.4 — CI Windows și macOS (build + teste headless)
- REM.4 — Make recovery package and metadata publication interruption-safe
- S10 — Select and prepare a PDF or image passage
- S07 — Finish a book and export matching PDF
- S08 — Listen to melody and ison
- REM.6 — Collect Windows and Mac feasibility and M1 evidence
- ReflowRange
- S07.1 — Apply reusable book styles and separate chapters from chants
- S07.2 — Lay out decorations and running page furniture
- S13 — Harden the integrated editor for release
- S14 — Package and demonstrate the thesis release
- S07.3 — Generate and stabilize an optional table of contents
- S12 — Review and insert recognition as editable notation
- S07.5 — Prove book authoring, reopen and PDF fidelity
- InfrastructureServiceCollectionExtensions.cs
- S06.2 — Paginate wrapped rows with A4 geometry
- S06.4 — Compute incremental pagination equivalent to full layout
- Task: S04.6 — Selecție, clipboard și ajustări
- S09.3 — Apply approved martyria and fthora context rules
- S01.1 — Soluție, reguli de build și teste de arhitectură
- S01.4 — CI Windows și macOS (build + teste headless)
- S08.1 — Compile the minimal musical catalog into a timeline
- S08.2 — Synthesize two PCM voices and output and dispose cleanly
- S08.3 — Control playback and follow the sample clock
- S08.4 — Start playback from a selected neume with prior context
- S08.5 — Stop on semantic edits and handle audio loss
- S06.6 — Publish only current page-layout results
- S09.2 — Convert degrees and registers through scale profiles
- S09 — Validate extended musical interpretation
- S10.2 — Preview original photos and clipboard snippets
- S09.5 — Publish editing versus playback coverage and prove seek
- S10.1 — Preview PDF pages on demand
- REM.5 — Enforce the existing Desktop composition dependency rule
- S10.3 — Map a selected rectangle to source pixels consistently
- S10.4 — Prepare reproducible crop and optional photo correction
- S12.6 — Prove the full editable transcription journey
- S13.1 — Measure repeatable editor, layout, seek and export baselines
- S13.2 — Improve measured hotspots without layout drift
- S13.3 — Prove integrated concurrency and failure recovery
- S13.4 — Validate cross-platform keyboard editing and accessibility
- S13.5 — Pilot a real chant and book excerpt with the author
- S14.1 — Create installable Windows and Mac release packages
- S14.2 — Validate signing for the chosen distribution audience
- S14.3 — Run the final frozen evaluation
- S14.4 — Document and demonstrate the delivered thesis workflow
- S01.2 — Fereastra aplicației
- S01 — Solution, shell and CI
- S02 — Immutable semantic model and transactions
- S10.5 — Capture a region-only request and stable insertion bookmark
- S06 — Wrap and paginate long scores
- LyricsNavigationOutcome
- S06.3 — Render viewport pages with bounded overscan
- S06.5 — Navigate the paged editor through normal input
- S09.1 — Approve reference rules for extended interpretation
- PlacementMode
- S09.4 — Interpret rhythmic signs and compound note groups
- UndoHistoryOptions
- ChangeFlags
- LineFragmentKind
- MutableFakeFontResolver
- Task: S01.2 — Fereastra aplicației
- S12.1 — Manage cancellable recognition jobs
- S12.2 — Validate proposals while retaining unresolved recognition
- S12.3 — Review and correct a proposal beside the source
- S12.4 — Insert reviewed notation with one semantic transaction
- REM — Protect the implemented baseline
- Task: S02.5 — Istoric Undo/Redo
- PLAN/edge-cases.md
- Task: S04.2 — Neume Mode
- BookStructureQuery.BuildTocSourceEntries
- PngImageComparer.Compare
- Task: S02.6 — Clipboard intern
- BookStyleModel.GetMusicStyleOptions
- UndoTransition
- BookOutline.cs
- FreeTextStyleModel.cs

## God Nodes (most connected - your core abstractions)
1. `MainViewModel` - 304 edges
2. `EditorSession` - 265 edges
3. `UiStrings` - 172 edges
4. `Status implementare — ByzWrite` - 111 edges
5. `EditorSurfaceControl` - 110 edges
6. `ByzWrite.Core.Documents` - 106 edges
7. `BookDocument` - 85 edges
8. `DocumentLayoutEngine` - 76 edges
9. `EditorInputController` - 75 edges
10. `InputProbeController` - 70 edges

## Surprising Connections (you probably didn't know these)
- `Criterii de acceptare` --references--> `UiStrings`  [INFERRED]
  docs/tasks/S01.2.md → src/ByzWrite.Desktop/Resources/UiStrings.cs
- `Observed evidence` --references--> `UiStrings`  [INFERRED]
  tasks/S01.2.md → src/ByzWrite.Desktop/Resources/UiStrings.cs
- `Criterii de acceptare` --references--> `ILoadedFontProvider`  [INFERRED]
  docs/tasks/S03.2.md → src/ByzWrite.Infrastructure/Fonts/ILoadedFontProvider.cs
- `Criterii de acceptare` --references--> `DocumentRevision`  [INFERRED]
  docs/tasks/S05.4.md → src/ByzWrite.Core/Documents/DocumentIds.cs
- `7. Evaluarea Porții Stage 00 (`M0`)` --references--> `ProbeDisplayList`  [INFERRED]
  docs/notation-catalog.md → spikes/font-probe/Models/ProbeDisplayList.cs

## Import Cycles
- None detected.

## Communities (326 total, 66 thin omitted)

### Community 0 - "Stage 11 — Recunoaștere AI: evaluare și alegerea abordării"
Cohesion: 0.10
Nodes (21): S10.1 — Vizualizator PDF, S10.2 — Fotografii și snip-uri, S10.3 — Coordonatele selecției, S10.4 — Pregătirea imaginii, S10.5 — Cererea și bookmarkul, S11.1 — Dataset și protocol, S11.2 — Ground truth structurat, S11.3 — Baseline multimodal (+13 more)

### Community 1 - "Stage 05 — Salvare, recuperare și proiecte portabile"
Cohesion: 0.11
Nodes (19): S05.1 — Serializare versionată, S05.2 — Save/Open/Save As, S05.3 — Migrații și validarea arhivei, S05.4 — Autosave și recovery, S05.5 — Resurse și fonturi lipsă, S06.1 — Ruperea rândurilor, S06.2 — Paginare A4, S06.3 — Pagini virtualizate (+11 more)

### Community 2 - "steps"
Cohesion: 0.06
Nodes (33): Conventions, CV-01 Code and tests, CV-02 Execution and evidence, name, runs-on, steps, strategy, concurrency (+25 more)

### Community 3 - "Stage 04 — Editor interactiv și cele patru moduri"
Cohesion: 0.14
Nodes (14): S03.1 — Resolver de fonturi, S03.2 — Text shaping (HarfBuzz), S03.3 — Compoziție de cluster + Golden Tests geometrice, S03.4 — Rând mixt și spațiere + Golden Tests, S03.5 — Preview, hit-test și randare headless PNG, S04.1 — Controller de input și caret, S04.2 — Neume Mode, S04.3 — Lyrics Mode (+6 more)

### Community 4 - "InputProbeController"
Cohesion: 0.10
Nodes (17): GraphemeHelper, InputProbeController, ActiveNodeIndex, ActiveParagraphIndex, DocumentRevision, EventLog, IsComposing, Mode (+9 more)

### Community 5 - "Stage 02 — Model semantic, contracte și Undo/Redo"
Cohesion: 0.15
Nodes (13): S01.1 — Soluție, reguli de build și teste de arhitectură, S01.2 — Fereastra aplicației, S01.3 — Composition root și servicii, S01.4 — CI Windows și macOS (build + teste headless), S02.1 — Tipurile de document (strict imutabile), S02.2 — Catalog și validatori, S02.3 — Contracte C#/JSON, S02.4 — Tranzacții de editare (+5 more)

### Community 6 - "inspect_ez_fonts.py"
Cohesion: 0.22
Nodes (5): extract_cmap(), get_glyph_bbox(), get_name_record(), inspect_font(), main()

### Community 7 - "Stage 08 — Audiție instrumentală de bază"
Cohesion: 0.15
Nodes (13): S08.1 — Interpretare minimă, S08.2 — Sinteză PCM și două voci, S08.3 — Transport și highlight, S08.4 — Play from neume, S08.5 — Dispozitive și editare în timpul audiției, S09.1 — Specificația muzicală, S09.2 — Profiluri de scară și stare, S09.3 — Mărturii și ftorale (+5 more)

### Community 8 - "Stage 13 — Performanță, robustețe și consistență"
Cohesion: 0.15
Nodes (13): S13.1 — Benchmark reprezentativ, S13.2 — Optimizări măsurate, S13.3 — Recuperare și concurență, S13.4 — Platforme, tastatură și accesibilitate, S13.5 — Pilot cu cărți reale, S14.1 — Pachete desktop, S14.2 — Semnare și distribuire, S14.3 — Testul final înghețat (+5 more)

### Community 9 - "ParagraphStyle"
Cohesion: 0.15
Nodes (12): ParagraphStyle, Alignment, BasedOnStyleId, DefaultMusicStyleId, DefaultTextStyleId, FirstLineIndentPt, Id, LineHeightMultiplier (+4 more)

### Community 10 - "UiStrings"
Cohesion: 0.02
Nodes (164): UiStrings, ActiveChantPrefix, ActiveClusterIsonPrefix, ActiveClusterNone, ActiveClusterSectionTitle, AlignCenterLabel, AlignJustifyLabel, AlignLeftLabel (+156 more)

### Community 12 - "Cerințe, jaloane și criterii de acceptare — ByzWrite"
Cohesion: 0.25
Nodes (7): 1. Cerințe confirmate și limite, 2. Ordine de lucru, jaloane și calendar orientativ, 3. Criterii de acceptare și trasabilitate, 4. Puncte deschise, 5. Extensii după versiunea de licență, 6. Surse tehnice, Cerințe, jaloane și criterii de acceptare — ByzWrite

### Community 13 - "Result"
Cohesion: 0.13
Nodes (5): Result, Error, IsFailure, IsSuccess, Value

### Community 14 - "2. Reguli anti-drift și protocol de implementare"
Cohesion: 0.29
Nodes (6): 1. Ghid de rutare pentru agentul de cod, 2. Reguli anti-drift și protocol de implementare, Harta fișierelor, PLAN — ByzWrite (Editor de documente și muzică psaltică), Reguli stricte (valabile în toate stage-urile), Template de task (`docs/tasks/<ID>.md`)

### Community 15 - "Arhitectură — ByzWrite"
Cohesion: 0.33
Nodes (5): 1. Decizii de arhitectură, 2. Convenții obligatorii de cod (înghețate din Stage 01), 3. Proiecte și dependențe, 4. Cele trei reprezentări, Arhitectură — ByzWrite

### Community 16 - "MartyriaNode"
Cohesion: 0.05
Nodes (43): Obiectiv observabil, Criterii de acceptare, BoundingBox, TranscriptionMartyriaProposal, InlineImage, Alignment, AltText, AssetId (+35 more)

### Community 17 - "migration-report.md"
Cohesion: 0.07
Nodes (25): ByzWrite repository instructions, DM-01 Semantic document, DM-02 Music and logical position, DM-03 Caret, anchors and fonts, Domain model, S01.3 — Composition root și servicii, Verification, S02.6 — Clipboard intern (+17 more)

### Community 18 - "RecoverySnapshotMetadata"
Cohesion: 0.05
Nodes (38): Obiectiv observabil, AutosaveCoordinator, CurrentState, Options, AutosaveState, Initial, LayoutJobLease, Identity (+30 more)

### Community 19 - "system_globalization"
Cohesion: 0.18
Nodes (4): ByzWrite.Spikes.InputProbe, ByzWrite.Spikes.InputProbe.Services, ByzWrite.Spikes.InputProbe.Models, Program

### Community 20 - "LoadedFont"
Cohesion: 0.13
Nodes (12): FontRegistry, TextFont, LoadedFont, CmapMode, FamilyName, FilePath, FontId, HbFace (+4 more)

### Community 21 - "EditorMode"
Cohesion: 0.09
Nodes (19): 1. Moduri de editare și comutare (`R02`, `R03`, `S00.5`), Reguli de paritate Toolbar ↔ Tastatură și `EC13`, Schema de scurtături remapabile (`ShortcutMap`), Context verificat, Criterii de acceptare, Scop, Task: S04.1 — Controller de input și caret, EditorMode (+11 more)

### Community 22 - "DocumentStyles"
Cohesion: 0.08
Nodes (24): DocumentStyles, BuiltinHeading1ParagraphStyleId, BuiltinHeading1TextStyleId, BuiltinHeading2ParagraphStyleId, BuiltinHeading2TextStyleId, BuiltinHeadingParagraphStyleId, BuiltinHeadingTextStyleId, BuiltinLyricsTextStyleId (+16 more)

### Community 23 - "PageViewportIndex"
Cohesion: 0.07
Nodes (19): PagePointHit, PageViewportIndex, Empty, MaxPageWidthPt, Options, PageCount, Slots, TotalHeightPt (+11 more)

### Community 24 - "ProbeDisplayList"
Cohesion: 0.07
Nodes (25): Comenzi de verificare, Constrângeri tehnice critice (din `ez-glyph-dump.json`), Context verificat, Criterii de acceptare, Obiectiv observabil, Pași, Raport final, Scop (+17 more)

### Community 25 - "LineLayout"
Cohesion: 0.14
Nodes (11): Context verificat, Criterii de acceptare, Scop, Task: S03.4 — Rând mixt și spațiere + Golden Tests, HitTestIndex, Targets, HitTestTarget, ComponentHitBox (+3 more)

### Community 26 - "Regex"
Cohesion: 0.18
Nodes (3): CatalogValidator, ProfileValidator, LogSanitizer

### Community 27 - "ProbeTextInputMethodClient"
Cohesion: 0.09
Nodes (12): Controller, ProbeTextInputMethodClient, CursorRectangle, Selection, SupportsPreedit, SupportsSurroundingText, TextViewVisual, EditorTextInputMethodClient (+4 more)

### Community 28 - "MixedDocumentFixture.Create"
Cohesion: 0.09
Nodes (17): Context verificat, Scop, Task: S04.5 — Free Text Mode, TocBlock, IncludePageNumbers, MaxHeadingLevel, Title, ComponentId (+9 more)

### Community 29 - "Status implementare — ByzWrite"
Cohesion: 0.04
Nodes (42): Obiectiv observabil, Obiectiv observabil, Status implementare — ByzWrite, INotationCatalogProvider, DocumentContractValidator, ProjectArchiveLimits, CompressionRatioMinBytes, Default (+34 more)

### Community 30 - "DocumentSnapshot.CreateInitial"
Cohesion: 0.22
Nodes (7): DocumentSnapshot, Document, Revision, InsertBlockOperation, ReplaceTextOperation, IncrementalLayoutEngineTests, BodyTextStyleId

### Community 31 - "PagedDocumentSurfaceControl"
Cohesion: 0.08
Nodes (18): IPagedSurfacePainter, PagedSurfaceCacheMetrics, PagedDocumentSurfaceControl, CurrentCacheMetrics, ExplicitViewportDip, LastPaintedPageCount, LastPaintedPageIndices, LastVisibleRange (+10 more)

### Community 33 - "LoadedFont"
Cohesion: 0.11
Nodes (14): Program, FontLoader, TextFont, LoadedFont, ActualSha256, CmapMode, FamilyName, FilePath (+6 more)

### Community 34 - "4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)"
Cohesion: 0.20
Nodes (9): 2. Arhitectura de input în Avalonia (`S3`, `S04.1`, `S04.5`), 3. Diferențe de platformă: Windows vs. macOS (`R01`, `S00.5`), 4.1 `Neume Mode` (`F9`), 4.2 `Ison Mode` (`F10`), 4.3 `Free Text Mode` (`F11` — confirmat), 4.4 `Lyrics Mode` (`F12`), 4.5 Scurtături globale și navigare, 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`) (+1 more)

### Community 35 - "Task: S01.1 — Soluție, reguli de build și teste de arhitectură"
Cohesion: 0.13
Nodes (12): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.1 — Soluție, reguli de build și teste de arhitectură, DiagnosticSeverity, Error (+4 more)

### Community 36 - "InputModels.cs"
Cohesion: 0.21
Nodes (5): IProbeNode, Id, ProbeNeumeNode, ProbeParagraph, ProbeTextNode

### Community 37 - "EditorKey"
Cohesion: 0.03
Nodes (61): EditorKey, A, B, Backspace, C, D, D0, D1 (+53 more)

### Community 38 - "MixedDocumentFixture.Create"
Cohesion: 0.12
Nodes (28): Criterii de acceptare, Obiectiv observabil, BlockId, Value, InlineId, Value, SignId, Value (+20 more)

### Community 39 - "InputProbeController.HandleKeyDown"
Cohesion: 0.41
Nodes (3): HeadlessProbeRunner, InputProbeReport, ScenarioResult

### Community 40 - "AssetReference"
Cohesion: 0.07
Nodes (24): Context verificat, Criterii de acceptare, Scop, Task: S05.5 — Resurse și fonturi lipsă (Poarta M1), AssetKind, Font, Image, SourceScan (+16 more)

### Community 41 - "EditorInputController"
Cohesion: 0.15
Nodes (8): EditorInputController, Clipboard, IsonKeys, LastResult, NeumeKeys, Session, Shortcuts, EditorInputDispatchResult

### Community 42 - "FontProbe.csproj"
Cohesion: 0.25
Nodes (7): net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4), Avalonia.Themes.Fluent (12.1.4), HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 44 - "EditorInputController.EditorInputController"
Cohesion: 0.19
Nodes (8): EditorKeyEvent, EditorTextInputEvent, ShortcutPreset, MacSafeWithChords, StandardFunctionKeys, ResourcesMissingFontsAndM1GateDesktopTests, PackageResourcesAndMissingFontsTests, EditorInputControllerTests

### Community 45 - "S00.md"
Cohesion: 0.05
Nodes (40): 1.1 Fonturi EZ (`Assets/fonts/`), 1.2 Documentație EZ, 1. Materiale de referință EZ disponibile în repository, 2. Fixtures reale necesare de la autor (`S00.1`), 3. Date sintetice (etichetate separat), ByzWrite — Corpus și Fixtures (`S00.1`), S00.1 — Corpus și inventar, S00.2 — Probă de fonturi, compunere psaltică și text (+32 more)

### Community 46 - "PsbookProjectStore"
Cohesion: 0.07
Nodes (15): IAtomicFileCommitter, LocalAtomicFileCommitter, Instance, PsbookProjectStore, Observed evidence, PsbookAtomicSaveTests, CorruptOnVerifyCommitter, FailingWriteStream (+7 more)

### Community 47 - "NeumeKeyMap"
Cohesion: 0.15
Nodes (9): EditorKeyModifiers, Alt, Control, Meta, None, Shift, NeumeKeyMap, PaletteItems (+1 more)

### Community 48 - "HarfBuzzTextShaper"
Cohesion: 0.14
Nodes (8): HarfBuzzNotationGlyphMetricsProvider, HarfBuzzTextShaper, CacheEntry, ClusterGoldenTests, GeometricGoldenHelper, HeadlessPngRenderTests, MixedRowGoldenTests, WrappedParagraphGoldenTests

### Community 49 - "ComposedCluster"
Cohesion: 0.07
Nodes (25): ClusterPartKind, Base, Component, Ison, ComposedCluster, AdvanceWidthPt, BaseAdvancePt, BaseBoundsPt (+17 more)

### Community 50 - "CatalogModels.cs"
Cohesion: 0.03
Nodes (64): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, CatalogIssue, CatalogSignEntry, CatalogTier, ExtendedPlanned (+56 more)

### Community 51 - "EditorPhysicalKey"
Cohesion: 0.04
Nodes (47): EditorPhysicalKey, Backslash, Digit0, Digit1, Digit2, Digit3, Digit4, Digit5 (+39 more)

### Community 52 - "ClusterComposer.Compose"
Cohesion: 0.10
Nodes (9): Obiectiv observabil, ClusterComposer, ComposedLyrics, INotationGlyphMetricsProvider, Observed evidence, S03.3 — Compoziție de cluster + Golden Tests geometrice, Verification, StubGlyphMetrics (+1 more)

### Community 53 - "InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure"
Cohesion: 0.06
Nodes (7): StubAudioBackendService, StubFileSystemService, StubFontAssetDiscoveryService, StubPdfRuntimeService, StubRecognitionBackendService, StubServiceOverrides, BookDecorationsAndFurnitureIntegrationTests

### Community 54 - "SkiaPagePictureCache"
Cohesion: 0.13
Nodes (5): SkiaPagedSurfacePainter, PageCacheMetrics, SkiaPagePictureCache, MaxCachedPages, PagedSurfaceRenderIntegrationTests

### Community 55 - "ProjectAssetPayload"
Cohesion: 0.06
Nodes (20): ProjectAssetPayload, AssetId, ByteLength, Content, MediaType, RelativePath, Sha256, ProjectPackage (+12 more)

### Community 56 - "Diagnostic.Error"
Cohesion: 0.16
Nodes (3): NotationFontProfileLoader, DocumentValidator, PaginationIntegrationTests

### Community 57 - "SignMapping"
Cohesion: 0.04
Nodes (57): CatalogLoader, AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below (+49 more)

### Community 58 - "CatalogProbe.csproj"
Cohesion: 0.40
Nodes (4): net10.0, HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 60 - "PagedLayoutCoordinator"
Cohesion: 0.11
Nodes (19): LayoutJobIdentity, IsCurrent, InsertClusterOperation, PagedLayoutCoordinator, CurrentLayout, InFlightJobCount, IsLayoutInProgress, LastError (+11 more)

### Community 61 - "TranscriptionJsonCodec.ParseLines"
Cohesion: 0.08
Nodes (15): ProjectManifestJsonCodec, TranscriptionOptions, TranscriptionRegion, TranscriptionRequest, ContractVersion, Hints, ImageBase64, ImageMediaType (+7 more)

### Community 62 - "DocumentSelection.Collapsed"
Cohesion: 0.11
Nodes (14): DocumentReducer, ReducerContext, AddedSectionIds, Document, Flags, ForceFullReflow, SectionsPotentiallyEmptied, SelectionAfter (+6 more)

### Community 63 - "Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0)"
Cohesion: 0.29
Nodes (6): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0)

### Community 64 - "MusicSection"
Cohesion: 0.05
Nodes (40): Context verificat, Criterii de acceptare, Scop, Task: S04.4 — Ison Mode, IsonPolicy, AllowImplicitStart, Default, InitialIsonPitch (+32 more)

### Community 65 - "ByzWrite.Layout.Contracts"
Cohesion: 0.08
Nodes (13): ByzWrite.Spikes.FontProbe, ByzWrite.Spikes.FontProbe.Models, ByzWrite.Spikes.FontProbe.Rendering, ByzWrite.Spikes.CatalogProbe.Models, ByzWrite.Infrastructure.Fonts, ByzWrite.Layout.Text, ByzWrite.Spikes.FontProbe.Export, ByzWrite.IntegrationTests.Fonts (+5 more)

### Community 66 - "IsonKeyMap"
Cohesion: 0.27
Nodes (3): IsonKeyMap, PaletteItems, IsonPaletteItem

### Community 67 - "ByzWrite.Application.Services"
Cohesion: 0.05
Nodes (20): ByzWrite.Application.Services, ByzWrite.Infrastructure.Pdf, ByzWrite.Core.Results, ByzWrite.Application.Logging, ByzWrite.Infrastructure.Recognition, ByzWrite.Infrastructure, ByzWrite.IntegrationTests, ByzWrite.Infrastructure.Logging (+12 more)

### Community 68 - "MainViewModel"
Cohesion: 0.01
Nodes (123): MainViewModel, ActiveAutosaveCoordinator, ActiveChantCount, ActiveChantName, ActiveClusterComponents, ActiveClusterLabel, ActiveDocumentId, ActiveInputController (+115 more)

### Community 70 - "byzwrite_core_results"
Cohesion: 0.10
Nodes (8): ByzWrite.IntegrationTests.Storage, ByzWrite.Application.Contracts, ByzWrite.UnitTests.Contracts, ByzWrite.Core.Contracts, ByzWrite.Layout.Preflight, ByzWrite.Core.Fonts, ByzWrite.Infrastructure.Storage, ByzWrite.Layout.Contracts

### Community 72 - "Fact"
Cohesion: 0.14
Nodes (6): ActiveParagraph, InMemoryClipboard, CurrentPayload, IntegrationSmokeTests, FreeTextModeTests, InternalClipboardTests

### Community 73 - "microsoft_extensions_dependencyinjection"
Cohesion: 0.15
Nodes (10): ByzWrite.Desktop.Input, ByzWrite.Desktop.Controls, ByzWrite.Desktop.Views, ByzWrite.Desktop.Services, ByzWrite.Desktop, ByzWrite.Desktop.ViewModels, ByzWrite.DesktopTests.Stubs, ByzWrite.DesktopTests (+2 more)

### Community 74 - "StyleId"
Cohesion: 0.05
Nodes (26): Obiectiv observabil, BookStyleModel, FreeTextStyleModel, BodyStyleId, DefaultColorPresets, DefaultStylePresets, EmphasisStyleId, HeadingStyleId (+18 more)

### Community 75 - "EditorShellController"
Cohesion: 0.11
Nodes (14): Obiectiv observabil, EditorMode, FreeText, Ison, Lyrics, Neume, EditorShellController, CurrentState (+6 more)

### Community 76 - "DefaultFontResolver"
Cohesion: 0.12
Nodes (7): DefaultFontResolver, CachedTextFontEntry, LoadDiagnostics, TextFontCacheKey, ShapingCacheKey, FontResolverTests, HarfBuzzTextShaperTests

### Community 77 - "CaretPosition"
Cohesion: 0.16
Nodes (4): CaretNavigator, ParagraphStopTable, ClipboardPlanner, CaretNavigatorTests

### Community 78 - "LoadedFontHandle"
Cohesion: 0.08
Nodes (13): LoadedProfileEntry, FontBinaryInspector, LoadedFontHandle, CacheKey, CmapMode, HbFace, HbFont, Identity (+5 more)

### Community 79 - "NotationCatalogLoader"
Cohesion: 0.04
Nodes (53): Context verificat, Obiectiv observabil, Scop, Task: S02.2 — Catalog și validatori, AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1 (+45 more)

### Community 80 - "SingleLineLayoutResult"
Cohesion: 0.10
Nodes (17): ParagraphLayoutResult, BlockId, BoundsPt, Diagnostics, HitTestIndex, MaxWidthPt, Rows, SingleLineLayoutResult (+9 more)

### Community 81 - "NotationFontProfile"
Cohesion: 0.07
Nodes (25): CmapMode, LegacyAscii, SymbolPua, Unicode, CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos (+17 more)

### Community 82 - "EditorShortcutMap"
Cohesion: 0.27
Nodes (3): EditorKeyChord, EditorShortcutMap, Preset

### Community 84 - "ClusterComposer.Compose"
Cohesion: 0.09
Nodes (26): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+18 more)

### Community 85 - "EditorSurfaceDrawOp"
Cohesion: 0.04
Nodes (32): Context verificat, Criterii de acceptare, Scop, Task: S03.5 — Preview, hit-test și randare headless PNG, DisplayListControl, DisplayList, DisplayListDrawOp, Bounds (+24 more)

### Community 86 - "Architecture"
Cohesion: 0.50
Nodes (4): ARCH-01 Component boundaries, ARCH-02 From input to save and recovery, ARCH-03 Derived data and asynchronous ownership, Architecture

### Community 87 - "DocumentLayoutEngine.PrepareToc"
Cohesion: 0.12
Nodes (10): ActiveTocBlock, LineLayout, BaselineYPt, BlockId, BoundsPt, GlyphRuns, LineIndex, PreparedToc (+2 more)

### Community 88 - "LocalRecoveryStore.SaveSnapshotAsync"
Cohesion: 0.08
Nodes (25): IRecoveryStore, RecoveryWriteRequest, Assets, BaseSavedRevision, Document, DocumentRevision, OriginalFileLastWriteUtc, OriginalFilePath (+17 more)

### Community 89 - "Diagnostic"
Cohesion: 0.05
Nodes (20): IPdfRasterizer, RasterizedPageResult, IProjectStore, ITranscriptionProvider, IProjectFileDialogService, ProjectFileDialogRequest, AvaloniaProjectFileDialogService, IPdfExporter (+12 more)

### Community 90 - "OperationId"
Cohesion: 0.07
Nodes (18): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.3 — Composition root și servicii, OperationId, BackendRuntimeRegistry, IBackendRuntimeRegistry (+10 more)

### Community 92 - "Task: S05.4 — Autosave și recovery"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S05.4 — Autosave și recovery

### Community 93 - "NeumeCluster"
Cohesion: 0.20
Nodes (11): VisualAdjustmentTarget, VisualAdjustmentTargetKind, ClusterBase, Component, Ison, Lyrics, SelectionClipboardAdjustmentsTests, FakeFontResolver (+3 more)

### Community 94 - "DecorationBlock"
Cohesion: 0.13
Nodes (14): ChapterBreakBlock, PagePolicy, StartsNewMusicSection, Title, ChapterPagePolicy, Inline, NextOddPage, NextPage (+6 more)

### Community 95 - "ByzWrite.Desktop.csproj"
Cohesion: 0.07
Nodes (38): Avalonia, Avalonia.Desktop, Avalonia.Fonts.Inter, Avalonia.Headless.XUnit, Avalonia.Themes.Fluent, AvaloniaUI.DiagnosticsSupport, CommunityToolkit.Mvvm, HarfBuzzSharp (+30 more)

### Community 96 - "LyricsEditState"
Cohesion: 0.11
Nodes (17): LyricsEditState, BlockId, CaretGraphemeOffset, ClusterId, DraftText, HasSelection, HasTargetCluster, Inactive (+9 more)

### Community 97 - "ByzWrite.Layout.Lines"
Cohesion: 0.09
Nodes (9): ByzWrite.Layout.Pagination, ByzWrite.Spikes.FontProbe.UI, ByzWrite.Infrastructure.Rendering, ByzWrite.IntegrationTests.Layout, ByzWrite.Spikes.InputProbe.UI, ByzWrite.Layout.Lines, ByzWrite.Layout.HitTesting, ByzWrite.UnitTests.Layout (+1 more)

### Community 98 - "EditorSurfaceControl"
Cohesion: 0.05
Nodes (30): EditorSurfaceControl, ActiveClusterIsonVisualState, CaretRectDip, DesiredVerticalXPt, ExplicitViewportDip, InputController, IsEndOfSectionIndicatorVisible, IsLyricsFieldVisible (+22 more)

### Community 99 - "ImageAssetImportData"
Cohesion: 0.15
Nodes (9): ImageAssetImportData, Content, DefaultHeightPt, DefaultWidthPt, FileName, MediaType, PixelHeight, PixelWidth (+1 more)

### Community 100 - "CompositionRoot.BuildServiceProvider"
Cohesion: 0.07
Nodes (12): InsertInlineOperation, BookStylesAndChaptersDesktopTests, CompositionStartupTests, DesktopSmokeTests, FreeTextModeDesktopTests, IsonModeDesktopTests, LyricsModeDesktopTests, MainWindowShellTests (+4 more)

### Community 101 - "PageLayout"
Cohesion: 0.12
Nodes (12): PageRenderCacheKey, PageLayout, Anchors, ContentBoundsPt, Fragments, Furniture, Images, Lines (+4 more)

### Community 102 - "PagedCaretNavigator"
Cohesion: 0.13
Nodes (9): PagedCaretLocation, PagedCaretNavigator, VisualRowEntry, PendingRequest, PageSettings, Snapshot, Task, Token (+1 more)

### Community 105 - "DocumentLayoutEngine.Layout"
Cohesion: 0.12
Nodes (11): LayoutExecutionMetrics, LayoutExecutionMode, Full, Incremental, PageFurnitureElement, PageFurnitureKind, Footer, Header (+3 more)

### Community 106 - "NotationCatalog"
Cohesion: 0.13
Nodes (9): AutosaveAndRecoveryTests, StubCatalogProvider, IsonModeTests, StubCatalogProvider, NeumeModeTests, StubCatalogProvider, ProjectSaveOpenSaveAsTests, StubCatalogProvider (+1 more)

### Community 107 - "PageSettings"
Cohesion: 0.14
Nodes (7): ILayoutEngine, PendingRequest, ChangeSet, PageSettings, Snapshot, Task, Token

### Community 108 - "CaretPosition"
Cohesion: 0.08
Nodes (27): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.1 — Tipurile de document (strict imutabile), Criterii de acceptare, CaretPosition, Affinity (+19 more)

### Community 109 - "MusicStyle"
Cohesion: 0.18
Nodes (11): MusicStyle, BasedOnStyleId, ClusterGapEm, FontProfileId, FontSizePt, Id, LyricsTextStyleId, Name (+3 more)

### Community 110 - "SignMapping"
Cohesion: 0.04
Nodes (48): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, ContextualCondition, AnchorRole, BaseSignIds, BaseWidthClass (+40 more)

### Community 111 - "DocumentLayoutEngine"
Cohesion: 0.16
Nodes (5): DocumentLayoutEngine, CachedPageRecord, LastExecutionMetrics, PreparedBlock, IsFlowableContent

### Community 112 - "PageBreakBlock"
Cohesion: 0.36
Nodes (4): PageBreakBlock, TocLayoutEngineTests, FakeGlyphMetrics, FakeTextShaper

### Community 113 - "ProjectDocumentWorkspace"
Cohesion: 0.07
Nodes (28): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S05.2 — Save/Open/Save As, Context verificat, Criterii de acceptare, Scop (+20 more)

### Community 114 - "ProjectManifest"
Cohesion: 0.04
Nodes (58): Obiectiv observabil, DocumentFontReferenceCollector, DocumentResourceReport, Assets, CanExportAsIdentical, Diagnostics, Fonts, HasFontHashOrVersionMismatch (+50 more)

### Community 115 - "UndoRedoHistory"
Cohesion: 0.16
Nodes (10): UndoEntry, UndoRedoHistory, CanRedo, CanUndo, RedoCount, TotalEstimatedMemoryBytes, UndoCount, Observed evidence (+2 more)

### Community 116 - "PageAnchorKind"
Cohesion: 0.22
Nodes (9): PageAnchorKind, Block, ChapterBreak, Decoration, Heading, Martyria, MusicCluster, PageBreak (+1 more)

### Community 117 - "HitTestKind"
Cohesion: 0.22
Nodes (9): HitTestKind, InlineImage, Ison, Lyrics, Martyria, NeumeCluster, NeumeComponent, None (+1 more)

### Community 119 - "Observed evidence"
Cohesion: 0.27
Nodes (4): AvaloniaInputMapper, Observed evidence, S04.1 — Controller de input și caret, Verification

### Community 120 - "Result.Ok"
Cohesion: 0.04
Nodes (25): Obiectiv observabil, IImageAssetLoader, Result, ILoadedFontProvider, SkiaImageAssetLoader, FontIdentity, IFontResolver, LoadDiagnostics (+17 more)

### Community 121 - "Diagnostic"
Cohesion: 0.24
Nodes (5): Diagnostic, Code, Message, Severity, SourceId

### Community 122 - "NotationFontProfile"
Cohesion: 0.03
Nodes (64): CmapMode, LegacyAscii, SymbolPua, Unicode, CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos (+56 more)

### Community 123 - "MainViewModel.MainViewModel"
Cohesion: 0.21
Nodes (3): AvaloniaUiThreadDispatcher, IUiThreadDispatcher, SynchronizationContextUiDispatcher

### Community 124 - "BookDocument.CreateBook"
Cohesion: 0.23
Nodes (5): BookStylesAndChaptersTests, FakeFontResolver, LoadDiagnostics, FakeGlyphMetrics, FakeTextShaper

### Community 125 - "CaretNavigatorTests.ResolveCaretRectPt_returns_monotonically_increasing_x_across_graphemes_and_cluster"
Cohesion: 0.18
Nodes (4): PointPt, Zero, EditorSurfaceControlTests, StubCatalogProvider

### Community 126 - "ClipboardFragment"
Cohesion: 0.12
Nodes (11): ClipboardFragment, Blocks, FormatVersion, PlainTextFallback, ReferencedAssets, ReferencedMusicStyles, ReferencedParagraphStyles, ReferencedTextStyles (+3 more)

### Community 127 - "FontResolverOptions"
Cohesion: 0.22
Nodes (7): FontResolverOptions, AdditionalFontSearchDirectories, DefaultFallbackNotationProfileId, FallbackTextFontFamilies, FontsDirectory, ProfilesDirectory, StubCatalogProvider

### Community 128 - "IFontResolver"
Cohesion: 0.15
Nodes (10): Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.2 — Text shaping (HarfBuzz), ShapingCacheStatistics, TextShaperOptions, MaxCacheEntries, Observed evidence (+2 more)

### Community 129 - "IAudioBackendService"
Cohesion: 0.20
Nodes (5): ByzWrite.Infrastructure.Audio, IAudioBackendService, SoundFlowAudioBackendService, CompositionRootTests, StubAudioBackendService

### Community 130 - "TextStyleProperty"
Cohesion: 0.20
Nodes (10): TextStyleProperty, All, ColorHex, FontFamily, FontSizePt, IsBold, IsItalic, IsUnderline (+2 more)

### Community 131 - "ClusterComposer.Compose"
Cohesion: 0.14
Nodes (9): GuideLine, MeasuredInlineItem, PositionedGlyphRun, ProbeSummary, ComponentSpec, ComposedCluster, ProbeClusterSpec, ProbeSceneBuilder (+1 more)

### Community 132 - "SemanticVersion"
Cohesion: 0.06
Nodes (22): ContractVersions, SchemaVersionClassification, Future, Invalid, LegacyMigratable, LegacyUnsupported, Supported, MigratedJsonPayload (+14 more)

### Community 133 - "CatalogSignEntry"
Cohesion: 0.04
Nodes (55): CatalogSignEntry, AllowedAnchorRoles, Category, Compatibility, DefaultShortcut, EzReference, MinimalPlaybackHint, NameEl (+47 more)

### Community 134 - "BackendRuntimeInfo"
Cohesion: 0.17
Nodes (5): BackendRuntimeInfo, IFontAssetDiscoveryService, IPdfRuntimeService, HarfBuzzFontAssetDiscoveryService, SkiaPdfRuntimeService

### Community 135 - "LayoutFullFallbackReason"
Cohesion: 0.11
Nodes (14): LayoutFullFallbackReason, BaseRevisionMismatch, DocumentAssetsChanged, DocumentChanged, DocumentStylesChanged, FontOrResourceChanged, GlobalOrUnclassifiedChange, MissingChangeSet (+6 more)

### Community 136 - "TextBreakScanner"
Cohesion: 0.31
Nodes (3): TextBreakScanner, GraphemeInfo, TextBreakSegment

### Community 137 - "ParagraphStyleProperty"
Cohesion: 0.20
Nodes (10): ParagraphStyleProperty, Alignment, All, DefaultMusicStyleId, DefaultTextStyleId, FirstLineIndentPt, LineHeightMultiplier, None (+2 more)

### Community 138 - "EditorInputSurface"
Cohesion: 0.14
Nodes (7): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.5 — Input și taste, EditorInputSurface

### Community 139 - "PdfRasterProbe.cs"
Cohesion: 0.20
Nodes (4): ByzWrite.Spikes.PlatformProbe, PdfRasterProbe, PdfRasterReport, Program

### Community 140 - "CaretNavigatorTests.ResolveCaretRectPt_returns_monotonically_increasing_x_across_graphemes_and_cluster"
Cohesion: 0.10
Nodes (17): RectPt, Bottom, Left, Right, Top, SizePt, Empty, MeasuredClusterResult (+9 more)

### Community 141 - "App"
Cohesion: 0.15
Nodes (4): App, Services, Program, TestAppBuilder

### Community 142 - "BookDocument.CreateEmpty"
Cohesion: 0.16
Nodes (3): Obiectiv observabil, EditorSessionTests, LyricsModeTests

### Community 143 - "BlockId"
Cohesion: 0.03
Nodes (42): ActiveParagraphAlignment, ActiveTextStyle, ChapterOutline, PreviewDocument, FreeTextEditPlanner, TextRunSlice, FreeTextStylePlan, StyledTextInsertPlan (+34 more)

### Community 144 - "Decisions"
Cohesion: 0.25
Nodes (8): ADR-001 Platform dependencies, ADR-002 Oversize line content, ADR-003 Restricted fonts in exported PDF, ADR-004 Recognition experiment data, ADR-005 Extended musical rules, ADR-006 Recognition provider and rollout, ADR-007 Release audience and Mac coverage, Decisions

### Community 145 - "ChangeSet"
Cohesion: 0.17
Nodes (9): ChangeSet, AffectedAssetIds, AffectedBlockIds, AffectedInlineIds, AffectedSectionIds, AffectedStyleIds, BaseRevision, Flags (+1 more)

### Community 146 - "PageViewportLayoutOptions"
Cohesion: 0.31
Nodes (4): PageViewportLayoutOptions, PageGapPt, ViewportPaddingPt, PageViewportIndexTests

### Community 147 - "NotationCatalog"
Cohesion: 0.05
Nodes (35): ITranscriptionImporter, TranscriptionImportResult, TranscriptionImportTransactionResult, TranscriptionImporter, NotationCatalog, CatalogId, CatalogVersion, Description (+27 more)

### Community 148 - "FlowParagraph"
Cohesion: 0.20
Nodes (11): DocumentBlock, Id, FlowParagraph, Alignment, HeadingLevel, Inlines, KeepWithNext, ParagraphStyleId (+3 more)

### Community 149 - "ShapedTextResult"
Cohesion: 0.14
Nodes (12): Context verificat, Criterii de acceptare, Scop, Task: S03.1 — Resolver de fonturi, Context verificat, ITextShaper, ResolvedFontRef, ShapedTextResult (+4 more)

### Community 150 - "3. Politici și algoritmi"
Cohesion: 0.22
Nodes (8): 1. Contracte între module, 2. Tipuri comune, 3.1 Layout, 3.2 Audiție și pornire din mijloc, 3.3 AI, 3.4 Persistență, 3. Politici și algoritmi, Contracte și politici de execuție — ByzWrite

### Community 151 - "ResolvedNotationProfile"
Cohesion: 0.08
Nodes (23): HashVerificationStatus, FileMissing, Mismatch, NotDeclared, Verified, NotationFallbackMode, DiagnosticPlaceholder, None (+15 more)

### Community 152 - "SpecimenRenderer.RenderMinimalSpecimen"
Cohesion: 0.26
Nodes (3): SpecimenGlyphRun, SpecimenRenderer, SpecimenRenderResult

### Community 154 - "Acceptance and requirement coverage"
Cohesion: 0.33
Nodes (6): Acceptance and requirement coverage, Edge-case routing, Legacy task trace, Milestones, Performance and launch scope, Requirements

### Community 155 - "MusicStyleProperty"
Cohesion: 0.22
Nodes (9): MusicStyleProperty, All, ClusterGapEm, FontProfileId, FontSizePt, LyricsTextStyleId, None, PrimaryColorHex (+1 more)

### Community 156 - "LyricsAttachment"
Cohesion: 0.14
Nodes (13): SignComponent, AnchorRole, Id, SemanticRole, SignId, LyricsAttachment, Language, Text (+5 more)

### Community 157 - "Contracts"
Cohesion: 0.33
Nodes (6): Contracts, CT-01 Editing and change notification, CT-02 Layout, display and overflow, CT-03 Package, resource and export, CT-04 Playback, CT-05 Imports and recognition

### Community 158 - "FileDialogsAndPersistenceDesktopTests.Legacy_migration_and_future_incomplete_archive_errors_work_safely_in_MainWindow"
Cohesion: 0.31
Nodes (4): FileDialogsAndPersistenceDesktopTests, QueuedProjectFileDialogService, OpenPickCount, SavePickCount

### Community 159 - "Diagnostic"
Cohesion: 0.04
Nodes (50): Obiectiv observabil, Obiectiv observabil, Obiectiv observabil, Obiectiv observabil, Obiectiv observabil, Criterii de acceptare, Obiectiv observabil, EditorSession (+42 more)

### Community 160 - "S04 — Four editor modes and interactions"
Cohesion: 0.50
Nodes (4): Observed baseline, S04 — Four editor modes and interactions, Stage gate and follow-up, Tasks

### Community 161 - "DocumentRevision"
Cohesion: 0.13
Nodes (8): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.4 — Tranzacții de editare (`DocumentReducer` + `EC01–EC09`), DocumentRevision, Initial, Value

### Community 162 - "EditorSurfaceControl.RenderPaged"
Cohesion: 0.19
Nodes (7): PageDrawSlice, PagedSurfaceDrawOp, Bounds, Painter, Slices, Snapshot, ZoomFactor

### Community 163 - "Edge cases"
Cohesion: 0.50
Nodes (4): EC14 Background layout, EC15 Editing during playback, EC17 Unfit geometry, Edge cases

### Community 164 - "VisualOverrides"
Cohesion: 0.13
Nodes (12): Context verificat, Criterii de acceptare, Scop, Task: S05.1 — Serializare versionată (`.psbook`: `document.json`, `manifest.json`, resurse), VisualOverrides, BaseOffsetEm, ComponentOverrides, ExtraSpaceAfterEm (+4 more)

### Community 165 - "ByzWrite planning migration report"
Cohesion: 0.33
Nodes (6): ByzWrite planning migration report, Code and evidence discrepancies, Decisions and sequencing, Outcome, Priorities, Verification

### Community 167 - "IsonPaletteModel.cs"
Cohesion: 0.29
Nodes (6): IsonNavigationOutcome, Moved, NoClusterInSection, ReachedEndOfSection, ReachedStartOfSection, IsonNavigationResult

### Community 168 - "Result.Fail"
Cohesion: 0.17
Nodes (4): LineRenderOptions, PageRenderOptions, SkiaDisplayListRenderer, CacheEntry

### Community 169 - "DocumentLayoutEngine.PaginateBlocksPass"
Cohesion: 0.11
Nodes (14): DisplayImageCommand, DisplayImageKind, DecorationBlock, InlineImage, PageAnchor, TocEntryLayout, PageBuilder, Anchors (+6 more)

### Community 170 - "ByzWrite"
Cohesion: 0.50
Nodes (4): ByzWrite, Product, References, Roadmap

### Community 171 - "Obiectiv observabil"
Cohesion: 0.29
Nodes (5): Context verificat, Criterii de acceptare, Scop, Task: S03.3 — Compoziție de cluster + Golden Tests geometrice, INotationMetrics

### Community 172 - "VisualAdjustmentTarget"
Cohesion: 0.27
Nodes (3): VisualAdjustmentHelper, VisualDragPreviewState, ActiveClusterComponentItem

### Community 173 - "BookStyleModel.GetMusicStyleOptions"
Cohesion: 0.15
Nodes (12): BookParagraphStyleOption, BookStyleCategory, Body, Custom, Heading, Music, Rubric, ParagraphAlignment (+4 more)

### Community 175 - "REM.8 — Expose compatible music and text font selection"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, REM.8 — Expose compatible music and text font selection, Requirements, Scope limits

### Community 176 - "ImmutableArrayEquality.Normalize"
Cohesion: 0.03
Nodes (48): EzReference, Character, CharCode, ContextualChars, SubFontId, VerifiedInProbe, MinimalPlaybackHint, BeatsDelta (+40 more)

### Community 177 - "S06.1 — Break mixed paragraphs into deterministic visual rows"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S06.1 — Break mixed paragraphs into deterministic visual rows, Scope limits

### Community 178 - "EditorInputDispatchOutcome"
Cohesion: 0.33
Nodes (6): EditorInputDispatchOutcome, DeferredAltGr, DeferredToIme, Handled, RejectedWithDiagnostic, Unhandled

### Community 179 - "TestHarness"
Cohesion: 0.13
Nodes (10): CountingFakeGlyphMetrics, CallCount, CountingFakeTextShaper, CallCount, OnShapeCall, TestHarness, Engine, FontResolver (+2 more)

### Community 180 - "UndoData"
Cohesion: 0.28
Nodes (7): UndoData, Description, IsTypingCoalesceable, PreviousDocument, SelectionAfter, SelectionBefore, UndoRedoHistoryTests

### Community 181 - "PageSettings"
Cohesion: 0.15
Nodes (12): PageSettings, BottomMarginPt, DefaultA4, FooterTemplate, HeaderTemplate, HeightPt, InnerMarginPt, MirrorMargins (+4 more)

### Community 182 - "PerformanceEvent"
Cohesion: 0.20
Nodes (7): PerformanceEvent, PerformanceVoice, Ison, Melody, RationalBeat, Denominator, Numerator

### Community 183 - "Modelul documentului — ByzWrite"
Cohesion: 0.33
Nodes (5): 1. Structură semantică (tipuri imutabile), 2. Paragraf mixt și secțiune muzicală, 3. Ancore, selecție și editare, 4. Fonturi și poziționare, Modelul documentului — ByzWrite

### Community 184 - "S07.4 — Export the editor’s vector page display list"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S07.4 — Export the editor’s vector page display list, Scope limits

### Community 185 - "decisions.md"
Cohesion: 0.05
Nodes (37): S11 — Measure and choose a recognition approach, Shared constraints, Stage gate, Tasks, Acceptance and verification, Code context, REM.1 — Complete the provenance-backed author corpus inventory, Requirements (+29 more)

### Community 187 - "3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)"
Cohesion: 0.12
Nodes (16): 1. Legenda statusului pe 4 axe, 2. Corecturi de denumire față de proba experimentală `S00.2`, 3.1 Semne de interval de bază (`IntervalBase` — 10 semne), 3.2 Semne de interval compuse (`IntervalCompound` — 6 semne), 3.3 Semne temporale (`TimeSign` — 7 semne), 3.4 Semne calitative (`QualitySign` — 5 semne), 3.5 Ftorale (`Fthora` — 4 semne), 3.6 Mărturii (`Martyria` — 7 semne) (+8 more)

### Community 188 - "ActiveIsonStatus"
Cohesion: 0.20
Nodes (10): ActiveIsonStatus, ActiveIsonStatus, Empty, IsonLocalMarkerState, None, Set, Stop, Observed evidence (+2 more)

### Community 189 - "S12.5 — Distribute the experimentally selected provider"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S12.5 — Distribute the experimentally selected provider, Scope limits

### Community 190 - "LineFragment"
Cohesion: 0.07
Nodes (28): LineHitTester, LineHitTestResult, LyricsAnchorResolver, ViewportCoordinateTransform, LineFragment, AdvanceWidthPt, AssetId, BaseSignId (+20 more)

### Community 191 - "LayoutSnapshot"
Cohesion: 0.09
Nodes (15): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.3 — Contracte C#/JSON, PerformanceTimeline, Diagnostics, Events (+7 more)

### Community 192 - "S14.5 — Verify and freeze the release candidate"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S14.5 — Verify and freeze the release candidate, Scope limits

### Community 195 - "SelectionRemap"
Cohesion: 0.20
Nodes (7): DocumentEditResult, SelectionRemap, SelectionAfter, SplitRightInlineIds, Observed evidence, S02.4 — Tranzacții de editare, Verification

### Community 196 - "LayoutSnapshot"
Cohesion: 0.20
Nodes (9): LayoutSnapshot, Diagnostics, FontProfileVersions, HitTestIndex, Pages, Revision, TocConverged, TocEntries (+1 more)

### Community 197 - "ByzWrite.Core.Documents"
Cohesion: 0.08
Nodes (15): ByzWrite.UnitTests.Fonts, ByzWrite.Infrastructure.Catalog, ByzWrite.UnitTests.Editing, ByzWrite.Core.Catalog, ByzWrite.Core.Validation, ByzWrite.Desktop.Resources, ByzWrite.Core.Documents, ByzWrite.Application.Editing (+7 more)

### Community 198 - "ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio"
Cohesion: 0.22
Nodes (9): 1. Context, 2. Decision Summary, 3. Mandatory Invariant: Unified Shaping (Editor = PDF), 4. Exact APIs Consumed, 5. Native Assets & Supported Platforms Matrix, 6. Licensing Audit, 7. Rejected Alternatives, 8. Verification Evidence (+1 more)

### Community 203 - "Task: S04.3 — Lyrics Mode"
Cohesion: 0.50
Nodes (3): Context verificat, Scop, Task: S04.3 — Lyrics Mode

### Community 204 - "S03 — Font resolution and mixed rows"
Cohesion: 0.50
Nodes (4): Observed baseline, S03 — Font resolution and mixed rows, Stage gate and follow-up, Tasks

### Community 205 - "SingleLineLayoutEngine"
Cohesion: 0.14
Nodes (11): DisplayGlyph, DisplayGlyphRun, BlockId, BoundsPt, ColorHex, Font, Glyphs, InlineId (+3 more)

### Community 206 - "DecorationsAndPageFurnitureDesktopTests.Decorations_odd_even_margins_and_running_furniture_survive_save_move_reopen_and_render_image"
Cohesion: 0.36
Nodes (5): DecorationsAndPageFurnitureDesktopTests, FakeFileDialogService, NextImagePath, NextOpenPath, NextSavePath

### Community 207 - "S05 — Portable persistence and recovery"
Cohesion: 0.50
Nodes (4): Observed baseline, S05 — Portable persistence and recovery, Stage gate and follow-up, Tasks

### Community 208 - "DocumentLayoutEngine.CaptureResourceFingerprint"
Cohesion: 0.09
Nodes (5): ResolvedNotationProfileEntry, ResolvedResourceFingerprint, ResolvedSubFontEntry, ResolvedTextFontEntry, TextFontRequestKey

### Community 209 - "NeumePaletteGroup"
Cohesion: 0.25
Nodes (8): NeumePaletteGroup, Fthora, IntervalBase, IntervalCompound, Martyria, MeasureAndBreath, QualitySign, TimeSign

### Community 210 - "REM.3 — Stabilize the S05 recovery freshness regression"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, REM.3 — Stabilize the S05 recovery freshness regression, Requirements

### Community 211 - "PerformanceTimeline.cs"
Cohesion: 0.29
Nodes (3): ByzWrite.Playback.Contracts, IScoreInterpreter, ScoreInterpretationOptions

### Community 212 - "Task: S01.4 — CI Windows și macOS (build + teste headless)"
Cohesion: 0.33
Nodes (5): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.4 — CI Windows și macOS (build + teste headless)

### Community 213 - "REM.4 — Make recovery package and metadata publication interruption-safe"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, REM.4 — Make recovery package and metadata publication interruption-safe, Requirements

### Community 214 - "S10 — Select and prepare a PDF or image passage"
Cohesion: 0.50
Nodes (4): S10 — Select and prepare a PDF or image passage, Shared constraints, Stage gate, Tasks

### Community 215 - "S07 — Finish a book and export matching PDF"
Cohesion: 0.50
Nodes (4): S07 — Finish a book and export matching PDF, Shared constraints, Stage gate, Tasks

### Community 216 - "S08 — Listen to melody and ison"
Cohesion: 0.50
Nodes (4): S08 — Listen to melody and ison, Shared constraints, Stage gate, Tasks

### Community 217 - "REM.6 — Collect Windows and Mac feasibility and M1 evidence"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, REM.6 — Collect Windows and Mac feasibility and M1 evidence, Requirements

### Community 218 - "ReflowRange"
Cohesion: 0.29
Nodes (5): ReflowRange, EndBlockId, Full, FullDocument, StartBlockId

### Community 219 - "S07.1 — Apply reusable book styles and separate chapters from chants"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S07.1 — Apply reusable book styles and separate chapters from chants

### Community 220 - "S07.2 — Lay out decorations and running page furniture"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S07.2 — Lay out decorations and running page furniture

### Community 221 - "S13 — Harden the integrated editor for release"
Cohesion: 0.50
Nodes (4): S13 — Harden the integrated editor for release, Shared constraints, Stage gate, Tasks

### Community 222 - "S14 — Package and demonstrate the thesis release"
Cohesion: 0.50
Nodes (4): S14 — Package and demonstrate the thesis release, Shared constraints, Stage gate, Tasks

### Community 223 - "S07.3 — Generate and stabilize an optional table of contents"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S07.3 — Generate and stabilize an optional table of contents

### Community 224 - "S12 — Review and insert recognition as editable notation"
Cohesion: 0.50
Nodes (4): S12 — Review and insert recognition as editable notation, Shared constraints, Stage gate, Tasks

### Community 225 - "S07.5 — Prove book authoring, reopen and PDF fidelity"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S07.5 — Prove book authoring, reopen and PDF fidelity

### Community 227 - "S06.2 — Paginate wrapped rows with A4 geometry"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S06.2 — Paginate wrapped rows with A4 geometry, Scope limits

### Community 228 - "S06.4 — Compute incremental pagination equivalent to full layout"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S06.4 — Compute incremental pagination equivalent to full layout, Scope limits

### Community 229 - "Task: S04.6 — Selecție, clipboard și ajustări"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S04.6 — Selecție, clipboard și ajustări

### Community 230 - "S09.3 — Apply approved martyria and fthora context rules"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S09.3 — Apply approved martyria and fthora context rules

### Community 231 - "S01.1 — Soluție, reguli de build și teste de arhitectură"
Cohesion: 0.67
Nodes (3): Observed evidence, S01.1 — Soluție, reguli de build și teste de arhitectură, Verification

### Community 232 - "S01.4 — CI Windows și macOS (build + teste headless)"
Cohesion: 0.67
Nodes (3): Observed evidence, S01.4 — CI Windows și macOS (build + teste headless), Verification

### Community 233 - "S08.1 — Compile the minimal musical catalog into a timeline"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S08.1 — Compile the minimal musical catalog into a timeline

### Community 234 - "S08.2 — Synthesize two PCM voices and output and dispose cleanly"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S08.2 — Synthesize two PCM voices and output and dispose cleanly

### Community 235 - "S08.3 — Control playback and follow the sample clock"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S08.3 — Control playback and follow the sample clock

### Community 236 - "S08.4 — Start playback from a selected neume with prior context"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S08.4 — Start playback from a selected neume with prior context

### Community 237 - "S08.5 — Stop on semantic edits and handle audio loss"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S08.5 — Stop on semantic edits and handle audio loss

### Community 238 - "S06.6 — Publish only current page-layout results"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S06.6 — Publish only current page-layout results, Scope limits

### Community 239 - "S09.2 — Convert degrees and registers through scale profiles"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S09.2 — Convert degrees and registers through scale profiles

### Community 240 - "S09 — Validate extended musical interpretation"
Cohesion: 0.50
Nodes (4): S09 — Validate extended musical interpretation, Shared constraints, Stage gate, Tasks

### Community 241 - "S10.2 — Preview original photos and clipboard snippets"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S10.2 — Preview original photos and clipboard snippets

### Community 242 - "S09.5 — Publish editing versus playback coverage and prove seek"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S09.5 — Publish editing versus playback coverage and prove seek

### Community 243 - "S10.1 — Preview PDF pages on demand"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S10.1 — Preview PDF pages on demand

### Community 247 - "REM.5 — Enforce the existing Desktop composition dependency rule"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, REM.5 — Enforce the existing Desktop composition dependency rule, Requirements

### Community 253 - "S10.3 — Map a selected rectangle to source pixels consistently"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S10.3 — Map a selected rectangle to source pixels consistently

### Community 255 - "S10.4 — Prepare reproducible crop and optional photo correction"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S10.4 — Prepare reproducible crop and optional photo correction

### Community 257 - "S12.6 — Prove the full editable transcription journey"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S12.6 — Prove the full editable transcription journey

### Community 258 - "S13.1 — Measure repeatable editor, layout, seek and export baselines"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S13.1 — Measure repeatable editor, layout, seek and export baselines

### Community 259 - "S13.2 — Improve measured hotspots without layout drift"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S13.2 — Improve measured hotspots without layout drift

### Community 260 - "S13.3 — Prove integrated concurrency and failure recovery"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S13.3 — Prove integrated concurrency and failure recovery

### Community 261 - "S13.4 — Validate cross-platform keyboard editing and accessibility"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S13.4 — Validate cross-platform keyboard editing and accessibility

### Community 262 - "S13.5 — Pilot a real chant and book excerpt with the author"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S13.5 — Pilot a real chant and book excerpt with the author

### Community 263 - "S14.1 — Create installable Windows and Mac release packages"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S14.1 — Create installable Windows and Mac release packages

### Community 264 - "S14.2 — Validate signing for the chosen distribution audience"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S14.2 — Validate signing for the chosen distribution audience

### Community 265 - "S14.3 — Run the final frozen evaluation"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S14.3 — Run the final frozen evaluation

### Community 266 - "S14.4 — Document and demonstrate the delivered thesis workflow"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S14.4 — Document and demonstrate the delivered thesis workflow

### Community 268 - "S01.2 — Fereastra aplicației"
Cohesion: 0.67
Nodes (3): Observed evidence, S01.2 — Fereastra aplicației, Verification

### Community 273 - "S01 — Solution, shell and CI"
Cohesion: 0.50
Nodes (4): Observed baseline, S01 — Solution, shell and CI, Stage gate and follow-up, Tasks

### Community 274 - "S02 — Immutable semantic model and transactions"
Cohesion: 0.50
Nodes (4): Observed baseline, S02 — Immutable semantic model and transactions, Stage gate and follow-up, Tasks

### Community 276 - "S10.5 — Capture a region-only request and stable insertion bookmark"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S10.5 — Capture a region-only request and stable insertion bookmark

### Community 277 - "S06 — Wrap and paginate long scores"
Cohesion: 0.50
Nodes (4): S06 — Wrap and paginate long scores, Shared constraints, Stage gate, Tasks

### Community 278 - "LyricsNavigationOutcome"
Cohesion: 0.50
Nodes (4): LyricsNavigationOutcome, Moved, NoClusterInSection, ReachedEndOfSection

### Community 281 - "S06.3 — Render viewport pages with bounded overscan"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S06.3 — Render viewport pages with bounded overscan

### Community 282 - "S06.5 — Navigate the paged editor through normal input"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S06.5 — Navigate the paged editor through normal input

### Community 283 - "S09.1 — Approve reference rules for extended interpretation"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S09.1 — Approve reference rules for extended interpretation

### Community 284 - "PlacementMode"
Cohesion: 0.33
Nodes (6): PlacementMode, Advance, AnchorToBase, BackstrikeFromBaseEnd, BackstrikeFromBaseOrigin, OpenTypeMark

### Community 285 - "S09.4 — Interpret rhythmic signs and compound note groups"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S09.4 — Interpret rhythmic signs and compound note groups

### Community 286 - "UndoHistoryOptions"
Cohesion: 0.33
Nodes (5): UndoHistoryOptions, MaxCoalescedCharacters, MaxEntries, MaxEstimatedMemoryBytes, TypingCoalesceWindow

### Community 287 - "ChangeFlags"
Cohesion: 0.33
Nodes (6): ChangeFlags, Assets, Layout, None, Semantic, Styles

### Community 288 - "LineFragmentKind"
Cohesion: 0.33
Nodes (6): LineFragmentKind, InlineImage, Martyria, NeumeCluster, SoftLineBreak, TextRun

### Community 290 - "MutableFakeFontResolver"
Cohesion: 0.33
Nodes (4): MutableFakeFontResolver, CurrentProfile, LoadDiagnostics, TextFontVersion

### Community 302 - "Task: S01.2 — Fereastra aplicației"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S01.2 — Fereastra aplicației

### Community 303 - "S12.1 — Manage cancellable recognition jobs"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S12.1 — Manage cancellable recognition jobs

### Community 304 - "S12.2 — Validate proposals while retaining unresolved recognition"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S12.2 — Validate proposals while retaining unresolved recognition

### Community 305 - "S12.3 — Review and correct a proposal beside the source"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S12.3 — Review and correct a proposal beside the source

### Community 306 - "S12.4 — Insert reviewed notation with one semantic transaction"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S12.4 — Insert reviewed notation with one semantic transaction

### Community 307 - "REM — Protect the implemented baseline"
Cohesion: 0.67
Nodes (3): Gate, REM — Protect the implemented baseline, Tasks by priority

### Community 308 - "Task: S02.5 — Istoric Undo/Redo"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S02.5 — Istoric Undo/Redo

### Community 312 - "Task: S04.2 — Neume Mode"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S04.2 — Neume Mode

### Community 319 - "Task: S02.6 — Clipboard intern"
Cohesion: 0.50
Nodes (3): Context verificat, Scop, Task: S02.6 — Clipboard intern

### Community 322 - "BookOutline.cs"
Cohesion: 0.50
Nodes (3): BookOutlineEntryKind, ChapterBreak, Heading

## Knowledge Gaps
- **1598 isolated node(s):** `Moved`, `ReachedEndOfSection`, `NoClusterInSection`, `SessionId`, `CurrentSnapshot` (+1593 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 2479 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **66 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Status implementare — ByzWrite` connect `Status implementare — ByzWrite` to `IFontResolver`, `SemanticVersion`, `UiStrings`, `BlockId`, `MartyriaNode`, `migration-report.md`, `RecoverySnapshotMetadata`, `NotationCatalog`, `ChangeSet`, `DocumentStyles`, `ProbeDisplayList`, `LineLayout`, `Regex`, `ProbeTextInputMethodClient`, `MixedDocumentFixture.Create`, `Diagnostic`, `DocumentRevision`, `Result.Fail`, `EditorInputController`, `PsbookProjectStore`, `NeumeKeyMap`, `HarfBuzzTextShaper`, `ComposedCluster`, `UndoData`, `ClusterComposer.Compose`, `Diagnostic.Error`, `ActiveIsonStatus`, `TranscriptionJsonCodec.ParseLines`, `DocumentSelection.Collapsed`, `LineFragment`, `MusicSection`, `LayoutSnapshot`, `IsonKeyMap`, `SelectionRemap`, `MainViewModel`, `JsonElement`, `LayoutSnapshot`, `Fact`, `StyleId`, `DefaultFontResolver`, `CaretPosition`, `LoadedFontHandle`, `NotationCatalogLoader`, `SingleLineLayoutEngine`, `SingleLineLayoutResult`, `EditorShortcutMap`, `EditorSurfaceDrawOp`, `LocalRecoveryStore.SaveSnapshotAsync`, `Diagnostic`, `OperationId`, `DecorationBlock`, `LyricsEditState`, `EditorSurfaceControl`, `LyricsOverlayRenderer`, `LineHitTester.ResolveCaretRectPt`, `CaretPosition`, `ProjectDocumentWorkspace`, `ProjectManifest`, `UndoRedoHistory`, `Observed evidence`, `Result.Ok`, `ClipboardFragment`?**
  _High betweenness centrality (0.165) - this node is a cross-community bridge._
- **Are the 19 inferred relationships involving `MainViewModel` (e.g. with `Obiectiv observabil` and `Obiectiv observabil`) actually correct?**
  _`MainViewModel` has 19 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Moved`, `ReachedEndOfSection`, `NoClusterInSection` to the rest of the system?**
  _1598 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Stage 11 — Recunoaștere AI: evaluare și alegerea abordării` be split into smaller, more focused modules?**
  _Cohesion score 0.09523809523809523 - nodes in this community are weakly interconnected._
- **Why does `MainViewModel` connect `MainViewModel` to `BlockId`, `RecoverySnapshotMetadata`, `RelayCommand`, `LyricsAttachment`, `Status implementare — ByzWrite`, `Diagnostic`, `DocumentLayoutEngine.PaginateBlocksPass`, `VisualAdjustmentTarget`, `MainViewModel.DetachActiveSession`, `PsbookProjectStore`, `InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure`, `ProjectAssetPayload`, `Diagnostic.Error`, `ChantSectionSummary`, `PagedLayoutCoordinator`, `TranscriptionJsonCodec.ParseLines`, `MusicSection`, `BookStyleModel.GetMusicStyleOptions`, `PagedLayoutPublicationDesktopTests.MainViewModel_publishes_only_latest_result_handles_same_revision_race_session_replace_and_current_failure`, `LayoutSnapshot`, `ByzWrite.Core.Documents`, `Fact`, `StyleId`, `EditorShellController`, `SingleLineLayoutEngine`, `DecorationsAndPageFurnitureDesktopTests.Decorations_odd_even_margins_and_running_furniture_survive_save_move_reopen_and_render_image`, `EditorShortcutMap`, `MainWindow`, `LocalRecoveryStore.SaveSnapshotAsync`, `Diagnostic`, `OperationId`, `EditorSurfaceControl`, `CompositionRoot.BuildServiceProvider`, `NotationCatalog`, `PageSettings`, `ProjectDocumentWorkspace`, `ProjectManifest`, `Result.Ok`, `MainViewModel.MainViewModel`, `CaretNavigatorTests.ResolveCaretRectPt_returns_monotonically_increasing_x_across_graphemes_and_cluster`?**
  _High betweenness centrality (0.131) - this node is a cross-community bridge._
- **Are the 70 inferred relationships involving `EditorSession` (e.g. with `Obiectiv observabil` and `Obiectiv observabil`) actually correct?**
  _`EditorSession` has 70 INFERRED edges - model-reasoned connections that need verification._
- **Should `Stage 05 — Salvare, recuperare și proiecte portabile` be split into smaller, more focused modules?**
  _Cohesion score 0.10526315789473684 - nodes in this community are weakly interconnected._