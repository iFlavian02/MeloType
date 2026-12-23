# Graph Report - ByzWrite  (2026-12-23)

## Corpus Check
- 470 files · ~242,415 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 22 file(s) not represented in the graph (top: .axaml 6, .TTF 4, .props 4)

## Summary
- 5697 nodes · 16836 edges · 276 communities (242 shown, 34 thin omitted)
- Extraction: 84% EXTRACTED · 16% INFERRED · 0% AMBIGUOUS · INFERRED: 2724 edges (avg confidence: 0.87)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `e137ffe0`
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
- planning/domain-model.md
- UiStrings
- planning/acceptance-criteria.md
- Cerințe, jaloane și criterii de acceptare — ByzWrite
- Stage 00 — Exemple, riscuri și decizii verificabile
- 2. Reguli anti-drift și protocol de implementare
- Arhitectură — ByzWrite
- Status implementare — ByzWrite
- migration-report.md
- RecoverySnapshotMetadata
- CaretPosition.AfterInline
- LoadedFont
- EditorMode
- BookDocument
- ReducerContext
- ProbeDisplayList
- DisplayGlyphRun
- Regex
- EditorTextInputMethodClient
- CaretPosition.AfterInline
- NotationCatalog
- MixedDocumentFixture.Create
- JsonElement
- MainWindow
- LoadedFont
- 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)
- Task: S01.1 — Soluție, reguli de build și teste de arhitectură
- InputModels.cs
- EditorKey
- DocumentReducer.Apply
- InputProbeController.HandleKeyDown
- LayoutSnapshot
- EditorInputController.HandleKeyDown
- FontProbe.csproj
- 3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)
- AssetReference
- S00.md
- PsbookProjectStore
- NeumeKeyMap
- NotationCatalogLoader
- ComposedCluster
- ImmutableArray
- EditorPhysicalKey
- ClusterComposer.Compose
- InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure
- AutosaveCoordinator
- PsbookArchiveSerializer.Read
- Diagnostic.Error
- SignMapping
- CatalogProbe.csproj
- ResolvedSubFont
- EditorInputDispatchResult
- ImmutableArray
- CaretPosition
- DisplayListDrawOp
- CaretPosition
- ByzWrite.Layout.Contracts
- IsonKeyMap
- ByzWrite.Application.Services
- MainViewModel
- PitchDescriptor
- system_collections_immutable
- ByzWrite — `CatalogProbe` (`S00.6`)
- MusicContextNode
- EditorSurfaceControlTests.cs
- ResourceAndMissingFontPreflightTests.Preflight_passes_when_all_fonts_and_assets_are_available_and_match_manifest
- EditorShellController
- FontProfileId
- BookDocument
- LoadedFontHandle
- CatalogIssue
- SingleLineLayoutEngine
- ContextualVariantRule
- EditorShortcutMap
- SignMapping
- ClusterComposer.Compose
- EditorSurfaceDrawOp
- Task: S01.4 — CI Windows și macOS (build + teste headless)
- DocumentResourceReport
- SupportStatus
- Task
- Obiectiv observabil
- DocumentValidator.Validate
- IntegrationSmokeTests.cs
- ProjectMigrationPipeline
- CatalogSignEntry
- ByzWrite.Desktop.csproj
- LyricsEditState
- ByzWrite.Core.Documents
- EditorSurfaceControl
- AvaloniaInputMapper
- SignCategory
- AnchorRole
- SemanticVersion
- LyricsOverlayRenderer
- CompositionRoot.BuildServiceProvider
- Result.Fail
- EditorSession
- Task: S02.6 — Clipboard intern
- Result
- LinePreviewControl
- ClusterComposerTests.CreateTestProfile
- Stream
- Program.BuildAvaloniaApp
- ProjectDocumentWorkspace
- ManifestFontProfileRef
- UndoRedoHistory
- PageLayout
- PerformanceTimeline.cs
- SchemaVersionClassification
- InputProbeController.HandleKeyDown
- NeumePaletteGroup
- Architecture
- NotationFontProfile
- PsbookArchiveSerializer.Write
- WidthClass
- FreeTextStyleModel
- Diagnostic
- HeadlessPngRenderTests.Headless_png_render_matches_reference_within_antialiasing_tolerance
- HarfBuzzTextShaper
- Obiectiv observabil
- OperationId
- ClusterComposer.Compose
- SubFontDescriptor
- EditorInputSurface
- BackendRuntimeInfo
- PdfRasterProbe.cs
- TextBreakScanner
- SelectionClipboardAdjustmentsTests.EC16_Visual_drag_100_updates_then_commit_compresses_to_single_undo_preserves_pitch_and_scales_with_font_size
- Task: S00.5 — Input și taste
- DualToneAudioProbe.cs
- IScoreInterpreter.cs
- HarfBuzzTextShaper
- byzwrite_core_documents
- BlockId
- Decisions
- NotationCatalog
- Obiectiv observabil
- BookDocument
- ResultTests
- ITextShaper.Shape
- MinimalPlaybackHint
- ResolvedNotationProfile
- SpecimenRenderer.RenderMinimalSpecimen
- ByzWrite — Corpus și Fixtures (`S00.1`)
- Acceptance and requirement coverage
- ProjectAssetPayload
- LyricsAttachment
- Contracts
- SubFontRole
- Diagnostic
- GlyphRef
- IAudioBackendService
- Observed evidence
- EzReference
- ByzWrite planning migration report
- IReadOnlyList
- SkiaDisplayListRenderer.DrawLine
- ProjectMigrationReport
- ByzWrite
- MainViewModel.MainViewModel
- ComponentId
- DocumentFontReferenceCollector.CollectReferencedTextFonts
- ImageAssetImportData
- REM.8 — Expose compatible music and text font selection
- ImmutableArrayEquality.Normalize
- S06.1 — Break mixed paragraphs into deterministic visual rows
- IsonNavigationOutcome
- S06.2 — Paginate wrapped rows with A4 geometry
- S06.4 — Compute incremental pagination equivalent to full layout
- Program.Main
- GraphemeHelper.GraphemeToUtf16Index
- S06.6 — Publish only current page-layout results
- S07.4 — Export the editor’s vector page display list
- S11.4 — Evaluate a specialized candidate when baseline evidence warrants it
- PointerDragMode
- S12.5 — Distribute the experimentally selected provider
- LineFragment
- Task: S04.3 — Lyrics Mode
- S14.5 — Verify and freeze the release candidate
- ProjectManifest
- EditorSession.cs
- ArchitectureTests
- Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0)
- ShapedTextResult
- Edge cases
- Program
- S01 — Solution, shell and CI
- S02 — Immutable semantic model and transactions
- S03 — Font resolution and mixed rows
- Task: S02.5 — Istoric Undo/Redo
- S05 — Portable persistence and recovery
- S06 — Wrap and paginate long scores
- S07 — Finish a book and export matching PDF
- S08 — Listen to melody and ison
- S09 — Validate extended musical interpretation
- S10 — Select and prepare a PDF or image passage
- S11 — Measure and choose a recognition approach
- S12 — Review and insert recognition as editable notation
- S13 — Harden the integrated editor for release
- S14 — Package and demonstrate the thesis release
- Task: S04.2 — Neume Mode
- Task: S05.4 — Autosave și recovery
- ComponentUpdateKind
- ViewModelBase.cs
- S06.3 — Render viewport pages with bounded overscan
- S06.5 — Navigate the paged editor through normal input
- S07.1 — Apply reusable book styles and separate chapters from chants
- S07.2 — Lay out decorations and running page furniture
- S07.3 — Generate and stabilize an optional table of contents
- S07.5 — Prove book authoring, reopen and PDF fidelity
- S08.1 — Compile the minimal musical catalog into a timeline
- S08.2 — Synthesize two PCM voices and output and dispose cleanly
- S08.3 — Control playback and follow the sample clock
- S08.4 — Start playback from a selected neume with prior context
- S08.5 — Stop on semantic edits and handle audio loss
- S09.1 — Approve reference rules for extended interpretation
- S09.2 — Convert degrees and registers through scale profiles
- S09.3 — Apply approved martyria and fthora context rules
- S09.4 — Interpret rhythmic signs and compound note groups
- S09.5 — Publish editing versus playback coverage and prove seek
- S10.1 — Preview PDF pages on demand
- S10.2 — Preview original photos and clipboard snippets
- S10.3 — Map a selected rectangle to source pixels consistently
- S10.4 — Prepare reproducible crop and optional photo correction
- S10.5 — Capture a region-only request and stable insertion bookmark
- S11.1 — Define a source-isolated recognition corpus and protocol
- S11.2 — Build reviewed structured ground truth
- S11.3 — Measure an online multimodal baseline on eligible samples
- S11.5 — Compare recognition quality, coverage and operating tradeoffs
- S11.6 — Measure whether recognition saves author time
- S12.1 — Manage cancellable recognition jobs
- S12.2 — Validate proposals while retaining unresolved recognition
- S12.3 — Review and correct a proposal beside the source
- S12.4 — Insert reviewed notation with one semantic transaction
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
- S01.1 — Soluție, reguli de build și teste de arhitectură
- S01.2 — Fereastra aplicației
- FreeTextEditPlanner.PlanInsertStyledText
- REM.3 — Stabilize the S05 recovery freshness regression
- REM.4 — Make recovery package and metadata publication interruption-safe
- S01.4 — CI Windows și macOS (build + teste headless)

