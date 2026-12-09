# Graph Report - ByzWrite  (2026-12-10)

## Corpus Check
- 343 files · ~213,783 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 22 file(s) not represented in the graph (top: .axaml 6, .TTF 4, .props 4)

## Summary
- 4942 nodes · 14692 edges · 184 communities (161 shown, 23 thin omitted)
- Extraction: 84% EXTRACTED · 16% INFERRED · 0% AMBIGUOUS · INFERRED: 2364 edges (avg confidence: 0.87)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `59439d2f`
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
- UiStrings
- GEMINI.md — ByzWrite Project Instructions
- Cerințe, jaloane și criterii de acceptare — ByzWrite
- Stage 00 — Exemple, riscuri și decizii verificabile
- 2. Reguli anti-drift și protocol de implementare
- Arhitectură — ByzWrite
- Modelul documentului — ByzWrite
- edge-cases.md
- RecoverySnapshotMetadata
- ByzWrite.Core.Documents
- LoadedFont
- EditorMode
- DualToneAudioProbe.cs
- ReducerContext
- Program.Main
- FileDialogsAndPersistenceDesktopTests.Legacy_migration_and_future_incomplete_archive_errors_work_safely_in_MainWindow
- Regex
- ProbeTextInputMethodClient
- LinePreviewControl
- NotationCatalog
- BookDocumentJsonCodec.ParseBlocks
- BookDocumentJsonCodec.ParseInlines
- MainWindow
- LoadedFont
- 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)
- Task: S01.1 — Soluție, reguli de build și teste de arhitectură
- InputModels.cs
- EditorKey
- DocumentReducer.Apply
- InputProbeController.HandleKeyDown
- LayoutSnapshot
- CaretPosition.AfterInline
- FontProbe.csproj
- 3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)
- AssetReference
- ByzWrite — S00.5 Input, Modes & IME Probe
- SignId
- NeumeKeyMap
- ComposedCluster
- ImmutableArray
- EditorPhysicalKey
- ClusterComposer.Compose
- InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure
- AutosaveAndRecoveryTests.AutosaveCoordinator_debounces_edits_captures_revision_and_path_and_preserves_visual_drag
- Status implementare — ByzWrite
- Diagnostic.Error
- SignMapping
- CatalogProbe.csproj
- HitTestKind
- ImmutableArray
- CaretPosition
- FreeTextEditPlanner.PlanApplyTextStyleToSelection
- EditorShellController
- ByzWrite.Spikes.FontProbe.Models
- IsonKeyMap
- ByzWrite.Application.Services
- MainViewModel
- PitchDescriptor
- IsonChange
- ByzWrite — `CatalogProbe` (`S00.6`)
- StyleId
- EditorSurfaceControlTests.cs
- CompositionRoot.BuildServiceProvider
- EditorShellController
- BackendRuntimeInfo
- BookDocument
- DefaultFontResolver
- CatalogIssue
- AvaloniaFact
- SpecimenRenderer.RenderMinimalSpecimen
- EditorShortcutMap
- DualToneAudioProbe.cs
- ClusterComposer.Compose
- EditorSurfaceDrawOp
- Task: S01.4 — CI Windows și macOS (build + teste headless)
- xunit
- CatalogTypes.cs
- Task
- LineFragment
- MixedDocumentFixture.Create
- IntegrationSmokeTests.cs
- PsbookArchiveSerializer.Read
- CatalogSignEntry
- ByzWrite.Desktop.csproj
- LyricsEditState
- xunit
- EditorSurfaceControl
- Key
- SignCategory
- AnchorRole
- SemanticVersion
- LyricsOverlayRenderer
- CompositionRoot.BuildServiceProvider
- TranscriptionClusterProposal
- EditorSession
- MusicSection
- Result
- ManifestFontProfileRef
- SignMapping
- PsbookProjectStore.SavePackageAsync
- NotationFontPickerEntry
- ProjectDocumentWorkspace
- SingleLineLayoutEngine.LayoutParagraph
- UndoRedoHistory
- DisplayGlyphRun
- PerformanceTimeline.cs
- SchemaVersionClassification
- MinimalPlaybackHint
- NeumePaletteGroup
- DocumentStyles
- FailingWriteStream
- SessionId
- ReducerContext
- FreeTextStyleModel
- EditorTextInputMethodClient
- HeadlessPngRenderTests.Headless_png_render_matches_reference_within_antialiasing_tolerance
- DefaultFontResolver
- ContractValidationTests
- ITextShaper.Shape
- ClusterComposer.Compose
- SubFontDescriptor
- EditorInputSurface
- ProjectManifest
- NotationFontProfile
- ClipboardFragment
- ILoadedFontProvider
- NotationFontProfile
- CaretNavigatorTests.ResolveCaretRectPt_returns_monotonically_increasing_x_across_graphemes_and_cluster
- HarfBuzzTextShaper
- byzwrite_layout_contracts
- BlockId
- FlowParagraph
- MainViewModel.ApplyShellState
- ProjectManifestJsonCodec.ParseManifest
- DocumentRevision
- ClusterComposerTests.CreateTestProfile
- JsonSerializerOptions
- MeasuredClusterResult
- ResolvedNotationProfile
- EditorInputTypes.cs
- EzReference
- ArchitectureTests.cs
- PsbookArchiveSerializer.Read
- BookDocument.CreateEmpty
- PageLayout
- ShapedTextResult
- Diagnostic
- Task: S00.4 — Alegerea dependențelor și probe PDF / Audio
- Obiectiv observabil
- BookDocument
- AutosaveCoordinator
- LineLayout
- Fact
- Task: S03.4 — Rând mixt și spațiere + Golden Tests
- SkiaDisplayListRenderer.DrawLine
- IPdfExporter.cs
- NeumeCluster
- VisualAdjustmentTarget
- ChangeSet
- ImmutableArrayEquality.Normalize
- Obiectiv observabil
- ViewModelBase.cs
- GraphemeHelper.GetGraphemeLength
- MainWindow
- ComponentUpdateKind

