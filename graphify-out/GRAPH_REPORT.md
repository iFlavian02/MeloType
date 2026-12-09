# Graph Report - ByzWrite  (2026-12-10)

## Corpus Check
- 314 files · ~195,563 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 22 file(s) not represented in the graph (top: .axaml 6, .TTF 4, .props 4)

## Summary
- 4445 nodes · 12784 edges · 182 communities (159 shown, 23 thin omitted)
- Extraction: 84% EXTRACTED · 16% INFERRED · 0% AMBIGUOUS · INFERRED: 1995 edges (avg confidence: 0.87)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `cb516479`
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
- UiStrings.Get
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
- GraphemeHelper.GraphemeToUtf16Index
- Regex
- ProbeTextInputMethodClient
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
- InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure
- ClusterPartKind
- UndoData
- Diagnostic.Error
- SignMapping
- CatalogProbe.csproj
- HitTestKind
- EditorInputController
- ImmutableArray
- CaretPosition
- FontProfileId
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
- EditorSurfaceDrawOp
- Task: S01.4 — CI Windows și macOS (build + teste headless)
- ByzWrite.Application.Editing
- CatalogTypes.cs
- HarfBuzzTextShaper.Shape
- LineFragment
- CaretPosition.AfterInline
- IntegrationSmokeTests.cs
- PsbookProjectStore.SavePackageAsync
- CatalogSignEntry
- ByzWrite.Desktop.csproj
- DecorationBlock
- xunit
- EditorSurfaceControl
- InputProbeController.HandleKeyDown
- SignCategory
- AnchorRole
- ChangeSet
- LyricsOverlayRenderer
- CompositionRoot.BuildServiceProvider
- EditorSession
- CompositionStrategy
- Result
- ManifestFontProfileRef
- SignMapping
- TextStyle
- ImmutableArrayEquality.Normalize
- ProjectManifest
- ProjectManifestJsonCodec.ParseManifest
- EditorTextInputMethodClient
- DisplayGlyphRun
- PerformanceTimeline.cs
- Program.Main
- MinimalPlaybackHint
- NeumePaletteGroup
- BookDocument
- Task: S02.6 — Clipboard intern
- EzReference
- PageLayout
- FreeTextStyleModel
- PageSettings
- SingleLineLayoutEngine.LayoutParagraph
- DocumentRevision
- ContractValidationTests
- ShapedTextResult
- ProbeDisplayList
- SubFontDescriptor
- SingleLineLayoutEngine.LayoutParagraph
- PsbookArchiveSerializer.Write
- SubFontRole
- MusicStyle
- ManifestAssetEntry
- NotationFontProfile
- Task: S02.1 — Tipurile de document (strict imutabile)
- ArchitectureTests
- HarfBuzzTextShaper
- MainWindow
- BlockId
- ArchitectureRuleValidator.FindDisallowedCoreReferences
- MusicSection
- ProjectPackage
- DocumentMetadata
- INotationMetrics.Measure
- ParagraphStyle
- MeasuredClusterResult
- ResolvedNotationProfile
- Obiectiv observabil
- Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0)
- xunit
- ProjectAssetPayload
- ClusterComposerTests.CreateTestProfile
- EditorInputDispatchOutcome
- Task: S00.5 — Input și taste
- ResultTests
- LayoutSnapshot
- Task: S01.3 — Composition root și servicii
- Task: S01.2 — Fereastra aplicației
- VisualOverrides
- MusicContextChangeKind
- Task: S04.2 — Neume Mode
- ShapedTextMetrics.GetCaretXPt
- LyricsNavigationOutcome
- SkiaDisplayListRenderer.DrawLine
- LoadedFontHandle
- ImmutableArrayEquality.Normalize
- LyricsAttachment
- VisualAdjustmentTarget
- ContextualCondition
- Obiectiv observabil
- ViewModelBase.cs
- Task: S04.3 — Lyrics Mode
- SelectionClipboardAdjustmentsTests.Visual_drag_on_ison_100_updates_escape_and_commit_never_changes_ison_pitch_and_does_not_shift_neighbors

## God Nodes (most connected - your core abstractions)
1. `EditorSession` - 197 edges
2. `MainViewModel` - 148 edges
3. `UiStrings` - 111 edges
4. `ByzWrite.Core.Documents` - 83 edges
5. `Status implementare — ByzWrite` - 83 edges
6. `InputProbeController` - 70 edges
7. `EditorInputController` - 69 edges
8. `EditorSurfaceControl` - 65 edges
9. `EditorKey` - 63 edges
10. `NeumeCluster` - 58 edges

## Surprising Connections (you probably didn't know these)
- `Criterii de acceptare` --references--> `ShortcutMap`  [INFERRED]
  docs/tasks/S04.1.md → spikes/input-probe/Models/InputModels.cs
- `Context verificat` --references--> `VisualOverrides`  [INFERRED]
  docs/tasks/S04.6.md → src/ByzWrite.Core/Documents/VisualOverrides.cs
- `Obiectiv observabil` --references--> `NotationCatalog`  [INFERRED]
  docs/tasks/S00.6.md → spikes/catalog-probe/Models/CatalogModels.cs
- `7. Evaluarea Porții Stage 00 (`M0`)` --references--> `ProbeDisplayList`  [INFERRED]
  docs/notation-catalog.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.6.md → spikes/font-probe/Models/ProbeDisplayList.cs

