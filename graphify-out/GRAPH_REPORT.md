# Graph Report - ByzWrite  (2026-12-10)

## Corpus Check
- 333 files · ~205,988 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 22 file(s) not represented in the graph (top: .axaml 6, .TTF 4, .props 4)

## Summary
- 4746 nodes · 13814 edges · 186 communities (157 shown, 29 thin omitted)
- Extraction: 84% EXTRACTED · 16% INFERRED · 0% AMBIGUOUS · INFERRED: 2210 edges (avg confidence: 0.87)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `ea1d3e4f`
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
- Diagnostic
- ByzWrite.Core.Documents
- LoadedFont
- EditorMode
- DualToneAudioProbe.cs
- ReducerContext
- ProbeDisplayList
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
- NeumeCluster
- InputProbeController.HandleKeyDown
- LayoutSnapshot
- CaretPosition.AfterInline
- FontProbe.csproj
- 3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)
- PageSettings
- ByzWrite — S00.5 Input, Modes & IME Probe
- SignId
- NeumeKeyMap
- ComposedCluster
- ImmutableArray
- EditorPhysicalKey
- ClusterComposer.Compose
- LinePreviewDrawOp
- Status implementare — ByzWrite
- Diagnostic.Error
- SignMapping
- CatalogProbe.csproj
- HitTestKind
- EditorInputController
- ImmutableArray
- CaretPosition
- ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe
- MainViewModel.MainViewModel
- ByzWrite.Spikes.FontProbe.Models
- IsonKeyMap
- ByzWrite.Application.Services
- MainViewModel
- MusicSection
- Diagnostic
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
- OperationId
- ClusterComposer.Compose
- EditorSurfaceDrawOp
- Task: S01.4 — CI Windows și macOS (build + teste headless)
- xunit
- CatalogTypes.cs
- Diagnostic
- LineFragment
- InMemoryClipboard
- IntegrationSmokeTests.cs
- PsbookArchiveSerializer.Read
- CatalogSignEntry
- ByzWrite.Desktop.csproj
- LyricsEditState
- xunit
- EditorSurfaceControl
- InputProbeController.HandleKeyDown
- SignCategory
- AnchorRole
- SemanticVersion
- LyricsOverlayRenderer
- CompositionRoot.BuildServiceProvider
- TranscriptionClusterProposal
- EditorSession
- ImmutableArrayEquality.GetHashCode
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
- ResolvedSubFont
- MinimalPlaybackHint
- NeumePaletteGroup
- DocumentStyles
- FailingWriteStream
- SessionId
- TranscriptionProposal
- FreeTextStyleModel
- EditorTextInputMethodClient
- HeadlessPngRenderTests.Headless_png_render_matches_reference_within_antialiasing_tolerance
- DefaultFontResolver.DefaultFontResolver
- ContractValidationTests
- ShapedTextResult
- ClusterComposer.Compose
- SubFontDescriptor
- EditorInputSurface
- ProjectManifest
- SubFontRole
- ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio
- ILoadedFontProvider
- NotationFontProfile
- Task: S02.2 — Catalog și validatori
- ManifestAssetEntry
- HarfBuzzTextShaper
- system_globalization
- BlockId
- MainViewModel.ApplyShellState
- Control
- BookDocument
- SingleLineLayoutEngineTests.CreateEngine
- IScoreInterpreter.cs
- RectPt
- ResolvedNotationProfile
- Task: S04.6 — Selecție, clipboard și ajustări
- PointerDragMode
- ArchitectureTests.cs
- ProjectAssetPayload
- ClusterComposerTests.CreateTestProfile
- AvaloniaInputMapper
- Task: S00.5 — Input și taste
- Result.Ok
- CompositionStrategy
- StubServiceOverrides.ApplyAll
- SubFontRole
- MixedDocumentFixture.Create
- ShapedTextMetrics.GetCaretXPt
- LyricsNavigationOutcome
- SkiaDisplayListRenderer.DrawLine
- SKTypeface
- ShortcutHint
- SelectionClipboardAdjustmentsTests.EC16_Visual_drag_100_updates_then_commit_compresses_to_single_undo_preserves_pitch_and_scales_with_font_size
- VisualAdjustmentTarget
- ChangeFlags
- ImmutableArrayEquality.Normalize
- Obiectiv observabil
- ViewModelBase.cs
- GraphemeHelper.GetGraphemeLength
- MainWindow
- ComponentUpdateKind
- ContextualCondition

## God Nodes (most connected - your core abstractions)
1. `EditorSession` - 199 edges
2. `MainViewModel` - 174 edges
3. `UiStrings` - 119 edges
4. `Status implementare — ByzWrite` - 100 edges
5. `ByzWrite.Core.Documents` - 77 edges
6. `InputProbeController` - 70 edges
7. `EditorInputController` - 67 edges
8. `EditorSurfaceControl` - 65 edges
9. `EditorKey` - 63 edges
10. `NeumeCluster` - 58 edges

## Surprising Connections (you probably didn't know these)
- `Criterii de acceptare` --references--> `UiStrings`  [INFERRED]
  docs/tasks/S01.2.md → src/ByzWrite.Desktop/Resources/UiStrings.cs
- `Obiectiv observabil` --references--> `NotationCatalog`  [INFERRED]
  docs/tasks/S00.6.md → spikes/catalog-probe/Models/CatalogModels.cs
- `Context verificat` --references--> `VisualOverrides`  [INFERRED]
  docs/tasks/S04.6.md → src/ByzWrite.Core/Documents/VisualOverrides.cs
