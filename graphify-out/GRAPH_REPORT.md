# Graph Report - ByzWrite  (2026-12-03)

## Corpus Check
- 286 files · ~165,005 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 22 file(s) not represented in the graph (top: .axaml 6, .TTF 4, .props 4)

## Summary
- 3810 nodes · 10127 edges · 195 communities (155 shown, 40 thin omitted)
- Extraction: 85% EXTRACTED · 15% INFERRED · 0% AMBIGUOUS · INFERRED: 1553 edges (avg confidence: 0.86)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `5c2a30c5`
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
- xunit
- LoadedFont
- EditorMode
- DualToneAudioProbe.cs
- ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio
- ProbeDisplayList
- Diagnostic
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
- Fact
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
- ClusterComposer
- ClusterPartKind
- UndoRedoHistory
- Diagnostic.Error
- SignMapping
- CatalogProbe.csproj
- HitTestKind
- CancellationToken
- ImmutableArray
- CaretPosition
- Result
- MainViewModel.ApplyShellState
- ByzWrite.Spikes.FontProbe.Models
- ResultTests
- ByzWrite.Application.Services
- MainViewModel
- MusicSection
- SubFontRole
- ByzWrite — `CatalogProbe` (`S00.6`)
- DocumentRevision
- EditorSurfaceControlTests.cs
- CompositionRoot.BuildServiceProvider
- EditorShellController
- BackendRuntimeInfo
- CaretNavigator.Normalize
- DefaultFontResolver
- CatalogIssue
- IFileSystemService
- SpecimenRenderer.RenderMinimalSpecimen
- EditorShortcutMap
- OperationId
- ClusterComposer.Compose
- LinePreviewDrawOp
- Task: S01.4 — CI Windows și macOS (build + teste headless)
- ByzWrite.Application.Editing
- CatalogTypes.cs
- EditorTextInputMethodClient
- LineFragment
- ResolvedTextFont
- SingleLineLayoutEngine.LayoutParagraph
- CatalogSignEntry
- ByzWrite.Desktop.csproj
- NotationCatalog
- byzwrite_core_documents
- EditorSurfaceControl
- InputProbeController.SetPreeditText
- SignCategory
- AnchorRole
- ChangeSet
- GlyphRef
- CompositionRoot.BuildServiceProvider
- TranscriptionClusterProposal
- EditorInputController
- CompositionStrategy
- Result
- TranscriptionProposal
- SignMapping
- TextStyle
- ImmutableArrayEquality.Normalize
- ILoadedFontProvider
- IScoreInterpreter.cs
- MartyriaNode
- DisplayGlyphRun
- PerformanceTimeline.cs
- NotationCatalog
- MinimalPlaybackHint
- NeumePaletteGroup
- DocumentStyles
- Status implementare — ByzWrite
- EzReference
- PageLayout
- ClusterComposerTests.CreateTestProfile
- NotationFontProfileTypes.cs
- ClusterGoldenTests.Cluster_composition_matches_geometric_golden_and_anti_collision_invariants
- CaretPosition
- ComponentId
- ResolvedFontRef
- ProbeDisplayList
- SubFontDescriptor
- ResolvedSubFont
- ImmutableArray
- SubFontRole
- TranscriptionImporter.PrepareImport
- Program.BuildAvaloniaApp
- NotationFontProfile
- Task: S02.1 — Tipurile de document (strict imutabile)
- ArchitectureTests
- HarfBuzzTextShaper
- App
- BlockId
- ArchitectureTests
- EditorSurfaceControlTests.EditorSurfaceControl_handles_TextInput_KeyDown_IME_preedit_and_grapheme_navigation
- PlaybackSupportStatus
- LayoutSnapshot
- INotationMetrics.Measure
- ParagraphStyle
- MeasuredClusterResult
- NotationFontPickerEntry
- SingleLineLayoutResult
- IsonChange
- ArchitectureTests.cs
- MusicSectionId
- SingleLineLayoutEngineTests.CreateEngine
- EditorInputDispatchOutcome
- MusicContextChangeKind
- AvaloniaInputMapper
- ShortcutHint
- Task: S01.2 — Fereastra aplicației
- VisualOverrides
- Task: S02.2 — Catalog și validatori
- ComponentUpdateKind
- IPdfRasterizer.cs
- CmapMode
- SkiaDisplayListRenderer.DrawLine
- LoadedFontHandle
- ActiveClusterComponentItem
- ContextualCondition
- Task: S01.3 — Composition root și servicii
- DecorationBlock
- PngImageComparer.cs
- LyricsNavigationOutcome

## God Nodes (most connected - your core abstractions)
1. `EditorSession` - 93 edges
2. `MainViewModel` - 78 edges
3. `ByzWrite.Core.Documents` - 77 edges
4. `InputProbeController` - 70 edges
5. `UiStrings` - 66 edges
6. `Status implementare — ByzWrite` - 65 edges
7. `EditorKey` - 64 edges
8. `DefaultFontResolver` - 57 edges
9. `BlockId` - 56 edges
10. `BookDocument` - 56 edges