## God Nodes (most connected - your core abstractions)
1. `EditorSession` - 206 edges
2. `MainViewModel` - 194 edges
3. `UiStrings` - 124 edges
4. `Status implementare — ByzWrite` - 106 edges
5. `ByzWrite.Core.Documents` - 77 edges
6. `InputProbeController` - 70 edges
7. `EditorInputController` - 67 edges
8. `EditorSurfaceControl` - 65 edges
9. `EditorKey` - 63 edges
10. `NeumeCluster` - 58 edges

## Surprising Connections (you probably didn't know these)
- `Criterii de acceptare` --references--> `UiStrings`  [INFERRED]
  docs/tasks/S01.2.md → src/ByzWrite.Desktop/Resources/UiStrings.cs
- `Criterii de acceptare` --references--> `MixedDocumentFixture`  [INFERRED]
  docs/tasks/S02.2.md → tests/ByzWrite.UnitTests/Fixtures/MixedDocumentFixture.cs
- `Context verificat` --references--> `VisualOverrides`  [INFERRED]
  docs/tasks/S04.6.md → src/ByzWrite.Core/Documents/VisualOverrides.cs
- `7. Evaluarea Porții Stage 00 (`M0`)` --references--> `ProbeDisplayList`  [INFERRED]
  docs/notation-catalog.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.2.md → spikes/font-probe/Models/ProbeDisplayList.cs

## Import Cycles
- None detected.

## Communities (184 total, 23 thin omitted)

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

### Community 10 - "UiStrings"
Cohesion: 0.03
Nodes (117): UiStrings, ActiveClusterIsonPrefix, ActiveClusterNone, ActiveClusterSectionTitle, AppTitle, DeleteClusterButton, DialogOpenProjectTitle, DialogSaveProjectAsTitle (+109 more)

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

### Community 18 - "RecoverySnapshotMetadata"
Cohesion: 0.06
Nodes (31): IOperationLogger, RecoveryMetadataJsonCodec, RecoveryFreshnessEvaluator, RecoveryFreshnessStatus, NewerThanOriginal, Recoverable, SupersededByNewerManualSave, RecoverySnapshotCandidate (+23 more)

### Community 19 - "ByzWrite.Core.Documents"
Cohesion: 0.09
Nodes (12): ByzWrite.Infrastructure.Catalog, ByzWrite.Core.Catalog, ByzWrite.Core.Validation, ByzWrite.Application.Contracts, ByzWrite.Core.Contracts, ByzWrite.UnitTests.Catalog, ByzWrite.UnitTests.Validation, ByzWrite.Core.Editing (+4 more)

### Community 20 - "LoadedFont"
Cohesion: 0.13
Nodes (12): FontRegistry, TextFont, LoadedFont, CmapMode, FamilyName, FilePath, FontId, HbFace (+4 more)

### Community 21 - "EditorMode"
Cohesion: 0.09
Nodes (18): 1. Moduri de editare și comutare (`R02`, `R03`, `S00.5`), Reguli de paritate Toolbar ↔ Tastatură și `EC13`, Schema de scurtături remapabile (`ShortcutMap`), Context verificat, Criterii de acceptare, Scop, Task: S04.1 — Controller de input și caret, EditorMode (+10 more)

### Community 22 - "DualToneAudioProbe.cs"
Cohesion: 0.16
Nodes (6): ByzWrite.Infrastructure.Pdf, ByzWrite.Spikes.PlatformProbe, PdfRasterProbe, PdfRasterReport, Program, SkiaPdfRuntimeService

### Community 24 - "Program.Main"
Cohesion: 0.11
Nodes (12): 1. Context, 2. Decision Summary, 3. Mandatory Invariant: Unified Shaping (Editor = PDF), 4. Exact APIs Consumed, 5. Native Assets & Supported Platforms Matrix, 6. Licensing Audit, 7. Rejected Alternatives, 8. Verification Evidence (+4 more)

### Community 25 - "FileDialogsAndPersistenceDesktopTests.Legacy_migration_and_future_incomplete_archive_errors_work_safely_in_MainWindow"
Cohesion: 0.30
Nodes (4): FileDialogsAndPersistenceDesktopTests, QueuedProjectFileDialogService, OpenPickCount, SavePickCount

### Community 26 - "Regex"
Cohesion: 0.06
Nodes (16): Context verificat, Criterii de acceptare, Scop, Task: S01.3 — Composition root și servicii, CatalogValidator, ProfileValidator, LogSanitizer, OperationId (+8 more)

### Community 27 - "ProbeTextInputMethodClient"
Cohesion: 0.13
Nodes (8): GraphemeHelper, Controller, ProbeTextInputMethodClient, CursorRectangle, Selection, SupportsPreedit, SupportsSurroundingText, TextViewVisual

### Community 28 - "LinePreviewControl"
Cohesion: 0.11
Nodes (13): Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.5 — Preview, hit-test și randare headless PNG, LinePreviewControl, LastHitResult, LayoutResult, PaddingPt (+5 more)

### Community 29 - "NotationCatalog"
Cohesion: 0.11
Nodes (15): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.2 — Catalog și validatori, NotationCatalog, CatalogId, CatalogVersion (+7 more)

### Community 30 - "BookDocumentJsonCodec.ParseBlocks"
Cohesion: 0.06
Nodes (39): ChapterBreakBlock, PagePolicy, StartsNewMusicSection, Title, ChapterPagePolicy, Inline, NextOddPage, NextPage (+31 more)

### Community 31 - "BookDocumentJsonCodec.ParseInlines"
Cohesion: 0.12
Nodes (13): ITranscriptionImporter, TranscriptionImportTransactionResult, TranscriptionImporter, BookDocumentJsonCodec, AssetId, Value, ComponentId, Value (+5 more)

### Community 32 - "MainWindow"
Cohesion: 0.20
Nodes (3): App, MainWindow, Program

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
Cohesion: 0.21
Nodes (5): IProbeNode, Id, ProbeNeumeNode, ProbeParagraph, ProbeTextNode

