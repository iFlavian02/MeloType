# Graph Report - ByzWrite  (2026-12-27)

## Corpus Check
- 508 files · ~298,871 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 22 file(s) not represented in the graph (top: .axaml 6, .TTF 4, .props 4)

## Summary
- 6889 nodes · 21618 edges · 311 communities (246 shown, 65 thin omitted)
- Extraction: 85% EXTRACTED · 15% INFERRED · 0% AMBIGUOUS · INFERRED: 3332 edges (avg confidence: 0.87)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `e96411c6`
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
- Result
- PLAN.md
- RecoverySnapshotMetadata
- DocumentSnapshot
- LoadedFont
- EditorMode
- DocumentStyles
- PageViewportIndex
- ProbeDisplayList
- ProjectManifest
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
- DocumentReducer.Apply
- InputProbeController.HandleKeyDown
- DocumentMetadata
- EditorInputController
- FontProbe.csproj
- Program.Main
- EditorInputController.EditorInputController
- S00.md
- PsbookProjectStore
- NeumeKeyMap
- HarfBuzzTextShaper
- ComposedCluster
- CatalogModels.cs
- EditorPhysicalKey
- RectPt
- InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure
- SkiaPagedSurfacePainter
- ProjectPackage
- Diagnostic.Error
- SignMapping
- CatalogProbe.csproj
- Stream
- PagedLayoutCoordinator
- TranscriptionJsonCodec.ParseLines
- DocumentSelection.Collapsed
- NotationCatalog
- MusicSection
- ByzWrite.Layout.Contracts
- IsonKeyMap
- ByzWrite.Application.Services
- MainViewModel
- JsonElement
- byzwrite_core_results
- ByzWrite — `CatalogProbe` (`S00.6`)
- IntegrationSmokeTests.cs
- microsoft_extensions_dependencyinjection
- FreeTextStyleModel
- EditorShellController
- DefaultFontResolver
- CaretPosition
- LoadedFontHandle
- NotationCatalogLoader
- SingleLineLayoutResult
- SubFontRole
- xunit
- MainWindow
- ClusterComposer.Compose
- EditorSurfaceDrawOp
- ManifestFontProfileRef
- DisplayGlyphRun
- FontProfileId
- Diagnostic
- OperationId
- Fact
- PolicyFakeFontResolver.ResolveNotationProfile
- HashSet
- DisplaySupportStatus
- ByzWrite.Desktop.csproj
- LyricsEditState
- ByzWrite.Layout.Lines
- EditorSurfaceControl
- ImageAssetImportData
- CompositionRoot.BuildServiceProvider
- LayoutSnapshot
- PagedCaretNavigator
- LyricsOverlayRenderer
- LineHitTester.ResolveCaretRectPt
- DocumentLayoutEngine
- NotationCatalog
- OperationId
- DocumentRevision
- TextStyle
- ContextualVariantRule
- SignMapping
- PageBreakBlock
- ProjectDocumentWorkspace
- ProjectManifest
- UndoRedoHistory
- PageAnchorKind
- HitTestKind
- DualToneAudioProbe.cs
- PdfStructureInspector.Inspect
- Result.Ok
- Diagnostic
- SubFontDescriptor
- CaretPosition
- FreeTextModeTests
- CaretNavigatorTests.ResolveCaretRectPt_returns_monotonically_increasing_x_across_graphemes_and_cluster
- ClipboardFragment
- ci.yml
- ClusterComposerTests.CreateTestProfile
- NotationFontPickerEntry
- TextStyleProperty
- ClusterComposer.Compose
- SemanticVersion
- AnchorRole
- BackendRuntimeInfo
- LayoutFullFallbackReason
- SubFontRole
- ParagraphStyleProperty
- Task: S00.5 — Input și taste
- TranscriptionProposal
- CaretNavigatorTests.ResolveCaretRectPt_returns_monotonically_increasing_x_across_graphemes_and_cluster
- App
- CaretPosition.AfterInline
- BlockId
- Decisions
- ChangeSet
- PageViewportLayoutOptions
- ImmutableArray
- FlowParagraph
- ContextualCondition
- 3. Politici și algoritmi
- ResolvedNotationProfile
- SpecimenRenderer.RenderMinimalSpecimen
- Acceptance and requirement coverage
- MusicStyleProperty
- LyricsAttachment
- Contracts
- QueuedProjectFileDialogService
- EditorSession
- GlyphRef
- NotationFontProfile
- EditorSurfaceControl.RenderPaged
- PerformanceTimeline
- SemanticVersion
- ByzWrite planning migration report
- IsonPaletteModel.cs
- Result.Fail
- NotationFontProfile
- ProjectManifestJsonCodec.ParseManifest
- TranscriptionRequest
- VisualAdjustmentTarget
- BookStyleModel.GetMusicStyleOptions
- MainViewModel.DetachActiveSession
- S03-04-editor.md
- ImmutableArrayEquality.Normalize
- S06.1 — Break mixed paragraphs into deterministic visual rows
- LicensedFixtureFontHarness
- ProjectDocumentWorkspace.ImportImageFromFile
- CompositionRoot
- PageSettings
- PerformanceEvent
- Modelul documentului — ByzWrite
- S07.4 — Export the editor’s vector page display list
- S11.4 — Evaluate a specialized candidate when baseline evidence warrants it
- MainViewModel.cs
- 3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)
- S12.5 — Distribute the experimentally selected provider
- LineFragment
- ArchitectureTests
- S14.5 — Verify and freeze the release candidate
- Stage 00 — Exemple, riscuri și decizii verificabile
- RecoveryMetadataJsonCodec.ParseMetadata
- ByzWrite — Corpus și Fixtures (`S00.1`)
- IAudioOutput
- ByzWrite.Core.Documents
- ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio
- ArchitectureRuleValidator.FindDisallowedCoreReferences
- PagedCaretNavigatorTests
- Task: S02.1 — Tipurile de document (strict imutabile)
- SingleLineLayoutEngine
- DecorationsAndPageFurnitureDesktopTests.Decorations_odd_even_margins_and_running_furniture_survive_save_move_reopen_and_render_image
- Task: S02.2 — Catalog și validatori
- DocumentLayoutEngine.CaptureResourceFingerprint
- ByzWrite — S00.5 Input, Modes & IME Probe
- HashVerificationStatus
- PerformanceTimeline.cs
- status.md
- S11 — Measure and choose a recognition approach
- S10 — Select and prepare a PDF or image passage
- S07 — Finish a book and export matching PDF
- S08 — Listen to melody and ison
- REM.7 — Resolve permitted compatible font coverage for book PDF and packages
- S11.1 — Define a source-isolated recognition corpus and protocol
- S07.1 — Apply reusable book styles and separate chapters from chants
- S07.2 — Lay out decorations and running page furniture
- S13 — Harden the integrated editor for release
- S14 — Package and demonstrate the thesis release
- S07.3 — Generate and stabilize an optional table of contents
- S12 — Review and insert recognition as editable notation
- S07.5 — Prove book authoring, reopen and PDF fidelity
- S11.2 — Build reviewed structured ground truth
- S06.2 — Paginate wrapped rows with A4 geometry
- S06.4 — Compute incremental pagination equivalent to full layout
- S11.3 — Measure an online multimodal baseline on eligible samples
- S09.3 — Apply approved martyria and fthora context rules
- S11.5 — Compare recognition quality, coverage and operating tradeoffs
- S11.6 — Measure whether recognition saves author time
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
- Observed evidence
- S10.5 — Capture a region-only request and stable insertion bookmark
- LyricsNavigationOutcome
- S06.5 — Navigate the paged editor through normal input
- S09.1 — Approve reference rules for extended interpretation
- S09.4 — Interpret rhythmic signs and compound note groups
- LineFragmentKind
- S12.1 — Manage cancellable recognition jobs
- S12.2 — Validate proposals while retaining unresolved recognition
- S12.3 — Review and correct a proposal beside the source
- S12.4 — Insert reviewed notation with one semantic transaction
- Task: S02.6 — Clipboard intern

