# Graph Report - ByzWrite  (2026-12-23)

## Corpus Check
- 478 files · ~248,768 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 22 file(s) not represented in the graph (top: .axaml 6, .TTF 4, .props 4)

## Summary
- 5789 nodes · 17296 edges · 268 communities (225 shown, 43 thin omitted)
- Extraction: 84% EXTRACTED · 16% INFERRED · 0% AMBIGUOUS · INFERRED: 2835 edges (avg confidence: 0.87)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `5aa34f0c`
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
- BookDocumentJsonCodec.ParseBlocks
- migration-report.md
- RecoverySnapshotMetadata
- LoadedFont
- EditorMode
- BookDocument
- ImmutableArray
- ProbeDisplayList
- SingleLineLayoutEngine.LayoutParagraphCore
- Regex
- EditorTextInputMethodClient
- LinePreviewControl
- StyleId
- MixedDocumentFixture.Create
- MainWindow
- LoadedFont
- 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)
- Task: S01.1 — Soluție, reguli de build și teste de arhitectură
- InputModels.cs
- EditorKey
- DocumentReducer.Apply
- InputProbeController.HandleKeyDown
- LayoutSnapshot
- BookDocument.CreateEmpty
- FontProbe.csproj
- MainWindow
- PageSettings
- ByzWrite — S00.5 Input, Modes & IME Probe
- PsbookProjectStore
- NeumeKeyMap
- NotationCatalog
- ComposedCluster
- ImmutableArray
- EditorPhysicalKey
- ClusterComposer.Compose
- InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure
- PsbookArchiveSerializer.Read
- Diagnostic.Error
- SignMapping
- CatalogProbe.csproj
- ProjectMigrationAndArchiveValidationTests.PsbookArchiveSerializer_produces_distinct_diagnostics_for_incomplete_archive_missing_references_and_zip_slip
- TranscriptionJsonCodec.ParseLines
- CaretPosition
- DisplayListDrawOp
- CaretPosition.BeforeInline
- ByzWrite.Layout.Contracts
- IsonKeyMap
- ByzWrite.Application.Services
- MainViewModel
- PitchDescriptor
- byzwrite_core_documents
- ByzWrite — `CatalogProbe` (`S00.6`)
- MusicContextNode
- EditorSurfaceControlTests.cs
- ResourceAndMissingFontPreflightTests.Preflight_passes_when_all_fonts_and_assets_are_available_and_match_manifest
- EditorShellController
- FontProfileId
- BookDocument
- LoadedFontHandle
- CatalogIssue
- DocumentLayoutEngine.Layout
- StubServiceOverrides.ApplyAll
- EditorShortcutMap
- Result
- ClusterComposer.Compose
- EditorSurfaceDrawOp
- Task: S01.4 — CI Windows și macOS (build + teste headless)
- DocumentResourceReport
- SupportStatus
- Task
- StructuredOperationLogger
- DocumentValidator.Validate
- IntegrationSmokeTests.cs
- ProjectMigrationPipeline
- CatalogSignEntry
- ByzWrite.Desktop.csproj
- LyricsEditState
- ByzWrite.Core.Documents
- EditorSurfaceControl
- EditorTextInputMethodClient
- FileDialogsAndPersistenceDesktopTests.Legacy_migration_and_future_incomplete_archive_errors_work_safely_in_MainWindow
- App
- SemanticVersion
- LyricsOverlayRenderer
- CompositionRoot.BuildServiceProvider
- FileNotationCatalogProvider
- EditorSession
- ManifestAssetEntry
- Result
- ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio
- SignMapping
- FailingWriteStream
- Program.BuildAvaloniaApp
- ProjectDocumentWorkspace
- ManifestFontProfileRef
- UndoRedoHistory
- PageAnchorKind
- HitTestKind
- SchemaVersionClassification
- InputProbeController.HandleKeyDown
- MigratedJsonPayload
- Architecture
- NotationFontProfile
- PsbookMigrationAndValidationTests.Future_version_psbook_is_rejected_on_load_and_never_overwritten_on_save
- StubOperationLogger
- FreeTextStyleModel
- Diagnostic
- HeadlessPngRenderTests.Headless_png_render_matches_reference_within_antialiasing_tolerance
- ShapedTextResult
- PsbookArchiveSerializer.Read
- OperationId
- ClusterComposer.Compose
- App
- BackendRuntimeInfo
- PdfRasterProbe.cs
- TextBreakScanner
- CaretPosition.AfterInline
- Task: S00.5 — Input și taste
- DualToneAudioProbe.cs
- IScoreInterpreter.cs
- HarfBuzzTextShaper
- byzwrite_core_results
- BlockId
- Decisions
- ChangeFlags
- ProjectMigrationStepRecord
- BookDocument
- Fact
- CaretNavigatorTests.ResolveCaretRectPt_returns_monotonically_increasing_x_across_graphemes_and_cluster
- Task: S01.2 — Fereastra aplicației
- ResolvedNotationProfile
- SpecimenRenderer.RenderMinimalSpecimen
- ByzWrite — Corpus și Fixtures (`S00.1`)
- Acceptance and requirement coverage
- Task: S04.3 — Lyrics Mode
- LyricsAttachment
- Contracts
- S00 — Feasibility and notation catalog
- Diagnostic
- S04 — Four editor modes and interactions
- REM.1 — Complete the provenance-backed author corpus inventory
- REM.2 — Finish the early structured recognition probe
- REM.5 — Enforce the existing Desktop composition dependency rule
- ByzWrite planning migration report
- REM.6 — Collect Windows and Mac feasibility and M1 evidence
- SkiaDisplayListRenderer.DrawLine
- REM.7 — Resolve permitted compatible font coverage for book PDF and packages
- ByzWrite
- MainViewModel.MainViewModel
- ComponentId
- DocumentFontReferenceCollector.CollectReferencedTextFonts
- ImageAssetImportData
- REM.8 — Expose compatible music and text font selection
- ImmutableArrayEquality.Normalize
- S06.5.md
- IsonNavigationOutcome
- REM — Protect the implemented baseline
- S00.1 — Corpus și inventar
- S00.3 — Probă AI timpurie
- S00.4 — Alegerea dependențelor
- S07.4 — Export the editor’s vector page display list
- S11.4 — Evaluate a specialized candidate when baseline evidence warrants it
- S00.5 — Input și taste
- PointerDragMode
- S12.5 — Distribute the experimentally selected provider
- LineFragment
- Task: S04.6 — Selecție, clipboard și ajustări
- S14.5 — Verify and freeze the release candidate
- ProjectManifest
- ByzWrite.Application.Editing
- S00.6 — Înghețarea primului catalog
- S01 — Solution, shell and CI
- S03 — Font resolution and mixed rows
- S05 — Portable persistence and recovery
- S07 — Finish a book and export matching PDF
- S08 — Listen to melody and ison
- S09 — Validate extended musical interpretation
- S10 — Select and prepare a PDF or image passage
- S11 — Measure and choose a recognition approach
- S12 — Review and insert recognition as editable notation
- S13 — Harden the integrated editor for release
- S14 — Package and demonstrate the thesis release
- Task: S05.4 — Autosave și recovery
- ViewModelBase.cs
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
- REM.3 — Stabilize the S05 recovery freshness regression
- REM.4 — Make recovery package and metadata publication interruption-safe
- S01.4 — CI Windows și macOS (build + teste headless)