- `Criterii de acceptare` --references--> `ShortcutMap`  [INFERRED]
  docs/tasks/S04.1.md → spikes/input-probe/Models/InputModels.cs
- `7. Evaluarea Porții Stage 00 (`M0`)` --references--> `ProbeDisplayList`  [INFERRED]
  docs/notation-catalog.md → spikes/font-probe/Models/ProbeDisplayList.cs

## Import Cycles
- None detected.

## Communities (186 total, 29 thin omitted)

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

### Community 10 - "UiStrings"
Cohesion: 0.03
Nodes (112): UiStrings, ActiveClusterIsonPrefix, ActiveClusterNone, ActiveClusterSectionTitle, AppTitle, DeleteClusterButton, DialogOpenProjectTitle, DialogSaveProjectAsTitle (+104 more)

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

### Community 18 - "Diagnostic"
Cohesion: 0.20
Nodes (5): IOperationLogger, OperationId, StubOperationLogger, NullOperationLogger, Instance

### Community 19 - "ByzWrite.Core.Documents"
Cohesion: 0.09
Nodes (14): ByzWrite.Infrastructure.Catalog, ByzWrite.Core.Catalog, ByzWrite.Core.Validation, ByzWrite.Core.Documents, ByzWrite.Application.Contracts, ByzWrite.UnitTests.Fixtures, ByzWrite.Core.Contracts, ByzWrite.UnitTests.Catalog (+6 more)

### Community 20 - "LoadedFont"
Cohesion: 0.12
Nodes (12): FontRegistry, TextFont, LoadedFont, CmapMode, FamilyName, FilePath, FontId, HbFace (+4 more)

### Community 21 - "EditorMode"
Cohesion: 0.11
Nodes (14): 1. Moduri de editare și comutare (`R02`, `R03`, `S00.5`), Reguli de paritate Toolbar ↔ Tastatură și `EC13`, Schema de scurtături remapabile (`ShortcutMap`), EditorMode, FreeText, Ison, Lyrics, Neume (+6 more)

### Community 22 - "DualToneAudioProbe.cs"
Cohesion: 0.12
Nodes (6): ByzWrite.Spikes.PlatformProbe, DualToneAudioProbe, DualToneAudioReport, PdfRasterProbe, PdfRasterReport, Program

### Community 23 - "ReducerContext"
Cohesion: 0.11
Nodes (9): ClipboardPlanner, ReducerContext, AddedSectionIds, Document, Flags, ForceFullReflow, SectionsPotentiallyEmptied, SelectionAfter (+1 more)

### Community 24 - "ProbeDisplayList"
Cohesion: 0.05
Nodes (29): Comenzi de verificare, Constrângeri tehnice critice (din `ez-glyph-dump.json`), Context verificat, Criterii de acceptare, Obiectiv observabil, Pași, Raport final, Scop (+21 more)

### Community 25 - "FileDialogsAndPersistenceDesktopTests.Legacy_migration_and_future_incomplete_archive_errors_work_safely_in_MainWindow"
Cohesion: 0.27
Nodes (4): FileDialogsAndPersistenceDesktopTests, QueuedProjectFileDialogService, OpenPickCount, SavePickCount

### Community 26 - "Regex"
Cohesion: 0.16
Nodes (3): CatalogValidator, ProfileValidator, LogSanitizer

### Community 27 - "ProbeTextInputMethodClient"
Cohesion: 0.15
Nodes (7): Controller, ProbeTextInputMethodClient, CursorRectangle, Selection, SupportsPreedit, SupportsSurroundingText, TextViewVisual

### Community 28 - "LinePreviewControl"
Cohesion: 0.11
Nodes (14): Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.5 — Preview, hit-test și randare headless PNG, LinePreviewControl, LastHitResult, LayoutResult, PaddingPt (+6 more)

### Community 29 - "NotationCatalog"
Cohesion: 0.12
Nodes (11): NotationCatalog, CatalogId, CatalogVersion, Description, DisplayName, OpenIssues, SchemaVersion, Signs (+3 more)

### Community 30 - "BookDocumentJsonCodec.ParseBlocks"
Cohesion: 0.06
Nodes (42): ChapterBreakBlock, PagePolicy, StartsNewMusicSection, Title, ChapterPagePolicy, Inline, NextOddPage, NextPage (+34 more)

### Community 31 - "BookDocumentJsonCodec.ParseInlines"
Cohesion: 0.17
Nodes (4): BookDocumentJsonCodec, FontProfileId, DefaultEzPsaltica, Value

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
Cohesion: 0.23
Nodes (5): IProbeNode, Id, ProbeNeumeNode, ProbeParagraph, ProbeTextNode

### Community 37 - "EditorKey"
Cohesion: 0.03
Nodes (59): EditorKey, A, B, Backspace, C, D, D0, D1 (+51 more)

### Community 38 - "NeumeCluster"
Cohesion: 0.08
Nodes (43): Criterii de acceptare, DocumentSelection, Active, Anchor, IsCollapsed, FlowParagraph, HeadingLevel, Inlines (+35 more)

### Community 39 - "InputProbeController.HandleKeyDown"
Cohesion: 0.39
Nodes (3): HeadlessProbeRunner, InputProbeReport, ScenarioResult

### Community 40 - "LayoutSnapshot"
Cohesion: 0.06
Nodes (24): Context verificat, Criterii de acceptare, Scop, Task: S02.1 — Tipurile de document (strict imutabile), Context verificat, Criterii de acceptare, Obiectiv observabil, Scop (+16 more)