## God Nodes (most connected - your core abstractions)
1. `MainViewModel` - 207 edges
2. `EditorSession` - 204 edges
3. `UiStrings` - 135 edges
4. `Status implementare — ByzWrite` - 111 edges
5. `EditorInputController` - 75 edges
6. `ByzWrite.Core.Documents` - 74 edges
7. `InputProbeController` - 70 edges
8. `EditorSurfaceControl` - 70 edges
9. `NeumeCluster` - 69 edges
10. `DefaultFontResolver` - 63 edges

## Surprising Connections (you probably didn't know these)
- `Criterii de acceptare` --references--> `UiStrings`  [INFERRED]
  docs/tasks/S01.2.md → src/ByzWrite.Desktop/Resources/UiStrings.cs
- `Observed evidence` --references--> `UiStrings`  [INFERRED]
  tasks/S01.2.md → src/ByzWrite.Desktop/Resources/UiStrings.cs
- `Criterii de acceptare` --references--> `DocumentRevision`  [INFERRED]
  docs/tasks/S05.4.md → src/ByzWrite.Core/Documents/DocumentIds.cs
- `7. Evaluarea Porții Stage 00 (`M0`)` --references--> `ProbeDisplayList`  [INFERRED]
  docs/notation-catalog.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.6.md → spikes/font-probe/Models/ProbeDisplayList.cs

## Import Cycles
- None detected.

## Communities (276 total, 34 thin omitted)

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
Cohesion: 0.11
Nodes (15): InputProbeController, ActiveNodeIndex, ActiveParagraphIndex, DocumentRevision, EventLog, IsComposing, Mode, Paragraphs (+7 more)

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

### Community 9 - "planning/domain-model.md"
Cohesion: 0.10
Nodes (17): DM-01 Semantic document, DM-02 Music and logical position, DM-03 Caret, anchors and fonts, Domain model, 1. Contracte între module, 2. Tipuri comune, 3.1 Layout, 3.2 Audiție și pornire din mijloc (+9 more)

### Community 10 - "UiStrings"
Cohesion: 0.03
Nodes (127): UiStrings, ActiveClusterIsonPrefix, ActiveClusterNone, ActiveClusterSectionTitle, AppTitle, DeleteClusterButton, DialogInsertImageTitle, DialogOpenProjectTitle (+119 more)

### Community 12 - "Cerințe, jaloane și criterii de acceptare — ByzWrite"
Cohesion: 0.25
Nodes (7): 1. Cerințe confirmate și limite, 2. Ordine de lucru, jaloane și calendar orientativ, 3. Criterii de acceptare și trasabilitate, 4. Puncte deschise, 5. Extensii după versiunea de licență, 6. Surse tehnice, Cerințe, jaloane și criterii de acceptare — ByzWrite

### Community 13 - "Stage 00 — Exemple, riscuri și decizii verificabile"
Cohesion: 0.29
Nodes (7): S00.1 — Corpus și inventar, S00.2 — Probă de fonturi, compunere psaltică și text, S00.3 — Probă AI timpurie, S00.4 — Alegerea dependențelor, S00.5 — Input și taste, S00.6 — Înghețarea primului catalog, Stage 00 — Exemple, riscuri și decizii verificabile

### Community 14 - "2. Reguli anti-drift și protocol de implementare"
Cohesion: 0.29
Nodes (6): 1. Ghid de rutare pentru agentul de cod, 2. Reguli anti-drift și protocol de implementare, Harta fișierelor, PLAN — ByzWrite (Editor de documente și muzică psaltică), Reguli stricte (valabile în toate stage-urile), Template de task (`docs/tasks/<ID>.md`)

### Community 15 - "Arhitectură — ByzWrite"
Cohesion: 0.33
Nodes (5): 1. Decizii de arhitectură, 2. Convenții obligatorii de cod (înghețate din Stage 01), 3. Proiecte și dependențe, 4. Cele trei reprezentări, Arhitectură — ByzWrite

### Community 16 - "Status implementare — ByzWrite"
Cohesion: 0.08
Nodes (23): Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.2 — Text shaping (HarfBuzz), Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.5 — Preview, hit-test și randare headless PNG (+15 more)

### Community 17 - "migration-report.md"
Cohesion: 0.09
Nodes (12): S02.6 — Clipboard intern, Verification, S04.1 — Controller de input și caret, Verification, S04.3 — Lyrics Mode, Verification, S04.6 — Selecție, clipboard și ajustări, Verification (+4 more)

### Community 18 - "RecoverySnapshotMetadata"
Cohesion: 0.06
Nodes (33): RecoveryFreshnessEvaluator, RecoveryFreshnessStatus, NewerThanOriginal, Recoverable, SupersededByNewerManualSave, RecoverySnapshotCandidate, CurrentOriginalFileLastWriteUtc, CurrentOriginalManifestSavedUtc (+25 more)

### Community 19 - "CaretPosition.AfterInline"
Cohesion: 0.20
Nodes (3): Obiectiv observabil, LyricsNavigationResult, LyricsModeTests

### Community 20 - "LoadedFont"
Cohesion: 0.13
Nodes (12): FontRegistry, TextFont, LoadedFont, CmapMode, FamilyName, FilePath, FontId, HbFace (+4 more)

### Community 21 - "EditorMode"
Cohesion: 0.09
Nodes (18): 1. Moduri de editare și comutare (`R02`, `R03`, `S00.5`), Reguli de paritate Toolbar ↔ Tastatură și `EC13`, Schema de scurtături remapabile (`ShortcutMap`), Context verificat, Criterii de acceptare, Scop, Task: S04.1 — Controller de input și caret, EditorMode (+10 more)

### Community 22 - "BookDocument"
Cohesion: 0.03
Nodes (69): Context verificat, Criterii de acceptare, Scop, Task: S05.1 — Serializare versionată (`.psbook`: `document.json`, `manifest.json`, resurse), BookDocument, Assets, Blocks, DocumentId (+61 more)

### Community 23 - "ReducerContext"
Cohesion: 0.20
Nodes (8): ReducerContext, AddedSectionIds, Document, Flags, ForceFullReflow, SectionsPotentiallyEmptied, SelectionAfter, SplitRightInlineIds

### Community 24 - "ProbeDisplayList"
Cohesion: 0.06
Nodes (33): 1. Context, 2. Decision Summary, 3. Mandatory Invariant: Unified Shaping (Editor = PDF), 4. Exact APIs Consumed, 5. Native Assets & Supported Platforms Matrix, 6. Licensing Audit, 7. Rejected Alternatives, 8. Verification Evidence (+25 more)

### Community 25 - "DisplayGlyphRun"
Cohesion: 0.12
Nodes (15): Context verificat, DisplayGlyph, DisplayGlyphRun, BlockId, BoundsPt, ColorHex, Font, Glyphs (+7 more)

### Community 26 - "Regex"
Cohesion: 0.15
Nodes (4): CatalogValidator, GlyphRef, ProfileValidator, LogSanitizer