## God Nodes (most connected - your core abstractions)
1. `MainViewModel` - 207 edges
2. `EditorSession` - 204 edges
3. `UiStrings` - 135 edges
4. `Status implementare — ByzWrite` - 111 edges
5. `NeumeCluster` - 76 edges
6. `EditorInputController` - 75 edges
7. `ByzWrite.Core.Documents` - 73 edges
8. `InputProbeController` - 70 edges
9. `EditorSurfaceControl` - 70 edges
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
- `Context verificat` --references--> `VisualOverrides`  [INFERRED]
  docs/tasks/S04.6.md → src/ByzWrite.Core/Documents/VisualOverrides.cs

## Import Cycles
- None detected.

## Communities (268 total, 43 thin omitted)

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
Nodes (16): GraphemeHelper, InputProbeController, ActiveNodeIndex, ActiveParagraphIndex, DocumentRevision, EventLog, IsComposing, Mode (+8 more)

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
Cohesion: 0.05
Nodes (33): 1. Legenda statusului pe 4 axe, 2. Corecturi de denumire față de proba experimentală `S00.2`, 3.1 Semne de interval de bază (`IntervalBase` — 10 semne), 3.2 Semne de interval compuse (`IntervalCompound` — 6 semne), 3.3 Semne temporale (`TimeSign` — 7 semne), 3.4 Semne calitative (`QualitySign` — 5 semne), 3.5 Ftorale (`Fthora` — 4 semne), 3.6 Mărturii (`Martyria` — 7 semne) (+25 more)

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

### Community 16 - "BookDocumentJsonCodec.ParseBlocks"
Cohesion: 0.08
Nodes (28): ChapterBreakBlock, PagePolicy, StartsNewMusicSection, Title, ChapterPagePolicy, Inline, NextOddPage, NextPage (+20 more)

### Community 17 - "migration-report.md"
Cohesion: 0.07
Nodes (24): S03.1 — Resolver de fonturi, Verification, S03.2 — Text shaping (HarfBuzz), Verification, S03.3 — Compoziție de cluster + Golden Tests geometrice, Verification, S04.1 — Controller de input și caret, Verification (+16 more)

### Community 18 - "RecoverySnapshotMetadata"
Cohesion: 0.04
Nodes (55): Obiectiv observabil, RecoveryWriteRequest, Assets, BaseSavedRevision, Document, DocumentRevision, OriginalFileLastWriteUtc, OriginalFilePath (+47 more)

### Community 20 - "LoadedFont"
Cohesion: 0.09
Nodes (14): FontRegistry, TextFont, LoadedFont, CmapMode, FamilyName, FilePath, FontId, HbFace (+6 more)

### Community 21 - "EditorMode"
Cohesion: 0.09
Nodes (19): 1. Moduri de editare și comutare (`R02`, `R03`, `S00.5`), Reguli de paritate Toolbar ↔ Tastatură și `EC13`, Schema de scurtături remapabile (`ShortcutMap`), Context verificat, Criterii de acceptare, Scop, Task: S04.1 — Controller de input și caret, EditorMode (+11 more)

### Community 22 - "BookDocument"
Cohesion: 0.04
Nodes (39): DocumentStyles, BuiltinLyricsTextStyleId, BuiltinMusicStyleId, BuiltinParagraphStyleId, BuiltinTextStyleId, DefaultMusicStyleId, DefaultParagraphStyleId, DefaultTextStyleId (+31 more)

### Community 23 - "ImmutableArray"
Cohesion: 0.13
Nodes (5): RasterizedPageResult, DocumentContractValidator, TranscriptionContractValidator, NotationCatalogLoaderTests, ContractValidationTests

### Community 24 - "ProbeDisplayList"
Cohesion: 0.06
Nodes (29): Comenzi de verificare, Constrângeri tehnice critice (din `ez-glyph-dump.json`), Context verificat, Criterii de acceptare, Obiectiv observabil, Pași, Raport final, Scop (+21 more)

### Community 25 - "SingleLineLayoutEngine.LayoutParagraphCore"
Cohesion: 0.07
Nodes (25): Context verificat, DisplayGlyph, DisplayGlyphRun, BlockId, BoundsPt, ColorHex, Font, Glyphs (+17 more)

### Community 26 - "Regex"
Cohesion: 0.15
Nodes (4): CatalogValidator, GlyphRef, ProfileValidator, LogSanitizer

### Community 27 - "EditorTextInputMethodClient"
Cohesion: 0.11
Nodes (9): EditorInputSurface, Controller, ProbeTextInputMethodClient, CursorRectangle, Selection, SupportsPreedit, SupportsSurroundingText, SurroundingText (+1 more)

### Community 28 - "LinePreviewControl"
Cohesion: 0.11
Nodes (16): Context verificat, Criterii de acceptare, Scop, Task: S03.5 — Preview, hit-test și randare headless PNG, LinePreviewControl, LastHitResult, LayoutResult, PaddingPt (+8 more)

### Community 29 - "StyleId"
Cohesion: 0.05
Nodes (34): ITranscriptionImporter, TranscriptionImportResult, TranscriptionImportTransactionResult, TranscriptionImporter, InsertionBookmark, Affinity, BlockId, DocumentId (+26 more)

### Community 30 - "MixedDocumentFixture.Create"
Cohesion: 0.05
Nodes (41): Context verificat, Criterii de acceptare, Scop, Task: S05.1 — Serializare versionată (`.psbook`: `document.json`, `manifest.json`, resurse), ComponentId, Value, AssetKind, Font (+33 more)

### Community 33 - "LoadedFont"
Cohesion: 0.08
Nodes (17): CatalogLoader, FontProfileLoader, Program, ValidationSummary, FontLoader, TextFont, LoadedFont, ActualSha256 (+9 more)