## Import Cycles
- None detected.

## Communities (182 total, 23 thin omitted)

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
Nodes (17): ProbeEventLogEntry, GraphemeHelper, InputProbeController, ActiveNodeIndex, ActiveParagraphIndex, DocumentRevision, EventLog, IsComposing (+9 more)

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

### Community 10 - "UiStrings.Get"
Cohesion: 0.04
Nodes (52): ActiveClusterNone, ActiveClusterSectionTitle, DeleteClusterButton, EmptyDocumentModeHintPrefix, FreeTextBreaksSectionTitle, FreeTextParagraphPrefix, FreeTextSoftBreakButton, IsonAdvanceToggle (+44 more)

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
Nodes (3): OperationId, NullOperationLogger, Instance

### Community 19 - "ByzWrite.Core.Documents"
Cohesion: 0.08
Nodes (13): ByzWrite.IntegrationTests.Storage, ByzWrite.Playback.Contracts, ByzWrite.Core.Documents, ByzWrite.Application.Contracts, ByzWrite.Core.Contracts, ByzWrite.Core.Editing, RasterizedPageResult, ContractVersions (+5 more)

### Community 20 - "LoadedFont"
Cohesion: 0.12
Nodes (12): FontRegistry, TextFont, LoadedFont, CmapMode, FamilyName, FilePath, FontId, HbFace (+4 more)

### Community 21 - "EditorMode"
Cohesion: 0.11
Nodes (14): 1. Moduri de editare și comutare (`R02`, `R03`, `S00.5`), Reguli de paritate Toolbar ↔ Tastatură și `EC13`, Schema de scurtături remapabile (`ShortcutMap`), EditorMode, FreeText, Ison, Lyrics, Neume (+6 more)

### Community 22 - "DualToneAudioProbe.cs"
Cohesion: 0.11
Nodes (6): ByzWrite.Spikes.PlatformProbe, DualToneAudioProbe, DualToneAudioReport, PdfRasterProbe, PdfRasterReport, Program

### Community 23 - "ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio"
Cohesion: 0.20
Nodes (9): 1. Context, 2. Decision Summary, 3. Mandatory Invariant: Unified Shaping (Editor = PDF), 4. Exact APIs Consumed, 5. Native Assets & Supported Platforms Matrix, 6. Licensing Audit, 7. Rejected Alternatives, 8. Verification Evidence (+1 more)

### Community 24 - "ProbeDisplayList"
Cohesion: 0.07
Nodes (23): ByzWrite.Spikes.FontProbe.Export, Comenzi de verificare, Constrângeri tehnice critice (din `ez-glyph-dump.json`), Context verificat, Criterii de acceptare, Obiectiv observabil, Raport final, Scop (+15 more)

### Community 26 - "Regex"
Cohesion: 0.16
Nodes (3): CatalogValidator, ProfileValidator, LogSanitizer

### Community 27 - "ProbeTextInputMethodClient"
Cohesion: 0.11
Nodes (9): EditorInputSurface, Controller, ProbeTextInputMethodClient, CursorRectangle, Selection, SupportsPreedit, SupportsSurroundingText, SurroundingText (+1 more)

### Community 28 - "LinePreviewControl"
Cohesion: 0.11
Nodes (14): Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.5 — Preview, hit-test și randare headless PNG, LinePreviewControl, LastHitResult, LayoutResult, PaddingPt (+6 more)

### Community 29 - "NotationCatalog"
Cohesion: 0.13
Nodes (13): Obiectiv observabil, NotationCatalog, CatalogId, CatalogVersion, Description, DisplayName, OpenIssues, SchemaVersion (+5 more)

### Community 30 - "InlineNode"
Cohesion: 0.05
Nodes (34): Criterii de acceptare, Context verificat, Obiectiv observabil, Scop, Task: S04.5 — Free Text Mode, ComponentId, Value, InlineImage (+26 more)

### Community 31 - "BookDocumentJsonCodec.ParseInlines"
Cohesion: 0.18
Nodes (3): BookDocumentJsonCodec, AssetId, Value

### Community 33 - "LoadedFont"
Cohesion: 0.11
Nodes (13): FontLoader, TextFont, LoadedFont, ActualSha256, CmapMode, FamilyName, FilePath, FontId (+5 more)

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

### Community 38 - "NeumeCluster"
Cohesion: 0.10
Nodes (32): FlowParagraph, HeadingLevel, Inlines, KeepWithNext, ParagraphStyleId, PageBreakBlock, IdFactory, SignId (+24 more)

### Community 39 - "InputProbeController.HandleKeyDown"
Cohesion: 0.37
Nodes (3): HeadlessProbeRunner, InputProbeReport, ScenarioResult

### Community 40 - "PerformanceTimeline"
Cohesion: 0.20
Nodes (10): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.3 — Contracte C#/JSON, PerformanceTimeline, Diagnostics, Events (+2 more)

### Community 41 - "UiStrings"
Cohesion: 0.04
Nodes (52): UiStrings, ActiveClusterIsonPrefix, AppTitle, DocumentStatusNone, EmptyDocumentShortcutHint, EmptyDocumentSubtitle, EmptyDocumentTitle, EmptyNewDocumentButton (+44 more)