## God Nodes (most connected - your core abstractions)
1. `MainViewModel` - 314 edges
2. `EditorSession` - 264 edges
3. `UiStrings` - 178 edges
4. `Status implementare — ByzWrite` - 111 edges
5. `EditorSurfaceControl` - 110 edges
6. `ByzWrite.Core.Documents` - 101 edges
7. `BookDocument` - 85 edges
8. `DocumentLayoutEngine` - 76 edges
9. `EditorInputController` - 75 edges
10. `InputProbeController` - 70 edges

## Surprising Connections (you probably didn't know these)
- `Criterii de acceptare` --references--> `UiStrings`  [INFERRED]
  docs/tasks/S01.2.md → src/ByzWrite.Desktop/Resources/UiStrings.cs
- `Observed evidence` --references--> `UiStrings`  [INFERRED]
  tasks/S01.2.md → src/ByzWrite.Desktop/Resources/UiStrings.cs
- `Criterii de acceptare` --references--> `DocumentRevision`  [INFERRED]
  docs/tasks/S05.4.md → src/ByzWrite.Core/Documents/DocumentIds.cs
- `Context verificat` --references--> `VisualOverrides`  [INFERRED]
  docs/tasks/S04.6.md → src/ByzWrite.Core/Documents/VisualOverrides.cs
- `7. Evaluarea Porții Stage 00 (`M0`)` --references--> `ProbeDisplayList`  [INFERRED]
  docs/notation-catalog.md → spikes/font-probe/Models/ProbeDisplayList.cs

## Import Cycles
- None detected.

## Communities (311 total, 65 thin omitted)

### Community 0 - "Stage 11 — Recunoaștere AI: evaluare și alegerea abordării"
Cohesion: 0.10
Nodes (21): S10.1 — Vizualizator PDF, S10.2 — Fotografii și snip-uri, S10.3 — Coordonatele selecției, S10.4 — Pregătirea imaginii, S10.5 — Cererea și bookmarkul, S11.1 — Dataset și protocol, S11.2 — Ground truth structurat, S11.3 — Baseline multimodal (+13 more)

### Community 1 - "Stage 05 — Salvare, recuperare și proiecte portabile"
Cohesion: 0.11
Nodes (19): S05.1 — Serializare versionată, S05.2 — Save/Open/Save As, S05.3 — Migrații și validarea arhivei, S05.4 — Autosave și recovery, S05.5 — Resurse și fonturi lipsă, S06.1 — Ruperea rândurilor, S06.2 — Paginare A4, S06.3 — Pagini virtualizate (+11 more)

### Community 2 - "steps"
Cohesion: 0.10
Nodes (20): name, runs-on, steps, strategy, artifact, os, rid, jobs (+12 more)

### Community 3 - "Stage 04 — Editor interactiv și cele patru moduri"
Cohesion: 0.14
Nodes (14): S03.1 — Resolver de fonturi, S03.2 — Text shaping (HarfBuzz), S03.3 — Compoziție de cluster + Golden Tests geometrice, S03.4 — Rând mixt și spațiere + Golden Tests, S03.5 — Preview, hit-test și randare headless PNG, S04.1 — Controller de input și caret, S04.2 — Neume Mode, S04.3 — Lyrics Mode (+6 more)

### Community 4 - "InputProbeController"
Cohesion: 0.08
Nodes (18): ProbeEventLogEntry, GraphemeHelper, InputProbeController, ActiveNodeIndex, ActiveParagraphIndex, DocumentRevision, EventLog, IsComposing (+10 more)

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
Cohesion: 0.16
Nodes (12): ParagraphStyle, Alignment, BasedOnStyleId, DefaultMusicStyleId, DefaultTextStyleId, FirstLineIndentPt, Id, LineHeightMultiplier (+4 more)

### Community 10 - "UiStrings"
Cohesion: 0.02
Nodes (170): UiStrings, ActiveChantPrefix, ActiveClusterIsonPrefix, ActiveClusterNone, ActiveClusterSectionTitle, AlignCenterLabel, AlignJustifyLabel, AlignLeftLabel (+162 more)

### Community 12 - "Cerințe, jaloane și criterii de acceptare — ByzWrite"
Cohesion: 0.25
Nodes (7): 1. Cerințe confirmate și limite, 2. Ordine de lucru, jaloane și calendar orientativ, 3. Criterii de acceptare și trasabilitate, 4. Puncte deschise, 5. Extensii după versiunea de licență, 6. Surse tehnice, Cerințe, jaloane și criterii de acceptare — ByzWrite

### Community 13 - "Result"
Cohesion: 0.18
Nodes (5): Result, Error, IsFailure, IsSuccess, Value

### Community 14 - "2. Reguli anti-drift și protocol de implementare"
Cohesion: 0.29
Nodes (6): 1. Ghid de rutare pentru agentul de cod, 2. Reguli anti-drift și protocol de implementare, Harta fișierelor, PLAN — ByzWrite (Editor de documente și muzică psaltică), Reguli stricte (valabile în toate stage-urile), Template de task (`docs/tasks/<ID>.md`)

### Community 15 - "Arhitectură — ByzWrite"
Cohesion: 0.33
Nodes (5): 1. Decizii de arhitectură, 2. Convenții obligatorii de cod (înghețate din Stage 01), 3. Proiecte și dependențe, 4. Cele trei reprezentări, Arhitectură — ByzWrite

### Community 16 - "Result"
Cohesion: 0.09
Nodes (7): Obiectiv observabil, Obiectiv observabil, DeleteSelectionOperation, SetIsonOperation, SetParagraphStyleOperation, UpdateComponentOperation, UpdateDocumentStylesOperation

### Community 17 - "PLAN.md"
Cohesion: 0.03
Nodes (51): ByzWrite repository instructions, ARCH-01 Component boundaries, ARCH-02 From input to save and recovery, ARCH-03 Derived data and asynchronous ownership, Architecture, DM-01 Semantic document, DM-02 Music and logical position, DM-03 Caret, anchors and fonts (+43 more)

### Community 18 - "RecoverySnapshotMetadata"
Cohesion: 0.07
Nodes (29): RecoveryFreshnessEvaluator, RecoveryFreshnessStatus, NewerThanOriginal, Recoverable, SupersededByNewerManualSave, RecoverySnapshotCandidate, CurrentOriginalFileLastWriteUtc, CurrentOriginalManifestSavedUtc (+21 more)

### Community 19 - "DocumentSnapshot"
Cohesion: 0.09
Nodes (22): DocumentSnapshot, Document, Revision, ScaleProfileRef, DiatonicDefault, DisplayName, ProfileId, SkiaPdfExporter (+14 more)

### Community 20 - "LoadedFont"
Cohesion: 0.13
Nodes (12): FontRegistry, TextFont, LoadedFont, CmapMode, FamilyName, FilePath, FontId, HbFace (+4 more)

### Community 21 - "EditorMode"
Cohesion: 0.08
Nodes (18): 1. Moduri de editare și comutare (`R02`, `R03`, `S00.5`), Reguli de paritate Toolbar ↔ Tastatură și `EC13`, Schema de scurtături remapabile (`ShortcutMap`), Context verificat, Criterii de acceptare, Scop, Task: S04.1 — Controller de input și caret, EditorMode (+10 more)

### Community 22 - "DocumentStyles"
Cohesion: 0.07
Nodes (32): DocumentStyles, BuiltinHeading1ParagraphStyleId, BuiltinHeading1TextStyleId, BuiltinHeading2ParagraphStyleId, BuiltinHeading2TextStyleId, BuiltinHeadingParagraphStyleId, BuiltinHeadingTextStyleId, BuiltinLyricsTextStyleId (+24 more)

### Community 23 - "PageViewportIndex"
Cohesion: 0.09
Nodes (14): PagePointHit, PageViewportIndex, Empty, MaxPageWidthPt, Options, PageCount, Slots, TotalHeightPt (+6 more)

### Community 24 - "ProbeDisplayList"
Cohesion: 0.08
Nodes (24): Comenzi de verificare, Constrângeri tehnice critice (din `ez-glyph-dump.json`), Context verificat, Criterii de acceptare, Obiectiv observabil, Pași, Raport final, Scop (+16 more)

### Community 25 - "ProjectManifest"
Cohesion: 0.08
Nodes (20): ProjectManifest, ApplicationVersion, Assets, DocumentEntryPath, DocumentId, DocumentSchemaVersion, FontProfiles, NotationCatalogId (+12 more)