### Community 34 - "4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)"
Cohesion: 0.20
Nodes (9): 2. Arhitectura de input în Avalonia (`S3`, `S04.1`, `S04.5`), 3. Diferențe de platformă: Windows vs. macOS (`R01`, `S00.5`), 4.1 `Neume Mode` (`F9`), 4.2 `Ison Mode` (`F10`), 4.3 `Free Text Mode` (`F11` — confirmat), 4.4 `Lyrics Mode` (`F12`), 4.5 Scurtături globale și navigare, 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`) (+1 more)

### Community 35 - "Task: S01.1 — Soluție, reguli de build și teste de arhitectură"
Cohesion: 0.13
Nodes (12): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.1 — Soluție, reguli de build și teste de arhitectură, DiagnosticSeverity, Error (+4 more)

### Community 36 - "InputModels.cs"
Cohesion: 0.25
Nodes (5): IProbeNode, Id, ProbeNeumeNode, ProbeParagraph, ProbeTextNode

### Community 37 - "EditorKey"
Cohesion: 0.03
Nodes (59): EditorKey, A, B, Backspace, C, D, D0, D1 (+51 more)

### Community 38 - "DocumentReducer.Apply"
Cohesion: 0.13
Nodes (18): Obiectiv observabil, FlowParagraph, HeadingLevel, Inlines, KeepWithNext, ParagraphStyleId, SignId, Value (+10 more)

### Community 39 - "InputProbeController.HandleKeyDown"
Cohesion: 0.39
Nodes (3): HeadlessProbeRunner, InputProbeReport, ScenarioResult

### Community 40 - "LayoutSnapshot"
Cohesion: 0.05
Nodes (27): Context verificat, Criterii de acceptare, Scop, Task: S02.1 — Tipurile de document (strict imutabile), Context verificat, Criterii de acceptare, Obiectiv observabil, Scop (+19 more)

### Community 41 - "BookDocument.CreateEmpty"
Cohesion: 0.14
Nodes (13): EditorInputController, Clipboard, IsonKeys, LastResult, NeumeKeys, Session, Shortcuts, EditorKeyEvent (+5 more)

### Community 42 - "FontProbe.csproj"
Cohesion: 0.25
Nodes (7): net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4), Avalonia.Themes.Fluent (12.1.4), HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 44 - "PageSettings"
Cohesion: 0.15
Nodes (12): PageSettings, BottomMarginPt, DefaultA4, FooterTemplate, HeaderTemplate, HeightPt, InnerMarginPt, MirrorMargins (+4 more)

### Community 45 - "ByzWrite — S00.5 Input, Modes & IME Probe"
Cohesion: 0.40
Nodes (4): ByzWrite — S00.5 Input, Modes & IME Probe, Checklist verificare manuală (Windows / macOS), Rulare Headless (verificare automată), Rulare Interactivă (Desktop)

### Community 46 - "PsbookProjectStore"
Cohesion: 0.08
Nodes (24): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S05.2 — Save/Open/Save As, IRecoveryStore, SessionId, Value (+16 more)

### Community 47 - "NeumeKeyMap"
Cohesion: 0.10
Nodes (17): EditorKeyModifiers, Alt, Control, Meta, None, Shift, NeumeKeyMap, PaletteItems (+9 more)

### Community 48 - "NotationCatalog"
Cohesion: 0.10
Nodes (17): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.2 — Catalog și validatori, NotationCatalog, CatalogId, CatalogVersion (+9 more)

### Community 49 - "ComposedCluster"
Cohesion: 0.08
Nodes (24): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos, ComposedCluster, AdvanceWidthPt, BaseAdvancePt, BaseBoundsPt (+16 more)

### Community 50 - "ImmutableArray"
Cohesion: 0.03
Nodes (63): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, CatalogIssue, CatalogSignEntry, CatalogTier, ExtendedPlanned (+55 more)

### Community 51 - "EditorPhysicalKey"
Cohesion: 0.04
Nodes (47): EditorPhysicalKey, Backslash, Digit0, Digit1, Digit2, Digit3, Digit4, Digit5 (+39 more)

### Community 52 - "ClusterComposer.Compose"
Cohesion: 0.11
Nodes (10): ActiveClusterComponentItem, ClusterComposer, ClusterPartKind, Base, Component, Ison, ComposedClusterPart, ComposedLyrics (+2 more)

### Community 55 - "PsbookArchiveSerializer.Read"
Cohesion: 0.10
Nodes (18): ProjectArchiveLimits, CompressionRatioMinBytes, Default, MaxCompressionRatio, MaxDocumentBytes, MaxEntryCount, MaxManifestBytes, MaxPreviewBytes (+10 more)

### Community 56 - "Diagnostic.Error"
Cohesion: 0.16
Nodes (3): BookDocumentJsonCodec, ProjectManifestJsonCodec, NotationFontProfileLoader

### Community 57 - "SignMapping"
Cohesion: 0.04
Nodes (55): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+47 more)

### Community 58 - "CatalogProbe.csproj"
Cohesion: 0.40
Nodes (4): net10.0, HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 59 - "ProjectMigrationAndArchiveValidationTests.PsbookArchiveSerializer_produces_distinct_diagnostics_for_incomplete_archive_missing_references_and_zip_slip"
Cohesion: 0.19
Nodes (3): ProjectManifestAndArchiveTests, ProjectMigrationAndArchiveValidationTests, LogSanitizerTests

### Community 61 - "TranscriptionJsonCodec.ParseLines"
Cohesion: 0.05
Nodes (35): BoundingBox, TranscriptionComponentProposal, TranscriptionOptions, TranscriptionRegion, TranscriptionRequest, ContractVersion, Hints, ImageBase64 (+27 more)

### Community 62 - "CaretPosition"
Cohesion: 0.08
Nodes (11): GraphemeHelper, DocumentReducer, ReducerContext, AddedSectionIds, Document, Flags, ForceFullReflow, SectionsPotentiallyEmptied (+3 more)

### Community 63 - "DisplayListDrawOp"
Cohesion: 0.12
Nodes (8): ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe, Chosen Composition Strategy: `GeometricAnchors`, Commands, Observations for `S00.4` (Platform Dependencies), Platform Verification Status, DisplayListControl, DisplayList, ViewLocator

### Community 64 - "CaretPosition.BeforeInline"
Cohesion: 0.21
Nodes (8): Obiectiv observabil, DocumentSelection, Active, Anchor, IsCollapsed, Observed evidence, InternalClipboardTests, MixedDocumentFixture

### Community 65 - "ByzWrite.Layout.Contracts"
Cohesion: 0.09
Nodes (12): ByzWrite.Infrastructure.Pdf, ByzWrite.Spikes.FontProbe, ByzWrite.Spikes.FontProbe.Models, ByzWrite.Spikes.FontProbe.Rendering, ByzWrite.Spikes.CatalogProbe.Models, ByzWrite.Spikes.PlatformProbe, ByzWrite.Spikes.FontProbe.Export, ByzWrite.Spikes.CatalogProbe (+4 more)

### Community 66 - "IsonKeyMap"
Cohesion: 0.10
Nodes (12): ActiveIsonStatus, ActiveIsonStatus, Empty, IsonKeyMap, PaletteItems, IsonLocalMarkerState, None, Set (+4 more)

### Community 67 - "ByzWrite.Application.Services"
Cohesion: 0.10
Nodes (7): ByzWrite.Application.Services, ByzWrite.Core.Results, ByzWrite.Infrastructure.Catalog, ByzWrite.Application.Logging, ByzWrite.Infrastructure.Logging, ByzWrite.UnitTests.Logging, StructuredOperationLoggerTests

### Community 68 - "MainViewModel"
Cohesion: 0.02
Nodes (80): MainViewModel, ActiveAutosaveCoordinator, ActiveClusterComponents, ActiveClusterLabel, ActiveDocumentId, ActiveInputController, ActiveIsonEffectiveStateLabel, ActiveIsonLocalState (+72 more)

### Community 69 - "PitchDescriptor"
Cohesion: 0.05
Nodes (41): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S04.4 — Ison Mode, TranscriptionMartyriaProposal, IsonPolicy, AllowImplicitStart (+33 more)

### Community 70 - "byzwrite_core_documents"
Cohesion: 0.11
Nodes (7): ByzWrite.IntegrationTests.Storage, ByzWrite.Application.Contracts, ByzWrite.UnitTests.Contracts, ByzWrite.Core.Contracts, ByzWrite.Layout.Preflight, ByzWrite.Infrastructure.Storage, ITranscriptionProvider

### Community 72 - "MusicContextNode"
Cohesion: 0.06
Nodes (42): Criterii de acceptare, InlineImage, Alignment, AltText, AssetId, HeightPt, WidthPt, InlineNode (+34 more)

### Community 73 - "EditorSurfaceControlTests.cs"
Cohesion: 0.08
Nodes (15): ByzWrite.Spikes.InputProbe, ByzWrite.Desktop.Input, ByzWrite.Spikes.FontProbe.UI, ByzWrite.Desktop.Controls, ByzWrite.Desktop.Views, ByzWrite.Desktop.Services, ByzWrite.Desktop, ByzWrite.Desktop.ViewModels (+7 more)

### Community 74 - "ResourceAndMissingFontPreflightTests.Preflight_passes_when_all_fonts_and_assets_are_available_and_match_manifest"
Cohesion: 0.19
Nodes (11): ManifestTextFontRef, Embedded, FontFamily, FontVersion, IsBold, IsItalic, Sha256, DocumentResourcePreflightService (+3 more)

### Community 75 - "EditorShellController"
Cohesion: 0.13
Nodes (13): Obiectiv observabil, EditorMode, FreeText, Ison, Lyrics, Neume, EditorShellController, CurrentState (+5 more)

### Community 76 - "FontProfileId"
Cohesion: 0.15
Nodes (6): StubFontResolver, LoadDiagnostics, FakeFontResolver, LoadDiagnostics, FakeFontResolver, LoadDiagnostics

### Community 77 - "BookDocument"
Cohesion: 0.10
Nodes (8): PreviewDocument, FreeTextEditPlanner, TextRunSlice, FreeTextStylePlan, CaretNavigator, ParagraphStopTable, CaretNavigatorTests, LineHitTesterTests

### Community 78 - "LoadedFontHandle"
Cohesion: 0.09
Nodes (15): CmapMode, LegacyAscii, SymbolPua, Unicode, FontBinaryInspector, LoadedFontHandle, CacheKey, CmapMode (+7 more)

### Community 79 - "CatalogIssue"
Cohesion: 0.08
Nodes (25): CatalogIssue, AffectedSignIds, Description, IssueId, Owner, ResolutionCriteria, Severity, Status (+17 more)

### Community 80 - "DocumentLayoutEngine.Layout"
Cohesion: 0.05
Nodes (33): DisplayImageCommand, DisplayImageKind, DecorationBlock, InlineImage, PageAnchor, PageLayout, Anchors, ContentBoundsPt (+25 more)

### Community 81 - "StubServiceOverrides.ApplyAll"
Cohesion: 0.17
Nodes (6): StubAudioBackendService, StubFileSystemService, StubFontAssetDiscoveryService, StubPdfRuntimeService, StubRecognitionBackendService, StubServiceOverrides

### Community 82 - "EditorShortcutMap"
Cohesion: 0.12
Nodes (13): EditorInputDispatchOutcome, DeferredAltGr, DeferredToIme, Handled, RejectedWithDiagnostic, Unhandled, EditorInputDispatchResult, EditorKeyChord (+5 more)

### Community 83 - "Result"
Cohesion: 0.18
Nodes (3): Result, ProjectSaveOpenSaveAsTests, StubCatalogProvider

### Community 84 - "ClusterComposer.Compose"
Cohesion: 0.04
Nodes (54): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+46 more)

### Community 85 - "EditorSurfaceDrawOp"
Cohesion: 0.08
Nodes (14): DisplayListDrawOp, Bounds, EditorSurfaceDrawOp, Bounds, Line, PaddingPt, Painter, ZoomFactor (+6 more)

### Community 86 - "Task: S01.4 — CI Windows și macOS (build + teste headless)"
Cohesion: 0.33
Nodes (5): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.4 — CI Windows și macOS (build + teste headless)

### Community 87 - "DocumentResourceReport"
Cohesion: 0.11
Nodes (16): DocumentResourceReport, Assets, CanExportAsIdentical, Diagnostics, Fonts, HasFontHashOrVersionMismatch, HasMissingAssets, HasMissingFonts (+8 more)

### Community 88 - "SupportStatus"
Cohesion: 0.11
Nodes (20): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, DisplaySupportStatus, MappedUnverified, Planned, Unsupported (+12 more)

### Community 89 - "Task"
Cohesion: 0.07
Nodes (12): Obiectiv observabil, IProjectStore, IProjectFileDialogService, ProjectFileDialogRequest, AvaloniaProjectFileDialogService, IDocumentResourcePreflightService, IAudioOutput, CurrentSamplePosition (+4 more)

### Community 91 - "DocumentValidator.Validate"
Cohesion: 0.12
Nodes (10): Obiectiv observabil, IInternalClipboard, CurrentPayload, ClipboardCodec, ClipboardPayload, IsEmpty, ClipboardPlanner, Observed evidence (+2 more)

### Community 92 - "IntegrationSmokeTests.cs"
Cohesion: 0.12
Nodes (10): ByzWrite.Infrastructure, ByzWrite.IntegrationTests, ByzWrite.Playback, ByzWrite.Layout, ByzWrite.Application, ApplicationAssemblyMarker, InfrastructureAssemblyMarker, LayoutAssemblyMarker (+2 more)

### Community 94 - "CatalogSignEntry"
Cohesion: 0.05
Nodes (37): CatalogSignEntry, AllowedAnchorRoles, Category, Compatibility, DefaultShortcut, EzReference, MinimalPlaybackHint, NameEl (+29 more)

### Community 95 - "ByzWrite.Desktop.csproj"
Cohesion: 0.07
Nodes (38): Avalonia, Avalonia.Desktop, Avalonia.Fonts.Inter, Avalonia.Headless.XUnit, Avalonia.Themes.Fluent, AvaloniaUI.DiagnosticsSupport, CommunityToolkit.Mvvm, HarfBuzzSharp (+30 more)

### Community 96 - "LyricsEditState"
Cohesion: 0.11
Nodes (17): LyricsEditState, BlockId, CaretGraphemeOffset, ClusterId, DraftText, HasSelection, HasTargetCluster, Inactive (+9 more)

### Community 97 - "ByzWrite.Core.Documents"
Cohesion: 0.07
Nodes (16): ByzWrite.UnitTests.Fonts, ByzWrite.Core.Catalog, ByzWrite.Core.Validation, ByzWrite.Core.Documents, ByzWrite.UnitTests.Fixtures, ByzWrite.UnitTests.Documents, ByzWrite.UnitTests.Catalog, ByzWrite.UnitTests.Validation (+8 more)

### Community 98 - "EditorSurfaceControl"
Cohesion: 0.10
Nodes (12): EditorSurfaceControl, ActiveClusterIsonVisualState, CaretRectDip, IsEndOfSectionIndicatorVisible, IsLyricsFieldVisible, LastDispatchResult, LayoutResult, LyricsFieldRectDip (+4 more)

### Community 99 - "EditorTextInputMethodClient"
Cohesion: 0.16
Nodes (8): InputController, EditorTextInputMethodClient, CursorRectangle, Selection, SupportsPreedit, SupportsSurroundingText, SurroundingText, TextViewVisual

### Community 100 - "FileDialogsAndPersistenceDesktopTests.Legacy_migration_and_future_incomplete_archive_errors_work_safely_in_MainWindow"
Cohesion: 0.27
Nodes (4): FileDialogsAndPersistenceDesktopTests, QueuedProjectFileDialogService, OpenPickCount, SavePickCount

### Community 102 - "SemanticVersion"
Cohesion: 0.23
Nodes (4): SemanticVersion, Major, Minor, Patch

### Community 104 - "CompositionRoot.BuildServiceProvider"
Cohesion: 0.06
Nodes (14): Obiectiv observabil, Obiectiv observabil, PointPt, Zero, CompositionStartupTests, DesktopSmokeTests, EditorSurfaceControlTests, FreeTextModeDesktopTests (+6 more)

### Community 105 - "FileNotationCatalogProvider"
Cohesion: 0.24
Nodes (7): INotationCatalogProvider, FileNotationCatalogProvider, Observed evidence, S04.2 — Neume Mode, Verification, NeumeModeTests, StubCatalogProvider

### Community 106 - "EditorSession"
Cohesion: 0.05
Nodes (27): Obiectiv observabil, EditorSession, ActiveCluster, ActiveMode, ActiveTextStyle, ActiveTextStyleId, ActiveVisualDrag, CanRedo (+19 more)

### Community 107 - "ManifestAssetEntry"
Cohesion: 0.22
Nodes (8): ManifestAssetEntry, AssetId, ByteLength, DisplayName, Kind, MediaType, RelativePath, Sha256

### Community 108 - "Result"
Cohesion: 0.18
Nodes (5): Result, Error, IsFailure, IsSuccess, Value

### Community 109 - "ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio"
Cohesion: 0.22
Nodes (9): 1. Context, 2. Decision Summary, 3. Mandatory Invariant: Unified Shaping (Editor = PDF), 4. Exact APIs Consumed, 5. Native Assets & Supported Platforms Matrix, 6. Licensing Audit, 7. Rejected Alternatives, 8. Verification Evidence (+1 more)

### Community 110 - "SignMapping"
Cohesion: 0.03
Nodes (71): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, ContextualCondition, AnchorRole, BaseSignIds, BaseWidthClass (+63 more)

### Community 111 - "FailingWriteStream"
Cohesion: 0.14
Nodes (6): FailingWriteStream, CanRead, CanSeek, CanWrite, Length, Position

### Community 113 - "ProjectDocumentWorkspace"
Cohesion: 0.04
Nodes (40): Context verificat, Criterii de acceptare, Scop, Task: S05.3 — Migrații și validarea arhivei, ManualSaveCompletedEventArgs, ProjectDocumentWorkspace, CurrentFilePath, DocumentId (+32 more)

### Community 114 - "ManifestFontProfileRef"
Cohesion: 0.12
Nodes (11): ManifestFontProfileRef, DisplayName, Embedded, ProfileId, ProfileVersion, SubFonts, ManifestFontSubFontInfo, FamilyName (+3 more)

### Community 115 - "UndoRedoHistory"
Cohesion: 0.14
Nodes (11): UndoEntry, UndoRedoHistory, CanRedo, CanUndo, RedoCount, TotalEstimatedMemoryBytes, UndoCount, UndoTransition (+3 more)

### Community 116 - "PageAnchorKind"
Cohesion: 0.22
Nodes (9): PageAnchorKind, Block, ChapterBreak, Decoration, Heading, Martyria, MusicCluster, PageBreak (+1 more)

### Community 117 - "HitTestKind"
Cohesion: 0.22
Nodes (9): HitTestKind, InlineImage, Ison, Lyrics, Martyria, NeumeCluster, NeumeComponent, None (+1 more)

### Community 118 - "SchemaVersionClassification"
Cohesion: 0.19
Nodes (7): ContractVersions, SchemaVersionClassification, Future, Invalid, LegacyMigratable, LegacyUnsupported, Supported

### Community 120 - "MigratedJsonPayload"
Cohesion: 0.25
Nodes (5): MigratedJsonPayload, Json, SourceVersion, Steps, TargetVersion

### Community 121 - "Architecture"
Cohesion: 0.50
Nodes (4): ARCH-01 Component boundaries, ARCH-02 From input to save and recovery, ARCH-03 Derived data and asynchronous ownership, Architecture

### Community 122 - "NotationFontProfile"
Cohesion: 0.05
Nodes (30): NotationFontProfile, CompositionStrategy, DisplayName, Licensing, Metrics, ProfileId, ProfileVersion, SchemaVersion (+22 more)

### Community 125 - "FreeTextStyleModel"
Cohesion: 0.13
Nodes (10): FreeTextColorPreset, FreeTextStyleModel, BodyStyleId, DefaultColorPresets, DefaultStylePresets, EmphasisStyleId, HeadingStyleId, RubricStyleId (+2 more)

### Community 126 - "Diagnostic"
Cohesion: 0.12
Nodes (11): ByzWrite.Infrastructure.Recognition, Context verificat, Criterii de acceptare, Scop, Task: S04.2 — Neume Mode, Diagnostic, Code, Message (+3 more)

### Community 127 - "HeadlessPngRenderTests.Headless_png_render_matches_reference_within_antialiasing_tolerance"
Cohesion: 0.18
Nodes (8): Obiectiv observabil, HarfBuzzNotationGlyphMetricsProvider, INotationGlyphMetricsProvider, ClusterGoldenTests, GeometricGoldenHelper, HeadlessPngRenderTests, MixedRowGoldenTests, WrappedParagraphGoldenTests

### Community 128 - "ShapedTextResult"
Cohesion: 0.24
Nodes (4): ShapingCacheStatistics, ShapedTextMetrics, Observed evidence, ShapedTextMetricsTests

### Community 129 - "PsbookArchiveSerializer.Read"
Cohesion: 0.10
Nodes (7): Obiectiv observabil, Obiectiv observabil, IOperationLogger, ProjectPackagePath, DiagnosticCodes, PsbookArchiveSerializer, Observed evidence

### Community 130 - "OperationId"
Cohesion: 0.13
Nodes (11): Context verificat, Criterii de acceptare, Scop, Task: S01.3 — Composition root și servicii, OperationId, CompositionRoot, Observed evidence, S01.3 — Composition root și servicii (+3 more)

### Community 131 - "ClusterComposer.Compose"
Cohesion: 0.15
Nodes (10): NotationFontProfile, GuideLine, MeasuredInlineItem, PositionedGlyphRun, ProbeSummary, ComponentSpec, ComposedCluster, ProbeClusterSpec (+2 more)

### Community 134 - "BackendRuntimeInfo"
Cohesion: 0.10
Nodes (14): Obiectiv observabil, BackendRuntimeInfo, BackendRuntimeRegistry, IAudioBackendService, IBackendRuntimeRegistry, IFileSystemService, IFontAssetDiscoveryService, IPdfRuntimeService (+6 more)

### Community 135 - "PdfRasterProbe.cs"
Cohesion: 0.31
Nodes (3): PdfRasterProbe, PdfRasterReport, Program

### Community 136 - "TextBreakScanner"
Cohesion: 0.31
Nodes (3): TextBreakScanner, GraphemeInfo, TextBreakSegment

### Community 137 - "CaretPosition.AfterInline"
Cohesion: 0.10
Nodes (16): Obiectiv observabil, InMemoryClipboard, CurrentPayload, VisualAdjustmentTarget, VisualAdjustmentTargetKind, ClusterBase, Component, Ison (+8 more)

### Community 138 - "Task: S00.5 — Input și taste"
Cohesion: 0.29
Nodes (6): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.5 — Input și taste

### Community 139 - "DualToneAudioProbe.cs"
Cohesion: 0.17
Nodes (4): ByzWrite.Infrastructure.Audio, DualToneAudioProbe, DualToneAudioReport, SoundFlowAudioBackendService

### Community 141 - "HarfBuzzTextShaper"
Cohesion: 0.08
Nodes (15): DefaultFontResolver, LoadDiagnostics, FontResolverOptions, AdditionalFontSearchDirectories, DefaultFallbackNotationProfileId, FallbackTextFontFamilies, FontsDirectory, ProfilesDirectory (+7 more)

### Community 142 - "byzwrite_core_results"
Cohesion: 0.05
Nodes (18): ByzWrite.Layout.Pagination, ByzWrite.Infrastructure.Rendering, ByzWrite.Infrastructure.Fonts, ByzWrite.Layout.Text, ByzWrite.IntegrationTests.Layout, ByzWrite.IntegrationTests.Fonts, ByzWrite.Infrastructure.DependencyInjection, ByzWrite.Layout.Lines (+10 more)

### Community 143 - "BlockId"
Cohesion: 0.05
Nodes (54): Context verificat, Criterii de acceptare, Scop, Task: S04.5 — Free Text Mode, ReflowRange, EndBlockId, Full, FullDocument (+46 more)

### Community 144 - "Decisions"
Cohesion: 0.25
Nodes (8): ADR-001 Platform dependencies, ADR-002 Oversize line content, ADR-003 Restricted fonts in exported PDF, ADR-004 Recognition experiment data, ADR-005 Extended musical rules, ADR-006 Recognition provider and rollout, ADR-007 Release audience and Mac coverage, Decisions

### Community 145 - "ChangeFlags"
Cohesion: 0.33
Nodes (6): ChangeFlags, Assets, Layout, None, Semantic, Styles

### Community 146 - "ProjectMigrationStepRecord"
Cohesion: 0.33
Nodes (5): ProjectMigrationStepRecord, Description, FromVersion, Target, ToVersion

### Community 147 - "BookDocument"
Cohesion: 0.03
Nodes (53): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.4 — Tranzacții de editare (`DocumentReducer` + `EC01–EC09`), Context verificat, Criterii de acceptare, Scop (+45 more)

### Community 148 - "Fact"
Cohesion: 0.18
Nodes (7): TextRun, Text, TextStyleId, DocumentLayoutEngineTests, FakeGlyphMetrics, FakeTextShaper, ResultTests

### Community 149 - "CaretNavigatorTests.ResolveCaretRectPt_returns_monotonically_increasing_x_across_graphemes_and_cluster"
Cohesion: 0.05
Nodes (32): Context verificat, Context verificat, Context verificat, Criterii de acceptare, Scop, Task: S03.3 — Compoziție de cluster + Golden Tests geometrice, RectPt, Bottom (+24 more)

### Community 150 - "Task: S01.2 — Fereastra aplicației"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S01.2 — Fereastra aplicației

### Community 151 - "ResolvedNotationProfile"
Cohesion: 0.04
Nodes (45): Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.1 — Resolver de fonturi, Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.2 — Text shaping (HarfBuzz) (+37 more)

### Community 152 - "SpecimenRenderer.RenderMinimalSpecimen"
Cohesion: 0.26
Nodes (3): SpecimenGlyphRun, SpecimenRenderer, SpecimenRenderResult

### Community 153 - "ByzWrite — Corpus și Fixtures (`S00.1`)"
Cohesion: 0.33
Nodes (6): 1.1 Fonturi EZ (`Assets/fonts/`), 1.2 Documentație EZ, 1. Materiale de referință EZ disponibile în repository, 2. Fixtures reale necesare de la autor (`S00.1`), 3. Date sintetice (etichetate separat), ByzWrite — Corpus și Fixtures (`S00.1`)

### Community 154 - "Acceptance and requirement coverage"
Cohesion: 0.33
Nodes (6): Acceptance and requirement coverage, Edge-case routing, Legacy task trace, Milestones, Performance and launch scope, Requirements

### Community 155 - "Task: S04.3 — Lyrics Mode"
Cohesion: 0.50
Nodes (3): Context verificat, Scop, Task: S04.3 — Lyrics Mode

### Community 156 - "LyricsAttachment"
Cohesion: 0.10
Nodes (26): Criterii de acceptare, Obiectiv observabil, NeumeCluster, BaseSignId, Components, IsonChange, Lyrics, MusicFontProfileId (+18 more)

### Community 157 - "Contracts"
Cohesion: 0.33
Nodes (6): Contracts, CT-01 Editing and change notification, CT-02 Layout, display and overflow, CT-03 Package, resource and export, CT-04 Playback, CT-05 Imports and recognition

### Community 158 - "S00 — Feasibility and notation catalog"
Cohesion: 0.50
Nodes (4): Observed baseline, S00 — Feasibility and notation catalog, Stage gate and follow-up, Tasks

### Community 159 - "Diagnostic"
Cohesion: 0.06
Nodes (14): Obiectiv observabil, Obiectiv observabil, StyledTextInsertPlan, DeleteSelectionOperation, CachedTextFontEntry, TextFontCacheKey, FontIdentity, ResolvedTextFont (+6 more)

### Community 160 - "S04 — Four editor modes and interactions"
Cohesion: 0.50
Nodes (4): Observed baseline, S04 — Four editor modes and interactions, Stage gate and follow-up, Tasks

### Community 161 - "REM.1 — Complete the provenance-backed author corpus inventory"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, REM.1 — Complete the provenance-backed author corpus inventory, Requirements

### Community 162 - "REM.2 — Finish the early structured recognition probe"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, REM.2 — Finish the early structured recognition probe, Requirements

### Community 163 - "REM.5 — Enforce the existing Desktop composition dependency rule"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, REM.5 — Enforce the existing Desktop composition dependency rule, Requirements

### Community 165 - "ByzWrite planning migration report"
Cohesion: 0.33
Nodes (6): ByzWrite planning migration report, Code and evidence discrepancies, Decisions and sequencing, Outcome, Priorities, Verification

### Community 167 - "REM.6 — Collect Windows and Mac feasibility and M1 evidence"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, REM.6 — Collect Windows and Mac feasibility and M1 evidence, Requirements

### Community 168 - "SkiaDisplayListRenderer.DrawLine"
Cohesion: 0.21
Nodes (4): SkiaLinePreviewPainter, ILinePreviewPainter, LineRenderOptions, SkiaDisplayListRenderer

### Community 169 - "REM.7 — Resolve permitted compatible font coverage for book PDF and packages"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, REM.7 — Resolve permitted compatible font coverage for book PDF and packages, Requirements

### Community 170 - "ByzWrite"
Cohesion: 0.40
Nodes (5): ByzWrite, Implement one task, Product, References, Roadmap

### Community 173 - "DocumentFontReferenceCollector.CollectReferencedTextFonts"
Cohesion: 0.29
Nodes (5): DocumentFontReferenceCollector, ReferencedTextFontSpec, FontFamily, IsBold, IsItalic

### Community 174 - "ImageAssetImportData"
Cohesion: 0.14
Nodes (9): ImageAssetImportData, Content, DefaultHeightPt, DefaultWidthPt, FileName, MediaType, PixelHeight, PixelWidth (+1 more)

### Community 175 - "REM.8 — Expose compatible music and text font selection"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, REM.8 — Expose compatible music and text font selection, Requirements, Scope limits

### Community 176 - "ImmutableArrayEquality.Normalize"
Cohesion: 0.02
Nodes (50): EzReference, Character, CharCode, ContextualChars, SubFontId, VerifiedInProbe, MinimalPlaybackHint, BeatsDelta (+42 more)

### Community 177 - "S06.5.md"
Cohesion: 0.04
Nodes (50): EC14 Background layout, EC15 Editing during playback, EC17 Unfit geometry, Edge cases, Context verificat, Scop, Task: S02.6 — Clipboard intern, Matrice de cazuri limită — `EditorSession` (+42 more)

### Community 178 - "IsonNavigationOutcome"
Cohesion: 0.29
Nodes (6): IsonNavigationOutcome, Moved, NoClusterInSection, ReachedEndOfSection, ReachedStartOfSection, IsonNavigationResult

### Community 180 - "REM — Protect the implemented baseline"
Cohesion: 0.67
Nodes (3): Gate, REM — Protect the implemented baseline, Tasks by priority

### Community 181 - "S00.1 — Corpus și inventar"
Cohesion: 0.67
Nodes (3): Observed evidence, S00.1 — Corpus și inventar, Verification

### Community 182 - "S00.3 — Probă AI timpurie"
Cohesion: 0.67
Nodes (3): Observed evidence, S00.3 — Probă AI timpurie, Verification

### Community 183 - "S00.4 — Alegerea dependențelor"
Cohesion: 0.67
Nodes (3): Observed evidence, S00.4 — Alegerea dependențelor, Verification

### Community 184 - "S07.4 — Export the editor’s vector page display list"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S07.4 — Export the editor’s vector page display list, Scope limits

### Community 185 - "S11.4 — Evaluate a specialized candidate when baseline evidence warrants it"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S11.4 — Evaluate a specialized candidate when baseline evidence warrants it, Scope limits

### Community 186 - "S00.5 — Input și taste"
Cohesion: 0.67
Nodes (3): Observed evidence, S00.5 — Input și taste, Verification

### Community 187 - "PointerDragMode"
Cohesion: 0.40
Nodes (5): PointerDragMode, None, SelectionDrag, VisualAdjustmentActive, VisualAdjustmentPending

### Community 189 - "S12.5 — Distribute the experimentally selected provider"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S12.5 — Distribute the experimentally selected provider, Scope limits

### Community 190 - "LineFragment"
Cohesion: 0.05
Nodes (38): Criterii de acceptare, Scop, Task: S03.4 — Rând mixt și spațiere + Golden Tests, Status implementare — ByzWrite, LyricsCommitAndAdvanceResult, HitTestIndex, Targets, HitTestTarget (+30 more)

### Community 191 - "Task: S04.6 — Selecție, clipboard și ajustări"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S04.6 — Selecție, clipboard și ajustări

### Community 192 - "S14.5 — Verify and freeze the release candidate"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S14.5 — Verify and freeze the release candidate, Scope limits

### Community 196 - "ProjectManifest"
Cohesion: 0.15
Nodes (13): ProjectManifest, ApplicationVersion, Assets, DocumentEntryPath, DocumentId, DocumentSchemaVersion, FontProfiles, NotationCatalogId (+5 more)

### Community 197 - "ByzWrite.Application.Editing"
Cohesion: 0.14
Nodes (8): ByzWrite.UnitTests.Editing, ByzWrite.Desktop.Resources, ByzWrite.Application.Editing, ByzWrite.UnitTests.TestDoubles, LyricsNavigationOutcome, Moved, NoClusterInSection, ReachedEndOfSection

### Community 198 - "S00.6 — Înghețarea primului catalog"
Cohesion: 0.67
Nodes (3): Observed evidence, S00.6 — Înghețarea primului catalog, Verification

### Community 209 - "S01 — Solution, shell and CI"
Cohesion: 0.50
Nodes (4): Observed baseline, S01 — Solution, shell and CI, Stage gate and follow-up, Tasks

### Community 211 - "S03 — Font resolution and mixed rows"
Cohesion: 0.50
Nodes (4): Observed baseline, S03 — Font resolution and mixed rows, Stage gate and follow-up, Tasks

### Community 213 - "S05 — Portable persistence and recovery"
Cohesion: 0.50
Nodes (4): Observed baseline, S05 — Portable persistence and recovery, Stage gate and follow-up, Tasks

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

### Community 224 - "Task: S05.4 — Autosave și recovery"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S05.4 — Autosave și recovery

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
- **1390 isolated node(s):** `DecorationBlock`, `InlineImage`, `Block`, `Heading`, `MusicCluster` (+1385 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 2237 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **43 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Status implementare — ByzWrite` connect `LineFragment` to `ShapedTextResult`, `PsbookArchiveSerializer.Read`, `OperationId`, `CaretPosition.AfterInline`, `UiStrings`, `HarfBuzzTextShaper`, `BlockId`, `BookDocumentJsonCodec.ParseBlocks`, `migration-report.md`, `RecoverySnapshotMetadata`, `BookDocument`, `BookDocument`, `ResolvedNotationProfile`, `ProbeDisplayList`, `SingleLineLayoutEngine.LayoutParagraphCore`, `Regex`, `LyricsAttachment`, `StyleId`, `LinePreviewControl`, `Diagnostic`, `DocumentReducer.Apply`, `SkiaDisplayListRenderer.DrawLine`, `BookDocument.CreateEmpty`, `LayoutSnapshot`, `PsbookProjectStore`, `NeumeKeyMap`, `ImmutableArrayEquality.Normalize`, `NotationCatalog`, `ClusterComposer.Compose`, `PsbookArchiveSerializer.Read`, `Diagnostic.Error`, `CaretPosition.BeforeInline`, `IsonKeyMap`, `ProjectManifest`, `PitchDescriptor`, `MainViewModel`, `MusicContextNode`, `ResourceAndMissingFontPreflightTests.Preflight_passes_when_all_fonts_and_assets_are_available_and_match_manifest`, `BookDocument`, `LoadedFontHandle`, `CatalogIssue`, `EditorShortcutMap`, `Task`, `DocumentValidator.Validate`, `ProjectMigrationPipeline`, `LyricsEditState`, `EditorSurfaceControl`, `EditorTextInputMethodClient`, `SemanticVersion`, `LyricsOverlayRenderer`, `FileNotationCatalogProvider`, `EditorSession`, `ProjectDocumentWorkspace`, `UndoRedoHistory`, `InputProbeController.HandleKeyDown`, `FreeTextStyleModel`, `HeadlessPngRenderTests.Headless_png_render_matches_reference_within_antialiasing_tolerance`?**
  _High betweenness centrality (0.179) - this node is a cross-community bridge._
