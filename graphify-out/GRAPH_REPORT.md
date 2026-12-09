# Graph Report - ByzWrite  (2026-12-09)

## Corpus Check
- 305 files · ~189,405 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 22 file(s) not represented in the graph (top: .axaml 6, .TTF 4, .props 4)

## Summary
- 4310 nodes · 12227 edges · 190 communities (163 shown, 27 thin omitted)
- Extraction: 85% EXTRACTED · 15% INFERRED · 0% AMBIGUOUS · INFERRED: 1875 edges (avg confidence: 0.87)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `3f9d0a98`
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
- LinePreviewControl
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
- ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio
- ProbeDisplayList
- LyricsEditState
- Regex
- EditorInputSurface
- LinePreviewControl
- NotationCatalog
- InlineNode
- BookDocumentJsonCodec.ParseInlines
- MainWindow
- LoadedFont
- 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)
- Task: S01.1 — Soluție, reguli de build și teste de arhitectură
- InputModels.cs
- EditorKey
- NeumeCluster
- InputProbeController.HandleKeyDown
- PerformanceTimeline
- UiStrings
- FontProbe.csproj
- 3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)
- AssetReference
- ByzWrite — S00.5 Input, Modes & IME Probe
- EditorSession
- NeumeKeyMap
- ComposedCluster
- CatalogModels.cs
- EditorPhysicalKey
- ClusterComposer.Compose
- ClusterPartKind
- UndoData
- Diagnostic.Error
- SignMapping
- CatalogProbe.csproj
- HitTestKind
- EditorInputController
- ImmutableArray
- CaretPosition
- Diagnostic
- MainViewModel.MainViewModel
- ByzWrite.Spikes.FontProbe.Models
- IsonKeyMap
- ByzWrite.Application.Services
- MainViewModel
- MusicSection
- Diagnostic
- ByzWrite — `CatalogProbe` (`S00.6`)
- MusicSectionId
- EditorSurfaceControlTests.cs
- CompositionRoot.BuildServiceProvider
- EditorShellController
- BackendRuntimeInfo
- BookDocument
- DefaultFontResolver
- CatalogIssue
- BackendRuntimeInfo
- SpecimenRenderer.RenderMinimalSpecimen
- EditorShortcutMap
- OperationId
- ClusterComposer.Compose
- LinePreviewDrawOp
- Task: S01.4 — CI Windows și macOS (build + teste headless)
- ByzWrite.Application.Editing
- CatalogTypes.cs
- ProbeTextInputMethodClient
- LineFragment
- UndoRedoHistory
- IntegrationSmokeTests.cs
- EditorSurfaceDrawOp
- CatalogSignEntry
- ByzWrite.Desktop.csproj
- NotationCatalog
- xunit
- EditorSurfaceControl
- InputProbeController.HandleKeyDown
- SignCategory
- AnchorRole
- ChangeSet
- LyricsOverlayRenderer
- CompositionRoot.BuildServiceProvider
- TranscriptionClusterProposal
- Fact
- CompositionStrategy
- Result
- TranscriptionProposal
- SignMapping
- TextStyle
- ImmutableArrayEquality.Normalize
- ILoadedFontProvider
- DocumentSnapshot
- EditorTextInputMethodClient
- DisplayGlyphRun
- PerformanceTimeline.cs
- NotationCatalog
- MinimalPlaybackHint
- NeumePaletteGroup
- DocumentStyles
- Task: S02.6 — Clipboard intern
- EzReference
- PageLayout
- FreeTextStyleModel
- PageSettings
- SingleLineLayoutEngine.LayoutParagraph
- CaretPosition
- RectPt
- ResolvedFontRef
- ProbeDisplayList
- SubFontDescriptor
- ResolvedSubFont
- BookDocument
- SubFontRole
- SignCategory
- CatalogIssue
- NotationFontProfile
- Task: S02.1 — Tipurile de document (strict imutabile)
- ArchitectureTests
- HarfBuzzTextShaper
- BlockId
- ArchitectureTests
- DocumentReducer.Apply
- PlaybackSupportStatus
- SKTypeface
- INotationMetrics.Measure
- ParagraphStyle
- MeasuredClusterResult
- ResolvedNotationProfile
- Status implementare — ByzWrite
- IsonChange
- ArchitectureTests.cs
- ReducerContext
- ClusterComposerTests.CreateTestProfile
- EditorInputDispatchOutcome
- Task: S00.5 — Input și taste
- Obiectiv observabil
- AvaloniaInputMapper
- IssueSeverity
- Task: S01.2 — Fereastra aplicației
- VisualOverrides
- Task: S02.2 — Catalog și validatori
- SemanticRole
- ShapedTextMetrics.GetCaretXPt
- LineLayout
- SkiaDisplayListRenderer.DrawLine
- LoadedFontHandle
- ImmutableArrayEquality.Normalize
- VisualAdjustmentTarget
- ShapedTextResult
- DisplaySupportStatus
- PlaybackSupportStatus
- ContextualCondition
- MainWindow
- IsonNavigationOutcome
- ViewModelBase.cs
- Task: S04.3 — Lyrics Mode
- IPdfExporter.cs
- SelectionClipboardAdjustmentsTests.Visual_drag_on_ison_100_updates_escape_and_commit_never_changes_ison_pitch_and_does_not_shift_neighbors

## God Nodes (most connected - your core abstractions)
1. `EditorSession` - 196 edges
2. `MainViewModel` - 153 edges
3. `UiStrings` - 111 edges
4. `Status implementare — ByzWrite` - 77 edges
5. `ByzWrite.Core.Documents` - 71 edges
6. `EditorSurfaceControl` - 70 edges
7. `InputProbeController` - 70 edges
8. `EditorInputController` - 68 edges
9. `EditorKey` - 63 edges
10. `NeumeCluster` - 58 edges