### Community 26 - "Regex"
Cohesion: 0.18
Nodes (3): CatalogValidator, ProfileValidator, LogSanitizer

### Community 27 - "ProbeTextInputMethodClient"
Cohesion: 0.07
Nodes (15): EditorInputSurface, Controller, ProbeTextInputMethodClient, CursorRectangle, Selection, SupportsPreedit, SupportsSurroundingText, TextViewVisual (+7 more)

### Community 28 - "MixedDocumentFixture.Create"
Cohesion: 0.04
Nodes (53): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S04.5 — Free Text Mode, Context verificat, Criterii de acceptare, Scop (+45 more)

### Community 29 - "Status implementare — ByzWrite"
Cohesion: 0.07
Nodes (27): Obiectiv observabil, Status implementare — ByzWrite, ProjectArchiveLimits, CompressionRatioMinBytes, Default, MaxCompressionRatio, MaxDocumentBytes, MaxEntryCount (+19 more)

### Community 30 - "DocumentSnapshot.CreateInitial"
Cohesion: 0.10
Nodes (19): InsertBlockOperation, ReplaceTextOperation, DocumentReducerTests, IncrementalLayoutEngineTests, BodyTextStyleId, CountingFakeGlyphMetrics, CallCount, CountingFakeTextShaper (+11 more)

### Community 31 - "PagedDocumentSurfaceControl"
Cohesion: 0.08
Nodes (18): IPagedSurfacePainter, PagedSurfaceCacheMetrics, PagedDocumentSurfaceControl, CurrentCacheMetrics, ExplicitViewportDip, LastPaintedPageCount, LastPaintedPageIndices, LastVisibleRange (+10 more)

### Community 33 - "LoadedFont"
Cohesion: 0.07
Nodes (21): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos, LicensingMetadata, NotationFontProfile, ProfileMetrics, ValidationSummary (+13 more)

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

### Community 38 - "DocumentReducer.Apply"
Cohesion: 0.05
Nodes (63): Obiectiv observabil, Obiectiv observabil, Obiectiv observabil, Criterii de acceptare, ITranscriptionImporter, TranscriptionImportResult, TranscriptionImportTransactionResult, TranscriptionImporter (+55 more)

### Community 39 - "InputProbeController.HandleKeyDown"
Cohesion: 0.30
Nodes (3): HeadlessProbeRunner, InputProbeReport, ScenarioResult

### Community 40 - "DocumentMetadata"
Cohesion: 0.25
Nodes (8): DocumentMetadata, Author, Composer, Empty, Notes, PrimaryLanguage, Subtitle, Title

### Community 41 - "EditorInputController"
Cohesion: 0.12
Nodes (11): Obiectiv observabil, EditorInputController, Clipboard, IsonKeys, LastResult, NeumeKeys, Session, Shortcuts (+3 more)

### Community 42 - "FontProbe.csproj"
Cohesion: 0.25
Nodes (7): net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4), Avalonia.Themes.Fluent (12.1.4), HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 43 - "Program.Main"
Cohesion: 0.21
Nodes (3): App, MainWindow, Program

### Community 44 - "EditorInputController.EditorInputController"
Cohesion: 0.22
Nodes (5): EditorKeyEvent, EditorTextInputEvent, PackageResourcesAndMissingFontsTests, EditorInputControllerTests, NeumeModeTests

### Community 45 - "S00.md"
Cohesion: 0.06
Nodes (34): Gate, REM — Protect the implemented baseline, Tasks by priority, Observed baseline, S00 — Feasibility and notation catalog, Stage gate and follow-up, Tasks, Acceptance and verification (+26 more)

### Community 46 - "PsbookProjectStore"
Cohesion: 0.08
Nodes (23): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S05.2 — Save/Open/Save As, SessionId, Value, IAtomicFileCommitter (+15 more)

### Community 47 - "NeumeKeyMap"
Cohesion: 0.05
Nodes (32): EditorInputDispatchOutcome, DeferredAltGr, DeferredToIme, Handled, RejectedWithDiagnostic, Unhandled, EditorKeyChord, EditorKeyModifiers (+24 more)

### Community 48 - "HarfBuzzTextShaper"
Cohesion: 0.11
Nodes (8): HarfBuzzNotationGlyphMetricsProvider, HarfBuzzTextShaper, CacheEntry, SkiaDisplayListRenderer, GeometricGoldenHelper, HeadlessPngRenderTests, MixedRowGoldenTests, WrappedParagraphGoldenTests

### Community 49 - "ComposedCluster"
Cohesion: 0.10
Nodes (20): ComposedCluster, AdvanceWidthPt, BaseAdvancePt, BaseBoundsPt, ClusterId, CombinedBoundsPt, Diagnostics, IsonAnchorPt (+12 more)

### Community 50 - "CatalogModels.cs"
Cohesion: 0.05
Nodes (42): CatalogIssue, CatalogSignEntry, CatalogTier, ExtendedPlanned, MinimalVertical, CompatibilityRules, EzReference, IssueOwner (+34 more)

### Community 51 - "EditorPhysicalKey"
Cohesion: 0.04
Nodes (47): EditorPhysicalKey, Backslash, Digit0, Digit1, Digit2, Digit3, Digit4, Digit5 (+39 more)

### Community 52 - "RectPt"
Cohesion: 0.08
Nodes (11): ClusterComposer, ClusterPartKind, Base, Component, Ison, ComposedClusterPart, ComposedLyrics, MeasuredNotationGlyph (+3 more)

### Community 53 - "InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure"
Cohesion: 0.05
Nodes (7): InfrastructureServiceCollectionExtensions, StubAudioBackendService, StubFileSystemService, StubFontAssetDiscoveryService, StubPdfRuntimeService, StubRecognitionBackendService, BookDecorationsAndFurnitureIntegrationTests

### Community 54 - "SkiaPagedSurfacePainter"
Cohesion: 0.07
Nodes (11): SkiaPagedSurfacePainter, DecodedImageEntry, FileNotationCatalogProvider, PageCacheMetrics, SkiaPagePictureCache, MaxCachedPages, PagedSurfaceRenderIntegrationTests, PngComparisonReport (+3 more)

### Community 55 - "ProjectPackage"
Cohesion: 0.10
Nodes (14): ProjectAssetPayload, AssetId, ByteLength, Content, MediaType, RelativePath, Sha256, ProjectPackage (+6 more)

### Community 56 - "Diagnostic.Error"
Cohesion: 0.24
Nodes (5): NotationFontProfileLoader, CoordinatePoint, CoordinateUnit, Em, Pt

### Community 57 - "SignMapping"
Cohesion: 0.07
Nodes (36): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+28 more)

### Community 58 - "CatalogProbe.csproj"
Cohesion: 0.40
Nodes (4): net10.0, HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 59 - "Stream"
Cohesion: 0.07
Nodes (12): InterceptingWriteStream, CanRead, CanSeek, CanWrite, Length, Position, FailingWriteStream, CanRead (+4 more)

### Community 60 - "PagedLayoutCoordinator"
Cohesion: 0.06
Nodes (27): LayoutJobIdentity, LayoutJobLease, Identity, IsCurrent, Token, InsertClusterOperation, AvaloniaUiThreadDispatcher, IUiThreadDispatcher (+19 more)

### Community 61 - "TranscriptionJsonCodec.ParseLines"
Cohesion: 0.07
Nodes (23): BoundingBox, TranscriptionClusterProposal, BaseSignId, Bounds, Components, Confidence, IsonChange, Lyrics (+15 more)

### Community 62 - "DocumentSelection.Collapsed"
Cohesion: 0.10
Nodes (14): GraphemeHelper, DocumentReducer, ReducerContext, AddedSectionIds, Document, Flags, ForceFullReflow, SectionsPotentiallyEmptied (+6 more)

### Community 63 - "NotationCatalog"
Cohesion: 0.10
Nodes (12): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0), CatalogLoader, NotationCatalog (+4 more)

### Community 64 - "MusicSection"
Cohesion: 0.04
Nodes (50): Context verificat, Criterii de acceptare, Scop, Task: S04.4 — Ison Mode, MusicContextChangeKind, ExplicitContext, PitchReset, ScaleChange (+42 more)