### Community 41 - "CaretPosition.AfterInline"
Cohesion: 0.14
Nodes (9): EditorKeyEvent, EditorTextInputEvent, LyricsAttachment, Language, Text, TextStyleId, EditorInputControllerTests, FreeTextModeTests (+1 more)

### Community 42 - "FontProbe.csproj"
Cohesion: 0.25
Nodes (7): net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4), Avalonia.Themes.Fluent (12.1.4), HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 43 - "3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)"
Cohesion: 0.12
Nodes (16): 1. Legenda statusului pe 4 axe, 2. Corecturi de denumire față de proba experimentală `S00.2`, 3.1 Semne de interval de bază (`IntervalBase` — 10 semne), 3.2 Semne de interval compuse (`IntervalCompound` — 6 semne), 3.3 Semne temporale (`TimeSign` — 7 semne), 3.4 Semne calitative (`QualitySign` — 5 semne), 3.5 Ftorale (`Fthora` — 4 semne), 3.6 Mărturii (`Martyria` — 7 semne) (+8 more)

### Community 44 - "PageSettings"
Cohesion: 0.15
Nodes (12): PageSettings, BottomMarginPt, DefaultA4, FooterTemplate, HeaderTemplate, HeightPt, InnerMarginPt, MirrorMargins (+4 more)

### Community 45 - "ByzWrite — S00.5 Input, Modes & IME Probe"
Cohesion: 0.40
Nodes (4): ByzWrite — S00.5 Input, Modes & IME Probe, Checklist verificare manuală (Windows / macOS), Rulare Headless (verificare automată), Rulare Interactivă (Desktop)

### Community 46 - "SignId"
Cohesion: 0.17
Nodes (5): Obiectiv observabil, Obiectiv observabil, Obiectiv observabil, SetIsonOperation, UpdateComponentOperation

### Community 47 - "NeumeKeyMap"
Cohesion: 0.15
Nodes (9): EditorKeyModifiers, Alt, Control, Meta, None, Shift, NeumeKeyMap, PaletteItems (+1 more)

### Community 49 - "ComposedCluster"
Cohesion: 0.07
Nodes (25): ClusterPartKind, Base, Component, Ison, ComposedCluster, AdvanceWidthPt, BaseAdvancePt, BaseBoundsPt (+17 more)

### Community 50 - "ImmutableArray"
Cohesion: 0.03
Nodes (66): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, CatalogIssue, CatalogLoader, CatalogSignEntry, CatalogTier (+58 more)

### Community 51 - "EditorPhysicalKey"
Cohesion: 0.04
Nodes (47): EditorPhysicalKey, Backslash, Digit0, Digit1, Digit2, Digit3, Digit4, Digit5 (+39 more)

### Community 54 - "LinePreviewDrawOp"
Cohesion: 0.18
Nodes (6): LinePreviewDrawOp, Bounds, Line, PaddingPt, Painter, ZoomFactor

### Community 55 - "Status implementare — ByzWrite"
Cohesion: 0.07
Nodes (26): Obiectiv observabil, Obiectiv observabil, Status implementare — ByzWrite, ProjectArchiveLimits, CompressionRatioMinBytes, Default, MaxCompressionRatio, MaxDocumentBytes (+18 more)

### Community 57 - "SignMapping"
Cohesion: 0.05
Nodes (44): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+36 more)

### Community 58 - "CatalogProbe.csproj"
Cohesion: 0.40
Nodes (4): net10.0, HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 59 - "HitTestKind"
Cohesion: 0.25
Nodes (8): HitTestKind, Ison, Lyrics, Martyria, NeumeCluster, NeumeComponent, None, TextRun

### Community 60 - "EditorInputController"
Cohesion: 0.20
Nodes (7): EditorInputController, Clipboard, IsonKeys, LastResult, NeumeKeys, Session, Shortcuts

### Community 61 - "ImmutableArray"
Cohesion: 0.09
Nodes (15): BoundingBox, TranscriptionOptions, TranscriptionRegion, TranscriptionRequest, ContractVersion, Hints, ImageBase64, ImageMediaType (+7 more)

### Community 63 - "ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe"
Cohesion: 0.40
Nodes (4): ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe, Chosen Composition Strategy: `GeometricAnchors`, Commands, Platform Verification Status

### Community 64 - "MainViewModel.MainViewModel"
Cohesion: 0.16
Nodes (7): IBackendRuntimeRegistry, CompositionRootTests, StubAudioBackendService, StubCatalogProvider, NeumeModeTests, StubCatalogProvider, StubBackendRuntimeRegistry

### Community 65 - "ByzWrite.Spikes.FontProbe.Models"
Cohesion: 0.10
Nodes (10): ByzWrite.Spikes.FontProbe, ByzWrite.Spikes.FontProbe.Models, ByzWrite.Spikes.FontProbe.Rendering, ByzWrite.Spikes.CatalogProbe.Models, ByzWrite.Spikes.FontProbe.Export, ByzWrite.Spikes.CatalogProbe, ByzWrite.Spikes.FontProbe.Services, ByzWrite.Spikes.CatalogProbe.Services (+2 more)

### Community 66 - "IsonKeyMap"
Cohesion: 0.10
Nodes (12): ActiveIsonStatus, ActiveIsonStatus, Empty, IsonKeyMap, PaletteItems, IsonLocalMarkerState, None, Set (+4 more)

### Community 67 - "ByzWrite.Application.Services"
Cohesion: 0.09
Nodes (9): ByzWrite.Application.Services, ByzWrite.Infrastructure.Pdf, ByzWrite.Core.Results, ByzWrite.Application.Logging, ByzWrite.Infrastructure.Logging, ByzWrite.UnitTests.Logging, ByzWrite.UnitTests.Results, HarfBuzzFontAssetDiscoveryService (+1 more)