### Community 27 - "EditorTextInputMethodClient"
Cohesion: 0.08
Nodes (16): Controller, ProbeTextInputMethodClient, CursorRectangle, Selection, SupportsPreedit, SupportsSurroundingText, SurroundingText, TextViewVisual (+8 more)

### Community 28 - "CaretPosition.AfterInline"
Cohesion: 0.15
Nodes (12): HitTestKind, InlineImage, Ison, Lyrics, Martyria, NeumeCluster, NeumeComponent, None (+4 more)

### Community 29 - "NotationCatalog"
Cohesion: 0.09
Nodes (20): ITranscriptionImporter, TranscriptionImportTransactionResult, TranscriptionImporter, NotationCatalog, CatalogId, CatalogVersion, Description, DisplayName (+12 more)

### Community 30 - "MixedDocumentFixture.Create"
Cohesion: 0.04
Nodes (45): Context verificat, Criterii de acceptare, Scop, Task: S05.5 — Resurse și fonturi lipsă (Poarta M1), ChapterBreakBlock, PagePolicy, StartsNewMusicSection, Title (+37 more)

### Community 31 - "JsonElement"
Cohesion: 0.14
Nodes (5): BookDocumentJsonCodec, AssetId, Value, ComponentId, Value

### Community 32 - "MainWindow"
Cohesion: 0.20
Nodes (3): App, MainWindow, Program

### Community 33 - "LoadedFont"
Cohesion: 0.10
Nodes (14): ValidationSummary, FontLoader, TextFont, LoadedFont, ActualSha256, CmapMode, FamilyName, FilePath (+6 more)