## Surprising Connections (you probably didn't know these)
- `Criterii de acceptare` --references--> `UiStrings`  [INFERRED]
  docs/tasks/S01.2.md → src/ByzWrite.Desktop/Resources/UiStrings.cs
- `Status implementare — ByzWrite` --references--> `DiagnosticCodes`  [INFERRED]
  PLAN/status.md → src/ByzWrite.Core/Validation/DiagnosticCodes.cs
- `Criterii de acceptare` --references--> `MixedDocumentFixture`  [INFERRED]
  docs/tasks/S02.2.md → tests/ByzWrite.UnitTests/Fixtures/MixedDocumentFixture.cs
- `Criterii de acceptare` --references--> `ShortcutMap`  [INFERRED]
  docs/tasks/S04.1.md → spikes/input-probe/Models/InputModels.cs
- `7. Evaluarea Porții Stage 00 (`M0`)` --references--> `ProbeDisplayList`  [INFERRED]
  docs/notation-catalog.md → spikes/font-probe/Models/ProbeDisplayList.cs

## Import Cycles
- None detected.

## Communities (195 total, 40 thin omitted)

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
Nodes (16): ProbeEventLogEntry, InputProbeController, ActiveNodeIndex, ActiveParagraphIndex, DocumentRevision, EventLog, IsComposing, Mode (+8 more)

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
Cohesion: 0.11
Nodes (7): LinePreviewControl, LastHitResult, LayoutResult, PaddingPt, Painter, ZoomFactor, ViewLocator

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
Cohesion: 0.13
Nodes (8): OperationId, Diagnostic, Code, Message, Severity, SourceId, NullOperationLogger, Instance

### Community 19 - "xunit"
Cohesion: 0.10
Nodes (17): ByzWrite.UnitTests.Editing, ByzWrite.Core.Catalog, ByzWrite.Core.Validation, ByzWrite.Application.Contracts, ByzWrite.UnitTests.Contracts, ByzWrite.UnitTests.Fixtures, ByzWrite.UnitTests.Documents, ByzWrite.Core.Contracts (+9 more)

### Community 20 - "LoadedFont"
Cohesion: 0.14
Nodes (12): FontRegistry, TextFont, LoadedFont, CmapMode, FamilyName, FilePath, FontId, HbFace (+4 more)

### Community 21 - "EditorMode"
Cohesion: 0.12
Nodes (14): 1. Moduri de editare și comutare (`R02`, `R03`, `S00.5`), Reguli de paritate Toolbar ↔ Tastatură și `EC13`, Schema de scurtături remapabile (`ShortcutMap`), EditorMode, FreeText, Ison, Lyrics, Neume (+6 more)

### Community 22 - "DualToneAudioProbe.cs"
Cohesion: 0.12
Nodes (6): ByzWrite.Spikes.PlatformProbe, DualToneAudioProbe, DualToneAudioReport, PdfRasterProbe, PdfRasterReport, Program

### Community 23 - "ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio"
Cohesion: 0.20
Nodes (9): 1. Context, 2. Decision Summary, 3. Mandatory Invariant: Unified Shaping (Editor = PDF), 4. Exact APIs Consumed, 5. Native Assets & Supported Platforms Matrix, 6. Licensing Audit, 7. Rejected Alternatives, 8. Verification Evidence (+1 more)

### Community 24 - "ProbeDisplayList"
Cohesion: 0.08
Nodes (19): Comenzi de verificare, Constrângeri tehnice critice (din `ez-glyph-dump.json`), Context verificat, Criterii de acceptare, Obiectiv observabil, Pași, Raport final, Scop (+11 more)

### Community 25 - "Diagnostic"
Cohesion: 0.18
Nodes (5): Obiectiv observabil, Obiectiv observabil, DeleteSelectionOperation, UpdateComponentOperation, ComposedClusterPart

### Community 26 - "Regex"
Cohesion: 0.09
Nodes (13): ByzWrite.Infrastructure, ByzWrite.IntegrationTests, ByzWrite.Playback, ByzWrite.Layout, ByzWrite.Application, CatalogValidator, ProfileValidator, ApplicationAssemblyMarker (+5 more)

### Community 27 - "EditorInputSurface"
Cohesion: 0.14
Nodes (7): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.5 — Input și taste, EditorInputSurface

### Community 28 - "LinePreviewControl"
Cohesion: 0.22
Nodes (5): Obiectiv observabil, LineHitTester, LineHitTestResult, ViewportCoordinateTransform, LinePreviewControlTests

### Community 29 - "NotationCatalog"
Cohesion: 0.13
Nodes (14): Obiectiv observabil, NotationCatalog, CatalogId, CatalogVersion, Description, DisplayName, OpenIssues, SchemaVersion (+6 more)

### Community 30 - "InlineNode"
Cohesion: 0.05
Nodes (45): ChapterBreakBlock, PagePolicy, StartsNewMusicSection, Title, ChapterPagePolicy, Inline, NextOddPage, NextPage (+37 more)

### Community 31 - "BookDocumentJsonCodec.ParseInlines"
Cohesion: 0.24
Nodes (4): BookDocumentJsonCodec, FontProfileId, DefaultEzPsaltica, Value