### Community 37 - "EditorKey"
Cohesion: 0.03
Nodes (59): EditorKey, A, B, Backspace, C, D, D0, D1 (+51 more)

### Community 38 - "DocumentReducer.Apply"
Cohesion: 0.17
Nodes (15): InlineId, Value, SignId, Value, TextRun, Text, TextStyleId, DeleteBackwardOperation (+7 more)

### Community 39 - "InputProbeController.HandleKeyDown"
Cohesion: 0.41
Nodes (3): HeadlessProbeRunner, InputProbeReport, ScenarioResult

### Community 40 - "LayoutSnapshot"
Cohesion: 0.06
Nodes (22): Context verificat, Criterii de acceptare, Scop, Task: S02.1 — Tipurile de document (strict imutabile), Context verificat, Criterii de acceptare, Obiectiv observabil, Scop (+14 more)

### Community 41 - "CaretPosition.AfterInline"
Cohesion: 0.15
Nodes (12): EditorInputController, Clipboard, IsonKeys, LastResult, NeumeKeys, Session, Shortcuts, EditorKeyEvent (+4 more)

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

### Community 46 - "SignId"
Cohesion: 0.15
Nodes (6): Obiectiv observabil, Obiectiv observabil, Obiectiv observabil, ActiveCluster, SetIsonOperation, UpdateComponentOperation

### Community 47 - "NeumeKeyMap"
Cohesion: 0.16
Nodes (9): EditorKeyModifiers, Alt, Control, Meta, None, Shift, NeumeKeyMap, PaletteItems (+1 more)

### Community 49 - "ComposedCluster"
Cohesion: 0.10
Nodes (20): ComposedCluster, AdvanceWidthPt, BaseAdvancePt, BaseBoundsPt, ClusterId, CombinedBoundsPt, Diagnostics, IsonAnchorPt (+12 more)

### Community 50 - "ImmutableArray"
Cohesion: 0.04
Nodes (49): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0), CatalogIssue, CatalogSignEntry (+41 more)

### Community 51 - "EditorPhysicalKey"
Cohesion: 0.04
Nodes (47): EditorPhysicalKey, Backslash, Digit0, Digit1, Digit2, Digit3, Digit4, Digit5 (+39 more)

### Community 52 - "ClusterComposer.Compose"
Cohesion: 0.11
Nodes (7): ClusterComposer, ClusterPartKind, Base, Component, Ison, ComposedClusterPart, ComposedLyrics

### Community 53 - "InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure"
Cohesion: 0.07
Nodes (12): LocalRecoveryStore, RecoveryStoreOptions, AutosaveAndRecoveryDesktopTests, QueuedProjectFileDialogService, StubAudioBackendService, StubFileSystemService, StubFontAssetDiscoveryService, StubPdfRuntimeService (+4 more)

### Community 54 - "AutosaveAndRecoveryTests.AutosaveCoordinator_debounces_edits_captures_revision_and_path_and_preserves_visual_drag"
Cohesion: 0.10
Nodes (12): AutosaveOptions, DebounceDelay, Enabled, MaxDelay, AutosaveAndRecoveryTests, InMemoryRecoveryStore, ForcedFreshness, SaveCount (+4 more)

### Community 55 - "Status implementare — ByzWrite"
Cohesion: 0.12
Nodes (15): ProjectArchiveLimits, CompressionRatioMinBytes, Default, MaxCompressionRatio, MaxDocumentBytes, MaxEntryCount, MaxManifestBytes, MaxPreviewBytes (+7 more)

### Community 56 - "Diagnostic.Error"
Cohesion: 0.22
Nodes (5): NotationFontProfileLoader, CoordinatePoint, CoordinateUnit, Em, Pt

### Community 57 - "SignMapping"
Cohesion: 0.04
Nodes (55): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+47 more)

### Community 58 - "CatalogProbe.csproj"
Cohesion: 0.40
Nodes (4): net10.0, HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 59 - "HitTestKind"
Cohesion: 0.25
Nodes (8): HitTestKind, Ison, Lyrics, Martyria, NeumeCluster, NeumeComponent, None, TextRun

### Community 61 - "ImmutableArray"
Cohesion: 0.05
Nodes (35): RasterizedPageResult, TranscriptionImportResult, BoundingBox, TranscriptionMartyriaProposal, TranscriptionOptions, TranscriptionProposal, Confidence, ContractVersion (+27 more)

### Community 63 - "FreeTextEditPlanner.PlanApplyTextStyleToSelection"
Cohesion: 0.24
Nodes (4): FreeTextEditPlanner, TextRunSlice, FreeTextStylePlan, StyledTextInsertPlan

### Community 64 - "EditorShellController"
Cohesion: 0.17
Nodes (8): EditorShellController, CurrentState, INotationCatalogProvider, FileNotationCatalogProvider, EditorShellControllerTests, NeumeModeTests, StubCatalogProvider, StubBackendRuntimeRegistry

### Community 65 - "ByzWrite.Spikes.FontProbe.Models"
Cohesion: 0.11
Nodes (10): ByzWrite.Spikes.FontProbe, ByzWrite.Spikes.FontProbe.Models, ByzWrite.Spikes.FontProbe.Rendering, ByzWrite.Spikes.CatalogProbe.Models, ByzWrite.Spikes.FontProbe.Export, ByzWrite.Spikes.CatalogProbe, ByzWrite.Spikes.FontProbe.Services, ByzWrite.Spikes.CatalogProbe.Services (+2 more)

### Community 66 - "IsonKeyMap"
Cohesion: 0.11
Nodes (10): ActiveIsonStatus, ActiveIsonStatus, Empty, IsonKeyMap, PaletteItems, IsonLocalMarkerState, None, Set (+2 more)

### Community 67 - "ByzWrite.Application.Services"
Cohesion: 0.07
Nodes (10): ByzWrite.Application.Services, ByzWrite.Core.Results, ByzWrite.Application.Logging, ByzWrite.Infrastructure.Recognition, ByzWrite.Desktop.Services, ByzWrite.Infrastructure.Logging, ByzWrite.UnitTests.Logging, ByzWrite.UnitTests.Results (+2 more)