### Community 42 - "FontProbe.csproj"
Cohesion: 0.25
Nodes (7): net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4), Avalonia.Themes.Fluent (12.1.4), HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 43 - "3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)"
Cohesion: 0.12
Nodes (16): 1. Legenda statusului pe 4 axe, 2. Corecturi de denumire față de proba experimentală `S00.2`, 3.1 Semne de interval de bază (`IntervalBase` — 10 semne), 3.2 Semne de interval compuse (`IntervalCompound` — 6 semne), 3.3 Semne temporale (`TimeSign` — 7 semne), 3.4 Semne calitative (`QualitySign` — 5 semne), 3.5 Ftorale (`Fthora` — 4 semne), 3.6 Mărturii (`Martyria` — 7 semne) (+8 more)

### Community 44 - "AssetReference"
Cohesion: 0.14
Nodes (13): AssetKind, Font, Image, SourceScan, AssetReference, ByteLength, DisplayName, Id (+5 more)

### Community 45 - "ByzWrite — S00.5 Input, Modes & IME Probe"
Cohesion: 0.40
Nodes (4): ByzWrite — S00.5 Input, Modes & IME Probe, Checklist verificare manuală (Windows / macOS), Rulare Headless (verificare automată), Rulare Interactivă (Desktop)

### Community 46 - "EditorSession"
Cohesion: 0.10
Nodes (6): Obiectiv observabil, Obiectiv observabil, Obiectiv observabil, ActiveCluster, LyricsNavigationResult, LyricsCommitAndAdvanceResult

### Community 47 - "NeumeKeyMap"
Cohesion: 0.16
Nodes (9): EditorKeyModifiers, Alt, Control, Meta, None, Shift, NeumeKeyMap, PaletteItems (+1 more)

### Community 49 - "ComposedCluster"
Cohesion: 0.10
Nodes (20): ComposedCluster, AdvanceWidthPt, BaseAdvancePt, BaseBoundsPt, ClusterId, CombinedBoundsPt, Diagnostics, IsonAnchorPt (+12 more)

### Community 50 - "CatalogModels.cs"
Cohesion: 0.04
Nodes (49): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, CatalogIssue, CatalogSignEntry, CatalogTier, ExtendedPlanned (+41 more)

### Community 51 - "EditorPhysicalKey"
Cohesion: 0.04
Nodes (47): EditorPhysicalKey, Backslash, Digit0, Digit1, Digit2, Digit3, Digit4, Digit5 (+39 more)

### Community 52 - "ClusterComposer.Compose"
Cohesion: 0.15
Nodes (3): ClusterComposer, ComposedClusterPart, ComposedLyrics

### Community 53 - "InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure"
Cohesion: 0.08
Nodes (3): Status implementare — ByzWrite, INotationCatalogProvider, FileNotationCatalogProvider

### Community 54 - "ClusterPartKind"
Cohesion: 0.50
Nodes (4): ClusterPartKind, Base, Component, Ison

### Community 55 - "UndoData"
Cohesion: 0.11
Nodes (20): UndoEntry, UndoHistoryOptions, MaxCoalescedCharacters, MaxEntries, MaxEstimatedMemoryBytes, TypingCoalesceWindow, UndoRedoHistory, CanRedo (+12 more)

### Community 56 - "Diagnostic.Error"
Cohesion: 0.20
Nodes (9): NotationFontProfileLoader, CoordinatePoint, CoordinateUnit, Em, Pt, WidthClass, Medium, Narrow (+1 more)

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
Cohesion: 0.04
Nodes (46): BoundingBox, TranscriptionClusterProposal, BaseSignId, Bounds, Components, Confidence, IsonChange, Lyrics (+38 more)

### Community 63 - "FontProfileId"
Cohesion: 0.09
Nodes (14): IFontResolver, LoadDiagnostics, NotationFontPickerEntry, CompositionStrategy, Diagnostics, DisplayName, IsComplete, ProfileId (+6 more)

### Community 64 - "MainViewModel.MainViewModel"
Cohesion: 0.24
Nodes (3): StubCatalogProvider, IsonModeTests, StubCatalogProvider

### Community 65 - "ByzWrite.Spikes.FontProbe.Models"
Cohesion: 0.11
Nodes (10): ByzWrite.Spikes.FontProbe, ByzWrite.Spikes.FontProbe.Models, ByzWrite.Spikes.FontProbe.Rendering, ByzWrite.Spikes.CatalogProbe.Models, ByzWrite.Spikes.CatalogProbe, ByzWrite.Spikes.FontProbe.Services, ByzWrite.Spikes.CatalogProbe.Services, Program (+2 more)

### Community 66 - "IsonKeyMap"
Cohesion: 0.12
Nodes (10): ActiveIsonStatus, ActiveIsonStatus, Empty, IsonKeyMap, PaletteItems, IsonLocalMarkerState, None, Set (+2 more)

### Community 67 - "ByzWrite.Application.Services"
Cohesion: 0.05
Nodes (12): ByzWrite.Application.Services, ByzWrite.Core.Results, ByzWrite.Infrastructure.Catalog, ByzWrite.Application.Logging, ByzWrite.Infrastructure.Logging, ByzWrite.Infrastructure.DependencyInjection, ByzWrite.UnitTests.Logging, ByzWrite.UnitTests.Architecture (+4 more)

### Community 68 - "MainViewModel"
Cohesion: 0.03
Nodes (62): FreeTextColorPreset, MainViewModel, ActiveClusterComponents, ActiveClusterLabel, ActiveInputController, ActiveIsonEffectiveStateLabel, ActiveIsonLocalState, ActiveIsonLocalStateLabel (+54 more)

