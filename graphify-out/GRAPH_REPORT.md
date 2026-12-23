# Graph Report - ByzWrite  (2026-12-23)

## Corpus Check
- 487 files · ~261,971 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 22 file(s) not represented in the graph (top: .axaml 6, .TTF 4, .props 4)

## Summary
- 6101 nodes · 18332 edges · 288 communities (245 shown, 43 thin omitted)
- Extraction: 84% EXTRACTED · 16% INFERRED · 0% AMBIGUOUS · INFERRED: 2883 edges (avg confidence: 0.87)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `4b8df2a0`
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
- 3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)
- UiStrings
- planning/contracts.md
- Cerințe, jaloane și criterii de acceptare — ByzWrite
- Result
- 2. Reguli anti-drift și protocol de implementare
- Arhitectură — ByzWrite
- MixedDocumentFixture.Create
- migration-report.md
- Result.Fail
- LoadedFont
- EditorMode
- BookDocument
- PageViewportIndex
- ProbeDisplayList
- SingleLineLayoutEngine.LayoutParagraphCore
- Regex
- EditorTextInputMethodClient
- LinePreviewControl
- DocumentSnapshot.CreateInitial
- BookDocument
- PagedDocumentSurfaceControl
- MainWindow
- LoadedFont
- 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)
- Task: S01.1 — Soluție, reguli de build și teste de arhitectură
- InputModels.cs
- EditorKey
- BookDocument.CreateEmpty
- InputProbeController.HandleKeyDown
- BookDocumentJsonCodec.ParseBlocks
- BookDocument.CreateEmpty
- FontProbe.csproj
- MainWindow
- SkiaPagePictureCache
- S00.md
- PsbookProjectStore
- NeumeKeyMap
- NotationCatalogLoader
- ComposedCluster
- CatalogModels.cs
- EditorPhysicalKey
- ClusterComposer.Compose
- InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure
- PsbookArchiveSerializer.Read
- Diagnostic.Error
- SignMapping
- CatalogProbe.csproj
- ProjectMigrationAndArchiveValidationTests.PsbookArchiveSerializer_produces_distinct_diagnostics_for_incomplete_archive_missing_references_and_zip_slip
- DisplaySupportStatus
- ImmutableArray
- CaretPosition
- DisplayListDrawOp
- MusicSection
- ByzWrite.Layout.Contracts
- IsonKeyMap
- ByzWrite.Application.Services
- MainViewModel
- JsonElement
- byzwrite_core_documents
- ByzWrite — `CatalogProbe` (`S00.6`)
- DocumentLayoutEngine
- EditorSurfaceControlTests.cs
- ResourceAndMissingFontPreflightTests.Preflight_passes_when_all_fonts_and_assets_are_available_and_match_manifest
- EditorShellController
- DefaultFontResolver
- BookDocument
- LoadedFontHandle
- CatalogIssue
- ParagraphLayoutResult
- NotationFontProfile
- EditorShortcutMap
- DefaultFontResolver.DefaultFontResolver
- ClusterComposer.Compose
- EditorSurfaceDrawOp
- Task: S01.4 — CI Windows și macOS (build + teste headless)
- DocumentResourceReport
- DocumentLayoutEngine.Layout
- Diagnostic
- StructuredOperationLogger
- Status implementare — ByzWrite
- IntegrationSmokeTests.cs
- ProjectMigrationPipeline
- PagedDocumentSurfaceControlTests.Paged_surface_hit_tests_and_renders_viewport_png_consistently_across_zoom_and_dpi
- ByzWrite.Desktop.csproj
- LyricsEditState
- system_collections_immutable
- EditorSurfaceControl
- Obiectiv observabil
- AutosaveAndRecoveryDesktopTests.Crash_after_background_autosave_shows_RecoveryBanner_on_restart_and_recovers_without_overwriting_original
- App
- SemanticVersion
- LyricsOverlayRenderer
- AvaloniaFact
- FileNotationCatalogProvider.LoadCatalog
- AutosaveCoordinator
- LayoutSnapshot
- Result
- ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio
- SignMapping
- Stream
- Status implementare — ByzWrite
- ProjectDocumentWorkspace
- ManifestFontProfileRef
- UndoRedoHistory
- PageAnchorKind
- HitTestKind
- SchemaVersionClassification
- InputProbeController.HandleKeyDown
- ResolvedTextFont
- Architecture
- NotationFontProfile
- ProjectAssetPayload
- StubOperationLogger
- FreeTextStyleModel
- Obiectiv observabil
- HeadlessPngRenderTests.Headless_png_render_matches_reference_within_antialiasing_tolerance
- IFontResolver
- Stream
- OperationId
- ClusterComposer.Compose
- IssueSeverity
- TranscriptionProposal
- BackendRuntimeInfo
- LayoutFullFallbackReason
- TextBreakScanner
- ProjectManifest
- Task: S00.5 — Input și taste
- DualToneAudioProbe.cs
- MeasuredClusterResult
- HarfBuzzTextShaper
- ArchitectureTests.cs
- BlockId
- Decisions
- ChangeSet
- PageViewportLayoutOptions
- MusicSectionId
- Fact
- ShapedTextResult
- NotationFontPickerEntry
- FontProfileId
- SpecimenRenderer.RenderMinimalSpecimen
- PageSettings
- Acceptance and requirement coverage
- Task: S04.3 — Lyrics Mode
- LyricsAttachment
- Contracts
- PageLayout
- EditorSession
- S04 — Four editor modes and interactions
- ViewportRectDip
- PagedSurfaceDrawOp
- PLAN.md
- ByzWrite planning migration report
- PageBuilder
- Result.Fail
- ClipboardFragment
- ByzWrite
- MainViewModel.MainViewModel
- VisualAdjustmentTarget
- ManifestTextFontRef
- DocumentResourcePreflightService.Inspect
- REM.8 — Expose compatible music and text font selection
- ImmutableArrayEquality.Normalize
- S06.1 — Break mixed paragraphs into deterministic visual rows
- IsonNavigationOutcome
- IDisposable
- PdfRasterProbe.Run
- ManifestAssetEntry
- NotationCatalog
- S07.4 — Export the editor’s vector page display list
- S11.4 — Evaluate a specialized candidate when baseline evidence warrants it
- AnchorRole
- planning/domain-model.md
- DocumentLayoutEngine.CaptureResourceFingerprint
- S12.5 — Distribute the experimentally selected provider
- LineFragment
- Task: S04.6 — Selecție, clipboard și ajustări
- S14.5 — Verify and freeze the release candidate
- EditorInputTypes.cs
- xunit
- IScoreInterpreter.cs
- NeumePaletteGroup
- S03 — Font resolution and mixed rows
- SubFontRole
- S05 — Portable persistence and recovery
- ResolvedSubFontEntry
- S07 — Finish a book and export matching PDF
- S08 — Listen to melody and ison
- MigratedJsonPayload
- Program.BuildAvaloniaApp
- PreparedBlock
- S12 — Review and insert recognition as editable notation
- S13 — Harden the integrated editor for release
- S14 — Package and demonstrate the thesis release
- DocumentReducer.Apply
- Task: S05.4 — Autosave și recovery
- ComponentUpdateKind
- ViewModelBase.cs
- S06.2 — Paginate wrapped rows with A4 geometry
- S06.4 — Compute incremental pagination equivalent to full layout
- S07.1 — Apply reusable book styles and separate chapters from chants
- S07.2 — Lay out decorations and running page furniture
- S07.3 — Generate and stabilize an optional table of contents
- S07.5 — Prove book authoring, reopen and PDF fidelity
- S08.1 — Compile the minimal musical catalog into a timeline
- S08.2 — Synthesize two PCM voices and output and dispose cleanly
- S08.3 — Control playback and follow the sample clock
- S08.4 — Start playback from a selected neume with prior context
- S08.5 — Stop on semantic edits and handle audio loss
- S06.6 — Publish only current page-layout results
- S09.2 — Convert degrees and registers through scale profiles
- S09.3 — Apply approved martyria and fthora context rules
- MainViewModel.ApplyShellState
- S09.5 — Publish editing versus playback coverage and prove seek
- S10.1 — Preview PDF pages on demand
- ShapedTextMetrics.GetCaretXPt
- ChangeFlags
- S10.4 — Prepare reproducible crop and optional photo correction
- ProjectMigrationStepRecord
- S11.1 — Define a source-isolated recognition corpus and protocol
- S11.2 — Build reviewed structured ground truth
- Task: S01.2 — Fereastra aplicației
- Task: S03.3 — Compoziție de cluster + Golden Tests geometrice
- S11.6 — Measure whether recognition saves author time
- S12.1 — Manage cancellable recognition jobs
- PointerDragMode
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
- PsbookMigrationAndValidationTests.Future_version_psbook_is_rejected_on_load_and_never_overwritten_on_save
- REM.3 — Stabilize the S05 recovery freshness regression
- REM.4 — Make recovery package and metadata publication interruption-safe
- S01.4 — CI Windows și macOS (build + teste headless)
- S01 — Solution, shell and CI
- S02 — Immutable semantic model and transactions
- S09 — Validate extended musical interpretation
- Task: S02.6 — Clipboard intern
- S06 — Wrap and paginate long scores
- LyricsNavigationOutcome
- REM.2 — Finish the early structured recognition probe
- IPdfExporter.cs
- S06.3 — Render viewport pages with bounded overscan
- S06.5 — Navigate the paged editor through normal input
- S09.1 — Approve reference rules for extended interpretation
- S09.4 — Interpret rhythmic signs and compound note groups