### Community 68 - "MainViewModel"
Cohesion: 0.03
Nodes (68): MainViewModel, ActiveClusterComponents, ActiveClusterLabel, ActiveDocumentId, ActiveInputController, ActiveIsonEffectiveStateLabel, ActiveIsonLocalState, ActiveIsonLocalStateLabel (+60 more)

### Community 69 - "MusicSection"
Cohesion: 0.05
Nodes (41): Context verificat, Criterii de acceptare, Scop, Task: S04.4 — Ison Mode, TranscriptionMartyriaProposal, IsonPolicy, AllowImplicitStart, Default (+33 more)

### Community 70 - "Diagnostic"
Cohesion: 0.10
Nodes (14): ByzWrite.Infrastructure.Recognition, Context verificat, Criterii de acceptare, Scop, Task: S04.2 — Neume Mode, IFileSystemService, Diagnostic, Code (+6 more)

### Community 72 - "StyleId"
Cohesion: 0.04
Nodes (55): Criterii de acceptare, TranscriptionImportResult, InsertionBookmark, Affinity, BlockId, DocumentId, InitialRevision, LeftInlineId (+47 more)

### Community 73 - "EditorSurfaceControlTests.cs"
Cohesion: 0.08
Nodes (16): ByzWrite.Spikes.InputProbe, ByzWrite.Desktop.Input, ByzWrite.Spikes.FontProbe.UI, ByzWrite.Desktop.Controls, ByzWrite.Desktop.Views, ByzWrite.Desktop.Services, ByzWrite.Desktop, ByzWrite.Desktop.ViewModels (+8 more)

### Community 74 - "CompositionRoot.BuildServiceProvider"
Cohesion: 0.09
Nodes (5): MainWindow, CompositionStartupTests, IsonModeDesktopTests, LyricsModeDesktopTests, MainWindowShellTests

### Community 75 - "EditorShellController"
Cohesion: 0.10
Nodes (17): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.2 — Fereastra aplicației, EditorMode, FreeText, Ison (+9 more)

### Community 77 - "BookDocument"
Cohesion: 0.10
Nodes (10): ActiveTextStyle, PreviewDocument, FreeTextEditPlanner, TextRunSlice, FreeTextStylePlan, StyledTextInsertPlan, CaretNavigator, ParagraphStopTable (+2 more)

### Community 78 - "DefaultFontResolver"
Cohesion: 0.09
Nodes (16): INotationCatalogProvider, FileNotationCatalogProvider, DefaultFontResolver, CachedTextFontEntry, LoadDiagnostics, TextFontCacheKey, LoadedFontHandle, CacheKey (+8 more)

### Community 79 - "CatalogIssue"
Cohesion: 0.07
Nodes (24): CatalogIssue, AffectedSignIds, Description, IssueId, Owner, ResolutionCriteria, Severity, Status (+16 more)

### Community 80 - "AvaloniaFact"
Cohesion: 0.19
Nodes (5): PointPt, Zero, EditorSurfaceControlTests, NeumeModeDesktopTests, SelectionClipboardAdjustmentsDesktopTests

### Community 81 - "SpecimenRenderer.RenderMinimalSpecimen"
Cohesion: 0.22
Nodes (4): SpecimenGlyphRun, SpecimenRenderer, SpecimenRenderResult, GuideLine

### Community 82 - "EditorShortcutMap"
Cohesion: 0.12
Nodes (13): EditorInputDispatchOutcome, DeferredAltGr, DeferredToIme, Handled, RejectedWithDiagnostic, Unhandled, EditorInputDispatchResult, EditorKeyChord (+5 more)

### Community 83 - "OperationId"
Cohesion: 0.20
Nodes (4): StructuredOperationLogger, StructuredOperationLoggerTests, InMemoryLogger, Entries

### Community 84 - "ClusterComposer.Compose"
Cohesion: 0.07
Nodes (37): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+29 more)

### Community 85 - "EditorSurfaceDrawOp"
Cohesion: 0.11
Nodes (8): DisplayListDrawOp, Bounds, EditorSurfaceDrawOp, Bounds, Line, PaddingPt, Painter, ZoomFactor

### Community 86 - "Task: S01.4 — CI Windows și macOS (build + teste headless)"
Cohesion: 0.33
Nodes (5): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.4 — CI Windows și macOS (build + teste headless)

### Community 87 - "xunit"
Cohesion: 0.11
Nodes (9): ByzWrite.IntegrationTests.Storage, ByzWrite.UnitTests.Editing, ByzWrite.Desktop.Resources, ByzWrite.UnitTests.Contracts, ByzWrite.Application.Editing, ByzWrite.UnitTests.Documents, ByzWrite.UnitTests.TestDoubles, ByzWrite.Infrastructure.Storage (+1 more)

### Community 88 - "CatalogTypes.cs"
Cohesion: 0.10
Nodes (21): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, DisplaySupportStatus, MappedUnverified, Planned, Unsupported (+13 more)

### Community 89 - "Diagnostic"
Cohesion: 0.07
Nodes (12): Obiectiv observabil, IProjectStore, TranscriptionImportTransactionResult, IProjectFileDialogService, ProjectFileDialogRequest, AvaloniaProjectFileDialogService, IAudioOutput, CurrentSamplePosition (+4 more)