### Community 65 - "ByzWrite.Layout.Contracts"
Cohesion: 0.09
Nodes (8): ByzWrite.Spikes.FontProbe, ByzWrite.Spikes.FontProbe.Models, ByzWrite.Spikes.FontProbe.Rendering, ByzWrite.Spikes.CatalogProbe.Models, ByzWrite.Spikes.FontProbe.Export, ByzWrite.Spikes.CatalogProbe, ByzWrite.Spikes.FontProbe.Services, ByzWrite.Spikes.CatalogProbe.Services

### Community 66 - "IsonKeyMap"
Cohesion: 0.07
Nodes (22): ActiveIsonStatus, ChantSections, ChapterOutline, ActiveIsonStatus, Empty, IsonKeyMap, PaletteItems, IsonLocalMarkerState (+14 more)

### Community 67 - "ByzWrite.Application.Services"
Cohesion: 0.09
Nodes (9): ByzWrite.Application.Services, ByzWrite.Core.Results, ByzWrite.Infrastructure.Catalog, ByzWrite.Application.Logging, ByzWrite.Infrastructure.Logging, ByzWrite.UnitTests.Logging, ByzWrite.UnitTests.Results, LogSanitizerTests (+1 more)

### Community 68 - "MainViewModel"
Cohesion: 0.01
Nodes (124): MainViewModel, ActiveAutosaveCoordinator, ActiveChantCount, ActiveChantName, ActiveClusterComponents, ActiveClusterLabel, ActiveDocumentId, ActiveInputController (+116 more)

### Community 70 - "byzwrite_core_results"
Cohesion: 0.07
Nodes (16): ByzWrite.Infrastructure.Pdf, ByzWrite.IntegrationTests.Storage, ByzWrite.IntegrationTests.Pdf, ByzWrite.Application.Contracts, ByzWrite.UnitTests.Contracts, ByzWrite.Infrastructure.Rendering, ByzWrite.Infrastructure.Fonts, ByzWrite.Spikes.PlatformProbe (+8 more)

### Community 72 - "IntegrationSmokeTests.cs"
Cohesion: 0.12
Nodes (10): ByzWrite.Infrastructure, ByzWrite.IntegrationTests, ByzWrite.Playback, ByzWrite.Layout, ByzWrite.Application, ApplicationAssemblyMarker, InfrastructureAssemblyMarker, LayoutAssemblyMarker (+2 more)

### Community 73 - "microsoft_extensions_dependencyinjection"
Cohesion: 0.09
Nodes (16): ByzWrite.Spikes.InputProbe, ByzWrite.Desktop.Input, ByzWrite.Spikes.FontProbe.UI, ByzWrite.Desktop.Controls, ByzWrite.Desktop.Views, ByzWrite.Desktop.Services, ByzWrite.Desktop, ByzWrite.Desktop.ViewModels (+8 more)

### Community 74 - "FreeTextStyleModel"
Cohesion: 0.12
Nodes (10): FreeTextColorPreset, FreeTextStyleModel, BodyStyleId, DefaultColorPresets, DefaultStylePresets, EmphasisStyleId, HeadingStyleId, RubricStyleId (+2 more)

### Community 75 - "EditorShellController"
Cohesion: 0.08
Nodes (20): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.2 — Fereastra aplicației, EditorMode, FreeText, Ison (+12 more)

### Community 76 - "DefaultFontResolver"
Cohesion: 0.08
Nodes (14): DefaultFontResolver, CachedTextFontEntry, LoadDiagnostics, LoadedProfileEntry, TextFontCacheKey, FontResolverOptions, AdditionalFontSearchDirectories, DefaultFallbackNotationProfileId (+6 more)

### Community 77 - "CaretPosition"
Cohesion: 0.24
Nodes (3): CaretNavigator, ParagraphStopTable, CaretNavigatorTests

### Community 78 - "LoadedFontHandle"
Cohesion: 0.04
Nodes (39): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.1 — Resolver de fonturi, Context verificat, Criterii de acceptare, Obiectiv observabil (+31 more)

### Community 79 - "NotationCatalogLoader"
Cohesion: 0.04
Nodes (59): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, CatalogIssue, AffectedSignIds, Description, IssueId (+51 more)

### Community 80 - "SingleLineLayoutResult"
Cohesion: 0.07
Nodes (22): LyricsCommitAndAdvanceResult, LyricsAnchorResolver, ParagraphLayoutResult, BlockId, BoundsPt, Diagnostics, HitTestIndex, MaxWidthPt (+14 more)

### Community 81 - "SubFontRole"
Cohesion: 0.15
Nodes (12): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, SubFontRole, Fthora, Ison (+4 more)

### Community 82 - "xunit"
Cohesion: 0.19
Nodes (6): ByzWrite.UnitTests.Editing, ByzWrite.Desktop.Resources, ByzWrite.Application.Editing, ByzWrite.Layout.Text, ByzWrite.IntegrationTests.Fonts, ByzWrite.UnitTests.TestDoubles

### Community 83 - "MainWindow"
Cohesion: 0.08
Nodes (5): AvaloniaProjectFileDialogService, MainWindow, BookStylesAndChaptersDesktopTests, MainWindowShellTests, PagedLayoutPublicationDesktopTests

### Community 84 - "ClusterComposer.Compose"
Cohesion: 0.07
Nodes (37): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+29 more)

### Community 85 - "EditorSurfaceDrawOp"
Cohesion: 0.04
Nodes (32): Context verificat, Criterii de acceptare, Scop, Task: S03.5 — Preview, hit-test și randare headless PNG, DisplayListControl, DisplayList, DisplayListDrawOp, Bounds (+24 more)

### Community 86 - "ManifestFontProfileRef"
Cohesion: 0.09
Nodes (21): Obiectiv observabil, ManifestAssetEntry, AssetId, ByteLength, DisplayName, Kind, MediaType, RelativePath (+13 more)

### Community 87 - "DisplayGlyphRun"
Cohesion: 0.08
Nodes (23): Context verificat, Criterii de acceptare, Scop, Task: S03.4 — Rând mixt și spațiere + Golden Tests, ActiveTocBlock, DisplayGlyph, DisplayGlyphRun, BlockId (+15 more)

### Community 89 - "Diagnostic"
Cohesion: 0.05
Nodes (21): IProjectStore, IRecoveryStore, IOperationLogger, ProjectFileDialogRequest, PendingRequest, PageSettings, Snapshot, Task (+13 more)

### Community 91 - "Fact"
Cohesion: 0.17
Nodes (3): PsbookProjectStoreTests, NotationFontProfileLoaderTests, ResultTests

### Community 92 - "PolicyFakeFontResolver.ResolveNotationProfile"
Cohesion: 0.10
Nodes (21): LicensingMetadata, AllowDocumentEmbedding, AllowPdfEmbedding, AllowPdfOutlines, AllowRedistribution, AttributionNotice, LicenseName, LicenseUrl (+13 more)

### Community 93 - "HashSet"
Cohesion: 0.20
Nodes (6): DocumentValidator, Observed evidence, S02.2 — Catalog și validatori, Verification, ClusterGoldenTests, PaginationIntegrationTests

### Community 94 - "DisplaySupportStatus"
Cohesion: 0.10
Nodes (20): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, DisplaySupportStatus, MappedUnverified, Planned, Unsupported (+12 more)

### Community 95 - "ByzWrite.Desktop.csproj"
Cohesion: 0.07
Nodes (38): Avalonia, Avalonia.Desktop, Avalonia.Fonts.Inter, Avalonia.Headless.XUnit, Avalonia.Themes.Fluent, AvaloniaUI.DiagnosticsSupport, CommunityToolkit.Mvvm, HarfBuzzSharp (+30 more)

### Community 96 - "LyricsEditState"
Cohesion: 0.11
Nodes (17): LyricsEditState, BlockId, CaretGraphemeOffset, ClusterId, DraftText, HasSelection, HasTargetCluster, Inactive (+9 more)

### Community 97 - "ByzWrite.Layout.Lines"
Cohesion: 0.16
Nodes (5): ByzWrite.Layout.Pagination, ByzWrite.IntegrationTests.Layout, ByzWrite.Layout.Lines, ByzWrite.Layout.HitTesting, ByzWrite.UnitTests.Layout