## God Nodes (most connected - your core abstractions)
1. `MainViewModel` - 206 edges
2. `EditorSession` - 204 edges
3. `UiStrings` - 135 edges
4. `Status implementare — ByzWrite` - 111 edges
5. `EditorInputController` - 75 edges
6. `ByzWrite.Core.Documents` - 71 edges
7. `InputProbeController` - 70 edges
8. `EditorSurfaceControl` - 70 edges
9. `EditorKey` - 63 edges
10. `DefaultFontResolver` - 63 edges

## Surprising Connections (you probably didn't know these)
- `Criterii de acceptare` --references--> `UiStrings`  [INFERRED]
  docs/tasks/S01.2.md → src/ByzWrite.Desktop/Resources/UiStrings.cs
- `Observed evidence` --references--> `UiStrings`  [INFERRED]
  tasks/S01.2.md → src/ByzWrite.Desktop/Resources/UiStrings.cs
- `Criterii de acceptare` --references--> `DocumentRevision`  [INFERRED]
  docs/tasks/S05.4.md → src/ByzWrite.Core/Documents/DocumentIds.cs
- `Context verificat` --references--> `VisualOverrides`  [INFERRED]
  docs/tasks/S04.6.md → src/ByzWrite.Core/Documents/VisualOverrides.cs
- `Schema de scurtături remapabile (`ShortcutMap`)` --references--> `ShortcutMap`  [INFERRED]
  docs/input-map.md → spikes/input-probe/Models/InputModels.cs

## Import Cycles
- None detected.

## Communities (288 total, 43 thin omitted)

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
Nodes (17): ProbeEventLogEntry, GraphemeHelper, InputProbeController, ActiveNodeIndex, ActiveParagraphIndex, DocumentRevision, EventLog, IsComposing (+9 more)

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

### Community 9 - "3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)"
Cohesion: 0.12
Nodes (16): 1. Legenda statusului pe 4 axe, 2. Corecturi de denumire față de proba experimentală `S00.2`, 3.1 Semne de interval de bază (`IntervalBase` — 10 semne), 3.2 Semne de interval compuse (`IntervalCompound` — 6 semne), 3.3 Semne temporale (`TimeSign` — 7 semne), 3.4 Semne calitative (`QualitySign` — 5 semne), 3.5 Ftorale (`Fthora` — 4 semne), 3.6 Mărturii (`Martyria` — 7 semne) (+8 more)

### Community 10 - "UiStrings"
Cohesion: 0.03
Nodes (127): UiStrings, ActiveClusterIsonPrefix, ActiveClusterNone, ActiveClusterSectionTitle, AppTitle, DeleteClusterButton, DialogInsertImageTitle, DialogOpenProjectTitle (+119 more)

### Community 11 - "planning/contracts.md"
Cohesion: 0.17
Nodes (4): Acceptance and verification, Code context, Requirements, S12.2 — Validate proposals while retaining unresolved recognition

### Community 12 - "Cerințe, jaloane și criterii de acceptare — ByzWrite"
Cohesion: 0.25
Nodes (7): 1. Cerințe confirmate și limite, 2. Ordine de lucru, jaloane și calendar orientativ, 3. Criterii de acceptare și trasabilitate, 4. Puncte deschise, 5. Extensii după versiunea de licență, 6. Surse tehnice, Cerințe, jaloane și criterii de acceptare — ByzWrite

### Community 13 - "Result"
Cohesion: 0.05
Nodes (10): NotationGlyphMetrics, ShapedGlyph, FakeFontResolver, LoadDiagnostics, MutableFakeFontResolver, CurrentProfile, LoadDiagnostics, TextFontVersion (+2 more)

### Community 14 - "2. Reguli anti-drift și protocol de implementare"
Cohesion: 0.29
Nodes (6): 1. Ghid de rutare pentru agentul de cod, 2. Reguli anti-drift și protocol de implementare, Harta fișierelor, PLAN — ByzWrite (Editor de documente și muzică psaltică), Reguli stricte (valabile în toate stage-urile), Template de task (`docs/tasks/<ID>.md`)

### Community 15 - "Arhitectură — ByzWrite"
Cohesion: 0.33
Nodes (5): 1. Decizii de arhitectură, 2. Convenții obligatorii de cod (înghețate din Stage 01), 3. Proiecte și dependențe, 4. Cele trei reprezentări, Arhitectură — ByzWrite

### Community 16 - "MixedDocumentFixture.Create"
Cohesion: 0.04
Nodes (62): Criterii de acceptare, AssetId, Value, ComponentId, Value, InlineImage, Alignment, AltText (+54 more)

### Community 17 - "migration-report.md"
Cohesion: 0.09
Nodes (20): S02.4 — Tranzacții de editare, Verification, S02.6 — Clipboard intern, Verification, S04.1 — Controller de input și caret, Verification, S04.2 — Neume Mode, Verification (+12 more)

### Community 18 - "Result.Fail"
Cohesion: 0.06
Nodes (30): IOperationLogger, ProjectPackagePath, RecoverySnapshotCandidate, CurrentOriginalFileLastWriteUtc, CurrentOriginalManifestSavedUtc, Freshness, IsActionable, Metadata (+22 more)

### Community 20 - "LoadedFont"
Cohesion: 0.13
Nodes (12): FontRegistry, TextFont, LoadedFont, CmapMode, FamilyName, FilePath, FontId, HbFace (+4 more)

### Community 21 - "EditorMode"
Cohesion: 0.09
Nodes (15): Context verificat, Criterii de acceptare, Scop, Task: S04.1 — Controller de input și caret, EditorMode, FreeText, Ison, Lyrics (+7 more)

### Community 22 - "BookDocument"
Cohesion: 0.04
Nodes (44): Context verificat, Scop, Task: S04.5 — Free Text Mode, DocumentStyles, BuiltinLyricsTextStyleId, BuiltinMusicStyleId, BuiltinParagraphStyleId, BuiltinTextStyleId (+36 more)

### Community 23 - "PageViewportIndex"
Cohesion: 0.10
Nodes (13): PagePointHit, PageViewportIndex, Empty, MaxPageWidthPt, Options, PageCount, Slots, TotalHeightPt (+5 more)

### Community 24 - "ProbeDisplayList"
Cohesion: 0.07
Nodes (25): Comenzi de verificare, Constrângeri tehnice critice (din `ez-glyph-dump.json`), Context verificat, Criterii de acceptare, Obiectiv observabil, Pași, Raport final, Scop (+17 more)

### Community 25 - "SingleLineLayoutEngine.LayoutParagraphCore"
Cohesion: 0.09
Nodes (23): Context verificat, Context verificat, Criterii de acceptare, Scop, Task: S03.5 — Preview, hit-test și randare headless PNG, DisplayGlyph, DisplayGlyphRun, BlockId (+15 more)

### Community 26 - "Regex"
Cohesion: 0.17
Nodes (3): CatalogValidator, ProfileValidator, LogSanitizer

### Community 27 - "EditorTextInputMethodClient"
Cohesion: 0.12
Nodes (9): EditorInputSurface, Controller, ProbeTextInputMethodClient, CursorRectangle, Selection, SupportsPreedit, SupportsSurroundingText, SurroundingText (+1 more)