### Community 69 - "MusicSection"
Cohesion: 0.07
Nodes (27): IsonPolicy, AllowImplicitStart, Default, InitialIsonPitch, IsEnabled, PitchDescriptor, Di, Ga (+19 more)

### Community 70 - "Diagnostic"
Cohesion: 0.17
Nodes (9): ByzWrite.Infrastructure.Recognition, Diagnostic, Code, Message, Severity, SourceId, Result, HarfBuzzFontAssetDiscoveryService (+1 more)

### Community 72 - "MusicSectionId"
Cohesion: 0.07
Nodes (31): Criterii de acceptare, ITranscriptionImporter, TranscriptionImportResult, TranscriptionImportTransactionResult, TranscriptionImporter, InsertionBookmark, Affinity, BlockId (+23 more)

### Community 73 - "EditorSurfaceControlTests.cs"
Cohesion: 0.09
Nodes (15): ByzWrite.Spikes.InputProbe, ByzWrite.Desktop.Input, ByzWrite.Spikes.FontProbe.UI, ByzWrite.Desktop.Controls, ByzWrite.Desktop.Views, ByzWrite.Desktop, ByzWrite.Desktop.ViewModels, ByzWrite.Spikes.InputProbe.UI (+7 more)

### Community 74 - "CompositionRoot.BuildServiceProvider"
Cohesion: 0.08
Nodes (11): PointPt, Zero, CompositionStartupTests, DesktopSmokeTests, EditorSurfaceControlTests, FreeTextModeDesktopTests, IsonModeDesktopTests, LyricsModeDesktopTests (+3 more)

### Community 75 - "EditorShellController"
Cohesion: 0.11
Nodes (16): Obiectiv observabil, EditorMode, FreeText, Ison, Lyrics, Neume, EditorShellController, CurrentState (+8 more)

### Community 76 - "BackendRuntimeInfo"
Cohesion: 0.12
Nodes (19): Obiectiv observabil, IOperationLogger, BackendRuntimeRegistry, IAudioBackendService, IBackendRuntimeRegistry, IFileSystemService, IFontAssetDiscoveryService, IPdfRuntimeService (+11 more)

### Community 77 - "BookDocument"
Cohesion: 0.08
Nodes (9): FreeTextEditPlanner, TextRunSlice, FreeTextStylePlan, StyledTextInsertPlan, CaretNavigator, ParagraphStopTable, ClipboardPlanner, CaretNavigatorTests (+1 more)

### Community 78 - "DefaultFontResolver"
Cohesion: 0.16
Nodes (9): DefaultFontResolver, LoadDiagnostics, FontResolverOptions, AdditionalFontSearchDirectories, DefaultFallbackNotationProfileId, FallbackTextFontFamilies, FontsDirectory, ProfilesDirectory (+1 more)

### Community 79 - "CatalogIssue"
Cohesion: 0.08
Nodes (25): CatalogIssue, AffectedSignIds, Description, IssueId, Owner, ResolutionCriteria, Severity, Status (+17 more)

### Community 80 - "BackendRuntimeInfo"
Cohesion: 0.12
Nodes (5): ByzWrite.Infrastructure.Pdf, ByzWrite.Infrastructure.Audio, BackendRuntimeInfo, SoundFlowAudioBackendService, SkiaPdfRuntimeService

### Community 81 - "SpecimenRenderer.RenderMinimalSpecimen"
Cohesion: 0.10
Nodes (19): DisplaySupportStatus, MappedUnverified, Planned, Unsupported, Validated, EditingSupportStatus, PendingSpec, Planned (+11 more)

### Community 82 - "EditorShortcutMap"
Cohesion: 0.16
Nodes (7): EditorKeyChord, EditorShortcutMap, Preset, ShortcutPreset, MacSafeWithChords, StandardFunctionKeys, MainViewModelTests

### Community 83 - "OperationId"
Cohesion: 0.21
Nodes (4): StructuredOperationLogger, StructuredOperationLoggerTests, InMemoryLogger, Entries

### Community 84 - "ClusterComposer.Compose"
Cohesion: 0.06
Nodes (37): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+29 more)

### Community 85 - "EditorSurfaceDrawOp"
Cohesion: 0.06
Nodes (17): DisplayListControl, DisplayList, DisplayListDrawOp, Bounds, EditorSurfaceDrawOp, Bounds, Line, PaddingPt (+9 more)

### Community 86 - "Task: S01.4 — CI Windows și macOS (build + teste headless)"
Cohesion: 0.33
Nodes (5): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.4 — CI Windows și macOS (build + teste headless)

### Community 87 - "ByzWrite.Application.Editing"
Cohesion: 0.13
Nodes (6): ByzWrite.Core.Validation, ByzWrite.Desktop.Resources, ByzWrite.Application.Editing, ByzWrite.Layout.Lines, ByzWrite.Layout.HitTesting, ByzWrite.Layout.Composition

### Community 88 - "CatalogTypes.cs"
Cohesion: 0.11
Nodes (20): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, DisplaySupportStatus, MappedUnverified, Planned, Unsupported (+12 more)

### Community 89 - "HarfBuzzTextShaper.Shape"
Cohesion: 0.10
Nodes (11): CachedTextFontEntry, TextFontCacheKey, ShapingCacheKey, FontIdentity, ResolvedTextFont, Diagnostics, EffectiveFont, Identity (+3 more)