### Community 68 - "MainViewModel"
Cohesion: 0.02
Nodes (74): MainViewModel, ActiveAutosaveCoordinator, ActiveClusterComponents, ActiveClusterLabel, ActiveDocumentId, ActiveInputController, ActiveIsonEffectiveStateLabel, ActiveIsonLocalState (+66 more)

### Community 69 - "PitchDescriptor"
Cohesion: 0.09
Nodes (20): IsonPolicy, AllowImplicitStart, Default, InitialIsonPitch, IsEnabled, PitchDescriptor, Di, Ga (+12 more)

### Community 70 - "IsonChange"
Cohesion: 0.18
Nodes (7): IsonChange, Kind, Pitch, SignId, IsonChangeKind, Set, Stop

### Community 72 - "StyleId"
Cohesion: 0.04
Nodes (62): Context verificat, Criterii de acceptare, Scop, Task: S02.6 — Clipboard intern, Obiectiv observabil, Criterii de acceptare, InsertionBookmark, Affinity (+54 more)

### Community 73 - "EditorSurfaceControlTests.cs"
Cohesion: 0.14
Nodes (10): ByzWrite.IntegrationTests.Storage, ByzWrite.Desktop.Input, ByzWrite.Desktop.Controls, ByzWrite.Desktop.Views, ByzWrite.Desktop, ByzWrite.Desktop.ViewModels, ByzWrite.DesktopTests.Stubs, ByzWrite.DesktopTests (+2 more)

### Community 74 - "CompositionRoot.BuildServiceProvider"
Cohesion: 0.13
Nodes (3): MainWindow, CompositionStartupTests, DesktopSmokeTests

### Community 75 - "EditorShellController"
Cohesion: 0.10
Nodes (14): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.2 — Fereastra aplicației, EditorMode, FreeText, Ison (+6 more)

### Community 77 - "BookDocument"
Cohesion: 0.15
Nodes (4): CaretNavigator, ParagraphStopTable, CaretNavigatorTests, LineHitTesterTests

### Community 78 - "DefaultFontResolver"
Cohesion: 0.11
Nodes (11): FontBinaryInspector, LoadedFontHandle, CacheKey, CmapMode, HbFace, HbFont, Identity, ScaleFactor (+3 more)

### Community 79 - "CatalogIssue"
Cohesion: 0.07
Nodes (24): CatalogIssue, AffectedSignIds, Description, IssueId, Owner, ResolutionCriteria, Severity, Status (+16 more)

### Community 80 - "AvaloniaFact"
Cohesion: 0.19
Nodes (5): PointPt, Zero, EditorSurfaceControlTests, NeumeModeDesktopTests, SelectionClipboardAdjustmentsDesktopTests

### Community 81 - "SpecimenRenderer.RenderMinimalSpecimen"
Cohesion: 0.08
Nodes (23): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, DisplaySupportStatus, MappedUnverified, Planned, Unsupported (+15 more)

### Community 82 - "EditorShortcutMap"
Cohesion: 0.20
Nodes (6): EditorKeyChord, EditorShortcutMap, Preset, ShortcutPreset, MacSafeWithChords, StandardFunctionKeys

### Community 83 - "DualToneAudioProbe.cs"
Cohesion: 0.17
Nodes (4): ByzWrite.Infrastructure.Audio, DualToneAudioProbe, DualToneAudioReport, SoundFlowAudioBackendService

### Community 84 - "ClusterComposer.Compose"
Cohesion: 0.07
Nodes (37): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+29 more)

### Community 85 - "EditorSurfaceDrawOp"
Cohesion: 0.06
Nodes (21): ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe, Chosen Composition Strategy: `GeometricAnchors`, Commands, Observations for `S00.4` (Platform Dependencies), Platform Verification Status, DisplayListControl, DisplayList, DisplayListDrawOp (+13 more)

### Community 86 - "Task: S01.4 — CI Windows și macOS (build + teste headless)"
Cohesion: 0.33
Nodes (5): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.4 — CI Windows și macOS (build + teste headless)

### Community 87 - "xunit"
Cohesion: 0.15
Nodes (8): ByzWrite.UnitTests.Editing, ByzWrite.Desktop.Resources, ByzWrite.UnitTests.Contracts, ByzWrite.Application.Editing, ByzWrite.UnitTests.Fixtures, ByzWrite.UnitTests.Documents, ByzWrite.UnitTests.TestDoubles, ByzWrite.Infrastructure.Storage

### Community 88 - "CatalogTypes.cs"
Cohesion: 0.11
Nodes (21): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, DisplaySupportStatus, MappedUnverified, Planned, Unsupported (+13 more)

### Community 89 - "Task"
Cohesion: 0.09
Nodes (10): IProjectStore, IRecoveryStore, IProjectFileDialogService, ProjectFileDialogRequest, AvaloniaProjectFileDialogService, IAudioOutput, CurrentSamplePosition, IsPlaying (+2 more)

### Community 90 - "LineFragment"
Cohesion: 0.07
Nodes (28): LyricsAnchorResolver, LineFragment, AdvanceWidthPt, BaseSignId, BlockId, BoundsPt, Components, CoreBoundsPt (+20 more)

### Community 91 - "MixedDocumentFixture.Create"
Cohesion: 0.07
Nodes (24): Obiectiv observabil, Obiectiv observabil, Obiectiv observabil, IInternalClipboard, CurrentPayload, InMemoryClipboard, CurrentPayload, DocumentSelection (+16 more)

### Community 92 - "IntegrationSmokeTests.cs"
Cohesion: 0.12
Nodes (10): ByzWrite.Infrastructure, ByzWrite.IntegrationTests, ByzWrite.Playback, ByzWrite.Layout, ByzWrite.Application, ApplicationAssemblyMarker, InfrastructureAssemblyMarker, LayoutAssemblyMarker (+2 more)