### Community 90 - "LineFragment"
Cohesion: 0.08
Nodes (24): ShapedGlyph, LyricsAnchorResolver, LineFragment, AdvanceWidthPt, BaseSignId, BlockId, BoundsPt, Components (+16 more)

### Community 91 - "InMemoryClipboard"
Cohesion: 0.15
Nodes (10): Context verificat, Obiectiv observabil, Scop, Task: S02.6 — Clipboard intern, IInternalClipboard, CurrentPayload, InMemoryClipboard, CurrentPayload (+2 more)

### Community 92 - "IntegrationSmokeTests.cs"
Cohesion: 0.12
Nodes (10): ByzWrite.Infrastructure, ByzWrite.IntegrationTests, ByzWrite.Playback, ByzWrite.Layout, ByzWrite.Application, ApplicationAssemblyMarker, InfrastructureAssemblyMarker, LayoutAssemblyMarker (+2 more)

### Community 93 - "PsbookArchiveSerializer.Read"
Cohesion: 0.15
Nodes (6): ProjectMigrationStepRecord, Description, FromVersion, Target, ToVersion, ProjectMigrationPipeline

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
Cohesion: 0.10
Nodes (14): ByzWrite.UnitTests.Fonts, ByzWrite.Infrastructure.Rendering, ByzWrite.Infrastructure.Fonts, ByzWrite.Layout.Text, ByzWrite.IntegrationTests.Layout, ByzWrite.IntegrationTests.Fonts, ByzWrite.Layout.Lines, ByzWrite.Core.Fonts (+6 more)

### Community 98 - "EditorSurfaceControl"
Cohesion: 0.09
Nodes (12): EditorSurfaceControl, ActiveClusterIsonVisualState, CaretRectDip, IsEndOfSectionIndicatorVisible, IsLyricsFieldVisible, LastDispatchResult, LayoutResult, LyricsFieldRectDip (+4 more)

### Community 100 - "SignCategory"
Cohesion: 0.10
Nodes (17): CompatibilityRules, CanBeClusterBase, CanBeComponent, MaxPerCluster, MutuallyExclusiveWith, RequiredBaseCategories, SignCategory, Accidental (+9 more)

### Community 101 - "AnchorRole"
Cohesion: 0.11
Nodes (18): TranscriptionComponentProposal, AnchorRole, Above, Below, BottomRight, Center, Ison, Left (+10 more)

### Community 102 - "SemanticVersion"
Cohesion: 0.12
Nodes (11): ContractVersions, SchemaVersionClassification, Future, Invalid, LegacyMigratable, LegacyUnsupported, Supported, SemanticVersion (+3 more)

### Community 104 - "CompositionRoot.BuildServiceProvider"
Cohesion: 0.09
Nodes (6): App, Services, Program, DesktopSmokeTests, FreeTextModeDesktopTests, TestAppBuilder

### Community 105 - "TranscriptionClusterProposal"
Cohesion: 0.11
Nodes (12): TranscriptionClusterProposal, BaseSignId, Bounds, Components, Confidence, IsonChange, Lyrics, OrderIndex (+4 more)

### Community 106 - "EditorSession"
Cohesion: 0.07
Nodes (24): Obiectiv observabil, EditorSession, ActiveCluster, ActiveMode, ActiveTextStyleId, ActiveVisualDrag, CanRedo, CanUndo (+16 more)

### Community 107 - "ImmutableArrayEquality.GetHashCode"
Cohesion: 0.11
Nodes (5): MigratedJsonPayload, Json, SourceVersion, Steps, TargetVersion

### Community 108 - "Result"
Cohesion: 0.15
Nodes (6): Result, Result, Error, IsFailure, IsSuccess, Value

### Community 109 - "ManifestFontProfileRef"
Cohesion: 0.13
Nodes (12): ManifestFontProfileRef, DisplayName, Embedded, ProfileId, ProfileVersion, SubFonts, ManifestFontSubFontInfo, FamilyName (+4 more)

### Community 110 - "SignMapping"
Cohesion: 0.06
Nodes (38): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, ContextualVariantRule, AdvancePolicy, Description, Glyph (+30 more)

### Community 111 - "PsbookProjectStore.SavePackageAsync"
Cohesion: 0.13
Nodes (8): IAtomicFileCommitter, LocalAtomicFileCommitter, Instance, PsbookProjectStore, PsbookAtomicSaveTests, CorruptOnVerifyCommitter, MidWriteFailingCommitter, ReplaceFailingCommitter

### Community 112 - "NotationFontPickerEntry"
Cohesion: 0.15
Nodes (13): IFontResolver, LoadDiagnostics, NotationFontPickerEntry, CompositionStrategy, Diagnostics, DisplayName, IsComplete, ProfileId (+5 more)

### Community 113 - "ProjectDocumentWorkspace"
Cohesion: 0.09
Nodes (13): ProjectDocumentWorkspace, CurrentFilePath, DocumentId, IsDirty, LastManifest, LastSavedRevision, MigratedFromFilePath, MigrationReport (+5 more)

### Community 114 - "SingleLineLayoutEngine.LayoutParagraph"
Cohesion: 0.19
Nodes (8): HitTestTarget, SingleLineLayoutEngine, ComponentHitBox, LineFragmentKind, Martyria, NeumeCluster, SoftLineBreak, TextRun

### Community 115 - "UndoRedoHistory"
Cohesion: 0.11
Nodes (13): UndoEntry, UndoHistoryOptions, MaxCoalescedCharacters, MaxEntries, MaxEstimatedMemoryBytes, TypingCoalesceWindow, UndoRedoHistory, CanRedo (+5 more)