### Community 98 - "EditorSurfaceControl"
Cohesion: 0.05
Nodes (30): EditorSurfaceControl, ActiveClusterIsonVisualState, CaretRectDip, DesiredVerticalXPt, ExplicitViewportDip, InputController, IsEndOfSectionIndicatorVisible, IsLyricsFieldVisible (+22 more)

### Community 99 - "ImageAssetImportData"
Cohesion: 0.15
Nodes (9): ImageAssetImportData, Content, DefaultHeightPt, DefaultWidthPt, FileName, MediaType, PixelHeight, PixelWidth (+1 more)

### Community 100 - "CompositionRoot.BuildServiceProvider"
Cohesion: 0.08
Nodes (17): IProjectFileDialogService, IFontResolver, LoadDiagnostics, IPdfExporter, CompositionStartupTests, DesktopSmokeTests, FreeTextModeDesktopTests, IsonModeDesktopTests (+9 more)

### Community 101 - "LayoutSnapshot"
Cohesion: 0.05
Nodes (29): PageRenderCacheKey, LayoutSnapshot, Diagnostics, FontProfileVersions, HitTestIndex, Pages, Revision, TocConverged (+21 more)

### Community 102 - "PagedCaretNavigator"
Cohesion: 0.27
Nodes (3): PagedCaretLocation, PagedCaretNavigator, VisualRowEntry

### Community 105 - "DocumentLayoutEngine"
Cohesion: 0.05
Nodes (27): DisplayImageCommand, DisplayImageKind, DecorationBlock, InlineImage, HitTestIndex, Targets, HitTestTarget, ILayoutEngine (+19 more)

### Community 106 - "NotationCatalog"
Cohesion: 0.11
Nodes (13): AutosaveOptions, DebounceDelay, Enabled, MaxDelay, AutosaveAndRecoveryTests, InMemoryRecoveryStore, ForcedFreshness, SaveCount (+5 more)

### Community 107 - "OperationId"
Cohesion: 0.14
Nodes (3): StubOperationLogger, NullOperationLogger, Instance

### Community 108 - "DocumentRevision"
Cohesion: 0.04
Nodes (46): Obiectiv observabil, Criterii de acceptare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.4 — Tranzacții de editare (`DocumentReducer` + `EC01–EC09`), InsertionBookmark (+38 more)

### Community 109 - "TextStyle"
Cohesion: 0.15
Nodes (13): ActiveTextStyle, TextStyle, BasedOnStyleId, ColorHex, FontFamily, FontSizePt, Id, IsBold (+5 more)

### Community 110 - "ContextualVariantRule"
Cohesion: 0.11
Nodes (18): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, ContextualVariantRule, AdvancePolicy, Description, Glyph (+10 more)

### Community 111 - "SignMapping"
Cohesion: 0.11
Nodes (16): NotationColorRole, Accent, PrimaryInk, RubricRed, SignMapping, AdvancePolicy, Anchors, AttachPoint (+8 more)

### Community 112 - "PageBreakBlock"
Cohesion: 0.30
Nodes (5): TocLayoutEngineTests, FakeFontResolver, LoadDiagnostics, FakeGlyphMetrics, FakeTextShaper

### Community 113 - "ProjectDocumentWorkspace"
Cohesion: 0.04
Nodes (46): Context verificat, Criterii de acceptare, Scop, Task: S05.3 — Migrații și validarea arhivei, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop (+38 more)

### Community 114 - "ProjectManifest"
Cohesion: 0.05
Nodes (44): Obiectiv observabil, DocumentResourceReport, Assets, CanExportAsIdentical, Diagnostics, Fonts, HasFontHashOrVersionMismatch, HasForbiddenPdfFonts (+36 more)

### Community 115 - "UndoRedoHistory"
Cohesion: 0.13
Nodes (14): UndoEntry, UndoHistoryOptions, MaxCoalescedCharacters, MaxEntries, MaxEstimatedMemoryBytes, TypingCoalesceWindow, UndoRedoHistory, CanRedo (+6 more)

### Community 116 - "PageAnchorKind"
Cohesion: 0.22
Nodes (9): PageAnchorKind, Block, ChapterBreak, Decoration, Heading, Martyria, MusicCluster, PageBreak (+1 more)

### Community 117 - "HitTestKind"
Cohesion: 0.22
Nodes (9): HitTestKind, InlineImage, Ison, Lyrics, Martyria, NeumeCluster, NeumeComponent, None (+1 more)

### Community 118 - "DualToneAudioProbe.cs"
Cohesion: 0.11
Nodes (6): ByzWrite.Infrastructure.Audio, DualToneAudioProbe, DualToneAudioReport, PdfRasterProbe, PdfRasterReport, Program

### Community 119 - "PdfStructureInspector.Inspect"
Cohesion: 0.21
Nodes (4): PdfImageXObjectInfo, PdfInspectionReport, PdfPageContentInfo, PdfStructureInspector

### Community 120 - "Result.Ok"
Cohesion: 0.04
Nodes (14): ShapingCacheKey, FontIdentity, IsPdfEmbeddingRestrictedByOs2, ResolvedTextFont, Diagnostics, EffectiveFont, Identity, IsFallback (+6 more)

### Community 121 - "Diagnostic"
Cohesion: 0.12
Nodes (11): ByzWrite.Infrastructure.Recognition, Context verificat, Criterii de acceptare, Scop, Task: S04.2 — Neume Mode, Diagnostic, Code, Message (+3 more)

### Community 122 - "SubFontDescriptor"
Cohesion: 0.08
Nodes (23): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, AscenderUnits, BaselineShiftEm, CmapMode (+15 more)

### Community 124 - "FreeTextModeTests"
Cohesion: 0.13
Nodes (11): BookStylesAndChaptersTests, FakeFontResolver, LoadDiagnostics, FakeGlyphMetrics, FakeTextShaper, FreeTextModeTests, StubCatalogProvider, StubFontResolver (+3 more)

### Community 125 - "CaretNavigatorTests.ResolveCaretRectPt_returns_monotonically_increasing_x_across_graphemes_and_cluster"
Cohesion: 0.19
Nodes (4): PointPt, Zero, EditorSurfaceControlTests, StubCatalogProvider

### Community 126 - "ClipboardFragment"
Cohesion: 0.08
Nodes (19): IInternalClipboard, CurrentPayload, ClipboardFragment, Blocks, FormatVersion, PlainTextFallback, ReferencedAssets, ReferencedMusicStyles (+11 more)

### Community 127 - "ci.yml"
Cohesion: 0.13
Nodes (13): Conventions, CV-01 Code and tests, CV-02 Execution and evidence, concurrency, cancel-in-progress, group, name, on (+5 more)

### Community 128 - "ClusterComposerTests.CreateTestProfile"
Cohesion: 0.24
Nodes (7): Obiectiv observabil, INotationGlyphMetricsProvider, ClusterComposerTests, FakeFontResolver, LoadDiagnostics, FakeGlyphMetrics, FakeTextShaper

### Community 129 - "NotationFontPickerEntry"
Cohesion: 0.15
Nodes (11): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos, NotationFontPickerEntry, CompositionStrategy, Diagnostics, DisplayName (+3 more)

### Community 130 - "TextStyleProperty"
Cohesion: 0.20
Nodes (10): TextStyleProperty, All, ColorHex, FontFamily, FontSizePt, IsBold, IsItalic, IsUnderline (+2 more)

### Community 131 - "ClusterComposer.Compose"
Cohesion: 0.18
Nodes (8): MeasuredInlineItem, PositionedGlyphRun, ProbeSummary, ComponentSpec, ComposedCluster, ProbeClusterSpec, ProbeSceneBuilder, ShapedTextResult

### Community 132 - "SemanticVersion"
Cohesion: 0.08
Nodes (18): ContractVersions, SchemaVersionClassification, Future, Invalid, LegacyMigratable, LegacyUnsupported, Supported, MigratedJsonPayload (+10 more)

### Community 133 - "AnchorRole"
Cohesion: 0.11
Nodes (17): AnchorRole, Above, Below, BottomRight, Center, Ison, Left, Lyrics (+9 more)