### Community 90 - "LineFragment"
Cohesion: 0.06
Nodes (34): Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.4 — Rând mixt și spațiere + Golden Tests, HitTestTarget, LyricsAnchorResolver, ComponentHitBox, LineFragment (+26 more)

### Community 91 - "CaretPosition.AfterInline"
Cohesion: 0.13
Nodes (12): Obiectiv observabil, IInternalClipboard, CurrentPayload, InMemoryClipboard, CurrentPayload, DocumentSelection, Active, Anchor (+4 more)

### Community 92 - "IntegrationSmokeTests.cs"
Cohesion: 0.12
Nodes (10): ByzWrite.Infrastructure, ByzWrite.IntegrationTests, ByzWrite.Playback, ByzWrite.Layout, ByzWrite.Application, ApplicationAssemblyMarker, InfrastructureAssemblyMarker, LayoutAssemblyMarker (+2 more)

### Community 93 - "PsbookProjectStore.SavePackageAsync"
Cohesion: 0.13
Nodes (8): IPdfRasterizer, IProjectStore, ITranscriptionProvider, PsbookProjectStore, ILayoutEngine, IAudioOutput, CurrentSamplePosition, IsPlaying

### Community 94 - "CatalogSignEntry"
Cohesion: 0.10
Nodes (20): CatalogSignEntry, AllowedAnchorRoles, Category, Compatibility, DefaultShortcut, EzReference, MinimalPlaybackHint, NameEl (+12 more)

### Community 95 - "ByzWrite.Desktop.csproj"
Cohesion: 0.06
Nodes (42): Avalonia, Avalonia.Desktop, Avalonia.Fonts.Inter, Avalonia.Headless.XUnit, Avalonia.Themes.Fluent, AvaloniaUI.DiagnosticsSupport, CommunityToolkit.Mvvm, HarfBuzzSharp (+34 more)

### Community 96 - "DecorationBlock"
Cohesion: 0.11
Nodes (20): ChapterBreakBlock, PagePolicy, StartsNewMusicSection, Title, ChapterPagePolicy, Inline, NextOddPage, NextPage (+12 more)

### Community 97 - "xunit"
Cohesion: 0.09
Nodes (11): ByzWrite.UnitTests.Fonts, ByzWrite.Infrastructure.Rendering, ByzWrite.Infrastructure.Fonts, ByzWrite.Layout.Text, ByzWrite.IntegrationTests.Layout, ByzWrite.IntegrationTests.Fonts, ByzWrite.Core.Fonts, ByzWrite.UnitTests.Layout (+3 more)

### Community 98 - "EditorSurfaceControl"
Cohesion: 0.08
Nodes (17): EditorSurfaceControl, ActiveClusterIsonVisualState, CaretRectDip, IsEndOfSectionIndicatorVisible, IsLyricsFieldVisible, LastDispatchResult, LayoutResult, LyricsFieldRectDip (+9 more)

### Community 100 - "SignCategory"
Cohesion: 0.10
Nodes (17): CompatibilityRules, CanBeClusterBase, CanBeComponent, MaxPerCluster, MutuallyExclusiveWith, RequiredBaseCategories, SignCategory, Accidental (+9 more)

### Community 101 - "AnchorRole"
Cohesion: 0.11
Nodes (17): AnchorRole, Above, Below, BottomRight, Center, Ison, Left, Lyrics (+9 more)

### Community 102 - "ChangeSet"
Cohesion: 0.08
Nodes (19): ChangeFlags, Assets, Layout, None, Semantic, Styles, ChangeSet, AffectedAssetIds (+11 more)

### Community 104 - "CompositionRoot.BuildServiceProvider"
Cohesion: 0.14
Nodes (4): App, Services, Program, TestAppBuilder

### Community 106 - "EditorSession"
Cohesion: 0.08
Nodes (27): Obiectiv observabil, EditorKeyEvent, EditorTextInputEvent, EditorSession, ActiveMode, ActiveTextStyleId, ActiveVisualDrag, CanRedo (+19 more)

### Community 107 - "CompositionStrategy"
Cohesion: 0.50
Nodes (4): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos

### Community 108 - "Result"
Cohesion: 0.16
Nodes (5): Result, Error, IsFailure, IsSuccess, Value

### Community 109 - "ManifestFontProfileRef"
Cohesion: 0.13
Nodes (11): ManifestFontProfileRef, DisplayName, Embedded, ProfileId, ProfileVersion, SubFonts, ManifestFontSubFontInfo, FamilyName (+3 more)

### Community 110 - "SignMapping"
Cohesion: 0.06
Nodes (34): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, ContextualVariantRule, AdvancePolicy, Description, Glyph (+26 more)

### Community 111 - "TextStyle"
Cohesion: 0.20
Nodes (10): TextStyle, ColorHex, FontFamily, FontSizePt, Id, IsBold, IsItalic, IsUnderline (+2 more)

### Community 112 - "ImmutableArrayEquality.Normalize"
Cohesion: 0.17
Nodes (9): ClipboardFragment, Blocks, FormatVersion, PlainTextFallback, ReferencedAssets, ReferencedMusicStyles, ReferencedParagraphStyles, ReferencedTextStyles (+1 more)