### Community 33 - "LoadedFont"
Cohesion: 0.08
Nodes (19): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos, NotationFontProfile, ValidationSummary, FontLoader, TextFont (+11 more)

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

### Community 38 - "Fact"
Cohesion: 0.08
Nodes (44): Criterii de acceptare, Obiectiv observabil, FlowParagraph, HeadingLevel, Inlines, KeepWithNext, ParagraphStyleId, SignId (+36 more)

### Community 39 - "InputProbeController.HandleKeyDown"
Cohesion: 0.35
Nodes (3): HeadlessProbeRunner, InputProbeReport, ScenarioResult

### Community 40 - "PerformanceTimeline"
Cohesion: 0.20
Nodes (10): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.3 — Contracte C#/JSON, PerformanceTimeline, Diagnostics, Events (+2 more)

### Community 41 - "UiStrings"
Cohesion: 0.06
Nodes (60): UiStrings, ActiveClusterNone, ActiveClusterSectionTitle, AppTitle, DeleteClusterButton, DocumentStatusNone, EmptyDocumentModeHintPrefix, EmptyDocumentShortcutHint (+52 more)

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
Cohesion: 0.10
Nodes (16): EditorSession, ActiveCluster, ActiveMode, CanRedo, CanUndo, Caret, Catalog, CurrentSnapshot (+8 more)

### Community 47 - "NeumeKeyMap"
Cohesion: 0.14
Nodes (9): EditorKeyModifiers, Alt, Control, Meta, None, Shift, NeumeKeyMap, PaletteItems (+1 more)

### Community 49 - "ComposedCluster"
Cohesion: 0.10
Nodes (20): ComposedCluster, AdvanceWidthPt, BaseAdvancePt, BaseBoundsPt, ClusterId, CombinedBoundsPt, Diagnostics, IsonAnchorPt (+12 more)

### Community 50 - "CatalogModels.cs"
Cohesion: 0.05
Nodes (42): CatalogIssue, CatalogSignEntry, CatalogTier, ExtendedPlanned, MinimalVertical, CompatibilityRules, EzReference, IssueOwner (+34 more)

### Community 51 - "EditorPhysicalKey"
Cohesion: 0.04
Nodes (47): EditorPhysicalKey, Backslash, Digit0, Digit1, Digit2, Digit3, Digit4, Digit5 (+39 more)

### Community 52 - "ClusterComposer"
Cohesion: 0.25
Nodes (5): WidthClass, Medium, Narrow, Wide, ClusterComposer

### Community 54 - "ClusterPartKind"
Cohesion: 0.50
Nodes (4): ClusterPartKind, Base, Component, Ison

### Community 55 - "UndoRedoHistory"
Cohesion: 0.08
Nodes (29): UndoEntry, UndoHistoryOptions, MaxCoalescedCharacters, MaxEntries, MaxEstimatedMemoryBytes, TypingCoalesceWindow, UndoRedoHistory, CanRedo (+21 more)

### Community 56 - "Diagnostic.Error"
Cohesion: 0.23
Nodes (5): NotationFontProfileLoader, CoordinatePoint, CoordinateUnit, Em, Pt

### Community 57 - "SignMapping"
Cohesion: 0.06
Nodes (38): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+30 more)

### Community 58 - "CatalogProbe.csproj"
Cohesion: 0.40
Nodes (4): net10.0, HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 59 - "HitTestKind"
Cohesion: 0.25
Nodes (8): HitTestKind, Ison, Lyrics, Martyria, NeumeCluster, NeumeComponent, None, TextRun

### Community 60 - "CancellationToken"
Cohesion: 0.24
Nodes (4): IProjectStore, IAudioOutput, CurrentSamplePosition, IsPlaying

### Community 61 - "ImmutableArray"
Cohesion: 0.09
Nodes (15): BoundingBox, TranscriptionMartyriaProposal, TranscriptionOptions, TranscriptionRegion, TranscriptionRequest, ContractVersion, Hints, ImageBase64 (+7 more)

### Community 62 - "CaretPosition"
Cohesion: 0.16
Nodes (3): GraphemeHelper, DocumentReducer, DeleteBlockOperation

### Community 63 - "Result"
Cohesion: 0.10
Nodes (7): Obiectiv observabil, CachedTextFontEntry, TextFontCacheKey, ComposedLyrics, INotationGlyphMetricsProvider, NotationGlyphMetrics, FakeGlyphMetrics

### Community 65 - "ByzWrite.Spikes.FontProbe.Models"
Cohesion: 0.11
Nodes (8): ByzWrite.Spikes.FontProbe, ByzWrite.Spikes.FontProbe.Models, ByzWrite.Spikes.FontProbe.Rendering, ByzWrite.Spikes.CatalogProbe.Models, ByzWrite.Spikes.CatalogProbe, ByzWrite.Spikes.FontProbe.Services, ByzWrite.Spikes.CatalogProbe.Services, Program