### Community 134 - "BackendRuntimeInfo"
Cohesion: 0.10
Nodes (14): Obiectiv observabil, BackendRuntimeInfo, BackendRuntimeRegistry, IAudioBackendService, IBackendRuntimeRegistry, IFileSystemService, IFontAssetDiscoveryService, IPdfRuntimeService (+6 more)

### Community 135 - "LayoutFullFallbackReason"
Cohesion: 0.15
Nodes (13): LayoutFullFallbackReason, BaseRevisionMismatch, DocumentAssetsChanged, DocumentChanged, DocumentStylesChanged, FontOrResourceChanged, GlobalOrUnclassifiedChange, MissingChangeSet (+5 more)

### Community 136 - "SubFontRole"
Cohesion: 0.15
Nodes (12): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, SubFontRole, Fthora, Ison (+4 more)

### Community 137 - "ParagraphStyleProperty"
Cohesion: 0.20
Nodes (10): ParagraphStyleProperty, Alignment, All, DefaultMusicStyleId, DefaultTextStyleId, FirstLineIndentPt, LineHeightMultiplier, None (+2 more)

### Community 138 - "Task: S00.5 — Input și taste"
Cohesion: 0.29
Nodes (6): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.5 — Input și taste

### Community 139 - "TranscriptionProposal"
Cohesion: 0.15
Nodes (11): TranscriptionProposal, Confidence, ContractVersion, Diagnostics, HasLeadingContext, Lines, ModelId, NotationCatalogVersion (+3 more)

### Community 140 - "CaretNavigatorTests.ResolveCaretRectPt_returns_monotonically_increasing_x_across_graphemes_and_cluster"
Cohesion: 0.07
Nodes (21): Context verificat, Criterii de acceptare, Scop, Task: S03.3 — Compoziție de cluster + Golden Tests geometrice, RectPt, Bottom, Left, Right (+13 more)

### Community 141 - "App"
Cohesion: 0.16
Nodes (4): App, Services, Program, TestAppBuilder

### Community 142 - "CaretPosition.AfterInline"
Cohesion: 0.10
Nodes (12): Obiectiv observabil, ActiveParagraph, InMemoryClipboard, CurrentPayload, VisualAdjustmentTarget, EditorSessionTests, LyricsModeTests, SelectionClipboardAdjustmentsTests (+4 more)

### Community 143 - "BlockId"
Cohesion: 0.05
Nodes (36): ActiveParagraphAlignment, FreeTextEditPlanner, TextRunSlice, FreeTextStylePlan, StyledTextInsertPlan, BookDocument, Assets, Blocks (+28 more)

### Community 144 - "Decisions"
Cohesion: 0.25
Nodes (8): ADR-001 Platform dependencies, ADR-002 Oversize line content, ADR-003 Restricted fonts in exported PDF, ADR-004 Recognition experiment data, ADR-005 Extended musical rules, ADR-006 Recognition provider and rollout, ADR-007 Release audience and Mac coverage, Decisions

### Community 145 - "ChangeSet"
Cohesion: 0.08
Nodes (20): ChangeFlags, Assets, Layout, None, Semantic, Styles, ChangeSet, AffectedAssetIds (+12 more)

### Community 146 - "PageViewportLayoutOptions"
Cohesion: 0.31
Nodes (4): PageViewportLayoutOptions, PageGapPt, ViewportPaddingPt, PageViewportIndexTests

### Community 147 - "ImmutableArray"
Cohesion: 0.08
Nodes (13): RasterizedPageResult, NotationCatalog, CatalogId, CatalogVersion, Description, DisplayName, OpenIssues, SchemaVersion (+5 more)

### Community 148 - "FlowParagraph"
Cohesion: 0.09
Nodes (32): ChapterBreakBlock, PagePolicy, StartsNewMusicSection, Title, ChapterPagePolicy, Inline, NextOddPage, NextPage (+24 more)

### Community 149 - "ContextualCondition"
Cohesion: 0.15
Nodes (10): ContextualCondition, AnchorRole, BaseSignIds, BaseWidthClass, PresentComponentSignIds, PreviousSignIds, WidthClass, Medium (+2 more)

### Community 150 - "3. Politici și algoritmi"
Cohesion: 0.22
Nodes (8): 1. Contracte între module, 2. Tipuri comune, 3.1 Layout, 3.2 Audiție și pornire din mijloc, 3.3 AI, 3.4 Persistență, 3. Politici și algoritmi, Contracte și politici de execuție — ByzWrite

### Community 151 - "ResolvedNotationProfile"
Cohesion: 0.14
Nodes (12): NotationFallbackMode, DiagnosticPlaceholder, None, ProfileFallback, ResolvedNotationProfile, Diagnostics, EffectiveCompositionStrategy, FallbackMode (+4 more)

### Community 152 - "SpecimenRenderer.RenderMinimalSpecimen"
Cohesion: 0.22
Nodes (4): SpecimenGlyphRun, SpecimenRenderer, SpecimenRenderResult, GuideLine

### Community 154 - "Acceptance and requirement coverage"
Cohesion: 0.33
Nodes (6): Acceptance and requirement coverage, Edge-case routing, Legacy task trace, Milestones, Performance and launch scope, Requirements

### Community 155 - "MusicStyleProperty"
Cohesion: 0.12
Nodes (14): MusicStyleProperty, All, ClusterGapEm, FontProfileId, FontSizePt, LyricsTextStyleId, None, PrimaryColorHex (+6 more)

### Community 156 - "LyricsAttachment"
Cohesion: 0.13
Nodes (15): SignComponent, AnchorRole, Id, SemanticRole, SignId, LyricsAttachment, Language, Text (+7 more)

### Community 157 - "Contracts"
Cohesion: 0.33
Nodes (6): Contracts, CT-01 Editing and change notification, CT-02 Layout, display and overflow, CT-03 Package, resource and export, CT-04 Playback, CT-05 Imports and recognition

### Community 158 - "QueuedProjectFileDialogService"
Cohesion: 0.12
Nodes (8): AutosaveAndRecoveryDesktopTests, QueuedProjectFileDialogService, FileDialogsAndPersistenceDesktopTests, QueuedProjectFileDialogService, OpenPickCount, SavePickCount, ResourcesMissingFontsAndM1GateDesktopTests, QueuedProjectFileDialogService

### Community 159 - "EditorSession"
Cohesion: 0.04
Nodes (30): Obiectiv observabil, Obiectiv observabil, EditorSession, ActiveCluster, ActiveMode, ActiveMusicSection, ActiveParagraphStyle, ActiveTextStyleId (+22 more)

### Community 160 - "GlyphRef"
Cohesion: 0.18
Nodes (7): GlyphRef, CharCode, CharHex, GlyphId, Sequence, SubFontId, NotationGlyphMetrics

### Community 161 - "NotationFontProfile"
Cohesion: 0.15
Nodes (10): NotationFontProfile, CompositionStrategy, DisplayName, Licensing, Metrics, ProfileId, ProfileVersion, SchemaVersion (+2 more)

### Community 162 - "EditorSurfaceControl.RenderPaged"
Cohesion: 0.11
Nodes (12): PageDrawSlice, PagedSurfaceDrawOp, Bounds, Painter, Slices, Snapshot, ZoomFactor, VisiblePageRange (+4 more)

### Community 163 - "PerformanceTimeline"
Cohesion: 0.20
Nodes (10): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.3 — Contracte C#/JSON, PerformanceTimeline, Diagnostics, Events (+2 more)

### Community 164 - "SemanticVersion"
Cohesion: 0.23
Nodes (4): SemanticVersion, Major, Minor, Patch

### Community 165 - "ByzWrite planning migration report"
Cohesion: 0.33
Nodes (6): ByzWrite planning migration report, Code and evidence discrepancies, Decisions and sequencing, Outcome, Priorities, Verification

### Community 167 - "IsonPaletteModel.cs"
Cohesion: 0.29
Nodes (6): IsonNavigationOutcome, Moved, NoClusterInSection, ReachedEndOfSection, ReachedStartOfSection, IsonNavigationResult

### Community 168 - "Result.Fail"
Cohesion: 0.13
Nodes (3): Result, LineRenderOptions, CacheEntry

### Community 169 - "NotationFontProfile"
Cohesion: 0.18
Nodes (7): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos, LicensingMetadata, NotationFontProfile, ProfileMetrics