### Community 113 - "ProjectManifest"
Cohesion: 0.13
Nodes (12): ProjectManifest, ApplicationVersion, Assets, DocumentEntryPath, DocumentId, DocumentSchemaVersion, FontProfiles, NotationCatalogId (+4 more)

### Community 115 - "EditorTextInputMethodClient"
Cohesion: 0.15
Nodes (8): InputController, EditorTextInputMethodClient, CursorRectangle, Selection, SupportsPreedit, SupportsSurroundingText, SurroundingText, TextViewVisual

### Community 116 - "DisplayGlyphRun"
Cohesion: 0.07
Nodes (27): Context verificat, Context verificat, Context verificat, Criterii de acceptare, Scop, Task: S04.1 — Controller de input și caret, RectPt, Bottom (+19 more)

### Community 117 - "PerformanceTimeline.cs"
Cohesion: 0.20
Nodes (7): PerformanceEvent, PerformanceVoice, Ison, Melody, RationalBeat, Denominator, Numerator

### Community 118 - "Program.Main"
Cohesion: 0.27
Nodes (3): CatalogLoader, FontProfileLoader, Program

### Community 119 - "MinimalPlaybackHint"
Cohesion: 0.20
Nodes (7): MinimalPlaybackHint, BeatsDelta, DurationDivisor, IsonPitch, Notes, StepDelta, StepSequence

### Community 120 - "NeumePaletteGroup"
Cohesion: 0.25
Nodes (8): NeumePaletteGroup, Fthora, IntervalBase, IntervalCompound, Martyria, MeasureAndBreath, QualitySign, TimeSign

### Community 121 - "BookDocument"
Cohesion: 0.08
Nodes (24): Context verificat, Scop, Task: S05.1 — Serializare versionată (`.psbook`: `document.json`, `manifest.json`, resurse), BookDocument, Assets, Blocks, DocumentId, Metadata (+16 more)

### Community 122 - "Task: S02.6 — Clipboard intern"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S02.6 — Clipboard intern

### Community 123 - "EzReference"
Cohesion: 0.22
Nodes (6): EzReference, Character, CharCode, ContextualChars, SubFontId, VerifiedInProbe

### Community 124 - "PageLayout"
Cohesion: 0.22
Nodes (6): SizePt, Empty, PageLayout, Lines, PageIndex, SizePt

### Community 125 - "FreeTextStyleModel"
Cohesion: 0.08
Nodes (18): ActiveTextStyle, FreeTextStyleModel, BodyStyleId, DefaultColorPresets, DefaultStylePresets, EmphasisStyleId, HeadingStyleId, RubricStyleId (+10 more)

### Community 126 - "PageSettings"
Cohesion: 0.15
Nodes (12): PageSettings, BottomMarginPt, DefaultA4, FooterTemplate, HeaderTemplate, HeightPt, InnerMarginPt, MirrorMargins (+4 more)

### Community 127 - "SingleLineLayoutEngine.LayoutParagraph"
Cohesion: 0.19
Nodes (7): Obiectiv observabil, HarfBuzzNotationGlyphMetricsProvider, INotationGlyphMetricsProvider, ClusterGoldenTests, GeometricGoldenHelper, HeadlessPngRenderTests, MixedRowGoldenTests

### Community 128 - "DocumentRevision"
Cohesion: 0.07
Nodes (19): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.4 — Tranzacții de editare (`DocumentReducer` + `EC01–EC09`), Context verificat, Criterii de acceptare, Scop (+11 more)

### Community 130 - "ShapedTextResult"
Cohesion: 0.20
Nodes (9): Context verificat, Context verificat, ITextShaper, ResolvedFontRef, ShapedTextResult, BoundingBoxPt, Glyphs, GraphemeToFirstGlyphIndex (+1 more)

### Community 131 - "ProbeDisplayList"
Cohesion: 0.11
Nodes (14): Pași, LicensingMetadata, NotationFontProfile, ProfileLoader, ProfileMetrics, MeasuredInlineItem, PositionedGlyphRun, ProbeSummary (+6 more)

### Community 132 - "SubFontDescriptor"
Cohesion: 0.08
Nodes (23): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, AscenderUnits, BaselineShiftEm, CmapMode (+15 more)

### Community 135 - "SubFontRole"
Cohesion: 0.15
Nodes (12): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, SubFontRole, Fthora, Ison (+4 more)

### Community 136 - "MusicStyle"
Cohesion: 0.20
Nodes (9): MusicStyle, ClusterGapEm, FontProfileId, FontSizePt, Id, LyricsTextStyleId, Name, PrimaryColorHex (+1 more)

### Community 137 - "ManifestAssetEntry"
Cohesion: 0.22
Nodes (8): ManifestAssetEntry, AssetId, ByteLength, DisplayName, Kind, MediaType, RelativePath, Sha256

### Community 138 - "NotationFontProfile"
Cohesion: 0.10
Nodes (15): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos, NotationFontProfile, CompositionStrategy, DisplayName, Licensing (+7 more)

### Community 139 - "Task: S02.1 — Tipurile de document (strict imutabile)"
Cohesion: 0.17
Nodes (10): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S02.1 — Tipurile de document (strict imutabile), Context verificat, Criterii de acceptare, Scop (+2 more)

### Community 141 - "HarfBuzzTextShaper"
Cohesion: 0.08
Nodes (12): Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.2 — Text shaping (HarfBuzz), HarfBuzzTextShaper, CacheEntry, ILoadedFontProvider, ShapingCacheStatistics (+4 more)