### Community 67 - "ByzWrite.Application.Services"
Cohesion: 0.10
Nodes (12): ByzWrite.Core.Results, ByzWrite.Application.Logging, ByzWrite.Infrastructure.Recognition, ByzWrite.Infrastructure.Logging, ByzWrite.UnitTests.Logging, IRecognitionBackendService, DefaultRecognitionBackendService, StubAudioBackendService (+4 more)

### Community 68 - "MainViewModel"
Cohesion: 0.06
Nodes (31): MainViewModel, ActiveClusterComponents, ActiveClusterLabel, ActiveInputController, ActiveLineLayout, ActiveMode, ActiveModeDescription, ActiveModeLabel (+23 more)

### Community 69 - "MusicSection"
Cohesion: 0.07
Nodes (29): IsonPolicy, AllowImplicitStart, Default, InitialIsonPitch, IsEnabled, MusicSection, DefaultFontProfileId, DefaultMusicStyleId (+21 more)

### Community 70 - "SubFontRole"
Cohesion: 0.15
Nodes (12): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, SubFontRole, Fthora, Ison (+4 more)

### Community 72 - "DocumentRevision"
Cohesion: 0.05
Nodes (29): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.4 — Tranzacții de editare (`DocumentReducer` + `EC01–EC09`), Context verificat, Criterii de acceptare, Scop (+21 more)

### Community 73 - "EditorSurfaceControlTests.cs"
Cohesion: 0.08
Nodes (15): ByzWrite.Spikes.InputProbe, ByzWrite.Desktop.Input, ByzWrite.Spikes.FontProbe.UI, ByzWrite.Desktop.Controls, ByzWrite.Desktop.Views, ByzWrite.Desktop, ByzWrite.Desktop.ViewModels, ByzWrite.Spikes.InputProbe.UI (+7 more)

### Community 74 - "CompositionRoot.BuildServiceProvider"
Cohesion: 0.13
Nodes (5): MainWindow, CompositionStartupTests, DesktopSmokeTests, MainWindowShellTests, NeumeModeDesktopTests

### Community 75 - "EditorShellController"
Cohesion: 0.11
Nodes (15): Obiectiv observabil, EditorMode, FreeText, Ison, Lyrics, Neume, EditorShellController, CurrentState (+7 more)

### Community 76 - "BackendRuntimeInfo"
Cohesion: 0.09
Nodes (12): ByzWrite.Infrastructure.Audio, Obiectiv observabil, BackendRuntimeInfo, BackendRuntimeRegistry, IAudioBackendService, IBackendRuntimeRegistry, IPdfRuntimeService, SoundFlowAudioBackendService (+4 more)

### Community 78 - "DefaultFontResolver"
Cohesion: 0.16
Nodes (9): DefaultFontResolver, LoadDiagnostics, FontResolverOptions, AdditionalFontSearchDirectories, DefaultFallbackNotationProfileId, FallbackTextFontFamilies, FontsDirectory, ProfilesDirectory (+1 more)

### Community 79 - "CatalogIssue"
Cohesion: 0.08
Nodes (25): CatalogIssue, AffectedSignIds, Description, IssueId, Owner, ResolutionCriteria, Severity, Status (+17 more)

### Community 80 - "IFileSystemService"
Cohesion: 0.24
Nodes (4): ByzWrite.Infrastructure.Storage, IFileSystemService, LocalFileSystemService, StubFileSystemService

### Community 81 - "SpecimenRenderer.RenderMinimalSpecimen"
Cohesion: 0.22
Nodes (4): SpecimenGlyphRun, SpecimenRenderer, SpecimenRenderResult, GuideLine

### Community 82 - "EditorShortcutMap"
Cohesion: 0.20
Nodes (6): EditorKeyChord, EditorShortcutMap, Preset, ShortcutPreset, MacSafeWithChords, StandardFunctionKeys

### Community 83 - "OperationId"
Cohesion: 0.20
Nodes (4): StructuredOperationLogger, StructuredOperationLoggerTests, InMemoryLogger, Entries

### Community 84 - "ClusterComposer.Compose"
Cohesion: 0.06
Nodes (36): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+28 more)

### Community 85 - "LinePreviewDrawOp"
Cohesion: 0.08
Nodes (15): ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe, Chosen Composition Strategy: `GeometricAnchors`, Commands, Observations for `S00.4` (Platform Dependencies), Platform Verification Status, DisplayListControl, DisplayList, DisplayListDrawOp (+7 more)

### Community 86 - "Task: S01.4 — CI Windows și macOS (build + teste headless)"
Cohesion: 0.33
Nodes (5): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.4 — CI Windows și macOS (build + teste headless)

### Community 87 - "ByzWrite.Application.Editing"
Cohesion: 0.07
Nodes (6): ByzWrite.Application.Services, ByzWrite.Infrastructure.Pdf, ByzWrite.Infrastructure.Catalog, ByzWrite.Desktop.Resources, ByzWrite.Application.Editing, ViewModelBase

### Community 88 - "CatalogTypes.cs"
Cohesion: 0.10
Nodes (20): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, DisplaySupportStatus, MappedUnverified, Planned, Unsupported (+12 more)