### Community 34 - "4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)"
Cohesion: 0.20
Nodes (9): 2. Arhitectura de input în Avalonia (`S3`, `S04.1`, `S04.5`), 3. Diferențe de platformă: Windows vs. macOS (`R01`, `S00.5`), 4.1 `Neume Mode` (`F9`), 4.2 `Ison Mode` (`F10`), 4.3 `Free Text Mode` (`F11` — confirmat), 4.4 `Lyrics Mode` (`F12`), 4.5 Scurtături globale și navigare, 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`) (+1 more)

### Community 35 - "Task: S01.1 — Soluție, reguli de build și teste de arhitectură"
Cohesion: 0.13
Nodes (12): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.1 — Soluție, reguli de build și teste de arhitectură, DiagnosticSeverity, Error (+4 more)

### Community 36 - "InputModels.cs"
Cohesion: 0.23
Nodes (6): IProbeNode, Id, ProbeEventLogEntry, ProbeNeumeNode, ProbeParagraph, ProbeTextNode

### Community 37 - "EditorKey"
Cohesion: 0.03
Nodes (59): EditorKey, A, B, Backspace, C, D, D0, D1 (+51 more)

### Community 38 - "DocumentReducer.Apply"
Cohesion: 0.10
Nodes (34): Criterii de acceptare, Criterii de acceptare, FlowParagraph, HeadingLevel, Inlines, KeepWithNext, ParagraphStyleId, PageBreakBlock (+26 more)

### Community 39 - "InputProbeController.HandleKeyDown"
Cohesion: 0.29
Nodes (3): HeadlessProbeRunner, InputProbeReport, ScenarioResult

### Community 40 - "LayoutSnapshot"
Cohesion: 0.11
Nodes (19): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.3 — Contracte C#/JSON, LayoutSnapshot, Diagnostics, FontProfileVersions (+11 more)

### Community 41 - "EditorInputController.HandleKeyDown"
Cohesion: 0.12
Nodes (11): AutosaveOptions, DebounceDelay, Enabled, MaxDelay, EditorKeyEvent, EditorTextInputEvent, VisualAdjustmentTarget, PackageResourcesAndMissingFontsTests (+3 more)

### Community 42 - "FontProbe.csproj"
Cohesion: 0.25
Nodes (7): net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4), Avalonia.Themes.Fluent (12.1.4), HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 43 - "3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)"
Cohesion: 0.12
Nodes (16): 1. Legenda statusului pe 4 axe, 2. Corecturi de denumire față de proba experimentală `S00.2`, 3.1 Semne de interval de bază (`IntervalBase` — 10 semne), 3.2 Semne de interval compuse (`IntervalCompound` — 6 semne), 3.3 Semne temporale (`TimeSign` — 7 semne), 3.4 Semne calitative (`QualitySign` — 5 semne), 3.5 Ftorale (`Fthora` — 4 semne), 3.6 Mărturii (`Martyria` — 7 semne) (+8 more)

### Community 44 - "AssetReference"
Cohesion: 0.08
Nodes (24): AssetKind, Font, Image, SourceScan, AssetReference, ByteLength, DisplayName, Id (+16 more)

### Community 45 - "S00.md"
Cohesion: 0.05
Nodes (42): Gate, REM — Protect the implemented baseline, Tasks by priority, Observed baseline, S00 — Feasibility and notation catalog, Stage gate and follow-up, Tasks, ByzWrite — S00.5 Input, Modes & IME Probe (+34 more)

### Community 46 - "PsbookProjectStore"
Cohesion: 0.06
Nodes (31): Obiectiv observabil, IRecoveryStore, RecoveryWriteRequest, Assets, BaseSavedRevision, Document, DocumentRevision, OriginalFileLastWriteUtc (+23 more)

### Community 47 - "NeumeKeyMap"
Cohesion: 0.15
Nodes (9): EditorKeyModifiers, Alt, Control, Meta, None, Shift, NeumeKeyMap, PaletteItems (+1 more)

### Community 48 - "NotationCatalogLoader"
Cohesion: 0.14
Nodes (9): Context verificat, Obiectiv observabil, Scop, Task: S02.2 — Catalog și validatori, NotationCatalogLoader, Observed evidence, S02.2 — Catalog și validatori, Verification (+1 more)

### Community 49 - "ComposedCluster"
Cohesion: 0.10
Nodes (20): ComposedCluster, AdvanceWidthPt, BaseAdvancePt, BaseBoundsPt, ClusterId, CombinedBoundsPt, Diagnostics, IsonAnchorPt (+12 more)

### Community 50 - "ImmutableArray"
Cohesion: 0.03
Nodes (63): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, CatalogIssue, CatalogSignEntry, CatalogTier, ExtendedPlanned (+55 more)

### Community 51 - "EditorPhysicalKey"
Cohesion: 0.04
Nodes (47): EditorPhysicalKey, Backslash, Digit0, Digit1, Digit2, Digit3, Digit4, Digit5 (+39 more)

### Community 52 - "ClusterComposer.Compose"
Cohesion: 0.10
Nodes (10): ClusterComposer, ClusterPartKind, Base, Component, Ison, ComposedClusterPart, ComposedLyrics, Observed evidence (+2 more)

### Community 53 - "InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure"
Cohesion: 0.07
Nodes (7): InfrastructureServiceCollectionExtensions, StubAudioBackendService, StubFileSystemService, StubFontAssetDiscoveryService, StubPdfRuntimeService, StubRecognitionBackendService, StubServiceOverrides

### Community 54 - "AutosaveCoordinator"
Cohesion: 0.18
Nodes (5): AutosaveCoordinator, CurrentState, Options, AutosaveState, Initial

### Community 55 - "PsbookArchiveSerializer.Read"
Cohesion: 0.10
Nodes (18): ProjectArchiveLimits, CompressionRatioMinBytes, Default, MaxCompressionRatio, MaxDocumentBytes, MaxEntryCount, MaxManifestBytes, MaxPreviewBytes (+10 more)

### Community 56 - "Diagnostic.Error"
Cohesion: 0.13
Nodes (11): ProjectManifestJsonCodec, RecoveryMetadataJsonCodec, NotationFontProfileLoader, AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, CoordinatePoint (+3 more)

### Community 57 - "SignMapping"
Cohesion: 0.04
Nodes (55): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+47 more)

### Community 58 - "CatalogProbe.csproj"
Cohesion: 0.40
Nodes (4): net10.0, HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 59 - "ResolvedSubFont"
Cohesion: 0.11
Nodes (14): LoadedProfileEntry, FontIdentity, ResolvedSubFont, ActualIdentity, Descriptor, Diagnostics, HashStatus, IsLoaded (+6 more)

### Community 60 - "EditorInputDispatchResult"
Cohesion: 0.09
Nodes (7): EditorInputController, Clipboard, IsonKeys, LastResult, NeumeKeys, Session, Shortcuts

### Community 61 - "ImmutableArray"
Cohesion: 0.04
Nodes (48): DocumentContractValidator, BoundingBox, TranscriptionClusterProposal, BaseSignId, Bounds, Components, Confidence, IsonChange (+40 more)

### Community 63 - "DisplayListDrawOp"
Cohesion: 0.14
Nodes (5): DisplayListControl, DisplayList, DisplayListDrawOp, Bounds, ViewLocator

### Community 64 - "CaretPosition"
Cohesion: 0.06
Nodes (34): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.1 — Tipurile de document (strict imutabile), Criterii de acceptare, Context verificat, Scop (+26 more)

### Community 65 - "ByzWrite.Layout.Contracts"
Cohesion: 0.10
Nodes (10): ByzWrite.Spikes.FontProbe, ByzWrite.Spikes.FontProbe.Models, ByzWrite.Spikes.FontProbe.Rendering, ByzWrite.Spikes.CatalogProbe.Models, ByzWrite.Spikes.FontProbe.Export, ByzWrite.Spikes.CatalogProbe, ByzWrite.Spikes.FontProbe.Services, ByzWrite.Spikes.CatalogProbe.Services (+2 more)

### Community 66 - "IsonKeyMap"
Cohesion: 0.11
Nodes (13): ActiveIsonStatus, ActiveIsonStatus, Empty, IsonKeyMap, PaletteItems, IsonLocalMarkerState, None, Set (+5 more)

### Community 67 - "ByzWrite.Application.Services"
Cohesion: 0.07
Nodes (11): ByzWrite.Application.Services, ByzWrite.Core.Results, ByzWrite.Infrastructure.Catalog, ByzWrite.Application.Logging, ByzWrite.Infrastructure.Recognition, ByzWrite.Infrastructure.Logging, ByzWrite.Infrastructure.DependencyInjection, ByzWrite.UnitTests.Logging (+3 more)

### Community 68 - "MainViewModel"
Cohesion: 0.03
Nodes (80): MainViewModel, ActiveAutosaveCoordinator, ActiveClusterComponents, ActiveClusterLabel, ActiveDocumentId, ActiveInputController, ActiveIsonEffectiveStateLabel, ActiveIsonLocalState (+72 more)

### Community 69 - "PitchDescriptor"
Cohesion: 0.05
Nodes (36): IsonPolicy, AllowImplicitStart, Default, InitialIsonPitch, IsEnabled, MusicSection, DefaultFontProfileId, DefaultMusicStyleId (+28 more)

### Community 70 - "system_collections_immutable"
Cohesion: 0.11
Nodes (8): ByzWrite.IntegrationTests.Storage, ByzWrite.Application.Contracts, ByzWrite.Infrastructure.Fonts, ByzWrite.Core.Contracts, ByzWrite.Layout.Preflight, ByzWrite.Core.Fonts, ByzWrite.Infrastructure.Storage, ByzWrite.Layout.Contracts

### Community 72 - "MusicContextNode"
Cohesion: 0.05
Nodes (39): Obiectiv observabil, TranscriptionImportResult, InlineImage, Alignment, AltText, AssetId, HeightPt, WidthPt (+31 more)

### Community 73 - "EditorSurfaceControlTests.cs"
Cohesion: 0.08
Nodes (16): ByzWrite.Spikes.InputProbe, ByzWrite.Desktop.Input, ByzWrite.Spikes.FontProbe.UI, ByzWrite.Desktop.Controls, ByzWrite.Desktop.Views, ByzWrite.Desktop.Services, ByzWrite.Application.Editing, ByzWrite.Desktop (+8 more)

### Community 74 - "ResourceAndMissingFontPreflightTests.Preflight_passes_when_all_fonts_and_assets_are_available_and_match_manifest"
Cohesion: 0.20
Nodes (11): ManifestTextFontRef, Embedded, FontFamily, FontVersion, IsBold, IsItalic, Sha256, DocumentResourcePreflightService (+3 more)

### Community 75 - "EditorShellController"
Cohesion: 0.09
Nodes (17): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.2 — Fereastra aplicației, EditorMode, FreeText, Ison (+9 more)

### Community 76 - "FontProfileId"
Cohesion: 0.05
Nodes (22): RectPt, Bottom, Left, Right, Top, NotationFontPickerEntry, CompositionStrategy, Diagnostics (+14 more)

### Community 77 - "BookDocument"
Cohesion: 0.07
Nodes (9): ActiveTextStyle, FreeTextEditPlanner, TextRunSlice, FreeTextStylePlan, CaretNavigator, ParagraphStopTable, ClipboardPlanner, CaretNavigatorTests (+1 more)

### Community 78 - "LoadedFontHandle"
Cohesion: 0.09
Nodes (14): FontBinaryInspector, LoadedFontHandle, CacheKey, CmapMode, HbFace, HbFont, Identity, ScaleFactor (+6 more)

### Community 79 - "CatalogIssue"
Cohesion: 0.07
Nodes (24): CatalogIssue, AffectedSignIds, Description, IssueId, Owner, ResolutionCriteria, Severity, Status (+16 more)

### Community 80 - "SingleLineLayoutEngine"
Cohesion: 0.11
Nodes (13): SingleLineLayoutEngine, ParagraphLayoutResult, BlockId, BoundsPt, Diagnostics, HitTestIndex, MaxWidthPt, Rows (+5 more)

### Community 81 - "ContextualVariantRule"
Cohesion: 0.08
Nodes (20): ContextualCondition, AnchorRole, BaseSignIds, BaseWidthClass, PresentComponentSignIds, PreviousSignIds, ContextualVariantRule, AdvancePolicy (+12 more)

### Community 82 - "EditorShortcutMap"
Cohesion: 0.13
Nodes (13): EditorInputDispatchOutcome, DeferredAltGr, DeferredToIme, Handled, RejectedWithDiagnostic, Unhandled, EditorInputDispatchResult, EditorKeyChord (+5 more)

### Community 83 - "SignMapping"
Cohesion: 0.10
Nodes (16): NotationColorRole, Accent, PrimaryInk, RubricRed, SignMapping, AdvancePolicy, Anchors, AttachPoint (+8 more)

### Community 84 - "ClusterComposer.Compose"
Cohesion: 0.06
Nodes (36): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+28 more)

### Community 85 - "EditorSurfaceDrawOp"
Cohesion: 0.14
Nodes (6): EditorSurfaceDrawOp, Bounds, Line, PaddingPt, Painter, ZoomFactor

### Community 86 - "Task: S01.4 — CI Windows și macOS (build + teste headless)"
Cohesion: 0.18
Nodes (9): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.4 — CI Windows și macOS (build + teste headless), Acceptance and verification, Code context, REM.5 — Enforce the existing Desktop composition dependency rule (+1 more)

### Community 87 - "DocumentResourceReport"
Cohesion: 0.10
Nodes (17): DocumentResourceReport, Assets, CanExportAsIdentical, Diagnostics, Fonts, HasFontHashOrVersionMismatch, HasMissingAssets, HasMissingFonts (+9 more)

### Community 88 - "SupportStatus"
Cohesion: 0.12
Nodes (20): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, DisplaySupportStatus, MappedUnverified, Planned, Unsupported (+12 more)

### Community 89 - "Task"
Cohesion: 0.06
Nodes (17): IPdfRasterizer, RasterizedPageResult, IProjectStore, ITranscriptionProvider, IProjectFileDialogService, ProjectFileDialogRequest, AvaloniaProjectFileDialogService, ILayoutEngine (+9 more)

### Community 90 - "Obiectiv observabil"
Cohesion: 0.39
Nodes (4): Obiectiv observabil, LyricsCommitAndAdvanceResult, SetLyricsOperation, Observed evidence

### Community 91 - "DocumentValidator.Validate"
Cohesion: 0.13
Nodes (11): Obiectiv observabil, IInternalClipboard, CurrentPayload, InMemoryClipboard, CurrentPayload, ClipboardCodec, ClipboardPayload, IsEmpty (+3 more)

### Community 92 - "IntegrationSmokeTests.cs"
Cohesion: 0.12
Nodes (10): ByzWrite.Infrastructure, ByzWrite.IntegrationTests, ByzWrite.Playback, ByzWrite.Layout, ByzWrite.Application, ApplicationAssemblyMarker, InfrastructureAssemblyMarker, LayoutAssemblyMarker (+2 more)

### Community 93 - "ProjectMigrationPipeline"
Cohesion: 0.25
Nodes (6): ProjectMigrationStepRecord, Description, FromVersion, Target, ToVersion, ProjectMigrationPipeline

### Community 94 - "CatalogSignEntry"
Cohesion: 0.09
Nodes (20): CatalogSignEntry, AllowedAnchorRoles, Category, Compatibility, DefaultShortcut, EzReference, MinimalPlaybackHint, NameEl (+12 more)

### Community 95 - "ByzWrite.Desktop.csproj"
Cohesion: 0.06
Nodes (42): Avalonia, Avalonia.Desktop, Avalonia.Fonts.Inter, Avalonia.Headless.XUnit, Avalonia.Themes.Fluent, AvaloniaUI.DiagnosticsSupport, CommunityToolkit.Mvvm, HarfBuzzSharp (+34 more)

### Community 96 - "LyricsEditState"
Cohesion: 0.11
Nodes (17): LyricsEditState, BlockId, CaretGraphemeOffset, ClusterId, DraftText, HasSelection, HasTargetCluster, Inactive (+9 more)

### Community 97 - "ByzWrite.Core.Documents"
Cohesion: 0.09
Nodes (14): ByzWrite.UnitTests.Fonts, ByzWrite.UnitTests.Editing, ByzWrite.Core.Catalog, ByzWrite.Core.Validation, ByzWrite.Core.Documents, ByzWrite.Infrastructure.Rendering, ByzWrite.UnitTests.Fixtures, ByzWrite.UnitTests.Documents (+6 more)

### Community 98 - "EditorSurfaceControl"
Cohesion: 0.08
Nodes (12): EditorSurfaceControl, ActiveClusterIsonVisualState, CaretRectDip, IsEndOfSectionIndicatorVisible, IsLyricsFieldVisible, LastDispatchResult, LayoutResult, LyricsFieldRectDip (+4 more)

### Community 100 - "SignCategory"
Cohesion: 0.10
Nodes (17): CompatibilityRules, CanBeClusterBase, CanBeComponent, MaxPerCluster, MutuallyExclusiveWith, RequiredBaseCategories, SignCategory, Accidental (+9 more)

### Community 101 - "AnchorRole"
Cohesion: 0.11
Nodes (17): AnchorRole, Above, Below, BottomRight, Center, Ison, Left, Lyrics (+9 more)

### Community 102 - "SemanticVersion"
Cohesion: 0.23
Nodes (4): SemanticVersion, Major, Minor, Patch

### Community 104 - "CompositionRoot.BuildServiceProvider"
Cohesion: 0.04
Nodes (24): App, Services, MainWindow, PointPt, Zero, MeasuredClusterResult, AdvanceWidthPt, CombinedBoundsPt (+16 more)

### Community 105 - "Result.Fail"
Cohesion: 0.15
Nodes (11): Obiectiv observabil, Obiectiv observabil, ActiveCluster, INotationCatalogProvider, DeleteSelectionOperation, SetIsonOperation, UpdateComponentOperation, FileNotationCatalogProvider (+3 more)

### Community 106 - "EditorSession"
Cohesion: 0.05
Nodes (28): Obiectiv observabil, EditorSession, ActiveMode, ActiveTextStyleId, ActiveVisualDrag, CanRedo, CanUndo, Caret (+20 more)

### Community 107 - "Task: S02.6 — Clipboard intern"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S02.6 — Clipboard intern

### Community 108 - "Result"
Cohesion: 0.16
Nodes (5): Result, Error, IsFailure, IsSuccess, Value

### Community 109 - "LinePreviewControl"
Cohesion: 0.12
Nodes (13): ILinePreviewPainter, LinePreviewControl, LastHitResult, LayoutResult, LinePreviewDrawOp, Bounds, Line, PaddingPt (+5 more)

### Community 110 - "ClusterComposerTests.CreateTestProfile"
Cohesion: 0.11
Nodes (17): LicensingMetadata, AllowDocumentEmbedding, AllowPdfEmbedding, AllowRedistribution, AttributionNotice, LicenseName, LicenseUrl, Notes (+9 more)

### Community 111 - "Stream"
Cohesion: 0.11
Nodes (8): LocalAtomicFileCommitter, Instance, FailingWriteStream, CanRead, CanSeek, CanWrite, Length, Position

### Community 113 - "ProjectDocumentWorkspace"
Cohesion: 0.08
Nodes (24): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S05.2 — Save/Open/Save As, ManualSaveCompletedEventArgs, ProjectDocumentWorkspace, CurrentFilePath (+16 more)

### Community 114 - "ManifestFontProfileRef"
Cohesion: 0.13
Nodes (11): ManifestFontProfileRef, DisplayName, Embedded, ProfileId, ProfileVersion, SubFonts, ManifestFontSubFontInfo, FamilyName (+3 more)

### Community 115 - "UndoRedoHistory"
Cohesion: 0.09
Nodes (23): UndoEntry, UndoHistoryOptions, MaxCoalescedCharacters, MaxEntries, MaxEstimatedMemoryBytes, TypingCoalesceWindow, UndoRedoHistory, CanRedo (+15 more)

### Community 116 - "PageLayout"
Cohesion: 0.22
Nodes (6): SizePt, Empty, PageLayout, Lines, PageIndex, SizePt

### Community 117 - "PerformanceTimeline.cs"
Cohesion: 0.20
Nodes (7): PerformanceEvent, PerformanceVoice, Ison, Melody, RationalBeat, Denominator, Numerator

### Community 118 - "SchemaVersionClassification"
Cohesion: 0.18
Nodes (7): ContractVersions, SchemaVersionClassification, Future, Invalid, LegacyMigratable, LegacyUnsupported, Supported

### Community 120 - "NeumePaletteGroup"
Cohesion: 0.25
Nodes (8): NeumePaletteGroup, Fthora, IntervalBase, IntervalCompound, Martyria, MeasureAndBreath, QualitySign, TimeSign

### Community 121 - "Architecture"
Cohesion: 0.50
Nodes (4): ARCH-01 Component boundaries, ARCH-02 From input to save and recovery, ARCH-03 Derived data and asynchronous ownership, Architecture

### Community 122 - "NotationFontProfile"
Cohesion: 0.10
Nodes (15): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos, NotationFontProfile, CompositionStrategy, DisplayName, Licensing (+7 more)

### Community 123 - "PsbookArchiveSerializer.Write"
Cohesion: 0.20
Nodes (5): PsbookArchiveSerializer, Observed evidence, S05.1 — Serializare versionată, Verification, PsbookMigrationAndValidationTests

### Community 124 - "WidthClass"
Cohesion: 0.50
Nodes (4): WidthClass, Medium, Narrow, Wide

### Community 125 - "FreeTextStyleModel"
Cohesion: 0.13
Nodes (10): FreeTextColorPreset, FreeTextStyleModel, BodyStyleId, DefaultColorPresets, DefaultStylePresets, EmphasisStyleId, HeadingStyleId, RubricStyleId (+2 more)

### Community 126 - "Diagnostic"
Cohesion: 0.22
Nodes (6): Diagnostic, Code, Message, Severity, SourceId, Result

### Community 127 - "HeadlessPngRenderTests.Headless_png_render_matches_reference_within_antialiasing_tolerance"
Cohesion: 0.12
Nodes (11): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.3 — Compoziție de cluster + Golden Tests geometrice, HarfBuzzNotationGlyphMetricsProvider, INotationGlyphMetricsProvider, ClusterGoldenTests (+3 more)

### Community 128 - "HarfBuzzTextShaper"
Cohesion: 0.15
Nodes (4): HarfBuzzTextShaper, CacheEntry, ShapedTextMetrics, ShapedTextMetricsTests

### Community 129 - "Obiectiv observabil"
Cohesion: 0.18
Nodes (8): Obiectiv observabil, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S05.3 — Migrații și validarea arhivei, ProjectPackagePath, DiagnosticCodes

### Community 130 - "OperationId"
Cohesion: 0.07
Nodes (16): Context verificat, Criterii de acceptare, Scop, Task: S01.3 — Composition root și servicii, OperationId, CompositionRoot, StructuredOperationLogger, Observed evidence (+8 more)

### Community 131 - "ClusterComposer.Compose"
Cohesion: 0.11
Nodes (15): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos, LicensingMetadata, NotationFontProfile, ProfileMetrics, MeasuredInlineItem (+7 more)

### Community 132 - "SubFontDescriptor"
Cohesion: 0.08
Nodes (23): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, AscenderUnits, BaselineShiftEm, CmapMode (+15 more)

### Community 134 - "BackendRuntimeInfo"
Cohesion: 0.24
Nodes (3): BackendRuntimeInfo, IFontAssetDiscoveryService, HarfBuzzFontAssetDiscoveryService

### Community 135 - "PdfRasterProbe.cs"
Cohesion: 0.22
Nodes (4): ByzWrite.Infrastructure.Pdf, PdfRasterProbe, PdfRasterReport, SkiaPdfRuntimeService

### Community 136 - "TextBreakScanner"
Cohesion: 0.31
Nodes (3): TextBreakScanner, GraphemeInfo, TextBreakSegment

### Community 137 - "SelectionClipboardAdjustmentsTests.EC16_Visual_drag_100_updates_then_commit_compresses_to_single_undo_preserves_pitch_and_scales_with_font_size"
Cohesion: 0.38
Nodes (5): SelectionClipboardAdjustmentsTests, FakeFontResolver, LoadDiagnostics, FakeGlyphMetrics, FakeTextShaper

### Community 138 - "Task: S00.5 — Input și taste"
Cohesion: 0.29
Nodes (6): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.5 — Input și taste

### Community 140 - "IScoreInterpreter.cs"
Cohesion: 0.25
Nodes (3): ByzWrite.Playback.Contracts, AudioDeviceConfig, ScoreInterpretationOptions

### Community 141 - "HarfBuzzTextShaper"
Cohesion: 0.09
Nodes (15): DefaultFontResolver, CachedTextFontEntry, LoadDiagnostics, TextFontCacheKey, FontResolverOptions, AdditionalFontSearchDirectories, DefaultFallbackNotationProfileId, FallbackTextFontFamilies (+7 more)

### Community 142 - "byzwrite_core_documents"
Cohesion: 0.07
Nodes (6): ByzWrite.Desktop.Resources, ByzWrite.UnitTests.Contracts, ByzWrite.Layout.Lines, ByzWrite.UnitTests.Architecture, ByzWrite.Layout.HitTesting, ByzWrite.UnitTests.Layout

### Community 143 - "BlockId"
Cohesion: 0.11
Nodes (21): Criterii de acceptare, DocumentBlock, Id, BlockId, Value, DeleteBlockOperation, DeleteForwardOperation, DeleteInlineOperation (+13 more)

### Community 144 - "Decisions"
Cohesion: 0.25
Nodes (8): ADR-001 Platform dependencies, ADR-002 Oversize line content, ADR-003 Restricted fonts in exported PDF, ADR-004 Recognition experiment data, ADR-005 Extended musical rules, ADR-006 Recognition provider and rollout, ADR-007 Release audience and Mac coverage, Decisions

### Community 145 - "NotationCatalog"
Cohesion: 0.12
Nodes (10): Obiectiv observabil, Observed evidence, EditorSurfaceControlTests, FreeTextModeTests, StubCatalogProvider, IsonModeTests, StubCatalogProvider, NeumeModeTests (+2 more)

### Community 146 - "Obiectiv observabil"
Cohesion: 0.29
Nodes (6): Obiectiv observabil, BackendRuntimeRegistry, IBackendRuntimeRegistry, IFileSystemService, IPdfRuntimeService, IRecognitionBackendService

### Community 147 - "BookDocument"
Cohesion: 0.04
Nodes (45): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.4 — Tranzacții de editare (`DocumentReducer` + `EC01–EC09`), ChangeFlags, Assets, Layout (+37 more)

### Community 149 - "ITextShaper.Shape"
Cohesion: 0.24
Nodes (7): Context verificat, Criterii de acceptare, Scop, Task: S03.1 — Resolver de fonturi, Context verificat, ITextShaper, ResolvedFontRef

### Community 150 - "MinimalPlaybackHint"
Cohesion: 0.20
Nodes (7): MinimalPlaybackHint, BeatsDelta, DurationDivisor, IsonPitch, Notes, StepDelta, StepSequence

### Community 151 - "ResolvedNotationProfile"
Cohesion: 0.11
Nodes (18): Obiectiv observabil, HashVerificationStatus, FileMissing, Mismatch, NotDeclared, Verified, NotationFallbackMode, DiagnosticPlaceholder (+10 more)

### Community 152 - "SpecimenRenderer.RenderMinimalSpecimen"
Cohesion: 0.23
Nodes (4): SpecimenGlyphRun, SpecimenRenderer, SpecimenRenderResult, GuideLine

### Community 153 - "ByzWrite — Corpus și Fixtures (`S00.1`)"
Cohesion: 0.33
Nodes (6): 1.1 Fonturi EZ (`Assets/fonts/`), 1.2 Documentație EZ, 1. Materiale de referință EZ disponibile în repository, 2. Fixtures reale necesare de la autor (`S00.1`), 3. Date sintetice (etichetate separat), ByzWrite — Corpus și Fixtures (`S00.1`)

### Community 154 - "Acceptance and requirement coverage"
Cohesion: 0.33
Nodes (6): Acceptance and requirement coverage, Edge-case routing, Legacy task trace, Milestones, Performance and launch scope, Requirements

### Community 155 - "ProjectAssetPayload"
Cohesion: 0.10
Nodes (14): ProjectAssetPayload, AssetId, ByteLength, Content, MediaType, RelativePath, Sha256, ProjectPackage (+6 more)

### Community 156 - "LyricsAttachment"
Cohesion: 0.13
Nodes (15): SignComponent, AnchorRole, Id, SemanticRole, SignId, SoftLineBreak, LyricsAttachment, Language (+7 more)

### Community 157 - "Contracts"
Cohesion: 0.33
Nodes (6): Contracts, CT-01 Editing and change notification, CT-02 Layout, display and overflow, CT-03 Package, resource and export, CT-04 Playback, CT-05 Imports and recognition

### Community 158 - "SubFontRole"
Cohesion: 0.15
Nodes (12): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, SubFontRole, Fthora, Ison (+4 more)

### Community 159 - "Diagnostic"
Cohesion: 0.09
Nodes (7): Obiectiv observabil, NotationGlyphMetrics, INotationMetrics, IAudioOutput, CurrentSamplePosition, IsPlaying, IScoreInterpreter

### Community 160 - "GlyphRef"
Cohesion: 0.20
Nodes (6): GlyphRef, CharCode, CharHex, GlyphId, Sequence, SubFontId

### Community 161 - "IAudioBackendService"
Cohesion: 0.18
Nodes (5): ByzWrite.Infrastructure.Audio, IAudioBackendService, SoundFlowAudioBackendService, CompositionRootTests, StubAudioBackendService

### Community 162 - "Observed evidence"
Cohesion: 0.17
Nodes (6): Context verificat, Scop, Task: S04.4 — Ison Mode, Observed evidence, S04.5 — Free Text Mode, Verification

### Community 163 - "EzReference"
Cohesion: 0.22
Nodes (6): EzReference, Character, CharCode, ContextualChars, SubFontId, VerifiedInProbe

### Community 165 - "ByzWrite planning migration report"
Cohesion: 0.33
Nodes (6): ByzWrite planning migration report, Code and evidence discrepancies, Decisions and sequencing, Outcome, Priorities, Verification

### Community 169 - "ProjectMigrationReport"
Cohesion: 0.22
Nodes (6): ProjectMigrationReport, AppliedSteps, SourceDocumentSchemaVersion, SourcePackageSchemaVersion, TargetDocumentSchemaVersion, TargetPackageSchemaVersion

### Community 170 - "ByzWrite"
Cohesion: 0.40
Nodes (5): ByzWrite, Implement one task, Product, References, Roadmap

### Community 172 - "ComponentId"
Cohesion: 0.19
Nodes (4): PreviewDocument, VisualAdjustmentHelper, VisualDragPreviewState, ActiveClusterComponentItem

### Community 173 - "DocumentFontReferenceCollector.CollectReferencedTextFonts"
Cohesion: 0.29
Nodes (5): DocumentFontReferenceCollector, ReferencedTextFontSpec, FontFamily, IsBold, IsItalic

### Community 174 - "ImageAssetImportData"
Cohesion: 0.13
Nodes (13): Obiectiv observabil, IImageAssetLoader, ImageAssetImportData, Content, DefaultHeightPt, DefaultWidthPt, FileName, MediaType (+5 more)

### Community 175 - "REM.8 — Expose compatible music and text font selection"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, REM.8 — Expose compatible music and text font selection, Requirements, Scope limits

### Community 176 - "ImmutableArrayEquality.Normalize"
Cohesion: 0.06
Nodes (13): ShortcutHint, Mode, Modifiers, PhysicalKey, Provisional, MigratedJsonPayload, Json, SourceVersion (+5 more)

### Community 177 - "S06.1 — Break mixed paragraphs into deterministic visual rows"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S06.1 — Break mixed paragraphs into deterministic visual rows, Scope limits

### Community 178 - "IsonNavigationOutcome"
Cohesion: 0.20
Nodes (6): IsonNavigationOutcome, Moved, NoClusterInSection, ReachedEndOfSection, ReachedStartOfSection, IsonNavigationResult

### Community 179 - "S06.2 — Paginate wrapped rows with A4 geometry"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S06.2 — Paginate wrapped rows with A4 geometry, Scope limits

### Community 180 - "S06.4 — Compute incremental pagination equivalent to full layout"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S06.4 — Compute incremental pagination equivalent to full layout, Scope limits

### Community 181 - "Program.Main"
Cohesion: 0.10
Nodes (8): CatalogLoader, FontProfileLoader, Program, App, GeometryReportWriter, MainWindow, ProfileLoader, Program

### Community 183 - "S06.6 — Publish only current page-layout results"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S06.6 — Publish only current page-layout results, Scope limits

### Community 184 - "S07.4 — Export the editor’s vector page display list"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S07.4 — Export the editor’s vector page display list, Scope limits

### Community 185 - "S11.4 — Evaluate a specialized candidate when baseline evidence warrants it"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S11.4 — Evaluate a specialized candidate when baseline evidence warrants it, Scope limits

### Community 187 - "PointerDragMode"
Cohesion: 0.40
Nodes (5): PointerDragMode, None, SelectionDrag, VisualAdjustmentActive, VisualAdjustmentPending

### Community 189 - "S12.5 — Distribute the experimentally selected provider"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S12.5 — Distribute the experimentally selected provider, Scope limits

### Community 190 - "LineFragment"
Cohesion: 0.05
Nodes (43): Criterii de acceptare, Scop, Task: S03.4 — Rând mixt și spațiere + Golden Tests, Context verificat, HitTestIndex, Targets, HitTestTarget, LyricsAnchorResolver (+35 more)

### Community 191 - "Task: S04.3 — Lyrics Mode"
Cohesion: 0.13
Nodes (11): Context verificat, Scop, Task: S04.3 — Lyrics Mode, Context verificat, Criterii de acceptare, Scop, Task: S04.6 — Selecție, clipboard și ajustări, Observed baseline (+3 more)

### Community 192 - "S14.5 — Verify and freeze the release candidate"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S14.5 — Verify and freeze the release candidate, Scope limits

### Community 196 - "ProjectManifest"
Cohesion: 0.09
Nodes (22): ManifestAssetEntry, AssetId, ByteLength, DisplayName, Kind, MediaType, RelativePath, Sha256 (+14 more)

### Community 197 - "EditorSession.cs"
Cohesion: 0.18
Nodes (6): ByzWrite.Layout.Text, ByzWrite.IntegrationTests.Fonts, LyricsNavigationOutcome, Moved, NoClusterInSection, ReachedEndOfSection

### Community 205 - "Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0)"
Cohesion: 0.29
Nodes (6): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0)

### Community 206 - "ShapedTextResult"
Cohesion: 0.33
Nodes (5): ShapedTextResult, BoundingBoxPt, Glyphs, GraphemeToFirstGlyphIndex, TotalAdvancePt

### Community 207 - "Edge cases"
Cohesion: 0.50
Nodes (4): EC14 Background layout, EC15 Editing during playback, EC17 Unfit geometry, Edge cases

### Community 209 - "S01 — Solution, shell and CI"
Cohesion: 0.50
Nodes (4): Observed baseline, S01 — Solution, shell and CI, Stage gate and follow-up, Tasks

### Community 210 - "S02 — Immutable semantic model and transactions"
Cohesion: 0.50
Nodes (4): Observed baseline, S02 — Immutable semantic model and transactions, Stage gate and follow-up, Tasks

### Community 211 - "S03 — Font resolution and mixed rows"
Cohesion: 0.50
Nodes (4): Observed baseline, S03 — Font resolution and mixed rows, Stage gate and follow-up, Tasks

### Community 212 - "Task: S02.5 — Istoric Undo/Redo"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S02.5 — Istoric Undo/Redo

### Community 213 - "S05 — Portable persistence and recovery"
Cohesion: 0.50
Nodes (4): Observed baseline, S05 — Portable persistence and recovery, Stage gate and follow-up, Tasks

### Community 214 - "S06 — Wrap and paginate long scores"
Cohesion: 0.50
Nodes (4): S06 — Wrap and paginate long scores, Shared constraints, Stage gate, Tasks

### Community 215 - "S07 — Finish a book and export matching PDF"
Cohesion: 0.50
Nodes (4): S07 — Finish a book and export matching PDF, Shared constraints, Stage gate, Tasks

### Community 216 - "S08 — Listen to melody and ison"
Cohesion: 0.50
Nodes (4): S08 — Listen to melody and ison, Shared constraints, Stage gate, Tasks

### Community 217 - "S09 — Validate extended musical interpretation"
Cohesion: 0.50
Nodes (4): S09 — Validate extended musical interpretation, Shared constraints, Stage gate, Tasks

### Community 218 - "S10 — Select and prepare a PDF or image passage"
Cohesion: 0.50
Nodes (4): S10 — Select and prepare a PDF or image passage, Shared constraints, Stage gate, Tasks

### Community 219 - "S11 — Measure and choose a recognition approach"
Cohesion: 0.50
Nodes (4): S11 — Measure and choose a recognition approach, Shared constraints, Stage gate, Tasks

### Community 220 - "S12 — Review and insert recognition as editable notation"
Cohesion: 0.50
Nodes (4): S12 — Review and insert recognition as editable notation, Shared constraints, Stage gate, Tasks

### Community 221 - "S13 — Harden the integrated editor for release"
Cohesion: 0.50
Nodes (4): S13 — Harden the integrated editor for release, Shared constraints, Stage gate, Tasks

### Community 222 - "S14 — Package and demonstrate the thesis release"
Cohesion: 0.50
Nodes (4): S14 — Package and demonstrate the thesis release, Shared constraints, Stage gate, Tasks

### Community 223 - "Task: S04.2 — Neume Mode"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S04.2 — Neume Mode

### Community 224 - "Task: S05.4 — Autosave și recovery"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S05.4 — Autosave și recovery

### Community 225 - "ComponentUpdateKind"
Cohesion: 0.40
Nodes (5): ComponentUpdateKind, Add, Remove, Replace, UpdateVisualOverrides

### Community 227 - "S06.3 — Render viewport pages with bounded overscan"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S06.3 — Render viewport pages with bounded overscan

### Community 228 - "S06.5 — Navigate the paged editor through normal input"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S06.5 — Navigate the paged editor through normal input

### Community 229 - "S07.1 — Apply reusable book styles and separate chapters from chants"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S07.1 — Apply reusable book styles and separate chapters from chants

### Community 230 - "S07.2 — Lay out decorations and running page furniture"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S07.2 — Lay out decorations and running page furniture

### Community 231 - "S07.3 — Generate and stabilize an optional table of contents"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S07.3 — Generate and stabilize an optional table of contents

### Community 232 - "S07.5 — Prove book authoring, reopen and PDF fidelity"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S07.5 — Prove book authoring, reopen and PDF fidelity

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

### Community 238 - "S09.1 — Approve reference rules for extended interpretation"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S09.1 — Approve reference rules for extended interpretation

### Community 239 - "S09.2 — Convert degrees and registers through scale profiles"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S09.2 — Convert degrees and registers through scale profiles

### Community 240 - "S09.3 — Apply approved martyria and fthora context rules"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S09.3 — Apply approved martyria and fthora context rules

### Community 241 - "S09.4 — Interpret rhythmic signs and compound note groups"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S09.4 — Interpret rhythmic signs and compound note groups

### Community 242 - "S09.5 — Publish editing versus playback coverage and prove seek"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S09.5 — Publish editing versus playback coverage and prove seek

### Community 243 - "S10.1 — Preview PDF pages on demand"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S10.1 — Preview PDF pages on demand

### Community 244 - "S10.2 — Preview original photos and clipboard snippets"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S10.2 — Preview original photos and clipboard snippets

### Community 245 - "S10.3 — Map a selected rectangle to source pixels consistently"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S10.3 — Map a selected rectangle to source pixels consistently

### Community 246 - "S10.4 — Prepare reproducible crop and optional photo correction"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S10.4 — Prepare reproducible crop and optional photo correction

### Community 247 - "S10.5 — Capture a region-only request and stable insertion bookmark"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S10.5 — Capture a region-only request and stable insertion bookmark

### Community 248 - "S11.1 — Define a source-isolated recognition corpus and protocol"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S11.1 — Define a source-isolated recognition corpus and protocol

### Community 249 - "S11.2 — Build reviewed structured ground truth"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S11.2 — Build reviewed structured ground truth

### Community 250 - "S11.3 — Measure an online multimodal baseline on eligible samples"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S11.3 — Measure an online multimodal baseline on eligible samples

### Community 251 - "S11.5 — Compare recognition quality, coverage and operating tradeoffs"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S11.5 — Compare recognition quality, coverage and operating tradeoffs

### Community 252 - "S11.6 — Measure whether recognition saves author time"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S11.6 — Measure whether recognition saves author time

### Community 253 - "S12.1 — Manage cancellable recognition jobs"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S12.1 — Manage cancellable recognition jobs

### Community 254 - "S12.2 — Validate proposals while retaining unresolved recognition"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S12.2 — Validate proposals while retaining unresolved recognition

### Community 255 - "S12.3 — Review and correct a proposal beside the source"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S12.3 — Review and correct a proposal beside the source

### Community 256 - "S12.4 — Insert reviewed notation with one semantic transaction"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S12.4 — Insert reviewed notation with one semantic transaction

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

### Community 267 - "S01.1 — Soluție, reguli de build și teste de arhitectură"
Cohesion: 0.67
Nodes (3): Observed evidence, S01.1 — Soluție, reguli de build și teste de arhitectură, Verification

### Community 268 - "S01.2 — Fereastra aplicației"
Cohesion: 0.67
Nodes (3): Observed evidence, S01.2 — Fereastra aplicației, Verification

### Community 270 - "REM.3 — Stabilize the S05 recovery freshness regression"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, REM.3 — Stabilize the S05 recovery freshness regression, Requirements

### Community 271 - "REM.4 — Make recovery package and metadata publication interruption-safe"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, REM.4 — Make recovery package and metadata publication interruption-safe, Requirements

### Community 272 - "S01.4 — CI Windows și macOS (build + teste headless)"
Cohesion: 0.67
Nodes (3): Observed evidence, S01.4 — CI Windows și macOS (build + teste headless), Verification

## Knowledge Gaps
- **1373 isolated node(s):** `None`, `TextRun`, `NeumeCluster`, `NeumeComponent`, `Ison` (+1368 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 2212 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **34 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Status implementare — ByzWrite` connect `Status implementare — ByzWrite` to `HarfBuzzTextShaper`, `Obiectiv observabil`, `OperationId`, `UiStrings`, `HarfBuzzTextShaper`, `migration-report.md`, `NotationCatalog`, `BookDocument`, `BookDocument`, `ProbeDisplayList`, `Regex`, `EditorTextInputMethodClient`, `LyricsAttachment`, `NotationCatalog`, `MixedDocumentFixture.Create`, `Diagnostic`, `CaretPosition.AfterInline`, `DocumentReducer.Apply`, `LayoutSnapshot`, `ProjectMigrationReport`, `PsbookProjectStore`, `NeumeKeyMap`, `ImageAssetImportData`, `NotationCatalogLoader`, `ClusterComposer.Compose`, `AutosaveCoordinator`, `PsbookArchiveSerializer.Read`, `Diagnostic.Error`, `EditorInputDispatchResult`, `LineFragment`, `CaretPosition`, `IsonKeyMap`, `ProjectManifest`, `PitchDescriptor`, `MainViewModel`, `ArchitectureTests`, `MusicContextNode`, `ResourceAndMissingFontPreflightTests.Preflight_passes_when_all_fonts_and_assets_are_available_and_match_manifest`, `BookDocument`, `LoadedFontHandle`, `SingleLineLayoutEngine`, `EditorShortcutMap`, `Task`, `Obiectiv observabil`, `DocumentValidator.Validate`, `ProjectMigrationPipeline`, `LyricsEditState`, `EditorSurfaceControl`, `AvaloniaInputMapper`, `SemanticVersion`, `LyricsOverlayRenderer`, `Result.Fail`, `EditorSession`, `LinePreviewControl`, `ProjectDocumentWorkspace`, `UndoRedoHistory`, `PsbookArchiveSerializer.Write`, `FreeTextStyleModel`, `HeadlessPngRenderTests.Headless_png_render_matches_reference_within_antialiasing_tolerance`?**
  _High betweenness centrality (0.211) - this node is a cross-community bridge._