### Community 143 - "BlockId"
Cohesion: 0.05
Nodes (46): Criterii de acceptare, CaretPosition, Affinity, BlockId, Boundary, GraphemeOffset, InlineId, InlineBoundary (+38 more)

### Community 145 - "MusicSection"
Cohesion: 0.13
Nodes (13): Context verificat, Criterii de acceptare, Scop, Task: S04.4 — Ison Mode, MusicSection, DefaultFontProfileId, DefaultMusicStyleId, Id (+5 more)

### Community 146 - "ProjectPackage"
Cohesion: 0.22
Nodes (5): ProjectPackage, Assets, Document, Manifest, PreviewPng

### Community 147 - "DocumentMetadata"
Cohesion: 0.25
Nodes (8): DocumentMetadata, Author, Composer, Empty, Notes, PrimaryLanguage, Subtitle, Title

### Community 148 - "INotationMetrics.Measure"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S03.3 — Compoziție de cluster + Golden Tests geometrice

### Community 149 - "ParagraphStyle"
Cohesion: 0.12
Nodes (15): ParagraphAlignment, Center, Justify, Left, Right, ParagraphStyle, Alignment, DefaultMusicStyleId (+7 more)

### Community 150 - "MeasuredClusterResult"
Cohesion: 0.17
Nodes (10): MeasuredClusterResult, AdvanceWidthPt, CombinedBoundsPt, Glyphs, IsonAnchorPt, LeftOverhangPt, LyricsAnchorPt, NeumeBoundsPt (+2 more)

### Community 151 - "ResolvedNotationProfile"
Cohesion: 0.07
Nodes (28): Criterii de acceptare, Obiectiv observabil, Scop, Task: S03.1 — Resolver de fonturi, LoadedProfileEntry, HashVerificationStatus, FileMissing, Mismatch (+20 more)

### Community 152 - "Obiectiv observabil"
Cohesion: 0.25
Nodes (3): Obiectiv observabil, DiagnosticCodes, PsbookArchiveSerializer

### Community 153 - "Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0)"
Cohesion: 0.29
Nodes (6): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0)

### Community 154 - "xunit"
Cohesion: 0.17
Nodes (8): ByzWrite.UnitTests.Editing, ByzWrite.Core.Catalog, ByzWrite.UnitTests.Contracts, ByzWrite.UnitTests.Fixtures, ByzWrite.UnitTests.Documents, ByzWrite.UnitTests.Catalog, ByzWrite.UnitTests.Validation, ByzWrite.UnitTests.TestDoubles

### Community 155 - "ProjectAssetPayload"
Cohesion: 0.17
Nodes (7): ProjectAssetPayload, AssetId, ByteLength, Content, MediaType, RelativePath, Sha256

### Community 156 - "ClusterComposerTests.CreateTestProfile"
Cohesion: 0.07
Nodes (26): GlyphRef, CharCode, CharHex, GlyphId, Sequence, SubFontId, LicensingMetadata, AllowDocumentEmbedding (+18 more)

### Community 157 - "EditorInputDispatchOutcome"
Cohesion: 0.25
Nodes (7): EditorInputDispatchOutcome, DeferredAltGr, DeferredToIme, Handled, RejectedWithDiagnostic, Unhandled, EditorInputDispatchResult

### Community 158 - "Task: S00.5 — Input și taste"
Cohesion: 0.29
Nodes (6): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.5 — Input și taste

### Community 160 - "LayoutSnapshot"
Cohesion: 0.29
Nodes (6): LayoutSnapshot, Diagnostics, FontProfileVersions, HitTestIndex, Pages, Revision

### Community 161 - "Task: S01.3 — Composition root și servicii"
Cohesion: 0.33
Nodes (5): Context verificat, Criterii de acceptare, Scop, Task: S01.3 — Composition root și servicii, CompositionRoot

### Community 162 - "Task: S01.2 — Fereastra aplicației"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S01.2 — Fereastra aplicației

### Community 163 - "VisualOverrides"
Cohesion: 0.18
Nodes (8): VisualOverrides, BaseOffsetEm, ComponentOverrides, ExtraSpaceAfterEm, ExtraSpaceBeforeEm, IsonOffsetEm, LyricsOffsetEm, None

### Community 164 - "MusicContextChangeKind"
Cohesion: 0.33
Nodes (6): MusicContextChangeKind, ExplicitContext, PitchReset, ScaleChange, SectionStart, TempoChange

### Community 165 - "Task: S04.2 — Neume Mode"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S04.2 — Neume Mode

### Community 167 - "LyricsNavigationOutcome"
Cohesion: 0.50
Nodes (4): LyricsNavigationOutcome, Moved, NoClusterInSection, ReachedEndOfSection

### Community 168 - "SkiaDisplayListRenderer.DrawLine"
Cohesion: 0.21
Nodes (4): SkiaLinePreviewPainter, ILinePreviewPainter, LineRenderOptions, SkiaDisplayListRenderer

### Community 169 - "LoadedFontHandle"
Cohesion: 0.11
Nodes (11): FontBinaryInspector, LoadedFontHandle, CacheKey, CmapMode, HbFace, HbFont, Identity, ScaleFactor (+3 more)

### Community 170 - "ImmutableArrayEquality.Normalize"
Cohesion: 0.08
Nodes (8): ShortcutHint, Mode, Modifiers, PhysicalKey, Provisional, ImmutableArrayEquality, ImportAssetsOperation, Assets