### Community 28 - "LinePreviewControl"
Cohesion: 0.12
Nodes (14): SkiaLinePreviewPainter, ILinePreviewPainter, LinePreviewControl, LastHitResult, LayoutResult, PaddingPt, Painter, ZoomFactor (+6 more)

### Community 29 - "DocumentSnapshot.CreateInitial"
Cohesion: 0.09
Nodes (21): Obiectiv observabil, PageBreakBlock, DocumentMetadata, Author, Composer, Empty, Notes, PrimaryLanguage (+13 more)

### Community 30 - "BookDocument"
Cohesion: 0.07
Nodes (29): Context verificat, Criterii de acceptare, Scop, Task: S05.1 — Serializare versionată (`.psbook`: `document.json`, `manifest.json`, resurse), Context verificat, Criterii de acceptare, Scop, Task: S05.5 — Resurse și fonturi lipsă (Poarta M1) (+21 more)

### Community 31 - "PagedDocumentSurfaceControl"
Cohesion: 0.09
Nodes (15): PagedSurfaceCacheMetrics, PagedDocumentSurfaceControl, CurrentCacheMetrics, ExplicitViewportDip, LastPaintedPageCount, LastPaintedPageIndices, LastVisibleRange, LayoutSnapshot (+7 more)

### Community 33 - "LoadedFont"
Cohesion: 0.10
Nodes (15): Program, ValidationSummary, FontLoader, TextFont, LoadedFont, ActualSha256, CmapMode, FamilyName (+7 more)

### Community 34 - "4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)"
Cohesion: 0.15
Nodes (12): 1. Moduri de editare și comutare (`R02`, `R03`, `S00.5`), 2. Arhitectura de input în Avalonia (`S3`, `S04.1`, `S04.5`), 3. Diferențe de platformă: Windows vs. macOS (`R01`, `S00.5`), 4.1 `Neume Mode` (`F9`), 4.2 `Ison Mode` (`F10`), 4.3 `Free Text Mode` (`F11` — confirmat), 4.4 `Lyrics Mode` (`F12`), 4.5 Scurtături globale și navigare (+4 more)

### Community 35 - "Task: S01.1 — Soluție, reguli de build și teste de arhitectură"
Cohesion: 0.13
Nodes (12): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.1 — Soluție, reguli de build și teste de arhitectură, DiagnosticSeverity, Error (+4 more)

### Community 36 - "InputModels.cs"
Cohesion: 0.21
Nodes (5): IProbeNode, Id, ProbeNeumeNode, ProbeParagraph, ProbeTextNode

### Community 37 - "EditorKey"
Cohesion: 0.03
Nodes (59): EditorKey, A, B, Backspace, C, D, D0, D1 (+51 more)

### Community 38 - "BookDocument.CreateEmpty"
Cohesion: 0.12
Nodes (27): Criterii de acceptare, FlowParagraph, HeadingLevel, Inlines, KeepWithNext, ParagraphStyleId, InlineId, Value (+19 more)

### Community 39 - "InputProbeController.HandleKeyDown"
Cohesion: 0.34
Nodes (3): HeadlessProbeRunner, InputProbeReport, ScenarioResult

### Community 40 - "BookDocumentJsonCodec.ParseBlocks"
Cohesion: 0.09
Nodes (25): ChapterBreakBlock, PagePolicy, StartsNewMusicSection, Title, ChapterPagePolicy, Inline, NextOddPage, NextPage (+17 more)

### Community 41 - "BookDocument.CreateEmpty"
Cohesion: 0.10
Nodes (14): EditorInputController, Clipboard, IsonKeys, LastResult, NeumeKeys, Session, Shortcuts, EditorKeyEvent (+6 more)

### Community 42 - "FontProbe.csproj"
Cohesion: 0.25
Nodes (7): net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4), Avalonia.Themes.Fluent (12.1.4), HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 43 - "MainWindow"
Cohesion: 0.12
Nodes (4): MainWindow, MainWindow, CompositionStartupTests, DesktopSmokeTests

### Community 44 - "SkiaPagePictureCache"
Cohesion: 0.18
Nodes (4): PageCacheMetrics, PagedSurfaceRenderIntegrationTests, PngComparisonReport, PngImageComparer

### Community 45 - "S00.md"
Cohesion: 0.05
Nodes (44): 1.1 Fonturi EZ (`Assets/fonts/`), 1.2 Documentație EZ, 1. Materiale de referință EZ disponibile în repository, 2. Fixtures reale necesare de la autor (`S00.1`), 3. Date sintetice (etichetate separat), ByzWrite — Corpus și Fixtures (`S00.1`), S00.1 — Corpus și inventar, S00.2 — Probă de fonturi, compunere psaltică și text (+36 more)

### Community 46 - "PsbookProjectStore"
Cohesion: 0.13
Nodes (20): Obiectiv observabil, RecoveryWriteRequest, Assets, BaseSavedRevision, Document, DocumentRevision, OriginalFileLastWriteUtc, OriginalFilePath (+12 more)

### Community 47 - "NeumeKeyMap"
Cohesion: 0.16
Nodes (9): EditorKeyModifiers, Alt, Control, Meta, None, Shift, NeumeKeyMap, PaletteItems (+1 more)

### Community 48 - "NotationCatalogLoader"
Cohesion: 0.09
Nodes (20): Context verificat, Obiectiv observabil, Scop, Task: S02.2 — Catalog și validatori, SignCategory, Accidental, Fthora, IntervalBase (+12 more)

### Community 49 - "ComposedCluster"
Cohesion: 0.07
Nodes (28): ClusterPartKind, Base, Component, Ison, ComposedCluster, AdvanceWidthPt, BaseAdvancePt, BaseBoundsPt (+20 more)

### Community 50 - "CatalogModels.cs"
Cohesion: 0.08
Nodes (26): CatalogSignEntry, CatalogTier, ExtendedPlanned, MinimalVertical, CompatibilityRules, EzReference, MinimalPlaybackHint, SemanticRole (+18 more)

### Community 51 - "EditorPhysicalKey"
Cohesion: 0.04
Nodes (47): EditorPhysicalKey, Backslash, Digit0, Digit1, Digit2, Digit3, Digit4, Digit5 (+39 more)

### Community 53 - "InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure"
Cohesion: 0.07
Nodes (6): StubAudioBackendService, StubFileSystemService, StubFontAssetDiscoveryService, StubPdfRuntimeService, StubRecognitionBackendService, StubServiceOverrides

### Community 55 - "PsbookArchiveSerializer.Read"
Cohesion: 0.10
Nodes (18): ProjectArchiveLimits, CompressionRatioMinBytes, Default, MaxCompressionRatio, MaxDocumentBytes, MaxEntryCount, MaxManifestBytes, MaxPreviewBytes (+10 more)

### Community 56 - "Diagnostic.Error"
Cohesion: 0.13
Nodes (11): NotationCatalog, CatalogId, CatalogVersion, Description, DisplayName, OpenIssues, SchemaVersion, Signs (+3 more)

### Community 57 - "SignMapping"
Cohesion: 0.06
Nodes (39): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, CmapMode, LegacyAscii, SymbolPua, Unicode (+31 more)

### Community 58 - "CatalogProbe.csproj"
Cohesion: 0.40
Nodes (4): net10.0, HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 60 - "DisplaySupportStatus"
Cohesion: 0.10
Nodes (20): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, DisplaySupportStatus, MappedUnverified, Planned, Unsupported (+12 more)

### Community 61 - "ImmutableArray"
Cohesion: 0.07
Nodes (16): RasterizedPageResult, DocumentContractValidator, ProjectManifestJsonCodec, TranscriptionOptions, TranscriptionRegion, TranscriptionRequest, ContractVersion, Hints (+8 more)

### Community 62 - "CaretPosition"
Cohesion: 0.09
Nodes (9): DocumentReducer, ReducerContext, AddedSectionIds, Document, Flags, ForceFullReflow, SectionsPotentiallyEmptied, SelectionAfter (+1 more)

### Community 63 - "DisplayListDrawOp"
Cohesion: 0.12
Nodes (10): ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe, Chosen Composition Strategy: `GeometricAnchors`, Commands, Observations for `S00.4` (Platform Dependencies), Platform Verification Status, DisplayListControl, DisplayList, DisplayListDrawOp (+2 more)

### Community 64 - "MusicSection"
Cohesion: 0.05
Nodes (37): Context verificat, Criterii de acceptare, Scop, Task: S04.4 — Ison Mode, IsonPolicy, AllowImplicitStart, Default, InitialIsonPitch (+29 more)