### Community 93 - "PsbookArchiveSerializer.Read"
Cohesion: 0.14
Nodes (11): MigratedJsonPayload, Json, SourceVersion, Steps, TargetVersion, ProjectMigrationStepRecord, Description, FromVersion (+3 more)

### Community 94 - "CatalogSignEntry"
Cohesion: 0.10
Nodes (20): CatalogSignEntry, AllowedAnchorRoles, Category, Compatibility, DefaultShortcut, EzReference, MinimalPlaybackHint, NameEl (+12 more)

### Community 95 - "ByzWrite.Desktop.csproj"
Cohesion: 0.06
Nodes (42): Avalonia, Avalonia.Desktop, Avalonia.Fonts.Inter, Avalonia.Headless.XUnit, Avalonia.Themes.Fluent, AvaloniaUI.DiagnosticsSupport, CommunityToolkit.Mvvm, HarfBuzzSharp (+34 more)

### Community 96 - "LyricsEditState"
Cohesion: 0.11
Nodes (17): LyricsEditState, BlockId, CaretGraphemeOffset, ClusterId, DraftText, HasSelection, HasTargetCluster, Inactive (+9 more)

### Community 97 - "xunit"
Cohesion: 0.09
Nodes (11): ByzWrite.UnitTests.Fonts, ByzWrite.Core.Documents, ByzWrite.Infrastructure.Rendering, ByzWrite.Infrastructure.Fonts, ByzWrite.Layout.Text, ByzWrite.IntegrationTests.Layout, ByzWrite.IntegrationTests.Fonts, ByzWrite.Core.Fonts (+3 more)

### Community 98 - "EditorSurfaceControl"
Cohesion: 0.07
Nodes (21): Context verificat, Criterii de acceptare, Scop, Task: S04.2 — Neume Mode, EditorSurfaceControl, ActiveClusterIsonVisualState, CaretRectDip, IsEndOfSectionIndicatorVisible (+13 more)

### Community 100 - "SignCategory"
Cohesion: 0.10
Nodes (17): CompatibilityRules, CanBeClusterBase, CanBeComponent, MaxPerCluster, MutuallyExclusiveWith, RequiredBaseCategories, SignCategory, Accidental (+9 more)

### Community 101 - "AnchorRole"
Cohesion: 0.11
Nodes (18): TranscriptionComponentProposal, AnchorRole, Above, Below, BottomRight, Center, Ison, Left (+10 more)

### Community 102 - "SemanticVersion"
Cohesion: 0.21
Nodes (4): SemanticVersion, Major, Minor, Patch

### Community 104 - "CompositionRoot.BuildServiceProvider"
Cohesion: 0.07
Nodes (7): App, Services, Program, IsonModeDesktopTests, LyricsModeDesktopTests, MainWindowShellTests, TestAppBuilder

### Community 105 - "TranscriptionClusterProposal"
Cohesion: 0.11
Nodes (12): TranscriptionClusterProposal, BaseSignId, Bounds, Components, Confidence, IsonChange, Lyrics, OrderIndex (+4 more)

### Community 106 - "EditorSession"
Cohesion: 0.07
Nodes (22): EditorSession, ActiveMode, ActiveTextStyle, ActiveTextStyleId, ActiveVisualDrag, CanRedo, CanUndo, Caret (+14 more)

### Community 107 - "MusicSection"
Cohesion: 0.13
Nodes (13): Context verificat, Criterii de acceptare, Scop, Task: S04.4 — Ison Mode, MusicSection, DefaultFontProfileId, DefaultMusicStyleId, Id (+5 more)

### Community 108 - "Result"
Cohesion: 0.16
Nodes (5): Result, Error, IsFailure, IsSuccess, Value

### Community 109 - "ManifestFontProfileRef"
Cohesion: 0.08
Nodes (19): ManifestAssetEntry, AssetId, ByteLength, DisplayName, Kind, MediaType, RelativePath, Sha256 (+11 more)

### Community 110 - "SignMapping"
Cohesion: 0.04
Nodes (44): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, ContextualCondition, AnchorRole, BaseSignIds, BaseWidthClass (+36 more)

### Community 111 - "PsbookProjectStore.SavePackageAsync"
Cohesion: 0.12
Nodes (9): Context verificat, IAtomicFileCommitter, LocalAtomicFileCommitter, Instance, PsbookProjectStore, PsbookAtomicSaveTests, CorruptOnVerifyCommitter, MidWriteFailingCommitter (+1 more)

### Community 112 - "NotationFontPickerEntry"
Cohesion: 0.15
Nodes (11): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos, NotationFontPickerEntry, CompositionStrategy, Diagnostics, DisplayName (+3 more)

### Community 113 - "ProjectDocumentWorkspace"
Cohesion: 0.07
Nodes (22): Obiectiv observabil, ManualSaveCompletedEventArgs, ProjectDocumentWorkspace, CurrentFilePath, DocumentId, HasUnsavedRecoveryChanges, IsDirty, IsRecovered (+14 more)

### Community 114 - "SingleLineLayoutEngine.LayoutParagraph"
Cohesion: 0.30
Nodes (3): HitTestTarget, SingleLineLayoutEngine, ComponentHitBox

### Community 115 - "UndoRedoHistory"
Cohesion: 0.11
Nodes (13): UndoEntry, UndoHistoryOptions, MaxCoalescedCharacters, MaxEntries, MaxEstimatedMemoryBytes, TypingCoalesceWindow, UndoRedoHistory, CanRedo (+5 more)

### Community 116 - "DisplayGlyphRun"
Cohesion: 0.18
Nodes (10): Context verificat, DisplayGlyph, DisplayGlyphRun, BlockId, BoundsPt, ColorHex, Font, Glyphs (+2 more)

### Community 117 - "PerformanceTimeline.cs"
Cohesion: 0.12
Nodes (10): ByzWrite.Playback.Contracts, AudioDeviceConfig, IScoreInterpreter, ScoreInterpretationOptions, PerformanceVoice, Ison, Melody, RationalBeat (+2 more)