## Surprising Connections (you probably didn't know these)
- `Criterii de acceptare` --references--> `UiStrings`  [INFERRED]
  docs/tasks/S01.2.md → src/ByzWrite.Desktop/Resources/UiStrings.cs
- `Criterii de acceptare` --references--> `MixedDocumentFixture`  [INFERRED]
  docs/tasks/S02.2.md → tests/ByzWrite.UnitTests/Fixtures/MixedDocumentFixture.cs
- `7. Evaluarea Porții Stage 00 (`M0`)` --references--> `ProbeDisplayList`  [INFERRED]
  docs/notation-catalog.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.6.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Obiectiv observabil` --references--> `EditorInputController`  [INFERRED]
  docs/tasks/S04.1.md → src/ByzWrite.Application/Editing/EditorInputController.cs

## Import Cycles
- None detected.

## Communities (190 total, 27 thin omitted)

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
Nodes (18): App, Program, InputProbeController, ActiveNodeIndex, ActiveParagraphIndex, DocumentRevision, EventLog, IsComposing (+10 more)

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

### Community 10 - "LinePreviewControl"
Cohesion: 0.12
Nodes (13): ILinePreviewPainter, LinePreviewControl, LastHitResult, LayoutResult, LinePreviewDrawOp, Bounds, Line, PaddingPt (+5 more)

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
Cohesion: 0.19
Nodes (6): Criterii de acceptare, OperationId, CompositionRoot, StubOperationLogger, NullOperationLogger, Instance

### Community 19 - "ByzWrite.Core.Documents"
Cohesion: 0.08
Nodes (17): ByzWrite.Core.Catalog, ByzWrite.Core.Validation, ByzWrite.Playback.Contracts, ByzWrite.Core.Documents, ByzWrite.Application.Contracts, ByzWrite.UnitTests.Contracts, ByzWrite.UnitTests.Fixtures, ByzWrite.UnitTests.Documents (+9 more)

### Community 20 - "LoadedFont"
Cohesion: 0.12
Nodes (12): FontRegistry, TextFont, LoadedFont, CmapMode, FamilyName, FilePath, FontId, HbFace (+4 more)

### Community 21 - "EditorMode"
Cohesion: 0.11
Nodes (15): 1. Moduri de editare și comutare (`R02`, `R03`, `S00.5`), Reguli de paritate Toolbar ↔ Tastatură și `EC13`, Schema de scurtături remapabile (`ShortcutMap`), Context verificat, Criterii de acceptare, Scop, Task: S04.1 — Controller de input și caret, EditorMode (+7 more)

### Community 22 - "DualToneAudioProbe.cs"
Cohesion: 0.12
Nodes (6): ByzWrite.Spikes.PlatformProbe, DualToneAudioProbe, DualToneAudioReport, PdfRasterProbe, PdfRasterReport, Program

### Community 23 - "ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio"
Cohesion: 0.20
Nodes (9): 1. Context, 2. Decision Summary, 3. Mandatory Invariant: Unified Shaping (Editor = PDF), 4. Exact APIs Consumed, 5. Native Assets & Supported Platforms Matrix, 6. Licensing Audit, 7. Rejected Alternatives, 8. Verification Evidence (+1 more)

### Community 24 - "ProbeDisplayList"
Cohesion: 0.08
Nodes (20): Comenzi de verificare, Constrângeri tehnice critice (din `ez-glyph-dump.json`), Context verificat, Criterii de acceptare, Obiectiv observabil, Pași, Raport final, Scop (+12 more)

### Community 25 - "LyricsEditState"
Cohesion: 0.07
Nodes (21): LyricsEditState, BlockId, CaretGraphemeOffset, ClusterId, DraftText, HasSelection, HasTargetCluster, Inactive (+13 more)

### Community 26 - "Regex"
Cohesion: 0.15
Nodes (4): CatalogValidator, GlyphRef, ProfileValidator, LogSanitizer

### Community 28 - "LinePreviewControl"
Cohesion: 0.26
Nodes (3): LineHitTester, LineHitTestResult, ViewportCoordinateTransform

### Community 29 - "NotationCatalog"
Cohesion: 0.19
Nodes (9): NotationCatalog, CatalogId, CatalogVersion, Description, DisplayName, OpenIssues, SchemaVersion, Signs (+1 more)

### Community 30 - "InlineNode"
Cohesion: 0.04
Nodes (60): Criterii de acceptare, TranscriptionImportResult, ChapterBreakBlock, PagePolicy, StartsNewMusicSection, Title, ChapterPagePolicy, Inline (+52 more)

### Community 31 - "BookDocumentJsonCodec.ParseInlines"
Cohesion: 0.15
Nodes (11): BookDocumentJsonCodec, AssetId, Value, ComponentId, Value, StyleId, Value, ComponentVisualOverride (+3 more)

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
Cohesion: 0.21
Nodes (8): IProbeNode, Id, ProbeNeumeNode, ProbeParagraph, ProbeTextNode, ShortcutPreset, MacSafeWithChords, StandardFunctionKeys

### Community 37 - "EditorKey"
Cohesion: 0.03
Nodes (59): EditorKey, A, B, Backspace, C, D, D0, D1 (+51 more)

### Community 38 - "NeumeCluster"
Cohesion: 0.10
Nodes (29): Criterii de acceptare, Obiectiv observabil, FlowParagraph, HeadingLevel, Inlines, KeepWithNext, ParagraphStyleId, SignId (+21 more)

### Community 39 - "InputProbeController.HandleKeyDown"
Cohesion: 0.37
Nodes (3): HeadlessProbeRunner, InputProbeReport, ScenarioResult

### Community 40 - "PerformanceTimeline"
Cohesion: 0.13
Nodes (16): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.3 — Contracte C#/JSON, LayoutSnapshot, Diagnostics, FontProfileVersions (+8 more)

### Community 41 - "UiStrings"
Cohesion: 0.04
Nodes (104): UiStrings, ActiveClusterIsonPrefix, ActiveClusterNone, ActiveClusterSectionTitle, AppTitle, DeleteClusterButton, DocumentStatusNone, EmptyDocumentModeHintPrefix (+96 more)

### Community 42 - "FontProbe.csproj"
Cohesion: 0.25
Nodes (7): net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4), Avalonia.Themes.Fluent (12.1.4), HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 43 - "3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)"
Cohesion: 0.12
Nodes (16): 1. Legenda statusului pe 4 axe, 2. Corecturi de denumire față de proba experimentală `S00.2`, 3.1 Semne de interval de bază (`IntervalBase` — 10 semne), 3.2 Semne de interval compuse (`IntervalCompound` — 6 semne), 3.3 Semne temporale (`TimeSign` — 7 semne), 3.4 Semne calitative (`QualitySign` — 5 semne), 3.5 Ftorale (`Fthora` — 4 semne), 3.6 Mărturii (`Martyria` — 7 semne) (+8 more)

### Community 44 - "AssetReference"
Cohesion: 0.10
Nodes (20): AssetKind, Font, Image, SourceScan, AssetReference, ByteLength, DisplayName, Id (+12 more)

### Community 45 - "ByzWrite — S00.5 Input, Modes & IME Probe"
Cohesion: 0.40
Nodes (4): ByzWrite — S00.5 Input, Modes & IME Probe, Checklist verificare manuală (Windows / macOS), Rulare Headless (verificare automată), Rulare Interactivă (Desktop)

### Community 46 - "EditorSession"
Cohesion: 0.06
Nodes (30): Obiectiv observabil, Obiectiv observabil, Obiectiv observabil, Obiectiv observabil, Obiectiv observabil, Obiectiv observabil, EditorSession, ActiveCluster (+22 more)

### Community 47 - "NeumeKeyMap"
Cohesion: 0.15
Nodes (9): EditorKeyModifiers, Alt, Control, Meta, None, Shift, NeumeKeyMap, PaletteItems (+1 more)

### Community 49 - "ComposedCluster"
Cohesion: 0.10
Nodes (20): ComposedCluster, AdvanceWidthPt, BaseAdvancePt, BaseBoundsPt, ClusterId, CombinedBoundsPt, Diagnostics, IsonAnchorPt (+12 more)

### Community 50 - "CatalogModels.cs"
Cohesion: 0.20
Nodes (8): CatalogSignEntry, CatalogTier, ExtendedPlanned, MinimalVertical, CompatibilityRules, EzReference, MinimalPlaybackHint, ShortcutHint

### Community 51 - "EditorPhysicalKey"
Cohesion: 0.04
Nodes (47): EditorPhysicalKey, Backslash, Digit0, Digit1, Digit2, Digit3, Digit4, Digit5 (+39 more)

### Community 52 - "ClusterComposer.Compose"
Cohesion: 0.15
Nodes (3): ClusterComposer, ComposedClusterPart, ComposedLyrics

### Community 54 - "ClusterPartKind"
Cohesion: 0.50
Nodes (4): ClusterPartKind, Base, Component, Ison

### Community 55 - "UndoData"
Cohesion: 0.18
Nodes (12): UndoHistoryOptions, MaxCoalescedCharacters, MaxEntries, MaxEstimatedMemoryBytes, TypingCoalesceWindow, UndoData, Description, IsTypingCoalesceable (+4 more)

### Community 56 - "Diagnostic.Error"
Cohesion: 0.17
Nodes (6): NotationFontProfileLoader, CoordinatePoint, CoordinateUnit, Em, Pt, DocumentValidator

### Community 57 - "SignMapping"
Cohesion: 0.04
Nodes (55): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+47 more)

### Community 58 - "CatalogProbe.csproj"
Cohesion: 0.40
Nodes (4): net10.0, HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 59 - "HitTestKind"
Cohesion: 0.25
Nodes (8): HitTestKind, Ison, Lyrics, Martyria, NeumeCluster, NeumeComponent, None, TextRun

### Community 60 - "EditorInputController"
Cohesion: 0.11
Nodes (7): EditorInputController, Clipboard, IsonKeys, LastResult, NeumeKeys, Session, Shortcuts

### Community 61 - "ImmutableArray"
Cohesion: 0.06
Nodes (18): RasterizedPageResult, ContractVersions, BoundingBox, TranscriptionOptions, TranscriptionRegion, TranscriptionRequest, ContractVersion, Hints (+10 more)

### Community 63 - "Diagnostic"
Cohesion: 0.04
Nodes (31): IProjectStore, ClipboardCodec, CachedTextFontEntry, TextFontCacheKey, ShapingCacheKey, FontIdentity, IFontResolver, LoadDiagnostics (+23 more)

### Community 64 - "MainViewModel.MainViewModel"
Cohesion: 0.24
Nodes (3): StubCatalogProvider, IsonModeTests, StubCatalogProvider

### Community 65 - "ByzWrite.Spikes.FontProbe.Models"
Cohesion: 0.11
Nodes (10): ByzWrite.Spikes.FontProbe, ByzWrite.Spikes.FontProbe.Models, ByzWrite.Spikes.FontProbe.Rendering, ByzWrite.Spikes.CatalogProbe.Models, ByzWrite.Spikes.FontProbe.Export, ByzWrite.Spikes.CatalogProbe, ByzWrite.Spikes.FontProbe.Services, ByzWrite.Spikes.CatalogProbe.Services (+2 more)

### Community 66 - "IsonKeyMap"
Cohesion: 0.12
Nodes (10): ActiveIsonStatus, ActiveIsonStatus, Empty, IsonKeyMap, PaletteItems, IsonLocalMarkerState, None, Set (+2 more)

### Community 67 - "ByzWrite.Application.Services"
Cohesion: 0.08
Nodes (11): ByzWrite.Application.Services, ByzWrite.Infrastructure.Pdf, ByzWrite.Core.Results, ByzWrite.Application.Logging, ByzWrite.Infrastructure.Recognition, ByzWrite.Infrastructure.Logging, ByzWrite.UnitTests.Logging, ByzWrite.Infrastructure.Storage (+3 more)

### Community 68 - "MainViewModel"
Cohesion: 0.03
Nodes (61): MainViewModel, ActiveClusterComponents, ActiveClusterLabel, ActiveInputController, ActiveIsonEffectiveStateLabel, ActiveIsonLocalState, ActiveIsonLocalStateLabel, ActiveLineLayout (+53 more)

### Community 69 - "MusicSection"
Cohesion: 0.07
Nodes (26): TranscriptionMartyriaProposal, MartyriaRole, Cadence, ScaleReset, SectionOpening, Verification, IsonPolicy, AllowImplicitStart (+18 more)

### Community 70 - "Diagnostic"
Cohesion: 0.12
Nodes (12): Context verificat, Criterii de acceptare, Scop, Task: S04.2 — Neume Mode, IFontAssetDiscoveryService, Diagnostic, Code, Message (+4 more)

### Community 72 - "MusicSectionId"
Cohesion: 0.06
Nodes (29): ITranscriptionImporter, TranscriptionImportTransactionResult, TranscriptionImporter, InsertionBookmark, Affinity, BlockId, DocumentId, InitialRevision (+21 more)

### Community 73 - "EditorSurfaceControlTests.cs"
Cohesion: 0.09
Nodes (16): ByzWrite.Spikes.InputProbe, ByzWrite.Desktop.Input, ByzWrite.Spikes.FontProbe.UI, ByzWrite.Desktop.Controls, ByzWrite.Desktop.Views, ByzWrite.Desktop, ByzWrite.Desktop.ViewModels, ByzWrite.Spikes.InputProbe.UI (+8 more)

### Community 74 - "CompositionRoot.BuildServiceProvider"
Cohesion: 0.09
Nodes (9): MainWindow, CompositionStartupTests, DesktopSmokeTests, FreeTextModeDesktopTests, IsonModeDesktopTests, LyricsModeDesktopTests, MainWindowShellTests, NeumeModeDesktopTests (+1 more)

### Community 75 - "EditorShellController"
Cohesion: 0.12
Nodes (14): Obiectiv observabil, EditorMode, FreeText, Ison, Lyrics, Neume, EditorShellController, CurrentState (+6 more)

### Community 76 - "BackendRuntimeInfo"
Cohesion: 0.09
Nodes (18): ByzWrite.Infrastructure.Audio, Context verificat, Obiectiv observabil, Scop, Task: S01.3 — Composition root și servicii, BackendRuntimeRegistry, IAudioBackendService, IBackendRuntimeRegistry (+10 more)

### Community 77 - "BookDocument"
Cohesion: 0.10
Nodes (8): ActiveTextStyle, FreeTextEditPlanner, TextRunSlice, FreeTextStylePlan, StyledTextInsertPlan, CaretNavigator, ParagraphStopTable, CaretNavigatorTests

### Community 78 - "DefaultFontResolver"
Cohesion: 0.16
Nodes (9): DefaultFontResolver, LoadDiagnostics, FontResolverOptions, AdditionalFontSearchDirectories, DefaultFallbackNotationProfileId, FallbackTextFontFamilies, FontsDirectory, ProfilesDirectory (+1 more)

### Community 79 - "CatalogIssue"
Cohesion: 0.07
Nodes (24): CatalogIssue, AffectedSignIds, Description, IssueId, Owner, ResolutionCriteria, Severity, Status (+16 more)

### Community 80 - "BackendRuntimeInfo"
Cohesion: 0.16
Nodes (5): BackendRuntimeInfo, IFileSystemService, Result, LocalFileSystemService, StubFileSystemService

### Community 81 - "SpecimenRenderer.RenderMinimalSpecimen"
Cohesion: 0.26
Nodes (3): SpecimenGlyphRun, SpecimenRenderer, SpecimenRenderResult

### Community 82 - "EditorShortcutMap"
Cohesion: 0.16
Nodes (7): EditorKeyChord, EditorShortcutMap, Preset, ShortcutPreset, MacSafeWithChords, StandardFunctionKeys, MainViewModelTests

### Community 83 - "OperationId"
Cohesion: 0.20
Nodes (4): StructuredOperationLogger, StructuredOperationLoggerTests, InMemoryLogger, Entries

### Community 84 - "ClusterComposer.Compose"
Cohesion: 0.06
Nodes (35): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+27 more)

### Community 85 - "LinePreviewDrawOp"
Cohesion: 0.09
Nodes (10): ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe, Chosen Composition Strategy: `GeometricAnchors`, Commands, Observations for `S00.4` (Platform Dependencies), Platform Verification Status, DisplayListControl, DisplayList, DisplayListDrawOp (+2 more)

### Community 86 - "Task: S01.4 — CI Windows și macOS (build + teste headless)"
Cohesion: 0.33
Nodes (5): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.4 — CI Windows și macOS (build + teste headless)

### Community 87 - "ByzWrite.Application.Editing"
Cohesion: 0.11
Nodes (8): ByzWrite.UnitTests.Editing, ByzWrite.Desktop.Resources, ByzWrite.Application.Editing, ByzWrite.UnitTests.TestDoubles, LyricsNavigationOutcome, Moved, NoClusterInSection, ReachedEndOfSection

### Community 88 - "CatalogTypes.cs"
Cohesion: 0.10
Nodes (21): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, DisplaySupportStatus, MappedUnverified, Planned, Unsupported (+13 more)

### Community 89 - "ProbeTextInputMethodClient"
Cohesion: 0.14
Nodes (8): GraphemeHelper, Controller, ProbeTextInputMethodClient, CursorRectangle, Selection, SupportsPreedit, SupportsSurroundingText, TextViewVisual

### Community 90 - "LineFragment"
Cohesion: 0.06
Nodes (29): Criterii de acceptare, Scop, Task: S03.4 — Rând mixt și spațiere + Golden Tests, HitTestTarget, LyricsAnchorResolver, ComponentHitBox, LineFragment, AdvanceWidthPt (+21 more)

### Community 91 - "UndoRedoHistory"
Cohesion: 0.18
Nodes (8): UndoEntry, UndoRedoHistory, CanRedo, CanUndo, RedoCount, TotalEstimatedMemoryBytes, UndoCount, UndoTransition

### Community 92 - "IntegrationSmokeTests.cs"
Cohesion: 0.12
Nodes (10): ByzWrite.Infrastructure, ByzWrite.IntegrationTests, ByzWrite.Playback, ByzWrite.Layout, ByzWrite.Application, ApplicationAssemblyMarker, InfrastructureAssemblyMarker, LayoutAssemblyMarker (+2 more)

### Community 93 - "EditorSurfaceDrawOp"
Cohesion: 0.13
Nodes (6): EditorSurfaceDrawOp, Bounds, Line, PaddingPt, Painter, ZoomFactor

### Community 94 - "CatalogSignEntry"
Cohesion: 0.10
Nodes (20): CatalogSignEntry, AllowedAnchorRoles, Category, Compatibility, DefaultShortcut, EzReference, MinimalPlaybackHint, NameEl (+12 more)

### Community 95 - "ByzWrite.Desktop.csproj"
Cohesion: 0.06
Nodes (42): Avalonia, Avalonia.Desktop, Avalonia.Fonts.Inter, Avalonia.Headless.XUnit, Avalonia.Themes.Fluent, AvaloniaUI.DiagnosticsSupport, CommunityToolkit.Mvvm, HarfBuzzSharp (+34 more)

### Community 96 - "NotationCatalog"
Cohesion: 0.24
Nodes (5): INotationCatalogProvider, FileNotationCatalogProvider, NeumeModeTests, StubCatalogProvider, StubBackendRuntimeRegistry

### Community 97 - "xunit"
Cohesion: 0.14
Nodes (10): ByzWrite.UnitTests.Fonts, ByzWrite.Infrastructure.Rendering, ByzWrite.Infrastructure.Fonts, ByzWrite.Layout.Text, ByzWrite.IntegrationTests.Layout, ByzWrite.IntegrationTests.Fonts, ByzWrite.Core.Fonts, ByzWrite.UnitTests.Layout (+2 more)

### Community 98 - "EditorSurfaceControl"
Cohesion: 0.08
Nodes (17): EditorSurfaceControl, ActiveClusterIsonVisualState, CaretRectDip, IsEndOfSectionIndicatorVisible, IsLyricsFieldVisible, LastDispatchResult, LayoutResult, LyricsFieldRectDip (+9 more)

### Community 100 - "SignCategory"
Cohesion: 0.10
Nodes (17): CompatibilityRules, CanBeClusterBase, CanBeComponent, MaxPerCluster, MutuallyExclusiveWith, RequiredBaseCategories, SignCategory, Accidental (+9 more)

### Community 101 - "AnchorRole"
Cohesion: 0.11
Nodes (18): TranscriptionComponentProposal, AnchorRole, Above, Below, BottomRight, Center, Ison, Left (+10 more)

### Community 102 - "ChangeSet"
Cohesion: 0.08
Nodes (19): ChangeFlags, Assets, Layout, None, Semantic, Styles, ChangeSet, AffectedAssetIds (+11 more)

### Community 104 - "CompositionRoot.BuildServiceProvider"
Cohesion: 0.14
Nodes (4): App, Services, Program, TestAppBuilder

### Community 105 - "TranscriptionClusterProposal"
Cohesion: 0.08
Nodes (12): TranscriptionClusterProposal, BaseSignId, Bounds, Components, Confidence, IsonChange, Lyrics, OrderIndex (+4 more)

### Community 106 - "Fact"
Cohesion: 0.14
Nodes (9): EditorKeyEvent, EditorTextInputEvent, InMemoryClipboard, CurrentPayload, PageBreakBlock, EditorInputControllerTests, FreeTextModeTests, InternalClipboardTests (+1 more)

### Community 107 - "CompositionStrategy"
Cohesion: 0.50
Nodes (4): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos

### Community 108 - "Result"
Cohesion: 0.16
Nodes (5): Result, Error, IsFailure, IsSuccess, Value

### Community 109 - "TranscriptionProposal"
Cohesion: 0.14
Nodes (11): TranscriptionProposal, Confidence, ContractVersion, Diagnostics, HasLeadingContext, Lines, ModelId, NotationCatalogVersion (+3 more)

### Community 110 - "SignMapping"
Cohesion: 0.06
Nodes (34): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, ContextualVariantRule, AdvancePolicy, Description, Glyph (+26 more)

### Community 111 - "TextStyle"
Cohesion: 0.18
Nodes (10): TextStyle, ColorHex, FontFamily, FontSizePt, Id, IsBold, IsItalic, IsUnderline (+2 more)

### Community 112 - "ImmutableArrayEquality.Normalize"
Cohesion: 0.10
Nodes (13): IInternalClipboard, CurrentPayload, ClipboardFragment, Blocks, FormatVersion, PlainTextFallback, ReferencedAssets, ReferencedMusicStyles (+5 more)

### Community 113 - "ILoadedFontProvider"
Cohesion: 0.22
Nodes (6): Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.2 — Text shaping (HarfBuzz), ILoadedFontProvider, ShapingCacheStatistics

### Community 114 - "DocumentSnapshot"
Cohesion: 0.20
Nodes (6): DocumentSnapshot, Document, Revision, DocumentEditResult, IScoreInterpreter, ScoreInterpretationOptions

### Community 115 - "EditorTextInputMethodClient"
Cohesion: 0.19
Nodes (6): InputController, EditorTextInputMethodClient, CursorRectangle, SupportsPreedit, SupportsSurroundingText, TextViewVisual

### Community 116 - "DisplayGlyphRun"
Cohesion: 0.18
Nodes (10): Context verificat, DisplayGlyph, DisplayGlyphRun, BlockId, BoundsPt, ColorHex, Font, Glyphs (+2 more)

### Community 117 - "PerformanceTimeline.cs"
Cohesion: 0.20
Nodes (7): PerformanceEvent, PerformanceVoice, Ison, Melody, RationalBeat, Denominator, Numerator

### Community 118 - "NotationCatalog"
Cohesion: 0.12
Nodes (10): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0), CatalogLoader, NotationCatalog (+2 more)

### Community 119 - "MinimalPlaybackHint"
Cohesion: 0.20
Nodes (7): MinimalPlaybackHint, BeatsDelta, DurationDivisor, IsonPitch, Notes, StepDelta, StepSequence

### Community 120 - "NeumePaletteGroup"
Cohesion: 0.25
Nodes (8): NeumePaletteGroup, Fthora, IntervalBase, IntervalCompound, Martyria, MeasureAndBreath, QualitySign, TimeSign

### Community 121 - "DocumentStyles"
Cohesion: 0.09
Nodes (20): DocumentStyles, BuiltinLyricsTextStyleId, BuiltinMusicStyleId, BuiltinParagraphStyleId, BuiltinTextStyleId, DefaultMusicStyleId, DefaultParagraphStyleId, DefaultTextStyleId (+12 more)

### Community 122 - "Task: S02.6 — Clipboard intern"
Cohesion: 0.50
Nodes (3): Context verificat, Scop, Task: S02.6 — Clipboard intern

### Community 123 - "EzReference"
Cohesion: 0.22
Nodes (6): EzReference, Character, CharCode, ContextualChars, SubFontId, VerifiedInProbe

### Community 124 - "PageLayout"
Cohesion: 0.22
Nodes (6): SizePt, Empty, PageLayout, Lines, PageIndex, SizePt

### Community 125 - "FreeTextStyleModel"
Cohesion: 0.14
Nodes (10): FreeTextColorPreset, FreeTextStyleModel, BodyStyleId, DefaultColorPresets, DefaultStylePresets, EmphasisStyleId, HeadingStyleId, RubricStyleId (+2 more)

### Community 126 - "PageSettings"
Cohesion: 0.15
Nodes (12): PageSettings, BottomMarginPt, DefaultA4, FooterTemplate, HeaderTemplate, HeightPt, InnerMarginPt, MirrorMargins (+4 more)

### Community 127 - "SingleLineLayoutEngine.LayoutParagraph"
Cohesion: 0.14
Nodes (7): Obiectiv observabil, HarfBuzzNotationGlyphMetricsProvider, INotationGlyphMetricsProvider, SingleLineLayoutEngine, ClusterGoldenTests, GeometricGoldenHelper, HeadlessPngRenderTests

### Community 128 - "CaretPosition"
Cohesion: 0.04
Nodes (37): Obiectiv observabil, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.4 — Tranzacții de editare (`DocumentReducer` + `EC01–EC09`), Context verificat, Scop (+29 more)

### Community 129 - "RectPt"
Cohesion: 0.18
Nodes (8): PointPt, Zero, RectPt, Bottom, Left, Right, Top, MeasuredNotationGlyph

### Community 130 - "ResolvedFontRef"
Cohesion: 0.47
Nodes (4): Context verificat, Context verificat, ITextShaper, ResolvedFontRef

### Community 131 - "ProbeDisplayList"
Cohesion: 0.11
Nodes (13): LicensingMetadata, NotationFontProfile, ProfileMetrics, GuideLine, MeasuredInlineItem, PositionedGlyphRun, ProbeSummary, ClusterComposer (+5 more)

### Community 132 - "SubFontDescriptor"
Cohesion: 0.10
Nodes (19): SubFontDescriptor, AscenderUnits, BaselineShiftEm, CmapMode, DescenderUnits, FamilyName, FileName, Role (+11 more)

### Community 133 - "ResolvedSubFont"
Cohesion: 0.12
Nodes (12): LoadedProfileEntry, HashVerificationStatus, FileMissing, Mismatch, NotDeclared, Verified, ResolvedSubFont, ActualIdentity (+4 more)

### Community 134 - "BookDocument"
Cohesion: 0.18
Nodes (9): BookDocument, Assets, Blocks, DocumentId, Metadata, MusicSections, PageSettings, SchemaVersion (+1 more)

### Community 135 - "SubFontRole"
Cohesion: 0.15
Nodes (12): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, SubFontRole, Fthora, Ison (+4 more)

### Community 136 - "SignCategory"
Cohesion: 0.18
Nodes (11): SignCategory, Accidental, Fthora, IntervalBase, IntervalCompound, IsonIndicator, Martyria, MeasureAndBreath (+3 more)

### Community 137 - "CatalogIssue"
Cohesion: 0.20
Nodes (9): CatalogIssue, IssueOwner, Author, Engineering, Joint, IssueStatus, Deferred, Open (+1 more)

### Community 138 - "NotationFontProfile"
Cohesion: 0.12
Nodes (11): NotationFontProfile, CompositionStrategy, DisplayName, Licensing, Metrics, ProfileId, ProfileVersion, SchemaVersion (+3 more)

### Community 139 - "Task: S02.1 — Tipurile de document (strict imutabile)"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S02.1 — Tipurile de document (strict imutabile)

### Community 141 - "HarfBuzzTextShaper"
Cohesion: 0.13
Nodes (5): HarfBuzzTextShaper, CacheEntry, TextShaperOptions, MaxCacheEntries, HarfBuzzTextShaperTests

### Community 143 - "BlockId"
Cohesion: 0.06
Nodes (34): Criterii de acceptare, DocumentBlock, Id, BlockId, Value, InlineId, Value, ComponentUpdateKind (+26 more)

### Community 145 - "DocumentReducer.Apply"
Cohesion: 0.12
Nodes (16): Context verificat, Criterii de acceptare, Scop, Task: S04.4 — Ison Mode, TextRun, Text, TextStyleId, DeleteBackwardOperation (+8 more)

### Community 146 - "PlaybackSupportStatus"
Cohesion: 0.18
Nodes (10): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, EditingSupportStatus, PendingSpec, Planned, Supported (+2 more)

### Community 148 - "INotationMetrics.Measure"
Cohesion: 0.29
Nodes (5): Context verificat, Criterii de acceptare, Scop, Task: S03.3 — Compoziție de cluster + Golden Tests geometrice, INotationMetrics

### Community 149 - "ParagraphStyle"
Cohesion: 0.11
Nodes (16): ParagraphAlignment, Center, Justify, Left, Right, ParagraphStyle, Alignment, DefaultMusicStyleId (+8 more)

### Community 150 - "MeasuredClusterResult"
Cohesion: 0.20
Nodes (9): MeasuredClusterResult, AdvanceWidthPt, CombinedBoundsPt, Glyphs, IsonAnchorPt, LeftOverhangPt, LyricsAnchorPt, NeumeBoundsPt (+1 more)

### Community 151 - "ResolvedNotationProfile"
Cohesion: 0.10
Nodes (20): Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.1 — Resolver de fonturi, CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos (+12 more)

### Community 152 - "Status implementare — ByzWrite"
Cohesion: 0.10
Nodes (15): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.5 — Preview, hit-test și randare headless PNG, Status implementare — ByzWrite, DiagnosticCodes, SkiaLinePreviewPainter (+7 more)

### Community 153 - "IsonChange"
Cohesion: 0.18
Nodes (7): IsonChange, Kind, Pitch, SignId, IsonChangeKind, Set, Stop

### Community 154 - "ArchitectureTests.cs"
Cohesion: 0.09
Nodes (4): ByzWrite.Infrastructure.Catalog, ByzWrite.Infrastructure.DependencyInjection, ByzWrite.UnitTests.Architecture, InfrastructureServiceCollectionExtensions

### Community 155 - "ReducerContext"
Cohesion: 0.12
Nodes (9): ClipboardPlanner, ReducerContext, AddedSectionIds, Document, Flags, ForceFullReflow, SectionsPotentiallyEmptied, SelectionAfter (+1 more)

### Community 156 - "ClusterComposerTests.CreateTestProfile"
Cohesion: 0.07
Nodes (26): GlyphRef, CharCode, CharHex, GlyphId, Sequence, SubFontId, LicensingMetadata, AllowDocumentEmbedding (+18 more)

### Community 157 - "EditorInputDispatchOutcome"
Cohesion: 0.25
Nodes (7): EditorInputDispatchOutcome, DeferredAltGr, DeferredToIme, Handled, RejectedWithDiagnostic, Unhandled, EditorInputDispatchResult

### Community 158 - "Task: S00.5 — Input și taste"
Cohesion: 0.29
Nodes (6): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.5 — Input și taste

### Community 159 - "Obiectiv observabil"
Cohesion: 0.29
Nodes (5): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.5 — Istoric Undo/Redo

### Community 161 - "IssueSeverity"
Cohesion: 0.29
Nodes (7): IssueSeverity, BlockerForM0, Info, RequiredBeforeM5, RequiredBeforeS03, RequiredBeforeS09, RequiredBeforeS11

### Community 162 - "Task: S01.2 — Fereastra aplicației"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S01.2 — Fereastra aplicației

### Community 163 - "VisualOverrides"
Cohesion: 0.12
Nodes (12): Context verificat, Criterii de acceptare, Scop, Task: S04.6 — Selecție, clipboard și ajustări, VisualOverrides, BaseOffsetEm, ComponentOverrides, ExtraSpaceAfterEm (+4 more)

### Community 164 - "Task: S02.2 — Catalog și validatori"
Cohesion: 0.33
Nodes (5): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.2 — Catalog și validatori

### Community 165 - "SemanticRole"
Cohesion: 0.29
Nodes (7): SemanticRole, AttachedComponent, BaseNeume, IsonIndicator, MartyriaBase, MartyriaComponent, StandaloneMark

### Community 167 - "LineLayout"
Cohesion: 0.33
Nodes (5): LineLayout, BaselineYPt, BoundsPt, GlyphRuns, LineIndex

### Community 169 - "LoadedFontHandle"
Cohesion: 0.11
Nodes (14): CmapMode, LegacyAscii, SymbolPua, Unicode, LoadedFontHandle, CacheKey, CmapMode, HbFace (+6 more)

### Community 170 - "ImmutableArrayEquality.Normalize"
Cohesion: 0.09
Nodes (8): ShortcutHint, Mode, Modifiers, PhysicalKey, Provisional, ImmutableArrayEquality, ImportAssetsOperation, Assets

### Community 172 - "VisualAdjustmentTarget"
Cohesion: 0.11
Nodes (11): Obiectiv observabil, PreviewDocument, VisualAdjustmentHelper, VisualAdjustmentTarget, VisualAdjustmentTargetKind, ClusterBase, Component, Ison (+3 more)

### Community 173 - "ShapedTextResult"
Cohesion: 0.33
Nodes (5): ShapedTextResult, BoundingBoxPt, Glyphs, GraphemeToFirstGlyphIndex, TotalAdvancePt

### Community 174 - "DisplaySupportStatus"
Cohesion: 0.40
Nodes (5): DisplaySupportStatus, MappedUnverified, Planned, Unsupported, Validated

### Community 175 - "PlaybackSupportStatus"
Cohesion: 0.40
Nodes (5): PlaybackSupportStatus, MinimalProfile, NotApplicable, PendingSpec, PlannedS09

### Community 176 - "ContextualCondition"
Cohesion: 0.15
Nodes (10): ContextualCondition, AnchorRole, BaseSignIds, BaseWidthClass, PresentComponentSignIds, PreviousSignIds, WidthClass, Medium (+2 more)

### Community 178 - "IsonNavigationOutcome"
Cohesion: 0.40
Nodes (5): IsonNavigationOutcome, Moved, NoClusterInSection, ReachedEndOfSection, ReachedStartOfSection

### Community 180 - "Task: S04.3 — Lyrics Mode"
Cohesion: 0.50
Nodes (3): Context verificat, Scop, Task: S04.3 — Lyrics Mode

### Community 196 - "SelectionClipboardAdjustmentsTests.Visual_drag_on_ison_100_updates_escape_and_commit_never_changes_ison_pitch_and_does_not_shift_neighbors"
Cohesion: 0.16
Nodes (9): StubFontResolver, LoadDiagnostics, StubGlyphMetrics, StubTextShaper, SelectionClipboardAdjustmentsTests, FakeFontResolver, LoadDiagnostics, FakeGlyphMetrics (+1 more)

## Knowledge Gaps
- **1168 isolated node(s):** `Session`, `Shortcuts`, `NeumeKeys`, `IsonKeys`, `Clipboard` (+1163 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1709 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **27 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Status implementare — ByzWrite` connect `Status implementare — ByzWrite` to `CaretPosition`, `LinePreviewControl`, `ArchitectureTests`, `HarfBuzzTextShaper`, `BlockId`, `DocumentReducer.Apply`, `Diagnostic`, `SKTypeface`, `ProbeDisplayList`, `LyricsEditState`, `Regex`, `ReducerContext`, `LinePreviewControl`, `InlineNode`, `AvaloniaInputMapper`, `ShapedTextMetrics.GetCaretXPt`, `SkiaDisplayListRenderer.DrawLine`, `UiStrings`, `LoadedFontHandle`, `PerformanceTimeline`, `EditorSession`, `NeumeKeyMap`, `ClusterComposer.Compose`, `UndoData`, `Diagnostic.Error`, `EditorInputController`, `Diagnostic`, `IsonKeyMap`, `MusicSectionId`, `EditorShellController`, `BookDocument`, `DefaultFontResolver`, `EditorShortcutMap`, `CatalogTypes.cs`, `LineFragment`, `UndoRedoHistory`, `NotationCatalog`, `EditorSurfaceControl`, `ChangeSet`, `LyricsOverlayRenderer`, `Fact`, `ImmutableArrayEquality.Normalize`, `ILoadedFontProvider`, `EditorTextInputMethodClient`, `DocumentStyles`, `FreeTextStyleModel`, `SingleLineLayoutEngine.LayoutParagraph`?**
  _High betweenness centrality (0.167) - this node is a cross-community bridge._