### Community 65 - "ByzWrite.Layout.Contracts"
Cohesion: 0.09
Nodes (11): ByzWrite.Infrastructure.Pdf, ByzWrite.Spikes.FontProbe, ByzWrite.Spikes.FontProbe.Models, ByzWrite.Spikes.FontProbe.Rendering, ByzWrite.Spikes.CatalogProbe.Models, ByzWrite.Spikes.PlatformProbe, ByzWrite.Spikes.FontProbe.Export, ByzWrite.Spikes.CatalogProbe (+3 more)

### Community 66 - "IsonKeyMap"
Cohesion: 0.11
Nodes (13): ActiveIsonStatus, ActiveIsonStatus, Empty, IsonKeyMap, PaletteItems, IsonLocalMarkerState, None, Set (+5 more)

### Community 67 - "ByzWrite.Application.Services"
Cohesion: 0.05
Nodes (13): ByzWrite.Application.Services, ByzWrite.Core.Results, ByzWrite.Infrastructure.Catalog, ByzWrite.Application.Logging, ByzWrite.Infrastructure.Recognition, ByzWrite.Desktop.Services, ByzWrite.Infrastructure.Logging, ByzWrite.Infrastructure.DependencyInjection (+5 more)

### Community 68 - "MainViewModel"
Cohesion: 0.02
Nodes (80): MainViewModel, ActiveAutosaveCoordinator, ActiveClusterComponents, ActiveClusterLabel, ActiveDocumentId, ActiveInputController, ActiveIsonEffectiveStateLabel, ActiveIsonLocalState (+72 more)

### Community 70 - "byzwrite_core_documents"
Cohesion: 0.09
Nodes (9): ByzWrite.IntegrationTests.Storage, ByzWrite.Application.Contracts, ByzWrite.UnitTests.Contracts, ByzWrite.Application.Editing, ByzWrite.Core.Contracts, ByzWrite.Layout.Preflight, ByzWrite.Infrastructure.Storage, IPdfRasterizer (+1 more)

### Community 72 - "DocumentLayoutEngine"
Cohesion: 0.15
Nodes (5): ILayoutEngine, DocumentLayoutEngine, CachedPageRecord, IncrementalPlan, LastExecutionMetrics

### Community 73 - "EditorSurfaceControlTests.cs"
Cohesion: 0.08
Nodes (17): ByzWrite.Spikes.InputProbe, ByzWrite.Desktop.Input, ByzWrite.Spikes.FontProbe.UI, ByzWrite.Desktop.Controls, ByzWrite.Desktop.Views, ByzWrite.Desktop, ByzWrite.Infrastructure.Rendering, ByzWrite.Desktop.ViewModels (+9 more)

### Community 74 - "ResourceAndMissingFontPreflightTests.Preflight_passes_when_all_fonts_and_assets_are_available_and_match_manifest"
Cohesion: 0.35
Nodes (4): DocumentResourcePreflightService, ResourceAndMissingFontPreflightTests, FakeFontResolver, LoadDiagnostics

### Community 75 - "EditorShellController"
Cohesion: 0.14
Nodes (13): Obiectiv observabil, EditorMode, FreeText, Ison, Lyrics, Neume, EditorShellController, CurrentState (+5 more)

### Community 76 - "DefaultFontResolver"
Cohesion: 0.16
Nodes (6): DefaultFontResolver, CachedTextFontEntry, LoadDiagnostics, TextFontCacheKey, FontResolverTests, HarfBuzzTextShaperTests

### Community 77 - "BookDocument"
Cohesion: 0.08
Nodes (10): Obiectiv observabil, ActiveTextStyle, FreeTextEditPlanner, TextRunSlice, FreeTextStylePlan, IsonNavigationResult, CaretNavigator, ParagraphStopTable (+2 more)

### Community 78 - "LoadedFontHandle"
Cohesion: 0.10
Nodes (14): FontBinaryInspector, LoadedFontHandle, CacheKey, CmapMode, HbFace, HbFont, Identity, ScaleFactor (+6 more)

### Community 79 - "CatalogIssue"
Cohesion: 0.05
Nodes (47): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, CatalogIssue, AffectedSignIds, Description, IssueId (+39 more)

### Community 80 - "ParagraphLayoutResult"
Cohesion: 0.14
Nodes (12): ParagraphLayoutResult, BlockId, BoundsPt, Diagnostics, HitTestIndex, MaxWidthPt, Rows, WrappedRowLayout (+4 more)

### Community 81 - "NotationFontProfile"
Cohesion: 0.15
Nodes (12): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, SubFontRole, Fthora, Ison (+4 more)

### Community 82 - "EditorShortcutMap"
Cohesion: 0.23
Nodes (6): EditorKeyChord, EditorShortcutMap, Preset, ShortcutPreset, MacSafeWithChords, StandardFunctionKeys

### Community 83 - "DefaultFontResolver.DefaultFontResolver"
Cohesion: 0.18
Nodes (9): FontResolverOptions, AdditionalFontSearchDirectories, DefaultFallbackNotationProfileId, FallbackTextFontFamilies, FontsDirectory, ProfilesDirectory, StubCatalogProvider, ProjectSaveOpenSaveAsTests (+1 more)

### Community 84 - "ClusterComposer.Compose"
Cohesion: 0.06
Nodes (37): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+29 more)

### Community 85 - "EditorSurfaceDrawOp"
Cohesion: 0.09
Nodes (12): EditorSurfaceDrawOp, Bounds, Line, PaddingPt, Painter, ZoomFactor, LinePreviewDrawOp, Bounds (+4 more)

### Community 86 - "Task: S01.4 — CI Windows și macOS (build + teste headless)"
Cohesion: 0.33
Nodes (5): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.4 — CI Windows și macOS (build + teste headless)

### Community 87 - "DocumentResourceReport"
Cohesion: 0.14
Nodes (10): DocumentResourceReport, Assets, CanExportAsIdentical, Diagnostics, Fonts, HasFontHashOrVersionMismatch, HasMissingAssets, HasMissingFonts (+2 more)

### Community 88 - "DocumentLayoutEngine.Layout"
Cohesion: 0.16
Nodes (6): DisplayImageCommand, DisplayImageKind, DecorationBlock, InlineImage, PageAnchor, CachedLayoutState

### Community 89 - "Diagnostic"
Cohesion: 0.07
Nodes (13): IProjectStore, IRecoveryStore, ManualSaveCompletedEventArgs, ProjectFileDialogRequest, IAudioOutput, CurrentSamplePosition, IsPlaying, Observed evidence (+5 more)

### Community 91 - "Status implementare — ByzWrite"
Cohesion: 0.16
Nodes (10): Obiectiv observabil, IInternalClipboard, CurrentPayload, InMemoryClipboard, CurrentPayload, ClipboardCodec, ClipboardPayload, IsEmpty (+2 more)

### Community 92 - "IntegrationSmokeTests.cs"
Cohesion: 0.12
Nodes (10): ByzWrite.Infrastructure, ByzWrite.IntegrationTests, ByzWrite.Playback, ByzWrite.Layout, ByzWrite.Application, ApplicationAssemblyMarker, InfrastructureAssemblyMarker, LayoutAssemblyMarker (+2 more)

### Community 95 - "ByzWrite.Desktop.csproj"
Cohesion: 0.07
Nodes (38): Avalonia, Avalonia.Desktop, Avalonia.Fonts.Inter, Avalonia.Headless.XUnit, Avalonia.Themes.Fluent, AvaloniaUI.DiagnosticsSupport, CommunityToolkit.Mvvm, HarfBuzzSharp (+30 more)

### Community 96 - "LyricsEditState"
Cohesion: 0.11
Nodes (17): LyricsEditState, BlockId, CaretGraphemeOffset, ClusterId, DraftText, HasSelection, HasTargetCluster, Inactive (+9 more)

### Community 97 - "system_collections_immutable"
Cohesion: 0.08
Nodes (13): ByzWrite.UnitTests.Fonts, ByzWrite.Layout.Pagination, ByzWrite.Core.Documents, ByzWrite.Infrastructure.Fonts, ByzWrite.Layout.Text, ByzWrite.IntegrationTests.Layout, ByzWrite.IntegrationTests.Fonts, ByzWrite.Layout.Lines (+5 more)