### Community 116 - "DisplayGlyphRun"
Cohesion: 0.07
Nodes (25): Context verificat, Criterii de acceptare, Scop, Task: S03.4 — Rând mixt și spațiere + Golden Tests, Context verificat, Context verificat, Criterii de acceptare, Scop (+17 more)

### Community 117 - "PerformanceTimeline.cs"
Cohesion: 0.20
Nodes (7): PerformanceEvent, PerformanceVoice, Ison, Melody, RationalBeat, Denominator, Numerator

### Community 118 - "ResolvedSubFont"
Cohesion: 0.13
Nodes (12): LoadedProfileEntry, HashVerificationStatus, FileMissing, Mismatch, NotDeclared, Verified, ResolvedSubFont, ActualIdentity (+4 more)

### Community 119 - "MinimalPlaybackHint"
Cohesion: 0.20
Nodes (7): MinimalPlaybackHint, BeatsDelta, DurationDivisor, IsonPitch, Notes, StepDelta, StepSequence

### Community 120 - "NeumePaletteGroup"
Cohesion: 0.25
Nodes (8): NeumePaletteGroup, Fthora, IntervalBase, IntervalCompound, Martyria, MeasureAndBreath, QualitySign, TimeSign

### Community 121 - "DocumentStyles"
Cohesion: 0.03
Nodes (60): Obiectiv observabil, Context verificat, Scop, Task: S04.5 — Free Text Mode, DocumentStyles, BuiltinLyricsTextStyleId, BuiltinMusicStyleId, BuiltinParagraphStyleId (+52 more)

### Community 122 - "FailingWriteStream"
Cohesion: 0.13
Nodes (6): FailingWriteStream, CanRead, CanSeek, CanWrite, Length, Position

### Community 123 - "SessionId"
Cohesion: 0.12
Nodes (10): Context verificat, Criterii de acceptare, Scop, Task: S05.2 — Save/Open/Save As, Context verificat, Criterii de acceptare, Scop, Task: S05.3 — Migrații și validarea arhivei (+2 more)

### Community 124 - "TranscriptionProposal"
Cohesion: 0.14
Nodes (11): TranscriptionProposal, Confidence, ContractVersion, Diagnostics, HasLeadingContext, Lines, ModelId, NotationCatalogVersion (+3 more)

### Community 125 - "FreeTextStyleModel"
Cohesion: 0.12
Nodes (10): Obiectiv observabil, FreeTextStyleModel, BodyStyleId, DefaultColorPresets, DefaultStylePresets, EmphasisStyleId, HeadingStyleId, RubricStyleId (+2 more)

### Community 126 - "EditorTextInputMethodClient"
Cohesion: 0.16
Nodes (8): InputController, EditorTextInputMethodClient, CursorRectangle, Selection, SupportsPreedit, SupportsSurroundingText, SurroundingText, TextViewVisual

### Community 127 - "HeadlessPngRenderTests.Headless_png_render_matches_reference_within_antialiasing_tolerance"
Cohesion: 0.10
Nodes (14): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.3 — Compoziție de cluster + Golden Tests geometrice, HarfBuzzNotationGlyphMetricsProvider, INotationGlyphMetricsProvider, ClusterGoldenTests (+6 more)

### Community 128 - "DefaultFontResolver.DefaultFontResolver"
Cohesion: 0.21
Nodes (7): FontResolverOptions, AdditionalFontSearchDirectories, DefaultFallbackNotationProfileId, FallbackTextFontFamilies, FontsDirectory, ProfilesDirectory, FontResolverTests

### Community 130 - "ShapedTextResult"
Cohesion: 0.14
Nodes (12): Context verificat, Criterii de acceptare, Scop, Task: S03.1 — Resolver de fonturi, Context verificat, ITextShaper, ResolvedFontRef, ShapedTextResult (+4 more)

### Community 131 - "ClusterComposer.Compose"
Cohesion: 0.13
Nodes (11): LicensingMetadata, NotationFontProfile, ProfileMetrics, MeasuredInlineItem, PositionedGlyphRun, ProbeSummary, ComponentSpec, ComposedCluster (+3 more)

### Community 132 - "SubFontDescriptor"
Cohesion: 0.08
Nodes (23): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, AscenderUnits, BaselineShiftEm, CmapMode (+15 more)

### Community 134 - "ProjectManifest"
Cohesion: 0.09
Nodes (15): ProjectManifest, ApplicationVersion, Assets, DocumentEntryPath, DocumentId, DocumentSchemaVersion, FontProfiles, NotationCatalogId (+7 more)

### Community 135 - "SubFontRole"
Cohesion: 0.15
Nodes (12): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, SubFontRole, Fthora, Ison (+4 more)

### Community 136 - "ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio"
Cohesion: 0.20
Nodes (9): 1. Context, 2. Decision Summary, 3. Mandatory Invariant: Unified Shaping (Editor = PDF), 4. Exact APIs Consumed, 5. Native Assets & Supported Platforms Matrix, 6. Licensing Audit, 7. Rejected Alternatives, 8. Verification Evidence (+1 more)

### Community 137 - "ILoadedFontProvider"
Cohesion: 0.22
Nodes (6): Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.2 — Text shaping (HarfBuzz), ILoadedFontProvider, ShapingCacheStatistics

### Community 138 - "NotationFontProfile"
Cohesion: 0.12
Nodes (11): NotationFontProfile, CompositionStrategy, DisplayName, Licensing, Metrics, ProfileId, ProfileVersion, SchemaVersion (+3 more)

### Community 139 - "Task: S02.2 — Catalog și validatori"
Cohesion: 0.33
Nodes (5): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.2 — Catalog și validatori