- **Are the 19 inferred relationships involving `MainViewModel` (e.g. with `Obiectiv observabil` and `Obiectiv observabil`) actually correct?**
  _`MainViewModel` has 19 INFERRED edges - model-reasoned connections that need verification._
- **What connects `DecorationBlock`, `InlineImage`, `Block` to the rest of the system?**
  _1390 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Stage 11 — Recunoaștere AI: evaluare și alegerea abordării` be split into smaller, more focused modules?**
  _Cohesion score 0.09523809523809523 - nodes in this community are weakly interconnected._
- **Why does `MainViewModel` connect `MainViewModel` to `PsbookArchiveSerializer.Read`, `BackendRuntimeInfo`, `CaretPosition.AfterInline`, `RecoverySnapshotMetadata`, `RelayCommand`, `LoadedFont`, `ImmutableArray`, `SingleLineLayoutEngine.LayoutParagraphCore`, `Diagnostic`, `MainViewModel.MainViewModel`, `ComponentId`, `MainWindow`, `PsbookProjectStore`, `MainViewModel.ApplyAutosaveState`, `ClusterComposer.Compose`, `InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure`, `MainViewModel.DetachActiveSession`, `PsbookArchiveSerializer.Read`, `EditorInputDispatchResult`, `LineFragment`, `IsonKeyMap`, `PitchDescriptor`, `byzwrite_core_documents`, `EditorShellController`, `StubServiceOverrides.ApplyAll`, `EditorShortcutMap`, `DocumentResourceReport`, `Task`, `DocumentValidator.Validate`, `CompositionRoot.BuildServiceProvider`, `ProjectDocumentWorkspace`?**
  _High betweenness centrality (0.068) - this node is a cross-community bridge._
- **Are the 55 inferred relationships involving `EditorSession` (e.g. with `Obiectiv observabil` and `Obiectiv observabil`) actually correct?**
  _`EditorSession` has 55 INFERRED edges - model-reasoned connections that need verification._
- **Should `Stage 05 — Salvare, recuperare și proiecte portabile` be split into smaller, more focused modules?**
  _Cohesion score 0.10526315789473684 - nodes in this community are weakly interconnected._