### Community 98 - "EditorSurfaceControl"
Cohesion: 0.05
Nodes (27): Context verificat, Criterii de acceptare, Scop, Task: S04.2 — Neume Mode, Obiectiv observabil, EditorSurfaceControl, ActiveClusterIsonVisualState, CaretRectDip (+19 more)

### Community 99 - "Obiectiv observabil"
Cohesion: 0.13
Nodes (6): Obiectiv observabil, LyricsNavigationResult, LyricsCommitAndAdvanceResult, GraphemeHelper, SetLyricsOperation, Observed evidence

### Community 100 - "AutosaveAndRecoveryDesktopTests.Crash_after_background_autosave_shows_RecoveryBanner_on_restart_and_recovers_without_overwriting_original"
Cohesion: 0.07
Nodes (11): IProjectFileDialogService, AutosaveAndRecoveryDesktopTests, QueuedProjectFileDialogService, FileDialogsAndPersistenceDesktopTests, QueuedProjectFileDialogService, OpenPickCount, SavePickCount, IsonModeDesktopTests (+3 more)

### Community 101 - "App"
Cohesion: 0.17
Nodes (5): App, Services, CountingFakeTextShaper, CallCount, OnShapeCall

### Community 102 - "SemanticVersion"
Cohesion: 0.23
Nodes (4): SemanticVersion, Major, Minor, Patch

### Community 104 - "AvaloniaFact"
Cohesion: 0.14
Nodes (6): PointPt, Zero, EditorSurfaceControlTests, FreeTextModeDesktopTests, LyricsModeDesktopTests, SelectionClipboardAdjustmentsDesktopTests

### Community 106 - "AutosaveCoordinator"
Cohesion: 0.12
Nodes (14): AutosaveCoordinator, CurrentState, Options, AutosaveOptions, DebounceDelay, Enabled, MaxDelay, AutosaveState (+6 more)

### Community 107 - "LayoutSnapshot"
Cohesion: 0.05
Nodes (28): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.3 — Contracte C#/JSON, LayoutSnapshot, Diagnostics, FontProfileVersions (+20 more)

### Community 108 - "Result"
Cohesion: 0.16
Nodes (5): Result, Error, IsFailure, IsSuccess, Value

### Community 109 - "ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio"
Cohesion: 0.22
Nodes (9): 1. Context, 2. Decision Summary, 3. Mandatory Invariant: Unified Shaping (Editor = PDF), 4. Exact APIs Consumed, 5. Native Assets & Supported Platforms Matrix, 6. Licensing Audit, 7. Rejected Alternatives, 8. Verification Evidence (+1 more)

### Community 110 - "SignMapping"
Cohesion: 0.03
Nodes (73): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, ContextualCondition, AnchorRole, BaseSignIds, BaseWidthClass (+65 more)

### Community 111 - "Stream"
Cohesion: 0.12
Nodes (6): FailingWriteStream, CanRead, CanSeek, CanWrite, Length, Position

### Community 112 - "Status implementare — ByzWrite"
Cohesion: 0.10
Nodes (15): Obiectiv observabil, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S05.2 — Save/Open/Save As, Status implementare — ByzWrite, SessionId (+7 more)

### Community 113 - "ProjectDocumentWorkspace"
Cohesion: 0.06
Nodes (29): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S05.3 — Migrații și validarea arhivei, ProjectDocumentWorkspace, CurrentFilePath, DocumentId (+21 more)

### Community 114 - "ManifestFontProfileRef"
Cohesion: 0.13
Nodes (11): ManifestFontProfileRef, DisplayName, Embedded, ProfileId, ProfileVersion, SubFonts, ManifestFontSubFontInfo, FamilyName (+3 more)

### Community 115 - "UndoRedoHistory"
Cohesion: 0.16
Nodes (10): UndoEntry, UndoRedoHistory, CanRedo, CanUndo, RedoCount, TotalEstimatedMemoryBytes, UndoCount, Observed evidence (+2 more)

### Community 116 - "PageAnchorKind"
Cohesion: 0.22
Nodes (9): PageAnchorKind, Block, ChapterBreak, Decoration, Heading, Martyria, MusicCluster, PageBreak (+1 more)

### Community 117 - "HitTestKind"
Cohesion: 0.22
Nodes (9): HitTestKind, InlineImage, Ison, Lyrics, Martyria, NeumeCluster, NeumeComponent, None (+1 more)

### Community 118 - "SchemaVersionClassification"
Cohesion: 0.18
Nodes (7): ContractVersions, SchemaVersionClassification, Future, Invalid, LegacyMigratable, LegacyUnsupported, Supported

### Community 120 - "ResolvedTextFont"
Cohesion: 0.21
Nodes (7): FontIdentity, ResolvedTextFont, Diagnostics, EffectiveFont, Identity, IsFallback, RequestedFontFamily

### Community 121 - "Architecture"
Cohesion: 0.50
Nodes (4): ARCH-01 Component boundaries, ARCH-02 From input to save and recovery, ARCH-03 Derived data and asynchronous ownership, Architecture

### Community 122 - "NotationFontProfile"
Cohesion: 0.05
Nodes (34): CmapMode, LegacyAscii, SymbolPua, Unicode, NotationFontProfile, CompositionStrategy, DisplayName, Licensing (+26 more)

### Community 123 - "ProjectAssetPayload"
Cohesion: 0.05
Nodes (31): Obiectiv observabil, IImageAssetLoader, ImageAssetImportData, Content, DefaultHeightPt, DefaultWidthPt, FileName, MediaType (+23 more)

### Community 125 - "FreeTextStyleModel"
Cohesion: 0.14
Nodes (10): FreeTextColorPreset, FreeTextStyleModel, BodyStyleId, DefaultColorPresets, DefaultStylePresets, EmphasisStyleId, HeadingStyleId, RubricStyleId (+2 more)

### Community 126 - "Obiectiv observabil"
Cohesion: 0.18
Nodes (10): Obiectiv observabil, BackendRuntimeRegistry, IAudioBackendService, IBackendRuntimeRegistry, IFileSystemService, IFontAssetDiscoveryService, IRecognitionBackendService, HarfBuzzFontAssetDiscoveryService (+2 more)

### Community 127 - "HeadlessPngRenderTests.Headless_png_render_matches_reference_within_antialiasing_tolerance"
Cohesion: 0.12
Nodes (10): Obiectiv observabil, HarfBuzzNotationGlyphMetricsProvider, INotationGlyphMetricsProvider, ClusterGoldenTests, GeometricGoldenHelper, HeadlessPngRenderTests, WrappedParagraphGoldenTests, ProjectManifestAndArchiveTests (+2 more)

### Community 128 - "IFontResolver"
Cohesion: 0.14
Nodes (11): Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.2 — Text shaping (HarfBuzz), ILoadedFontProvider, ShapingCacheStatistics, TextShaperOptions, MaxCacheEntries (+3 more)

### Community 129 - "Stream"
Cohesion: 0.16
Nodes (4): IAtomicFileCommitter, LocalAtomicFileCommitter, Instance, MidWriteFailingCommitter

### Community 130 - "OperationId"
Cohesion: 0.14
Nodes (10): Context verificat, Criterii de acceptare, Scop, Task: S01.3 — Composition root și servicii, OperationId, Observed evidence, S01.3 — Composition root și servicii, Verification (+2 more)

### Community 131 - "ClusterComposer.Compose"
Cohesion: 0.12
Nodes (14): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos, LicensingMetadata, NotationFontProfile, ProfileMetrics, MeasuredInlineItem (+6 more)

### Community 132 - "IssueSeverity"
Cohesion: 0.12
Nodes (16): CatalogIssue, IssueOwner, Author, Engineering, Joint, IssueSeverity, BlockerForM0, Info (+8 more)

### Community 133 - "TranscriptionProposal"
Cohesion: 0.04
Nodes (47): BoundingBox, TranscriptionClusterProposal, BaseSignId, Bounds, Components, Confidence, IsonChange, Lyrics (+39 more)

### Community 134 - "BackendRuntimeInfo"
Cohesion: 0.19
Nodes (3): BackendRuntimeInfo, IPdfRuntimeService, SkiaPdfRuntimeService

### Community 135 - "LayoutFullFallbackReason"
Cohesion: 0.12
Nodes (16): LayoutExecutionMetrics, LayoutExecutionMode, Full, Incremental, LayoutFullFallbackReason, BaseRevisionMismatch, DocumentAssetsChanged, DocumentChanged (+8 more)