### Community 118 - "SchemaVersionClassification"
Cohesion: 0.24
Nodes (7): ContractVersions, SchemaVersionClassification, Future, Invalid, LegacyMigratable, LegacyUnsupported, Supported

### Community 119 - "MinimalPlaybackHint"
Cohesion: 0.20
Nodes (7): MinimalPlaybackHint, BeatsDelta, DurationDivisor, IsonPitch, Notes, StepDelta, StepSequence

### Community 120 - "NeumePaletteGroup"
Cohesion: 0.25
Nodes (8): NeumePaletteGroup, Fthora, IntervalBase, IntervalCompound, Martyria, MeasureAndBreath, QualitySign, TimeSign

### Community 121 - "DocumentStyles"
Cohesion: 0.05
Nodes (35): DocumentStyles, BuiltinLyricsTextStyleId, BuiltinMusicStyleId, BuiltinParagraphStyleId, BuiltinTextStyleId, DefaultMusicStyleId, DefaultParagraphStyleId, DefaultTextStyleId (+27 more)

### Community 122 - "FailingWriteStream"
Cohesion: 0.14
Nodes (6): FailingWriteStream, CanRead, CanSeek, CanWrite, Length, Position

### Community 123 - "SessionId"
Cohesion: 0.13
Nodes (9): Criterii de acceptare, Scop, Task: S05.2 — Save/Open/Save As, Context verificat, Criterii de acceptare, Scop, Task: S05.3 — Migrații și validarea arhivei, SessionId (+1 more)

### Community 124 - "ReducerContext"
Cohesion: 0.15
Nodes (8): ReducerContext, AddedSectionIds, Document, Flags, ForceFullReflow, SectionsPotentiallyEmptied, SelectionAfter, SplitRightInlineIds

### Community 125 - "FreeTextStyleModel"
Cohesion: 0.11
Nodes (11): FreeTextColorPreset, FreeTextStyleModel, BodyStyleId, DefaultColorPresets, DefaultStylePresets, EmphasisStyleId, HeadingStyleId, RubricStyleId (+3 more)

### Community 126 - "EditorTextInputMethodClient"
Cohesion: 0.20
Nodes (8): InputController, EditorTextInputMethodClient, CursorRectangle, Selection, SupportsPreedit, SupportsSurroundingText, SurroundingText, TextViewVisual

### Community 127 - "HeadlessPngRenderTests.Headless_png_render_matches_reference_within_antialiasing_tolerance"
Cohesion: 0.11
Nodes (13): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.3 — Compoziție de cluster + Golden Tests geometrice, HarfBuzzNotationGlyphMetricsProvider, INotationGlyphMetricsProvider, ClusterGoldenTests (+5 more)

### Community 128 - "DefaultFontResolver"
Cohesion: 0.12
Nodes (12): DefaultFontResolver, LoadDiagnostics, LoadedProfileEntry, FontResolverOptions, AdditionalFontSearchDirectories, DefaultFallbackNotationProfileId, FallbackTextFontFamilies, FontsDirectory (+4 more)

### Community 130 - "ITextShaper.Shape"
Cohesion: 0.47
Nodes (4): Context verificat, Context verificat, ITextShaper, ResolvedFontRef

### Community 131 - "ClusterComposer.Compose"
Cohesion: 0.15
Nodes (10): GuideLine, MeasuredInlineItem, PositionedGlyphRun, ProbeDisplayList, ProbeSummary, ComponentSpec, ComposedCluster, ProbeClusterSpec (+2 more)

### Community 132 - "SubFontDescriptor"
Cohesion: 0.08
Nodes (23): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, AscenderUnits, BaselineShiftEm, CmapMode (+15 more)

### Community 133 - "EditorInputSurface"
Cohesion: 0.10
Nodes (8): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.5 — Input și taste, EditorInputSurface, ViewLocator

### Community 134 - "ProjectManifest"
Cohesion: 0.10
Nodes (15): ProjectManifest, ApplicationVersion, Assets, DocumentEntryPath, DocumentId, DocumentSchemaVersion, FontProfiles, NotationCatalogId (+7 more)

### Community 135 - "NotationFontProfile"
Cohesion: 0.06
Nodes (29): Comenzi de verificare, Constrângeri tehnice critice (din `ez-glyph-dump.json`), Context verificat, Criterii de acceptare, Obiectiv observabil, Pași, Raport final, Scop (+21 more)

### Community 136 - "ClipboardFragment"
Cohesion: 0.15
Nodes (9): ClipboardFragment, Blocks, FormatVersion, PlainTextFallback, ReferencedAssets, ReferencedMusicStyles, ReferencedParagraphStyles, ReferencedTextStyles (+1 more)

### Community 137 - "ILoadedFontProvider"
Cohesion: 0.15
Nodes (10): Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.2 — Text shaping (HarfBuzz), Context verificat, Status implementare — ByzWrite, ILoadedFontProvider, ShapingCacheStatistics (+2 more)

### Community 138 - "NotationFontProfile"
Cohesion: 0.12
Nodes (11): NotationFontProfile, CompositionStrategy, DisplayName, Licensing, Metrics, ProfileId, ProfileVersion, SchemaVersion (+3 more)

### Community 139 - "CaretNavigatorTests.ResolveCaretRectPt_returns_monotonically_increasing_x_across_graphemes_and_cluster"
Cohesion: 0.26
Nodes (6): RectPt, Bottom, Left, Right, Top, ShapedGlyph

### Community 141 - "HarfBuzzTextShaper"
Cohesion: 0.10
Nodes (9): HarfBuzzTextShaper, CacheEntry, ShapingCacheKey, TextShaperOptions, MaxCacheEntries, ShapedTextMetrics, HarfBuzzTextShaperTests, StubTextShaper (+1 more)

### Community 142 - "byzwrite_layout_contracts"
Cohesion: 0.09
Nodes (7): ByzWrite.Spikes.InputProbe, ByzWrite.Spikes.FontProbe.UI, ByzWrite.Spikes.InputProbe.UI, ByzWrite.Layout.Lines, ByzWrite.Layout.HitTesting, ByzWrite.Spikes.InputProbe.Services, ByzWrite.Spikes.InputProbe.Models