### Community 89 - "EditorTextInputMethodClient"
Cohesion: 0.09
Nodes (15): Controller, ProbeTextInputMethodClient, CursorRectangle, Selection, SupportsPreedit, SupportsSurroundingText, SurroundingText, TextViewVisual (+7 more)

### Community 90 - "LineFragment"
Cohesion: 0.08
Nodes (23): Criterii de acceptare, Scop, Task: S03.4 — Rând mixt și spațiere + Golden Tests, LineFragment, AdvanceWidthPt, BaseSignId, BlockId, BoundsPt (+15 more)

### Community 91 - "ResolvedTextFont"
Cohesion: 0.26
Nodes (7): FontIdentity, ResolvedTextFont, Diagnostics, EffectiveFont, Identity, IsFallback, RequestedFontFamily

### Community 93 - "SingleLineLayoutEngine.LayoutParagraph"
Cohesion: 0.27
Nodes (4): HitTestTarget, SingleLineLayoutEngine, ComponentHitBox, LineHitTesterTests

### Community 94 - "CatalogSignEntry"
Cohesion: 0.10
Nodes (20): CatalogSignEntry, AllowedAnchorRoles, Category, Compatibility, DefaultShortcut, EzReference, MinimalPlaybackHint, NameEl (+12 more)

### Community 95 - "ByzWrite.Desktop.csproj"
Cohesion: 0.06
Nodes (42): Avalonia, Avalonia.Desktop, Avalonia.Fonts.Inter, Avalonia.Headless.XUnit, Avalonia.Themes.Fluent, AvaloniaUI.DiagnosticsSupport, CommunityToolkit.Mvvm, HarfBuzzSharp (+34 more)

### Community 96 - "NotationCatalog"
Cohesion: 0.38
Nodes (4): INotationCatalogProvider, FileNotationCatalogProvider, NeumeModeTests, StubCatalogProvider

### Community 97 - "byzwrite_core_documents"
Cohesion: 0.09
Nodes (16): ByzWrite.UnitTests.Fonts, ByzWrite.Core.Documents, ByzWrite.Infrastructure.Rendering, ByzWrite.Infrastructure.Fonts, ByzWrite.Layout.Text, ByzWrite.IntegrationTests.Layout, ByzWrite.Layout.Lines, ByzWrite.Core.Fonts (+8 more)

### Community 98 - "EditorSurfaceControl"
Cohesion: 0.08
Nodes (20): Context verificat, Criterii de acceptare, Scop, Task: S04.2 — Neume Mode, EditorSurfaceControl, CaretRectDip, EditorSurfaceDrawOp, Bounds (+12 more)

### Community 100 - "SignCategory"
Cohesion: 0.10
Nodes (17): CompatibilityRules, CanBeClusterBase, CanBeComponent, MaxPerCluster, MutuallyExclusiveWith, RequiredBaseCategories, SignCategory, Accidental (+9 more)

### Community 101 - "AnchorRole"
Cohesion: 0.11
Nodes (18): TranscriptionComponentProposal, AnchorRole, Above, Below, BottomRight, Center, Ison, Left (+10 more)

### Community 102 - "ChangeSet"
Cohesion: 0.09
Nodes (19): ChangeFlags, Assets, Layout, None, Semantic, Styles, ChangeSet, AffectedAssetIds (+11 more)

### Community 103 - "GlyphRef"
Cohesion: 0.20
Nodes (6): GlyphRef, CharCode, CharHex, GlyphId, Sequence, SubFontId

### Community 105 - "TranscriptionClusterProposal"
Cohesion: 0.11
Nodes (12): TranscriptionClusterProposal, BaseSignId, Bounds, Components, Confidence, IsonChange, Lyrics, OrderIndex (+4 more)

### Community 106 - "EditorInputController"
Cohesion: 0.21
Nodes (9): EditorInputController, LastResult, NeumeKeys, Session, Shortcuts, EditorInputDispatchResult, EditorKeyEvent, EditorTextInputEvent (+1 more)

### Community 107 - "CompositionStrategy"
Cohesion: 0.50
Nodes (4): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos

### Community 108 - "Result"
Cohesion: 0.13
Nodes (9): IFontAssetDiscoveryService, Result, Result, Error, IsFailure, IsSuccess, Value, HarfBuzzFontAssetDiscoveryService (+1 more)

### Community 109 - "TranscriptionProposal"
Cohesion: 0.15
Nodes (11): TranscriptionProposal, Confidence, ContractVersion, Diagnostics, HasLeadingContext, Lines, ModelId, NotationCatalogVersion (+3 more)

### Community 110 - "SignMapping"
Cohesion: 0.09
Nodes (20): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, NotationColorRole, Accent, PrimaryInk, RubricRed (+12 more)

### Community 111 - "TextStyle"
Cohesion: 0.17
Nodes (10): TextStyle, ColorHex, FontFamily, FontSizePt, Id, IsBold, IsItalic, IsUnderline (+2 more)

### Community 112 - "ImmutableArrayEquality.Normalize"
Cohesion: 0.10
Nodes (10): ImmutableArrayEquality, ClipboardFragment, Blocks, FormatVersion, PlainTextFallback, ReferencedAssets, ReferencedMusicStyles, ReferencedParagraphStyles (+2 more)