### Community 136 - "TextBreakScanner"
Cohesion: 0.31
Nodes (3): TextBreakScanner, GraphemeInfo, TextBreakSegment

### Community 137 - "ProjectManifest"
Cohesion: 0.15
Nodes (13): ProjectManifest, ApplicationVersion, Assets, DocumentEntryPath, DocumentId, DocumentSchemaVersion, FontProfiles, NotationCatalogId (+5 more)

### Community 138 - "Task: S00.5 — Input și taste"
Cohesion: 0.29
Nodes (6): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.5 — Input și taste

### Community 139 - "DualToneAudioProbe.cs"
Cohesion: 0.17
Nodes (4): ByzWrite.Infrastructure.Audio, DualToneAudioProbe, DualToneAudioReport, SoundFlowAudioBackendService

### Community 140 - "MeasuredClusterResult"
Cohesion: 0.09
Nodes (17): RectPt, Bottom, Left, Right, Top, SizePt, Empty, MeasuredClusterResult (+9 more)

### Community 141 - "HarfBuzzTextShaper"
Cohesion: 0.12
Nodes (5): HarfBuzzTextShaper, CacheEntry, ShapingCacheKey, SkiaPagePictureCache, MaxCachedPages

### Community 143 - "BlockId"
Cohesion: 0.04
Nodes (54): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.1 — Tipurile de document (strict imutabile), Criterii de acceptare, Criterii de acceptare, CaretPosition (+46 more)

### Community 144 - "Decisions"
Cohesion: 0.25
Nodes (8): ADR-001 Platform dependencies, ADR-002 Oversize line content, ADR-003 Restricted fonts in exported PDF, ADR-004 Recognition experiment data, ADR-005 Extended musical rules, ADR-006 Recognition provider and rollout, ADR-007 Release audience and Mac coverage, Decisions

### Community 145 - "ChangeSet"
Cohesion: 0.10
Nodes (14): ChangeSet, AffectedAssetIds, AffectedBlockIds, AffectedInlineIds, AffectedSectionIds, AffectedStyleIds, BaseRevision, Flags (+6 more)

### Community 146 - "PageViewportLayoutOptions"
Cohesion: 0.24
Nodes (6): PageViewportLayoutOptions, PageGapPt, ViewportPaddingPt, PageViewportSlot, BottomPt, PageViewportIndexTests

### Community 147 - "MusicSectionId"
Cohesion: 0.08
Nodes (21): ITranscriptionImporter, TranscriptionImportResult, TranscriptionImportTransactionResult, TranscriptionImporter, InsertionBookmark, Affinity, BlockId, DocumentId (+13 more)

### Community 148 - "Fact"
Cohesion: 0.24
Nodes (7): TextRun, Text, TextStyleId, StubGlyphMetrics, DocumentLayoutEngineTests, FakeGlyphMetrics, FakeTextShaper

### Community 149 - "ShapedTextResult"
Cohesion: 0.14
Nodes (12): Context verificat, Criterii de acceptare, Scop, Task: S03.1 — Resolver de fonturi, Context verificat, ITextShaper, ResolvedFontRef, ShapedTextResult (+4 more)

### Community 150 - "NotationFontPickerEntry"
Cohesion: 0.10
Nodes (14): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos, IFontResolver, LoadDiagnostics, NotationFontPickerEntry, CompositionStrategy (+6 more)

### Community 151 - "FontProfileId"
Cohesion: 0.07
Nodes (25): Obiectiv observabil, LoadedProfileEntry, HashVerificationStatus, FileMissing, Mismatch, NotDeclared, Verified, NotationFallbackMode (+17 more)

### Community 152 - "SpecimenRenderer.RenderMinimalSpecimen"
Cohesion: 0.26
Nodes (3): SpecimenGlyphRun, SpecimenRenderer, SpecimenRenderResult

### Community 153 - "PageSettings"
Cohesion: 0.15
Nodes (12): PageSettings, BottomMarginPt, DefaultA4, FooterTemplate, HeaderTemplate, HeightPt, InnerMarginPt, MirrorMargins (+4 more)

### Community 154 - "Acceptance and requirement coverage"
Cohesion: 0.33
Nodes (6): Acceptance and requirement coverage, Edge-case routing, Legacy task trace, Milestones, Performance and launch scope, Requirements

### Community 155 - "Task: S04.3 — Lyrics Mode"
Cohesion: 0.50
Nodes (3): Context verificat, Scop, Task: S04.3 — Lyrics Mode

### Community 156 - "LyricsAttachment"
Cohesion: 0.11
Nodes (15): Obiectiv observabil, SignComponent, AnchorRole, Id, SemanticRole, SignId, LyricsAttachment, Language (+7 more)

### Community 157 - "Contracts"
Cohesion: 0.33
Nodes (6): Contracts, CT-01 Editing and change notification, CT-02 Layout, display and overflow, CT-03 Package, resource and export, CT-04 Playback, CT-05 Imports and recognition

### Community 158 - "PageLayout"
Cohesion: 0.22
Nodes (8): PageLayout, Anchors, ContentBoundsPt, Fragments, Images, Lines, PageIndex, SizePt

### Community 159 - "EditorSession"
Cohesion: 0.06
Nodes (27): Obiectiv observabil, Obiectiv observabil, EditorSession, ActiveCluster, ActiveMode, ActiveTextStyleId, ActiveVisualDrag, CanRedo (+19 more)

### Community 160 - "S04 — Four editor modes and interactions"
Cohesion: 0.50
Nodes (4): Observed baseline, S04 — Four editor modes and interactions, Stage gate and follow-up, Tasks

### Community 161 - "ViewportRectDip"
Cohesion: 0.22
Nodes (6): ViewportPointDip, ViewportRectDip, Bottom, Left, Right, Top

### Community 162 - "PagedSurfaceDrawOp"
Cohesion: 0.17
Nodes (7): PageDrawSlice, PagedSurfaceDrawOp, Bounds, Painter, Slices, Snapshot, ZoomFactor

### Community 163 - "PLAN.md"
Cohesion: 0.04
Nodes (45): ByzWrite repository instructions, EC14 Background layout, EC15 Editing during playback, EC17 Unfit geometry, Edge cases, Matrice de cazuri limită — `EditorSession`, Gate, REM — Protect the implemented baseline (+37 more)

### Community 165 - "ByzWrite planning migration report"
Cohesion: 0.33
Nodes (6): ByzWrite planning migration report, Code and evidence discrepancies, Decisions and sequencing, Outcome, Priorities, Verification

### Community 167 - "PageBuilder"
Cohesion: 0.17
Nodes (8): PageBuilder, Anchors, Diagnostics, Fragments, HitTargets, Images, IsEmpty, Lines

### Community 168 - "Result.Fail"
Cohesion: 0.13
Nodes (7): SkiaPagedSurfacePainter, IPagedSurfacePainter, LineRenderOptions, PageRenderOptions, SkiaDisplayListRenderer, PageRenderCacheKey, CacheEntry

### Community 169 - "ClipboardFragment"
Cohesion: 0.12
Nodes (11): UndoTransition, ClipboardFragment, Blocks, FormatVersion, PlainTextFallback, ReferencedAssets, ReferencedMusicStyles, ReferencedParagraphStyles (+3 more)

### Community 170 - "ByzWrite"
Cohesion: 0.40
Nodes (5): ByzWrite, Implement one task, Product, References, Roadmap

### Community 171 - "MainViewModel.MainViewModel"
Cohesion: 0.24
Nodes (5): StubCatalogProvider, StubCatalogProvider, NeumeModeTests, StubCatalogProvider, StubBackendRuntimeRegistry

### Community 172 - "VisualAdjustmentTarget"
Cohesion: 0.07
Nodes (21): Obiectiv observabil, Obiectiv observabil, VisualAdjustmentHelper, VisualAdjustmentTarget, VisualAdjustmentTargetKind, ClusterBase, Component, Ison (+13 more)

### Community 173 - "ManifestTextFontRef"
Cohesion: 0.13
Nodes (12): DocumentFontReferenceCollector, ReferencedTextFontSpec, FontFamily, IsBold, IsItalic, ManifestTextFontRef, Embedded, FontFamily (+4 more)

### Community 174 - "DocumentResourcePreflightService.Inspect"
Cohesion: 0.24
Nodes (7): FontAvailabilityItem, ImageAssetAvailabilityItem, ResourceAvailabilityStatus, Available, FallbackUsed, HashMismatch, Missing