- **Are the 49 inferred relationships involving `EditorSession` (e.g. with `Obiectiv observabil` and `Obiectiv observabil`) actually correct?**
  _`EditorSession` has 49 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Session`, `Shortcuts`, `NeumeKeys` to the rest of the system?**
  _1168 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Stage 11 — Recunoaștere AI: evaluare și alegerea abordării` be split into smaller, more focused modules?**
  _Cohesion score 0.09090909090909091 - nodes in this community are weakly interconnected._
- **Why does `MainViewModel` connect `MainViewModel` to `MainViewModel.RefreshSessionState`, `DocumentReducer.Apply`, `LoadedFont`, `Status implementare — ByzWrite`, `VisualAdjustmentTarget`, `EditorSession`, `RelayCommand`, `InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure`, `EditorInputController`, `ImmutableArray`, `MainViewModel.MainViewModel`, `IsonKeyMap`, `CompositionRoot.BuildServiceProvider`, `EditorShellController`, `BackendRuntimeInfo`, `EditorShortcutMap`, `ByzWrite.Application.Editing`, `LineFragment`, `EditorSurfaceDrawOp`, `NotationCatalog`, `FreeTextStyleModel`, `SingleLineLayoutEngine.LayoutParagraph`?**
  _High betweenness centrality (0.075) - this node is a cross-community bridge._
- **Are the 12 inferred relationships involving `MainViewModel` (e.g. with `Obiectiv observabil` and `Obiectiv observabil`) actually correct?**
  _`MainViewModel` has 12 INFERRED edges - model-reasoned connections that need verification._
- **Should `Stage 05 — Salvare, recuperare și proiecte portabile` be split into smaller, more focused modules?**
  _Cohesion score 0.1 - nodes in this community are weakly interconnected._