### Community 113 - "ILoadedFontProvider"
Cohesion: 0.15
Nodes (8): Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.2 — Text shaping (HarfBuzz), ILoadedFontProvider, ShapingCacheStatistics, TextShaperOptions, MaxCacheEntries

### Community 114 - "IScoreInterpreter.cs"
Cohesion: 0.25
Nodes (4): ByzWrite.Playback.Contracts, AudioDeviceConfig, IScoreInterpreter, ScoreInterpretationOptions

### Community 115 - "MartyriaNode"
Cohesion: 0.14
Nodes (14): MartyriaNode, ModeSignId, MusicalRole, MusicFontProfileId, MusicSectionId, MusicStyleId, NoteSignId, TargetPitch (+6 more)

### Community 116 - "DisplayGlyphRun"
Cohesion: 0.07
Nodes (25): Context verificat, Context verificat, Criterii de acceptare, Scop, Task: S03.5 — Preview, hit-test și randare headless PNG, Context verificat, Criterii de acceptare, Scop (+17 more)

### Community 117 - "PerformanceTimeline.cs"
Cohesion: 0.20
Nodes (7): PerformanceEvent, PerformanceVoice, Ison, Melody, RationalBeat, Denominator, Numerator

### Community 118 - "NotationCatalog"
Cohesion: 0.10
Nodes (12): ByzWrite.Spikes.FontProbe.Export, Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0), CatalogLoader (+4 more)

### Community 119 - "MinimalPlaybackHint"
Cohesion: 0.20
Nodes (7): MinimalPlaybackHint, BeatsDelta, DurationDivisor, IsonPitch, Notes, StepDelta, StepSequence

### Community 120 - "NeumePaletteGroup"
Cohesion: 0.25
Nodes (8): NeumePaletteGroup, Fthora, IntervalBase, IntervalCompound, Martyria, MeasureAndBreath, QualitySign, TimeSign

### Community 121 - "DocumentStyles"
Cohesion: 0.09
Nodes (20): DocumentStyles, BuiltinLyricsTextStyleId, BuiltinMusicStyleId, BuiltinParagraphStyleId, BuiltinTextStyleId, DefaultMusicStyleId, DefaultParagraphStyleId, DefaultTextStyleId (+12 more)

### Community 122 - "Status implementare — ByzWrite"
Cohesion: 0.14
Nodes (12): Context verificat, Obiectiv observabil, Scop, Task: S02.6 — Clipboard intern, Status implementare — ByzWrite, IInternalClipboard, CurrentPayload, InMemoryClipboard (+4 more)

### Community 123 - "EzReference"
Cohesion: 0.22
Nodes (6): EzReference, Character, CharCode, ContextualChars, SubFontId, VerifiedInProbe

### Community 124 - "PageLayout"
Cohesion: 0.22
Nodes (6): SizePt, Empty, PageLayout, Lines, PageIndex, SizePt

### Community 125 - "ClusterComposerTests.CreateTestProfile"
Cohesion: 0.24
Nodes (4): ClusterGoldenTests, ClusterComposerTests, FakeGlyphMetrics, FakeTextShaper

### Community 126 - "NotationFontProfileTypes.cs"
Cohesion: 0.13
Nodes (14): ContextualVariantRule, AdvancePolicy, Description, Glyph, Offset, PlacementMode, Priority, When (+6 more)

### Community 127 - "ClusterGoldenTests.Cluster_composition_matches_geometric_golden_and_anti_collision_invariants"
Cohesion: 0.25
Nodes (4): HarfBuzzNotationGlyphMetricsProvider, GeometricGoldenHelper, HeadlessPngRenderTests, MixedRowGoldenTests

### Community 128 - "CaretPosition"
Cohesion: 0.10
Nodes (21): Obiectiv observabil, Obiectiv observabil, CaretPosition, Affinity, BlockId, Boundary, GraphemeOffset, InlineId (+13 more)

### Community 129 - "ComponentId"
Cohesion: 0.25
Nodes (6): ComponentId, Value, ComponentVisualOverride, ColorHexOverride, ComponentId, OffsetEm

### Community 130 - "ResolvedFontRef"
Cohesion: 0.22
Nodes (7): Context verificat, Criterii de acceptare, Scop, Task: S03.1 — Resolver de fonturi, Context verificat, ITextShaper, ResolvedFontRef

### Community 131 - "ProbeDisplayList"
Cohesion: 0.13
Nodes (11): LicensingMetadata, NotationFontProfile, ProfileMetrics, MeasuredInlineItem, PositionedGlyphRun, ProbeSummary, ComponentSpec, ComposedCluster (+3 more)

### Community 132 - "SubFontDescriptor"
Cohesion: 0.10
Nodes (19): SubFontDescriptor, AscenderUnits, BaselineShiftEm, CmapMode, DescenderUnits, FamilyName, FileName, Role (+11 more)

### Community 133 - "ResolvedSubFont"
Cohesion: 0.10
Nodes (12): LoadedProfileEntry, HashVerificationStatus, FileMissing, Mismatch, NotDeclared, Verified, ResolvedSubFont, ActualIdentity (+4 more)