### Community 171 - "LyricsAttachment"
Cohesion: 0.13
Nodes (12): SignComponent, AnchorRole, Id, SemanticRole, SignId, LyricsAttachment, Language, Text (+4 more)

### Community 172 - "VisualAdjustmentTarget"
Cohesion: 0.06
Nodes (32): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S04.6 — Selecție, clipboard și ajustări, PreviewDocument, LyricsEditState, BlockId (+24 more)

### Community 176 - "ContextualCondition"
Cohesion: 0.22
Nodes (6): ContextualCondition, AnchorRole, BaseSignIds, BaseWidthClass, PresentComponentSignIds, PreviousSignIds

### Community 178 - "Obiectiv observabil"
Cohesion: 0.27
Nodes (7): Obiectiv observabil, IsonNavigationOutcome, Moved, NoClusterInSection, ReachedEndOfSection, ReachedStartOfSection, IsonNavigationResult

### Community 180 - "Task: S04.3 — Lyrics Mode"
Cohesion: 0.50
Nodes (3): Context verificat, Scop, Task: S04.3 — Lyrics Mode

### Community 196 - "SelectionClipboardAdjustmentsTests.Visual_drag_on_ison_100_updates_escape_and_commit_never_changes_ison_pitch_and_does_not_shift_neighbors"
Cohesion: 0.15
Nodes (5): StubFontResolver, LoadDiagnostics, StubGlyphMetrics, FakeFontResolver, LoadDiagnostics

## Knowledge Gaps
- **1205 isolated node(s):** `None`, `F9`, `F10`, `F11`, `F12` (+1200 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1744 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **23 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Status implementare — ByzWrite` connect `InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure` to `DocumentRevision`, `SingleLineLayoutEngine.LayoutParagraph`, `Task: S02.1 — Tipurile de document (strict imutabile)`, `ArchitectureTests`, `HarfBuzzTextShaper`, `BlockId`, `MusicSection`, `Diagnostic`, `ProbeDisplayList`, `Obiectiv observabil`, `Regex`, `LinePreviewControl`, `NotationCatalog`, `InlineNode`, `LayoutSnapshot`, `Task: S01.3 — Composition root și servicii`, `NeumeCluster`, `ShapedTextMetrics.GetCaretXPt`, `SkiaDisplayListRenderer.DrawLine`, `UiStrings`, `LoadedFontHandle`, `PerformanceTimeline`, `VisualAdjustmentTarget`, `EditorSession`, `NeumeKeyMap`, `ClusterComposer.Compose`, `UndoData`, `Diagnostic.Error`, `EditorInputController`, `FontProfileId`, `IsonKeyMap`, `MusicSectionId`, `BackendRuntimeInfo`, `BookDocument`, `DefaultFontResolver`, `CatalogIssue`, `EditorShortcutMap`, `LineFragment`, `CaretPosition.AfterInline`, `PsbookProjectStore.SavePackageAsync`, `EditorSurfaceControl`, `InputProbeController.HandleKeyDown`, `ChangeSet`, `LyricsOverlayRenderer`, `EditorSession`, `ImmutableArrayEquality.Normalize`, `ProjectManifest`, `ProjectManifestJsonCodec.ParseManifest`, `EditorTextInputMethodClient`, `DisplayGlyphRun`, `BookDocument`, `FreeTextStyleModel`, `SingleLineLayoutEngine.LayoutParagraph`?**
  _High betweenness centrality (0.113) - this node is a cross-community bridge._
- **Are the 50 inferred relationships involving `EditorSession` (e.g. with `Obiectiv observabil` and `Obiectiv observabil`) actually correct?**
  _`EditorSession` has 50 INFERRED edges - model-reasoned connections that need verification._
- **What connects `None`, `F9`, `F10` to the rest of the system?**
  _1205 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Stage 11 — Recunoaștere AI: evaluare și alegerea abordării` be split into smaller, more focused modules?**
  _Cohesion score 0.09090909090909091 - nodes in this community are weakly interconnected._
- **Why does `MainViewModel` connect `MainViewModel` to `SingleLineLayoutEngine.LayoutParagraph`, `MainWindow`, `MusicSection`, `LoadedFont`, `InlineNode`, `VisualAdjustmentTarget`, `EditorSession`, `RelayCommand`, `Obiectiv observabil`, `InfrastructureServiceCollectionExtensions.AddByzWriteInfrastructure`, `EditorInputController`, `ImmutableArray`, `MainViewModel.MainViewModel`, `IsonKeyMap`, `CompositionRoot.BuildServiceProvider`, `EditorShellController`, `BackendRuntimeInfo`, `EditorShortcutMap`, `ByzWrite.Application.Editing`, `LineFragment`, `CaretPosition.AfterInline`, `EditorSession`, `FreeTextStyleModel`?**
  _High betweenness centrality (0.086) - this node is a cross-community bridge._
- **Are the 11 inferred relationships involving `MainViewModel` (e.g. with `Obiectiv observabil` and `Obiectiv observabil`) actually correct?**
  _`MainViewModel` has 11 INFERRED edges - model-reasoned connections that need verification._
- **Should `Stage 05 — Salvare, recuperare și proiecte portabile` be split into smaller, more focused modules?**
  _Cohesion score 0.1 - nodes in this community are weakly interconnected._