### Community 140 - "ManifestAssetEntry"
Cohesion: 0.22
Nodes (8): ManifestAssetEntry, AssetId, ByteLength, DisplayName, Kind, MediaType, RelativePath, Sha256

### Community 141 - "HarfBuzzTextShaper"
Cohesion: 0.14
Nodes (6): HarfBuzzTextShaper, CacheEntry, ShapingCacheKey, TextShaperOptions, MaxCacheEntries, HarfBuzzTextShaperTests

### Community 143 - "BlockId"
Cohesion: 0.05
Nodes (44): Obiectiv observabil, Criterii de acceptare, ReflowRange, EndBlockId, Full, FullDocument, StartBlockId, CaretPosition (+36 more)

### Community 147 - "BookDocument"
Cohesion: 0.04
Nodes (43): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.4 — Tranzacții de editare (`DocumentReducer` + `EC01–EC09`), Context verificat, Criterii de acceptare, Scop (+35 more)

### Community 148 - "SingleLineLayoutEngineTests.CreateEngine"
Cohesion: 0.10
Nodes (15): GlyphRef, CharCode, CharHex, GlyphId, Sequence, SubFontId, ProfileMetrics, DefaultClusterGapEm (+7 more)

### Community 149 - "IScoreInterpreter.cs"
Cohesion: 0.25
Nodes (4): ByzWrite.Playback.Contracts, AudioDeviceConfig, IScoreInterpreter, ScoreInterpretationOptions

### Community 150 - "RectPt"
Cohesion: 0.07
Nodes (21): RectPt, Bottom, Left, Right, Top, SizePt, Empty, PageLayout (+13 more)

### Community 151 - "ResolvedNotationProfile"
Cohesion: 0.11
Nodes (17): Obiectiv observabil, CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos, NotationFallbackMode, DiagnosticPlaceholder, None (+9 more)

### Community 152 - "Task: S04.6 — Selecție, clipboard și ajustări"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S04.6 — Selecție, clipboard și ajustări

### Community 153 - "PointerDragMode"
Cohesion: 0.40
Nodes (5): PointerDragMode, None, SelectionDrag, VisualAdjustmentActive, VisualAdjustmentPending

### Community 154 - "ArchitectureTests.cs"
Cohesion: 0.10
Nodes (3): ByzWrite.Infrastructure.DependencyInjection, ByzWrite.UnitTests.Architecture, InfrastructureServiceCollectionExtensions

### Community 155 - "ProjectAssetPayload"
Cohesion: 0.09
Nodes (14): ProjectAssetPayload, AssetId, ByteLength, Content, MediaType, RelativePath, Sha256, ProjectPackage (+6 more)

### Community 156 - "ClusterComposerTests.CreateTestProfile"
Cohesion: 0.17
Nodes (11): LicensingMetadata, AllowDocumentEmbedding, AllowPdfEmbedding, AllowRedistribution, AttributionNotice, LicenseName, LicenseUrl, Notes (+3 more)

### Community 158 - "Task: S00.5 — Input și taste"
Cohesion: 0.29
Nodes (6): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.5 — Input și taste

### Community 159 - "Result.Ok"
Cohesion: 0.08
Nodes (9): FontIdentity, ResolvedTextFont, Diagnostics, EffectiveFont, Identity, IsFallback, RequestedFontFamily, NotationGlyphMetrics (+1 more)

### Community 160 - "CompositionStrategy"
Cohesion: 0.50
Nodes (4): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos

### Community 161 - "StubServiceOverrides.ApplyAll"
Cohesion: 0.10
Nodes (19): ByzWrite.Infrastructure.Audio, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.3 — Composition root și servicii, BackendRuntimeRegistry, IAudioBackendService (+11 more)

### Community 162 - "SubFontRole"
Cohesion: 0.15
Nodes (12): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, SubFontRole, Fthora, Ison (+4 more)

### Community 163 - "MixedDocumentFixture.Create"
Cohesion: 0.06
Nodes (26): Context verificat, Criterii de acceptare, Scop, Task: S05.1 — Serializare versionată (`.psbook`: `document.json`, `manifest.json`, resurse), AssetId, Value, ComponentId, Value (+18 more)

### Community 167 - "LyricsNavigationOutcome"
Cohesion: 0.50
Nodes (4): LyricsNavigationOutcome, Moved, NoClusterInSection, ReachedEndOfSection

### Community 168 - "SkiaDisplayListRenderer.DrawLine"
Cohesion: 0.35
Nodes (4): SkiaLinePreviewPainter, ILinePreviewPainter, LineRenderOptions, SkiaDisplayListRenderer

### Community 170 - "ShortcutHint"
Cohesion: 0.25
Nodes (5): ShortcutHint, Mode, Modifiers, PhysicalKey, Provisional

### Community 171 - "SelectionClipboardAdjustmentsTests.EC16_Visual_drag_100_updates_then_commit_compresses_to_single_undo_preserves_pitch_and_scales_with_font_size"
Cohesion: 0.42
Nodes (5): SelectionClipboardAdjustmentsTests, FakeFontResolver, LoadDiagnostics, FakeGlyphMetrics, FakeTextShaper

### Community 172 - "VisualAdjustmentTarget"
Cohesion: 0.12
Nodes (10): Obiectiv observabil, VisualAdjustmentHelper, VisualAdjustmentTarget, VisualAdjustmentTargetKind, ClusterBase, Component, Ison, Lyrics (+2 more)