### Community 134 - "ImmutableArray"
Cohesion: 0.12
Nodes (5): GlyphRef, DocumentContractValidator, TranscriptionContractValidator, NotationCatalogLoaderTests, ContractValidationTests

### Community 135 - "SubFontRole"
Cohesion: 0.15
Nodes (12): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, SubFontRole, Fthora, Ison (+4 more)

### Community 136 - "TranscriptionImporter.PrepareImport"
Cohesion: 0.24
Nodes (5): ITranscriptionImporter, TranscriptionImportResult, TranscriptionImportTransactionResult, TranscriptionImporter, TranscriptionUnknown

### Community 138 - "NotationFontProfile"
Cohesion: 0.12
Nodes (11): NotationFontProfile, CompositionStrategy, DisplayName, Licensing, Metrics, ProfileId, ProfileVersion, SchemaVersion (+3 more)

### Community 139 - "Task: S02.1 — Tipurile de document (strict imutabile)"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S02.1 — Tipurile de document (strict imutabile)

### Community 141 - "HarfBuzzTextShaper"
Cohesion: 0.12
Nodes (6): HarfBuzzTextShaper, CacheEntry, ShapingCacheKey, ShapedTextMetrics, HarfBuzzTextShaperTests, ShapedTextMetricsTests

### Community 143 - "BlockId"
Cohesion: 0.11
Nodes (22): BlockId, Value, InlineId, Value, DeleteForwardOperation, DeleteInlineOperation, DeleteTextOperation, EditOperation (+14 more)

### Community 146 - "PlaybackSupportStatus"
Cohesion: 0.10
Nodes (20): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, DisplaySupportStatus, MappedUnverified, Planned, Unsupported (+12 more)

### Community 147 - "LayoutSnapshot"
Cohesion: 0.29
Nodes (6): LayoutSnapshot, Diagnostics, FontProfileVersions, HitTestIndex, Pages, Revision

### Community 148 - "INotationMetrics.Measure"
Cohesion: 0.33
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S03.3 — Compoziție de cluster + Golden Tests geometrice

### Community 149 - "ParagraphStyle"
Cohesion: 0.15
Nodes (10): ParagraphStyle, Alignment, DefaultMusicStyleId, DefaultTextStyleId, FirstLineIndentPt, Id, LineHeightMultiplier, Name (+2 more)

### Community 150 - "MeasuredClusterResult"
Cohesion: 0.08
Nodes (21): RectPt, Bottom, Left, Right, Top, MeasuredClusterResult, AdvanceWidthPt, CombinedBoundsPt (+13 more)

### Community 151 - "NotationFontPickerEntry"
Cohesion: 0.07
Nodes (30): Obiectiv observabil, CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos, IFontResolver, LoadDiagnostics, NotationFallbackMode (+22 more)

### Community 152 - "SingleLineLayoutResult"
Cohesion: 0.24
Nodes (5): SingleLineLayoutResult, Diagnostics, Fragments, HitTestIndex, Line

### Community 153 - "IsonChange"
Cohesion: 0.18
Nodes (7): IsonChange, Kind, Pitch, SignId, IsonChangeKind, Set, Stop

### Community 154 - "ArchitectureTests.cs"
Cohesion: 0.08
Nodes (3): ByzWrite.Infrastructure.DependencyInjection, ByzWrite.UnitTests.Architecture, InfrastructureServiceCollectionExtensions

### Community 155 - "MusicSectionId"
Cohesion: 0.11
Nodes (11): IdFactory, MusicSectionId, Value, ReducerContext, AddedSectionIds, Document, Flags, ForceFullReflow (+3 more)

### Community 156 - "SingleLineLayoutEngineTests.CreateEngine"
Cohesion: 0.09
Nodes (15): LicensingMetadata, AllowDocumentEmbedding, AllowPdfEmbedding, AllowRedistribution, AttributionNotice, LicenseName, LicenseUrl, Notes (+7 more)

### Community 157 - "EditorInputDispatchOutcome"
Cohesion: 0.33
Nodes (6): EditorInputDispatchOutcome, DeferredAltGr, DeferredToIme, Handled, RejectedWithDiagnostic, Unhandled

### Community 158 - "MusicContextChangeKind"
Cohesion: 0.33
Nodes (6): MusicContextChangeKind, ExplicitContext, PitchReset, ScaleChange, SectionStart, TempoChange

### Community 161 - "ShortcutHint"
Cohesion: 0.25
Nodes (5): ShortcutHint, Mode, Modifiers, PhysicalKey, Provisional

### Community 162 - "Task: S01.2 — Fereastra aplicației"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S01.2 — Fereastra aplicației

### Community 163 - "VisualOverrides"
Cohesion: 0.18
Nodes (8): VisualOverrides, BaseOffsetEm, ComponentOverrides, ExtraSpaceAfterEm, ExtraSpaceBeforeEm, IsonOffsetEm, LyricsOffsetEm, None

### Community 164 - "Task: S02.2 — Catalog și validatori"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S02.2 — Catalog și validatori