### Community 171 - "TranscriptionRequest"
Cohesion: 0.17
Nodes (10): TranscriptionRequest, ContractVersion, Hints, ImageBase64, ImageMediaType, Languages, NotationCatalogVersion, Region (+2 more)

### Community 172 - "VisualAdjustmentTarget"
Cohesion: 0.13
Nodes (9): PreviewDocument, VisualAdjustmentHelper, VisualAdjustmentTargetKind, ClusterBase, Component, Ison, Lyrics, VisualDragPreviewState (+1 more)

### Community 173 - "BookStyleModel.GetMusicStyleOptions"
Cohesion: 0.17
Nodes (9): BookMusicStyleOption, BookParagraphStyleOption, BookStyleCategory, Body, Custom, Heading, Music, Rubric (+1 more)

### Community 175 - "S03-04-editor.md"
Cohesion: 0.11
Nodes (11): Observed baseline, S03 — Font resolution and mixed rows, Stage gate and follow-up, Tasks, Acceptance and verification, Code context, REM.8 — Expose compatible music and text font selection, Requirements (+3 more)

### Community 176 - "ImmutableArrayEquality.Normalize"
Cohesion: 0.03
Nodes (44): CatalogSignEntry, AllowedAnchorRoles, Category, Compatibility, DefaultShortcut, EzReference, MinimalPlaybackHint, NameEl (+36 more)

### Community 177 - "S06.1 — Break mixed paragraphs into deterministic visual rows"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S06.1 — Break mixed paragraphs into deterministic visual rows, Scope limits

### Community 178 - "LicensedFixtureFontHarness"
Cohesion: 0.18
Nodes (6): LicensedFixtureFontHarness, BoldFontPath, FontsDirectory, ProfilesDirectory, RegularFontPath, RestrictedFontPath

### Community 180 - "CompositionRoot"
Cohesion: 0.22
Nodes (8): Context verificat, Criterii de acceptare, Scop, Task: S01.3 — Composition root și servicii, CompositionRoot, Observed evidence, S01.3 — Composition root și servicii, Verification

### Community 181 - "PageSettings"
Cohesion: 0.11
Nodes (16): AssetKind, Font, Image, SourceScan, PageSettings, BottomMarginPt, DefaultA4, FooterTemplate (+8 more)

### Community 182 - "PerformanceEvent"
Cohesion: 0.20
Nodes (8): ByzWrite.Playback.Contracts, PerformanceEvent, PerformanceVoice, Ison, Melody, RationalBeat, Denominator, Numerator

### Community 183 - "Modelul documentului — ByzWrite"
Cohesion: 0.33
Nodes (5): 1. Structură semantică (tipuri imutabile), 2. Paragraf mixt și secțiune muzicală, 3. Ancore, selecție și editare, 4. Fonturi și poziționare, Modelul documentului — ByzWrite

### Community 184 - "S07.4 — Export the editor’s vector page display list"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S07.4 — Export the editor’s vector page display list, Scope limits

### Community 185 - "S11.4 — Evaluate a specialized candidate when baseline evidence warrants it"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S11.4 — Evaluate a specialized candidate when baseline evidence warrants it, Scope limits

### Community 186 - "MainViewModel.cs"
Cohesion: 0.08
Nodes (3): ByzWrite.Infrastructure.DependencyInjection, ByzWrite.UnitTests.Architecture, ViewModelBase

### Community 187 - "3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)"
Cohesion: 0.12
Nodes (16): 1. Legenda statusului pe 4 axe, 2. Corecturi de denumire față de proba experimentală `S00.2`, 3.1 Semne de interval de bază (`IntervalBase` — 10 semne), 3.2 Semne de interval compuse (`IntervalCompound` — 6 semne), 3.3 Semne temporale (`TimeSign` — 7 semne), 3.4 Semne calitative (`QualitySign` — 5 semne), 3.5 Ftorale (`Fthora` — 4 semne), 3.6 Mărturii (`Martyria` — 7 semne) (+8 more)

### Community 189 - "S12.5 — Distribute the experimentally selected provider"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S12.5 — Distribute the experimentally selected provider, Scope limits

### Community 190 - "LineFragment"
Cohesion: 0.09
Nodes (24): LineHitTester, LineHitTestResult, ViewportCoordinateTransform, LineFragment, AdvanceWidthPt, AssetId, BaseSignId, BlockId (+16 more)

### Community 192 - "S14.5 — Verify and freeze the release candidate"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S14.5 — Verify and freeze the release candidate, Scope limits

### Community 193 - "Stage 00 — Exemple, riscuri și decizii verificabile"
Cohesion: 0.29
Nodes (7): S00.1 — Corpus și inventar, S00.2 — Probă de fonturi, compunere psaltică și text, S00.3 — Probă AI timpurie, S00.4 — Alegerea dependențelor, S00.5 — Input și taste, S00.6 — Înghețarea primului catalog, Stage 00 — Exemple, riscuri și decizii verificabile

### Community 195 - "ByzWrite — Corpus și Fixtures (`S00.1`)"
Cohesion: 0.33
Nodes (6): 1.1 Fonturi EZ (`Assets/fonts/`), 1.2 Documentație EZ, 1. Materiale de referință EZ disponibile în repository, 2. Fixtures reale necesare de la autor (`S00.1`), 3. Date sintetice (etichetate separat), ByzWrite — Corpus și Fixtures (`S00.1`)

### Community 196 - "IAudioOutput"
Cohesion: 0.33
Nodes (4): AudioDeviceConfig, IAudioOutput, CurrentSamplePosition, IsPlaying

### Community 197 - "ByzWrite.Core.Documents"
Cohesion: 0.11
Nodes (9): ByzWrite.UnitTests.Fonts, ByzWrite.Core.Catalog, ByzWrite.Core.Validation, ByzWrite.Core.Documents, ByzWrite.UnitTests.Fixtures, ByzWrite.UnitTests.Documents, ByzWrite.UnitTests.Catalog, ByzWrite.UnitTests.Validation (+1 more)

### Community 198 - "ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio"
Cohesion: 0.22
Nodes (9): 1. Context, 2. Decision Summary, 3. Mandatory Invariant: Unified Shaping (Editor = PDF), 4. Exact APIs Consumed, 5. Native Assets & Supported Platforms Matrix, 6. Licensing Audit, 7. Rejected Alternatives, 8. Verification Evidence (+1 more)

### Community 204 - "Task: S02.1 — Tipurile de document (strict imutabile)"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S02.1 — Tipurile de document (strict imutabile)

### Community 205 - "SingleLineLayoutEngine"
Cohesion: 0.11
Nodes (9): SingleLineLayoutEngine, FragmentLayoutMeta, ComponentHitBox, TextBreakScanner, GraphemeInfo, TextBreakSegment, Observed evidence, S03.4 — Rând mixt și spațiere + Golden Tests (+1 more)

### Community 206 - "DecorationsAndPageFurnitureDesktopTests.Decorations_odd_even_margins_and_running_furniture_survive_save_move_reopen_and_render_image"
Cohesion: 0.38
Nodes (5): DecorationsAndPageFurnitureDesktopTests, FakeFileDialogService, NextImagePath, NextOpenPath, NextSavePath

### Community 207 - "Task: S02.2 — Catalog și validatori"
Cohesion: 0.40
Nodes (4): Context verificat, Obiectiv observabil, Scop, Task: S02.2 — Catalog și validatori

### Community 208 - "DocumentLayoutEngine.CaptureResourceFingerprint"
Cohesion: 0.09
Nodes (5): ResolvedNotationProfileEntry, ResolvedResourceFingerprint, ResolvedSubFontEntry, ResolvedTextFontEntry, TextFontRequestKey

### Community 209 - "ByzWrite — S00.5 Input, Modes & IME Probe"
Cohesion: 0.40
Nodes (4): ByzWrite — S00.5 Input, Modes & IME Probe, Checklist verificare manuală (Windows / macOS), Rulare Headless (verificare automată), Rulare Interactivă (Desktop)

### Community 210 - "HashVerificationStatus"
Cohesion: 0.40
Nodes (5): HashVerificationStatus, FileMissing, Mismatch, NotDeclared, Verified