### Community 143 - "BlockId"
Cohesion: 0.05
Nodes (40): Context verificat, Criterii de acceptare, Scop, Task: S04.5 — Free Text Mode, CaretPosition, Affinity, BlockId, Boundary (+32 more)

### Community 147 - "DocumentRevision"
Cohesion: 0.07
Nodes (19): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.4 — Tranzacții de editare (`DocumentReducer` + `EC01–EC09`), Context verificat, Criterii de acceptare, Scop (+11 more)

### Community 148 - "ClusterComposerTests.CreateTestProfile"
Cohesion: 0.07
Nodes (30): GlyphRef, CharCode, CharHex, GlyphId, Sequence, SubFontId, LicensingMetadata, AllowDocumentEmbedding (+22 more)

### Community 149 - "JsonSerializerOptions"
Cohesion: 0.25
Nodes (4): CatalogLoader, FontProfileLoader, GeometryReportWriter, ProfileLoader

### Community 150 - "MeasuredClusterResult"
Cohesion: 0.17
Nodes (10): MeasuredClusterResult, AdvanceWidthPt, CombinedBoundsPt, Glyphs, IsonAnchorPt, LeftOverhangPt, LyricsAnchorPt, NeumeBoundsPt (+2 more)

### Community 151 - "ResolvedNotationProfile"
Cohesion: 0.07
Nodes (27): Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.1 — Resolver de fonturi, HashVerificationStatus, FileMissing, Mismatch, NotDeclared (+19 more)

### Community 152 - "EditorInputTypes.cs"
Cohesion: 0.25
Nodes (7): EditorInputDispatchOutcome, DeferredAltGr, DeferredToIme, Handled, RejectedWithDiagnostic, Unhandled, EditorInputDispatchResult

### Community 153 - "EzReference"
Cohesion: 0.22
Nodes (6): EzReference, Character, CharCode, ContextualChars, SubFontId, VerifiedInProbe

### Community 154 - "ArchitectureTests.cs"
Cohesion: 0.11
Nodes (3): ByzWrite.Infrastructure.DependencyInjection, ByzWrite.UnitTests.Architecture, InfrastructureServiceCollectionExtensions

### Community 155 - "PsbookArchiveSerializer.Read"
Cohesion: 0.06
Nodes (20): Obiectiv observabil, Obiectiv observabil, ProjectAssetPayload, AssetId, ByteLength, Content, MediaType, RelativePath (+12 more)

### Community 156 - "BookDocument.CreateEmpty"
Cohesion: 0.10
Nodes (16): FlowParagraph, HeadingLevel, Inlines, KeepWithNext, ParagraphStyleId, SignComponent, AnchorRole, Id (+8 more)

### Community 157 - "PageLayout"
Cohesion: 0.22
Nodes (6): SizePt, Empty, PageLayout, Lines, PageIndex, SizePt

### Community 158 - "ShapedTextResult"
Cohesion: 0.33
Nodes (5): ShapedTextResult, BoundingBoxPt, Glyphs, GraphemeToFirstGlyphIndex, TotalAdvancePt

### Community 159 - "Diagnostic"
Cohesion: 0.06
Nodes (16): Diagnostic, Code, Message, Severity, SourceId, Result, CachedTextFontEntry, TextFontCacheKey (+8 more)

### Community 160 - "Task: S00.4 — Alegerea dependențelor și probe PDF / Audio"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Obiectiv observabil, Task: S00.4 — Alegerea dependențelor și probe PDF / Audio

### Community 161 - "Obiectiv observabil"
Cohesion: 0.15
Nodes (12): Obiectiv observabil, BackendRuntimeRegistry, IAudioBackendService, IBackendRuntimeRegistry, IFileSystemService, IFontAssetDiscoveryService, IPdfRuntimeService, IRecognitionBackendService (+4 more)

### Community 163 - "BookDocument"
Cohesion: 0.05
Nodes (29): Context verificat, Criterii de acceptare, Scop, Task: S02.5 — Istoric Undo/Redo, Context verificat, Criterii de acceptare, Scop, Task: S05.1 — Serializare versionată (`.psbook`: `document.json`, `manifest.json`, resurse) (+21 more)

### Community 164 - "AutosaveCoordinator"
Cohesion: 0.11
Nodes (16): Obiectiv observabil, RecoveryWriteRequest, Assets, BaseSavedRevision, Document, DocumentRevision, OriginalFileLastWriteUtc, OriginalFilePath (+8 more)

### Community 165 - "LineLayout"
Cohesion: 0.40
Nodes (5): LineLayout, BaselineYPt, BoundsPt, GlyphRuns, LineIndex

### Community 166 - "Fact"
Cohesion: 0.14
Nodes (8): UndoData, Description, IsTypingCoalesceable, PreviousDocument, SelectionAfter, SelectionBefore, UndoRedoHistoryTests, ResultTests

### Community 167 - "Task: S03.4 — Rând mixt și spațiere + Golden Tests"
Cohesion: 0.50
Nodes (3): Criterii de acceptare, Scop, Task: S03.4 — Rând mixt și spațiere + Golden Tests

### Community 168 - "SkiaDisplayListRenderer.DrawLine"
Cohesion: 0.23
Nodes (4): SkiaLinePreviewPainter, ILinePreviewPainter, LineRenderOptions, SkiaDisplayListRenderer

### Community 171 - "NeumeCluster"
Cohesion: 0.18
Nodes (7): VisualAdjustmentTarget, FreeTextModeDesktopTests, SelectionClipboardAdjustmentsTests, FakeFontResolver, LoadDiagnostics, FakeGlyphMetrics, FakeTextShaper

### Community 172 - "VisualAdjustmentTarget"
Cohesion: 0.11
Nodes (14): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S04.6 — Selecție, clipboard și ajustări, PreviewDocument, VisualAdjustmentHelper, VisualAdjustmentTargetKind (+6 more)