### Community 165 - "ComponentUpdateKind"
Cohesion: 0.40
Nodes (5): ComponentUpdateKind, Add, Remove, Replace, UpdateVisualOverrides

### Community 167 - "CmapMode"
Cohesion: 0.50
Nodes (4): CmapMode, LegacyAscii, SymbolPua, Unicode

### Community 168 - "SkiaDisplayListRenderer.DrawLine"
Cohesion: 0.22
Nodes (3): SkiaLinePreviewPainter, LineRenderOptions, SkiaDisplayListRenderer

### Community 169 - "LoadedFontHandle"
Cohesion: 0.12
Nodes (11): FontBinaryInspector, LoadedFontHandle, CacheKey, CmapMode, HbFace, HbFont, Identity, ScaleFactor (+3 more)

### Community 176 - "ContextualCondition"
Cohesion: 0.22
Nodes (6): ContextualCondition, AnchorRole, BaseSignIds, BaseWidthClass, PresentComponentSignIds, PreviousSignIds

### Community 178 - "Task: S01.3 — Composition root și servicii"
Cohesion: 0.33
Nodes (5): Context verificat, Criterii de acceptare, Scop, Task: S01.3 — Composition root și servicii, CompositionRoot

### Community 181 - "DecorationBlock"
Cohesion: 0.18
Nodes (11): DecorationBlock, Alignment, AltText, AssetId, HeightPt, WidthPt, ParagraphAlignment, Center (+3 more)

### Community 185 - "LyricsNavigationOutcome"
Cohesion: 0.33
Nodes (5): LyricsNavigationOutcome, Moved, NoClusterInSection, ReachedEndOfSection, LyricsNavigationResult

## Knowledge Gaps
- **1087 isolated node(s):** `Session`, `Shortcuts`, `NeumeKeys`, `LastResult`, `None` (+1082 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1597 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **40 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Status implementare — ByzWrite` connect `Status implementare — ByzWrite` to `CaretPosition`, `TranscriptionImporter.PrepareImport`, `LinePreviewControl`, `ArchitectureTests`, `HarfBuzzTextShaper`, `Diagnostic`, `xunit`, `LayoutSnapshot`, `NotationFontPickerEntry`, `ProbeDisplayList`, `Diagnostic`, `Regex`, `SingleLineLayoutResult`, `LinePreviewControl`, `NotationCatalog`, `InlineNode`, `AvaloniaInputMapper`, `Fact`, `SkiaDisplayListRenderer.DrawLine`, `UiStrings`, `LoadedFontHandle`, `PerformanceTimeline`, `EditorSession`, `NeumeKeyMap`, `Task: S01.3 — Composition root și servicii`, `UndoRedoHistory`, `Diagnostic.Error`, `Result`, `DocumentRevision`, `EditorShellController`, `CaretNavigator.Normalize`, `DefaultFontResolver`, `CatalogIssue`, `EditorShortcutMap`, `EditorTextInputMethodClient`, `LineFragment`, `SingleLineLayoutEngine.LayoutParagraph`, `NotationCatalog`, `EditorSurfaceControl`, `ChangeSet`, `EditorInputController`, `ImmutableArrayEquality.Normalize`, `ILoadedFontProvider`, `DisplayGlyphRun`, `ClusterGoldenTests.Cluster_composition_matches_geometric_golden_and_anti_collision_invariants`?**
  _High betweenness centrality (0.119) - this node is a cross-community bridge._
- **Are the 19 inferred relationships involving `EditorSession` (e.g. with `Obiectiv observabil` and `Obiectiv observabil`) actually correct?**
  _`EditorSession` has 19 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Session`, `Shortcuts`, `NeumeKeys` to the rest of the system?**
  _1087 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Stage 11 — Recunoaștere AI: evaluare și alegerea abordării` be split into smaller, more focused modules?**
  _Cohesion score 0.09090909090909091 - nodes in this community are weakly interconnected._
- **Why does `MainViewModel` connect `MainViewModel` to `NotationCatalog`, `MainViewModel.ApplyShellState`, `EditorSurfaceControl`, `ImmutableArray`, `CompositionRoot.BuildServiceProvider`, `EditorInputController`, `EditorShellController`, `BackendRuntimeInfo`, `ActiveClusterComponentItem`, `EditorSession`, `NeumeKeyMap`, `MainViewModel.NewDocument`, `CompositionRoot.BuildServiceProvider`, `EditorShortcutMap`, `LoadedFont`, `InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure`, `ByzWrite.Application.Editing`, `Diagnostic`?**
  _High betweenness centrality (0.073) - this node is a cross-community bridge._
- **Should `Stage 05 — Salvare, recuperare și proiecte portabile` be split into smaller, more focused modules?**
  _Cohesion score 0.1 - nodes in this community are weakly interconnected._
- **Why does `UiStrings` connect `UiStrings` to `MainViewModel.ApplyShellState`, `Task: S01.2 — Fereastra aplicației`, `Status implementare — ByzWrite`, `ByzWrite.Application.Editing`?**
  _High betweenness centrality (0.044) - this node is a cross-community bridge._