### Community 173 - "ChangeFlags"
Cohesion: 0.33
Nodes (6): ChangeFlags, Assets, Layout, None, Semantic, Styles

### Community 176 - "ImmutableArrayEquality.Normalize"
Cohesion: 0.08
Nodes (9): EzReference, Character, CharCode, ContextualChars, SubFontId, VerifiedInProbe, ImmutableArrayEquality, ImportAssetsOperation (+1 more)

### Community 178 - "Obiectiv observabil"
Cohesion: 0.29
Nodes (6): IsonNavigationOutcome, Moved, NoClusterInSection, ReachedEndOfSection, ReachedStartOfSection, IsonNavigationResult

### Community 180 - "GraphemeHelper.GetGraphemeLength"
Cohesion: 0.10
Nodes (8): Context verificat, Obiectiv observabil, Scop, Task: S04.3 — Lyrics Mode, LyricsNavigationResult, LyricsCommitAndAdvanceResult, GraphemeHelper, SetLyricsOperation

### Community 183 - "ComponentUpdateKind"
Cohesion: 0.40
Nodes (5): ComponentUpdateKind, Add, Remove, Replace, UpdateVisualOverrides

### Community 186 - "ContextualCondition"
Cohesion: 0.15
Nodes (10): ContextualCondition, AnchorRole, BaseSignIds, BaseWidthClass, PresentComponentSignIds, PreviousSignIds, WidthClass, Medium (+2 more)

## Knowledge Gaps
- **1270 isolated node(s):** `Session`, `SessionId`, `DocumentId`, `CurrentFilePath`, `PackageAssets` (+1265 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1842 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **29 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Status implementare — ByzWrite` connect `Status implementare — ByzWrite` to `ProjectManifest`, `ILoadedFontProvider`, `UiStrings`, `HarfBuzzTextShaper`, `BlockId`, `Diagnostic`, `BookDocument`, `ReducerContext`, `ProbeDisplayList`, `Regex`, `LinePreviewControl`, `NotationCatalog`, `BookDocumentJsonCodec.ParseBlocks`, `AvaloniaInputMapper`, `StubServiceOverrides.ApplyAll`, `MixedDocumentFixture.Create`, `NeumeCluster`, `ShapedTextMetrics.GetCaretXPt`, `SkiaDisplayListRenderer.DrawLine`, `SKTypeface`, `LayoutSnapshot`, `SignId`, `NeumeKeyMap`, `ComposedCluster`, `GraphemeHelper.GetGraphemeLength`, `ClusterComposer.Compose`, `Diagnostic.Error`, `EditorInputController`, `IsonKeyMap`, `MainViewModel`, `MusicSection`, `StyleId`, `BookDocument`, `DefaultFontResolver`, `EditorShortcutMap`, `CatalogTypes.cs`, `Diagnostic`, `LineFragment`, `InMemoryClipboard`, `PsbookArchiveSerializer.Read`, `LyricsEditState`, `EditorSurfaceControl`, `SemanticVersion`, `LyricsOverlayRenderer`, `EditorSession`, `ManifestFontProfileRef`, `PsbookProjectStore.SavePackageAsync`, `NotationFontPickerEntry`, `ProjectDocumentWorkspace`, `SingleLineLayoutEngine.LayoutParagraph`, `UndoRedoHistory`, `DisplayGlyphRun`, `DocumentStyles`, `SessionId`, `FreeTextStyleModel`, `EditorTextInputMethodClient`, `HeadlessPngRenderTests.Headless_png_render_matches_reference_within_antialiasing_tolerance`?**
  _High betweenness centrality (0.179) - this node is a cross-community bridge._
- **Are the 50 inferred relationships involving `EditorSession` (e.g. with `Obiectiv observabil` and `Obiectiv observabil`) actually correct?**
  _`EditorSession` has 50 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Session`, `SessionId`, `DocumentId` to the rest of the system?**
  _1270 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Stage 11 — Recunoaștere AI: evaluare și alegerea abordării` be split into smaller, more focused modules?**
  _Cohesion score 0.09090909090909091 - nodes in this community are weakly interconnected._
- **Why does `MainViewModel` connect `MainViewModel` to `MainViewModel.ApplyShellState`, `LoadedFont`, `FileDialogsAndPersistenceDesktopTests.Legacy_migration_and_future_incomplete_archive_errors_work_safely_in_MainWindow`, `StubServiceOverrides.ApplyAll`, `CaretPosition.AfterInline`, `VisualAdjustmentTarget`, `SignId`, `RelayCommand`, `ImmutableArray`, `GraphemeHelper.GetGraphemeLength`, `Status implementare — ByzWrite`, `MainViewModel.MainViewModel`, `IsonKeyMap`, `MusicSection`, `CompositionRoot.BuildServiceProvider`, `EditorShellController`, `AvaloniaFact`, `EditorShortcutMap`, `xunit`, `Diagnostic`, `LineFragment`, `InMemoryClipboard`, `CompositionRoot.BuildServiceProvider`, `PsbookProjectStore.SavePackageAsync`, `ProjectDocumentWorkspace`, `FreeTextStyleModel`?**
  _High betweenness centrality (0.078) - this node is a cross-community bridge._
- **Are the 14 inferred relationships involving `MainViewModel` (e.g. with `Obiectiv observabil` and `Obiectiv observabil`) actually correct?**
  _`MainViewModel` has 14 INFERRED edges - model-reasoned connections that need verification._
- **Should `Stage 05 — Salvare, recuperare și proiecte portabile` be split into smaller, more focused modules?**
  _Cohesion score 0.1 - nodes in this community are weakly interconnected._