### Community 173 - "ChangeSet"
Cohesion: 0.08
Nodes (19): ChangeFlags, Assets, Layout, None, Semantic, Styles, ChangeSet, AffectedAssetIds (+11 more)

### Community 176 - "ImmutableArrayEquality.Normalize"
Cohesion: 0.05
Nodes (14): ShortcutHint, Mode, Modifiers, PhysicalKey, Provisional, ProjectMigrationReport, AppliedSteps, SourceDocumentSchemaVersion (+6 more)

### Community 178 - "Obiectiv observabil"
Cohesion: 0.29
Nodes (6): IsonNavigationOutcome, Moved, NoClusterInSection, ReachedEndOfSection, ReachedStartOfSection, IsonNavigationResult

### Community 180 - "GraphemeHelper.GetGraphemeLength"
Cohesion: 0.11
Nodes (13): Obiectiv observabil, Context verificat, Obiectiv observabil, Scop, Task: S04.3 — Lyrics Mode, LyricsNavigationOutcome, Moved, NoClusterInSection (+5 more)

### Community 183 - "ComponentUpdateKind"
Cohesion: 0.40
Nodes (5): ComponentUpdateKind, Add, Remove, Replace, UpdateVisualOverrides

## Knowledge Gaps
- **1322 isolated node(s):** `RecoveryId`, `SessionId`, `Document`, `DocumentRevision`, `BaseSavedRevision` (+1317 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1894 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **23 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Status implementare — ByzWrite` connect `ILoadedFontProvider` to `DefaultFontResolver`, `ClusterComposer.Compose`, `ProjectManifest`, `ClipboardFragment`, `UiStrings`, `HarfBuzzTextShaper`, `BlockId`, `RecoverySnapshotMetadata`, `ProjectManifestJsonCodec.ParseManifest`, `DocumentRevision`, `ReducerContext`, `Regex`, `PsbookArchiveSerializer.Read`, `LinePreviewControl`, `NotationCatalog`, `BookDocumentJsonCodec.ParseBlocks`, `Diagnostic`, `BookDocumentJsonCodec.ParseInlines`, `BookDocument`, `AutosaveCoordinator`, `Fact`, `DocumentReducer.Apply`, `SkiaDisplayListRenderer.DrawLine`, `CaretPosition.AfterInline`, `LayoutSnapshot`, `ChangeSet`, `SignId`, `NeumeKeyMap`, `ImmutableArrayEquality.Normalize`, `GraphemeHelper.GetGraphemeLength`, `InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure`, `ClusterComposer.Compose`, `Status implementare — ByzWrite`, `Diagnostic.Error`, `FreeTextEditPlanner.PlanApplyTextStyleToSelection`, `EditorShellController`, `IsonKeyMap`, `MainViewModel`, `StyleId`, `BookDocument`, `DefaultFontResolver`, `EditorShortcutMap`, `CatalogTypes.cs`, `Task`, `LineFragment`, `MixedDocumentFixture.Create`, `PsbookArchiveSerializer.Read`, `LyricsEditState`, `EditorSurfaceControl`, `Key`, `SemanticVersion`, `LyricsOverlayRenderer`, `EditorSession`, `MusicSection`, `PsbookProjectStore.SavePackageAsync`, `ProjectDocumentWorkspace`, `SingleLineLayoutEngine.LayoutParagraph`, `UndoRedoHistory`, `DocumentStyles`, `SessionId`, `FreeTextStyleModel`, `EditorTextInputMethodClient`, `HeadlessPngRenderTests.Headless_png_render_matches_reference_within_antialiasing_tolerance`?**
  _High betweenness centrality (0.158) - this node is a cross-community bridge._
- **Are the 55 inferred relationships involving `EditorSession` (e.g. with `Obiectiv observabil` and `Obiectiv observabil`) actually correct?**
  _`EditorSession` has 55 INFERRED edges - model-reasoned connections that need verification._
- **What connects `RecoveryId`, `SessionId`, `Document` to the rest of the system?**
  _1322 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Stage 11 — Recunoaștere AI: evaluare și alegerea abordării` be split into smaller, more focused modules?**
  _Cohesion score 0.09090909090909091 - nodes in this community are weakly interconnected._
- **Why does `MainViewModel` connect `MainViewModel` to `ILoadedFontProvider`, `MainViewModel.ApplyShellState`, `RecoverySnapshotMetadata`, `ByzWrite.Core.Documents`, `LoadedFont`, `FileDialogsAndPersistenceDesktopTests.Legacy_migration_and_future_incomplete_archive_errors_work_safely_in_MainWindow`, `PsbookArchiveSerializer.Read`, `Obiectiv observabil`, `MainViewModel.DetachActiveSession`, `AutosaveCoordinator`, `MainViewModel.RefreshSessionState`, `NeumeCluster`, `VisualAdjustmentTarget`, `SignId`, `RelayCommand`, `GraphemeHelper.GetGraphemeLength`, `InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure`, `AutosaveAndRecoveryTests.AutosaveCoordinator_debounces_edits_captures_revision_and_path_and_preserves_visual_drag`, `ImmutableArray`, `EditorShellController`, `CompositionRoot.BuildServiceProvider`, `EditorShellController`, `AvaloniaFact`, `EditorShortcutMap`, `Task`, `LineFragment`, `MixedDocumentFixture.Create`, `CompositionRoot.BuildServiceProvider`, `EditorSession`, `MusicSection`, `ProjectDocumentWorkspace`, `FreeTextStyleModel`?**
  _High betweenness centrality (0.089) - this node is a cross-community bridge._
- **Are the 15 inferred relationships involving `MainViewModel` (e.g. with `Obiectiv observabil` and `Obiectiv observabil`) actually correct?**
  _`MainViewModel` has 15 INFERRED edges - model-reasoned connections that need verification._
- **Should `Stage 05 — Salvare, recuperare și proiecte portabile` be split into smaller, more focused modules?**
  _Cohesion score 0.1 - nodes in this community are weakly interconnected._