### Community 175 - "REM.8 — Expose compatible music and text font selection"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, REM.8 — Expose compatible music and text font selection, Requirements, Scope limits

### Community 176 - "ImmutableArrayEquality.Normalize"
Cohesion: 0.03
Nodes (50): CatalogSignEntry, AllowedAnchorRoles, Category, Compatibility, DefaultShortcut, EzReference, MinimalPlaybackHint, NameEl (+42 more)

### Community 177 - "S06.1 — Break mixed paragraphs into deterministic visual rows"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S06.1 — Break mixed paragraphs into deterministic visual rows, Scope limits

### Community 178 - "IsonNavigationOutcome"
Cohesion: 0.40
Nodes (5): IsonNavigationOutcome, Moved, NoClusterInSection, ReachedEndOfSection, ReachedStartOfSection

### Community 180 - "IDisposable"
Cohesion: 0.22
Nodes (3): StructuredOperationLoggerTests, InMemoryLogger, Entries

### Community 181 - "PdfRasterProbe.Run"
Cohesion: 0.31
Nodes (3): PdfRasterProbe, PdfRasterReport, Program

### Community 182 - "ManifestAssetEntry"
Cohesion: 0.22
Nodes (8): ManifestAssetEntry, AssetId, ByteLength, DisplayName, Kind, MediaType, RelativePath, Sha256

### Community 183 - "NotationCatalog"
Cohesion: 0.18
Nodes (7): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0), NotationCatalog

### Community 184 - "S07.4 — Export the editor’s vector page display list"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S07.4 — Export the editor’s vector page display list, Scope limits

### Community 185 - "S11.4 — Evaluate a specialized candidate when baseline evidence warrants it"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S11.4 — Evaluate a specialized candidate when baseline evidence warrants it, Scope limits

### Community 186 - "AnchorRole"
Cohesion: 0.20
Nodes (10): AnchorRole, Above, Below, BottomRight, Center, Ison, Left, Lyrics (+2 more)

### Community 187 - "planning/domain-model.md"
Cohesion: 0.10
Nodes (17): DM-01 Semantic document, DM-02 Music and logical position, DM-03 Caret, anchors and fonts, Domain model, 1. Contracte între module, 2. Tipuri comune, 3.1 Layout, 3.2 Audiție și pornire din mijloc (+9 more)

### Community 188 - "DocumentLayoutEngine.CaptureResourceFingerprint"
Cohesion: 0.12
Nodes (4): ResolvedNotationProfileEntry, ResolvedResourceFingerprint, ResolvedTextFontEntry, TextFontRequestKey

### Community 189 - "S12.5 — Distribute the experimentally selected provider"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S12.5 — Distribute the experimentally selected provider, Scope limits

### Community 190 - "LineFragment"
Cohesion: 0.05
Nodes (41): Criterii de acceptare, Scop, Task: S03.4 — Rând mixt și spațiere + Golden Tests, HitTestTarget, LyricsAnchorResolver, ComponentHitBox, LineFragment, AdvanceWidthPt (+33 more)

### Community 191 - "Task: S04.6 — Selecție, clipboard și ajustări"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S04.6 — Selecție, clipboard și ajustări

### Community 192 - "S14.5 — Verify and freeze the release candidate"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S14.5 — Verify and freeze the release candidate, Scope limits

### Community 196 - "EditorInputTypes.cs"
Cohesion: 0.25
Nodes (7): EditorInputDispatchOutcome, DeferredAltGr, DeferredToIme, Handled, RejectedWithDiagnostic, Unhandled, EditorInputDispatchResult

### Community 197 - "xunit"
Cohesion: 0.12
Nodes (11): ByzWrite.UnitTests.Editing, ByzWrite.Core.Catalog, ByzWrite.Core.Validation, ByzWrite.Desktop.Resources, ByzWrite.UnitTests.Fixtures, ByzWrite.UnitTests.Documents, ByzWrite.UnitTests.Catalog, ByzWrite.UnitTests.Validation (+3 more)

### Community 198 - "IScoreInterpreter.cs"
Cohesion: 0.25
Nodes (4): ByzWrite.Playback.Contracts, AudioDeviceConfig, IScoreInterpreter, ScoreInterpretationOptions

### Community 209 - "NeumePaletteGroup"
Cohesion: 0.25
Nodes (8): NeumePaletteGroup, Fthora, IntervalBase, IntervalCompound, Martyria, MeasureAndBreath, QualitySign, TimeSign

### Community 211 - "S03 — Font resolution and mixed rows"
Cohesion: 0.50
Nodes (4): Observed baseline, S03 — Font resolution and mixed rows, Stage gate and follow-up, Tasks

### Community 212 - "SubFontRole"
Cohesion: 0.29
Nodes (7): SubFontRole, Fthora, Ison, LyricsText, Martyria, PrimaryNotation, Special

### Community 213 - "S05 — Portable persistence and recovery"
Cohesion: 0.50
Nodes (4): Observed baseline, S05 — Portable persistence and recovery, Stage gate and follow-up, Tasks

### Community 215 - "S07 — Finish a book and export matching PDF"
Cohesion: 0.50
Nodes (4): S07 — Finish a book and export matching PDF, Shared constraints, Stage gate, Tasks

### Community 216 - "S08 — Listen to melody and ison"
Cohesion: 0.50
Nodes (4): S08 — Listen to melody and ison, Shared constraints, Stage gate, Tasks

### Community 217 - "MigratedJsonPayload"
Cohesion: 0.25
Nodes (5): MigratedJsonPayload, Json, SourceVersion, Steps, TargetVersion

### Community 220 - "S12 — Review and insert recognition as editable notation"
Cohesion: 0.50
Nodes (4): S12 — Review and insert recognition as editable notation, Shared constraints, Stage gate, Tasks

### Community 221 - "S13 — Harden the integrated editor for release"
Cohesion: 0.50
Nodes (4): S13 — Harden the integrated editor for release, Shared constraints, Stage gate, Tasks

### Community 222 - "S14 — Package and demonstrate the thesis release"
Cohesion: 0.50
Nodes (4): S14 — Package and demonstrate the thesis release, Shared constraints, Stage gate, Tasks

### Community 223 - "DocumentReducer.Apply"
Cohesion: 0.05
Nodes (28): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.4 — Tranzacții de editare (`DocumentReducer` + `EC01–EC09`), Context verificat, Criterii de acceptare, Scop (+20 more)

### Community 224 - "Task: S05.4 — Autosave și recovery"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S05.4 — Autosave și recovery

### Community 225 - "ComponentUpdateKind"
Cohesion: 0.40
Nodes (5): ComponentUpdateKind, Add, Remove, Replace, UpdateVisualOverrides

### Community 227 - "S06.2 — Paginate wrapped rows with A4 geometry"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S06.2 — Paginate wrapped rows with A4 geometry, Scope limits

### Community 228 - "S06.4 — Compute incremental pagination equivalent to full layout"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S06.4 — Compute incremental pagination equivalent to full layout, Scope limits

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

### Community 238 - "S06.6 — Publish only current page-layout results"
Cohesion: 0.40
Nodes (5): Acceptance and verification, Code context, Requirements, S06.6 — Publish only current page-layout results, Scope limits

### Community 239 - "S09.2 — Convert degrees and registers through scale profiles"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S09.2 — Convert degrees and registers through scale profiles

### Community 240 - "S09.3 — Apply approved martyria and fthora context rules"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S09.3 — Apply approved martyria and fthora context rules

### Community 242 - "S09.5 — Publish editing versus playback coverage and prove seek"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S09.5 — Publish editing versus playback coverage and prove seek

### Community 243 - "S10.1 — Preview PDF pages on demand"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S10.1 — Preview PDF pages on demand

### Community 245 - "ChangeFlags"
Cohesion: 0.33
Nodes (6): ChangeFlags, Assets, Layout, None, Semantic, Styles

### Community 246 - "S10.4 — Prepare reproducible crop and optional photo correction"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S10.4 — Prepare reproducible crop and optional photo correction

### Community 247 - "ProjectMigrationStepRecord"
Cohesion: 0.33
Nodes (5): ProjectMigrationStepRecord, Description, FromVersion, Target, ToVersion

### Community 248 - "S11.1 — Define a source-isolated recognition corpus and protocol"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S11.1 — Define a source-isolated recognition corpus and protocol

### Community 249 - "S11.2 — Build reviewed structured ground truth"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S11.2 — Build reviewed structured ground truth