### Community 212 - "status.md"
Cohesion: 0.06
Nodes (32): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.4 — CI Windows și macOS (build + teste headless), Context verificat, Criterii de acceptare, Scop (+24 more)

### Community 213 - "S11 — Measure and choose a recognition approach"
Cohesion: 0.50
Nodes (4): S11 — Measure and choose a recognition approach, Shared constraints, Stage gate, Tasks

### Community 214 - "S10 — Select and prepare a PDF or image passage"
Cohesion: 0.50
Nodes (4): S10 — Select and prepare a PDF or image passage, Shared constraints, Stage gate, Tasks

### Community 215 - "S07 — Finish a book and export matching PDF"
Cohesion: 0.50
Nodes (4): S07 — Finish a book and export matching PDF, Shared constraints, Stage gate, Tasks

### Community 216 - "S08 — Listen to melody and ison"
Cohesion: 0.50
Nodes (4): S08 — Listen to melody and ison, Shared constraints, Stage gate, Tasks

### Community 217 - "REM.7 — Resolve permitted compatible font coverage for book PDF and packages"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, REM.7 — Resolve permitted compatible font coverage for book PDF and packages, Requirements

### Community 218 - "S11.1 — Define a source-isolated recognition corpus and protocol"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S11.1 — Define a source-isolated recognition corpus and protocol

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

### Community 226 - "S11.2 — Build reviewed structured ground truth"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S11.2 — Build reviewed structured ground truth

### Community 227 - "S06.2 — Paginate wrapped rows with A4 geometry"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S06.2 — Paginate wrapped rows with A4 geometry, Scope limits

### Community 228 - "S06.4 — Compute incremental pagination equivalent to full layout"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S06.4 — Compute incremental pagination equivalent to full layout, Scope limits

### Community 229 - "S11.3 — Measure an online multimodal baseline on eligible samples"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S11.3 — Measure an online multimodal baseline on eligible samples

### Community 230 - "S09.3 — Apply approved martyria and fthora context rules"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S09.3 — Apply approved martyria and fthora context rules

### Community 231 - "S11.5 — Compare recognition quality, coverage and operating tradeoffs"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S11.5 — Compare recognition quality, coverage and operating tradeoffs

### Community 232 - "S11.6 — Measure whether recognition saves author time"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S11.6 — Measure whether recognition saves author time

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

### Community 274 - "Observed evidence"
Cohesion: 0.67
Nodes (3): Observed evidence, S02.3 — Contracte C#/JSON, Verification

### Community 276 - "S10.5 — Capture a region-only request and stable insertion bookmark"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S10.5 — Capture a region-only request and stable insertion bookmark

### Community 278 - "LyricsNavigationOutcome"
Cohesion: 0.33
Nodes (5): LyricsNavigationOutcome, Moved, NoClusterInSection, ReachedEndOfSection, LyricsNavigationResult

### Community 282 - "S06.5 — Navigate the paged editor through normal input"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S06.5 — Navigate the paged editor through normal input

### Community 283 - "S09.1 — Approve reference rules for extended interpretation"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S09.1 — Approve reference rules for extended interpretation

### Community 285 - "S09.4 — Interpret rhythmic signs and compound note groups"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S09.4 — Interpret rhythmic signs and compound note groups

### Community 288 - "LineFragmentKind"
Cohesion: 0.33
Nodes (6): LineFragmentKind, InlineImage, Martyria, NeumeCluster, SoftLineBreak, TextRun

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

### Community 319 - "Task: S02.6 — Clipboard intern"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S02.6 — Clipboard intern

## Knowledge Gaps
- **1629 isolated node(s):** `FontFamily`, `IsBold`, `IsItalic`, `FileName`, `MediaType` (+1624 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 2514 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **65 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Status implementare — ByzWrite` connect `Status implementare — ByzWrite` to `SemanticVersion`, `UiStrings`, `CaretPosition.AfterInline`, `BlockId`, `Result`, `ChangeSet`, `FlowParagraph`, `DocumentStyles`, `ProbeDisplayList`, `ProjectManifest`, `Regex`, `ProbeTextInputMethodClient`, `MixedDocumentFixture.Create`, `EditorSession`, `PerformanceTimeline`, `SemanticVersion`, `DocumentReducer.Apply`, `EditorInputController`, `ProjectManifestJsonCodec.ParseManifest`, `PsbookProjectStore`, `NeumeKeyMap`, `HarfBuzzTextShaper`, `ProjectDocumentWorkspace.ImportImageFromFile`, `CompositionRoot`, `RectPt`, `SkiaPagedSurfacePainter`, `Diagnostic.Error`, `LineFragment`, `ArchitectureTests`, `MusicSection`, `IsonKeyMap`, `RecoveryMetadataJsonCodec.ParseMetadata`, `MainViewModel`, `FreeTextStyleModel`, `EditorShellController`, `DefaultFontResolver`, `CaretPosition`, `LoadedFontHandle`, `NotationCatalogLoader`, `SingleLineLayoutResult`, `SingleLineLayoutEngine`, `MainWindow`, `status.md`, `EditorSurfaceDrawOp`, `ManifestFontProfileRef`, `Diagnostic`, `OperationId`, `HashSet`, `LyricsEditState`, `EditorSurfaceControl`, `CompositionRoot.BuildServiceProvider`, `LayoutSnapshot`, `LyricsOverlayRenderer`, `LineHitTester.ResolveCaretRectPt`, `DocumentLayoutEngine`, `DocumentRevision`, `ProjectDocumentWorkspace`, `ProjectManifest`, `UndoRedoHistory`, `CaretPosition`, `ClipboardFragment`?**
  _High betweenness centrality (0.167) - this node is a cross-community bridge._
- **Are the 19 inferred relationships involving `MainViewModel` (e.g. with `Obiectiv observabil` and `Obiectiv observabil`) actually correct?**
  _`MainViewModel` has 19 INFERRED edges - model-reasoned connections that need verification._
- **What connects `FontFamily`, `IsBold`, `IsItalic` to the rest of the system?**
  _1629 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Stage 11 — Recunoaștere AI: evaluare și alegerea abordării` be split into smaller, more focused modules?**
  _Cohesion score 0.09523809523809523 - nodes in this community are weakly interconnected._
- **Why does `MainViewModel` connect `MainViewModel` to `BackendRuntimeInfo`, `ParagraphStyle`, `CaretPosition.AfterInline`, `BlockId`, `Result`, `EditorSession.NavigateToBlock`, `ImmutableArray`, `MainViewModel.OnPagedLayoutFailed`, `RelayCommand`, `MixedDocumentFixture.Create`, `Status implementare — ByzWrite`, `EditorSession`, `PagedDocumentSurfaceControl`, `MainViewModel.ExportPdfAsync`, `VisualAdjustmentTarget`, `BookStyleModel.GetMusicStyleOptions`, `PsbookProjectStore`, `NeumeKeyMap`, `MainViewModel.DetachActiveSession`, `InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure`, `SkiaPagedSurfacePainter`, `MainViewModel.cs`, `PagedLayoutCoordinator`, `MusicSection`, `FreeTextStyleModel`, `EditorShellController`, `DecorationsAndPageFurnitureDesktopTests.Decorations_odd_even_margins_and_running_furniture_survive_save_move_reopen_and_render_image`, `MainWindow`, `Diagnostic`, `EditorSurfaceControl`, `CompositionRoot.BuildServiceProvider`, `LyricsOverlayRenderer`, `NotationCatalog`, `ProjectDocumentWorkspace`, `ProjectManifest`, `MainViewModel.ApplyAutosaveState`, `FreeTextModeTests`, `CaretNavigatorTests.ResolveCaretRectPt_returns_monotonically_increasing_x_across_graphemes_and_cluster`?**
  _High betweenness centrality (0.094) - this node is a cross-community bridge._
- **Are the 70 inferred relationships involving `EditorSession` (e.g. with `Obiectiv observabil` and `Obiectiv observabil`) actually correct?**
  _`EditorSession` has 70 INFERRED edges - model-reasoned connections that need verification._
- **Should `Stage 05 — Salvare, recuperare și proiecte portabile` be split into smaller, more focused modules?**
  _Cohesion score 0.10526315789473684 - nodes in this community are weakly interconnected._