- **Are the 19 inferred relationships involving `MainViewModel` (e.g. with `Obiectiv observabil` and `Obiectiv observabil`) actually correct?**
  _`MainViewModel` has 19 INFERRED edges - model-reasoned connections that need verification._
- **What connects `None`, `TextRun`, `NeumeCluster` to the rest of the system?**
  _1373 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Stage 11 — Recunoaștere AI: evaluare și alegerea abordării` be split into smaller, more focused modules?**
  _Cohesion score 0.09523809523809523 - nodes in this community are weakly interconnected._
- **Why does `MainViewModel` connect `MainViewModel` to `Obiectiv observabil`, `Status implementare — ByzWrite`, `NotationCatalog`, `Obiectiv observabil`, `Diagnostic`, `DocumentReducer.Apply`, `EditorInputController.HandleKeyDown`, `MainViewModel.MainViewModel`, `ComponentId`, `PsbookProjectStore`, `ImageAssetImportData`, `InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure`, `AutosaveCoordinator`, `PsbookArchiveSerializer.Read`, `EditorInputDispatchResult`, `ImmutableArray`, `LineFragment`, `system_collections_immutable`, `EditorShellController`, `LoadedFontHandle`, `SingleLineLayoutEngine`, `EditorShortcutMap`, `DocumentResourceReport`, `Task`, `Obiectiv observabil`, `DocumentValidator.Validate`, `CompositionRoot.BuildServiceProvider`, `Result.Fail`, `EditorSession`, `ProjectDocumentWorkspace`, `FreeTextStyleModel`?**
  _High betweenness centrality (0.109) - this node is a cross-community bridge._
- **Are the 55 inferred relationships involving `EditorSession` (e.g. with `Obiectiv observabil` and `Obiectiv observabil`) actually correct?**
  _`EditorSession` has 55 INFERRED edges - model-reasoned connections that need verification._
- **Should `Stage 05 — Salvare, recuperare și proiecte portabile` be split into smaller, more focused modules?**
  _Cohesion score 0.10526315789473684 - nodes in this community are weakly interconnected._