### Community 250 - "Task: S01.2 — Fereastra aplicației"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S01.2 — Fereastra aplicației

### Community 251 - "Task: S03.3 — Compoziție de cluster + Golden Tests geometrice"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S03.3 — Compoziție de cluster + Golden Tests geometrice

### Community 252 - "S11.6 — Measure whether recognition saves author time"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S11.6 — Measure whether recognition saves author time

### Community 253 - "S12.1 — Manage cancellable recognition jobs"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S12.1 — Manage cancellable recognition jobs

### Community 254 - "PointerDragMode"
Cohesion: 0.40
Nodes (5): PointerDragMode, None, SelectionDrag, VisualAdjustmentActive, VisualAdjustmentPending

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

### Community 273 - "S01 — Solution, shell and CI"
Cohesion: 0.50
Nodes (4): Observed baseline, S01 — Solution, shell and CI, Stage gate and follow-up, Tasks

### Community 274 - "S02 — Immutable semantic model and transactions"
Cohesion: 0.50
Nodes (4): Observed baseline, S02 — Immutable semantic model and transactions, Stage gate and follow-up, Tasks

### Community 275 - "S09 — Validate extended musical interpretation"
Cohesion: 0.50
Nodes (4): S09 — Validate extended musical interpretation, Shared constraints, Stage gate, Tasks

### Community 276 - "Task: S02.6 — Clipboard intern"
Cohesion: 0.50
Nodes (3): Context verificat, Scop, Task: S02.6 — Clipboard intern

### Community 277 - "S06 — Wrap and paginate long scores"
Cohesion: 0.50
Nodes (4): S06 — Wrap and paginate long scores, Shared constraints, Stage gate, Tasks

### Community 278 - "LyricsNavigationOutcome"
Cohesion: 0.50
Nodes (4): LyricsNavigationOutcome, Moved, NoClusterInSection, ReachedEndOfSection

### Community 279 - "REM.2 — Finish the early structured recognition probe"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, REM.2 — Finish the early structured recognition probe, Requirements

### Community 281 - "S06.3 — Render viewport pages with bounded overscan"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S06.3 — Render viewport pages with bounded overscan

### Community 282 - "S06.5 — Navigate the paged editor through normal input"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S06.5 — Navigate the paged editor through normal input

### Community 283 - "S09.1 — Approve reference rules for extended interpretation"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S09.1 — Approve reference rules for extended interpretation

### Community 285 - "S09.4 — Interpret rhythmic signs and compound note groups"
Cohesion: 0.50
Nodes (4): Acceptance and verification, Code context, Requirements, S09.4 — Interpret rhythmic signs and compound note groups

## Knowledge Gaps
- **1451 isolated node(s):** `None`, `Semantic`, `Layout`, `Styles`, `Assets` (+1446 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 2317 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **43 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Status implementare — ByzWrite` connect `Status implementare — ByzWrite` to `IFontResolver`, `Stream`, `OperationId`, `ProjectManifest`, `UiStrings`, `Result`, `BlockId`, `MixedDocumentFixture.Create`, `migration-report.md`, `Result.Fail`, `MusicSectionId`, `ChangeSet`, `BookDocument`, `NotationFontPickerEntry`, `ProbeDisplayList`, `SingleLineLayoutEngine.LayoutParagraphCore`, `Regex`, `LinePreviewControl`, `EditorSession`, `BookDocumentJsonCodec.ParseBlocks`, `BookDocument.CreateEmpty`, `ClipboardFragment`, `Result.Fail`, `VisualAdjustmentTarget`, `ManifestTextFontRef`, `PsbookProjectStore`, `NeumeKeyMap`, `NotationCatalogLoader`, `ImmutableArrayEquality.Normalize`, `ComposedCluster`, `ClusterComposer.Compose`, `PsbookArchiveSerializer.Read`, `Diagnostic.Error`, `ImmutableArray`, `LineFragment`, `MusicSection`, `IsonKeyMap`, `MainViewModel`, `JsonElement`, `ResourceAndMissingFontPreflightTests.Preflight_passes_when_all_fonts_and_assets_are_available_and_match_manifest`, `DefaultFontResolver`, `BookDocument`, `LoadedFontHandle`, `EditorShortcutMap`, `Diagnostic`, `Status implementare — ByzWrite`, `ProjectMigrationPipeline`, `DocumentReducer.Apply`, `LyricsEditState`, `EditorSurfaceControl`, `Obiectiv observabil`, `AutosaveAndRecoveryDesktopTests.Crash_after_background_autosave_shows_RecoveryBanner_on_restart_and_recovers_without_overwriting_original`, `SemanticVersion`, `LyricsOverlayRenderer`, `AutosaveCoordinator`, `LayoutSnapshot`, `ProjectDocumentWorkspace`, `UndoRedoHistory`, `ShapedTextMetrics.GetCaretXPt`, `InputProbeController.HandleKeyDown`, `ProjectAssetPayload`, `FreeTextStyleModel`, `HeadlessPngRenderTests.Headless_png_render_matches_reference_within_antialiasing_tolerance`?**
  _High betweenness centrality (0.170) - this node is a cross-community bridge._
- **Are the 19 inferred relationships involving `MainViewModel` (e.g. with `Obiectiv observabil` and `Obiectiv observabil`) actually correct?**
  _`MainViewModel` has 19 INFERRED edges - model-reasoned connections that need verification._
- **What connects `None`, `Semantic`, `Layout` to the rest of the system?**
  _1451 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Stage 11 — Recunoaștere AI: evaluare și alegerea abordării` be split into smaller, more focused modules?**
  _Cohesion score 0.09523809523809523 - nodes in this community are weakly interconnected._
- **Why does `MainViewModel` connect `MainViewModel` to `RelayCommand`, `SingleLineLayoutEngine.LayoutParagraphCore`, `MainViewModel.MainViewModel`, `VisualAdjustmentTarget`, `MainWindow`, `PsbookProjectStore`, `MainViewModel.ApplyAutosaveState`, `IDisposable`, `InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure`, `MainViewModel.OpenDocumentAsync`, `PsbookArchiveSerializer.Read`, `ImmutableArray`, `LineFragment`, `MusicSection`, `byzwrite_core_documents`, `EditorShellController`, `BookDocument`, `EditorShortcutMap`, `MainViewModel.SaveDocumentAsAsync`, `DocumentResourceReport`, `Diagnostic`, `Status implementare — ByzWrite`, `EditorSurfaceControl`, `Obiectiv observabil`, `AutosaveAndRecoveryDesktopTests.Crash_after_background_autosave_shows_RecoveryBanner_on_restart_and_recovers_without_overwriting_original`, `AvaloniaFact`, `Status implementare — ByzWrite`, `ProjectDocumentWorkspace`, `MainViewModel.ApplyShellState`, `ProjectAssetPayload`, `FreeTextStyleModel`, `Obiectiv observabil`?**
  _High betweenness centrality (0.087) - this node is a cross-community bridge._
- **Should `Stage 05 — Salvare, recuperare și proiecte portabile` be split into smaller, more focused modules?**
  _Cohesion score 0.10526315789473684 - nodes in this community are weakly interconnected._
- **Why does `ProjectManifest` connect `ProjectManifest` to `PsbookMigrationAndValidationTests.Future_version_psbook_is_rejected_on_load_and_never_overwritten_on_save`, `Result.Fail`, `LyricsAttachment`, `ManifestTextFontRef`, `PsbookProjectStore`, `DocumentResourcePreflightService.Inspect`, `ImmutableArrayEquality.Normalize`, `ManifestAssetEntry`, `ProjectMigrationAndArchiveValidationTests.PsbookArchiveSerializer_produces_distinct_diagnostics_for_incomplete_archive_missing_references_and_zip_slip`, `ImmutableArray`, `ByzWrite.Layout.Contracts`, `JsonElement`, `ResourceAndMissingFontPreflightTests.Preflight_passes_when_all_fonts_and_assets_are_available_and_match_manifest`, `DocumentResourceReport`, `Diagnostic`, `AutosaveAndRecoveryDesktopTests.Crash_after_background_autosave_shows_RecoveryBanner_on_restart_and_recovers_without_overwriting_original`, `Status implementare — ByzWrite`, `ProjectDocumentWorkspace`, `ManifestFontProfileRef`, `ProjectAssetPayload`?**
  _High betweenness centrality (0.036) - this node is a cross-community bridge._