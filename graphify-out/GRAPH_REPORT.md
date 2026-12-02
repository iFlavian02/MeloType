# Graph Report - ByzWrite  (2026-12-03)

## Corpus Check
- 140 files · ~95,163 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 22 file(s) not represented in the graph (top: .axaml 6, .TTF 4, .props 4)

## Summary
- 1444 nodes · 2714 edges · 90 communities (74 shown, 16 thin omitted)
- Extraction: 91% EXTRACTED · 9% INFERRED · 0% AMBIGUOUS · INFERRED: 236 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `84ba2ddd`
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
- DisplayListDrawOp
- GEMINI.md — ByzWrite Project Instructions
- Cerințe, jaloane și criterii de acceptare — ByzWrite
- Stage 00 — Exemple, riscuri și decizii verificabile
- 2. Reguli anti-drift și protocol de implementare
- Arhitectură — ByzWrite
- Modelul documentului — ByzWrite
- edge-cases.md
- OperationId
- Task: S00.2 — Probă de fonturi, compunere psaltică și text
- LoadedFont
- EditorMode
- DualToneAudioProbe.cs
- ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio
- font-probe/Models/FontProfileModels.cs
- ArchitectureTests.cs
- Regex
- EditorInputSurface
- ByzWrite.sln
- BackendRuntimeInfo
- InputProbeController.HandleKeyDown
- DisplayListControl
- MainWindow
- LoadedFont
- 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)
- Result
- InputModels.cs
- MainWindowShellTests.cs
- PlacementMode
- InputProbeController.HandleKeyDown
- Fact
- UiStrings
- FontProbe.csproj
- 3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)
- IBackendRuntimeRegistry
- ByzWrite — S00.5 Input, Modes & IME Probe
- PlatformProbe.csproj
- IssueOwner
- IssueSeverity
- DisplaySupportStatus
- CatalogModels.cs
- catalog-probe/Models/FontProfileModels.cs
- ByzWrite.Application.Editing
- ClusterComposer.Compose
- Diagnostic
- IFileSystemService
- SignCategory
- AnchorRole
- CatalogProbe.csproj
- Program.BuildAvaloniaApp
- SubFontRole
- avalonia_controls
- ByzWrite.Spikes.FontProbe.Models
- Task: S00.5 — Input și taste
- ByzWrite — `CatalogProbe` (`S00.6`)
- MainWindowShellTests.MainWindow_renders_all_menus_empty_document_area_and_collapsible_side_panel
- MainViewModel
- Obiectiv observabil
- EditorShellState
- SemanticRole
- EditorMode
- ByzWrite.Application.Logging
- OperationId
- ClusterComposer.Compose
- ProbeDisplayList
- Task: S01.4 — CI Windows și macOS (build + teste headless)
- EditorShellController
- ViewLocator
- ProbeTextInputMethodClient
- ByzWrite.Desktop.csproj
- ByzWrite.UnitTests.csproj
- ByzWrite.IntegrationTests.csproj
- system_collections_immutable
- InputProbe.csproj

## God Nodes (most connected - your core abstractions)
1. `InputProbeController` - 70 edges
2. `UiStrings` - 55 edges
3. `MainViewModel` - 36 edges
4. `Diagnostic` - 30 edges
5. `LoadedFont` - 29 edges
6. `LoadedFont` - 27 edges
7. `OperationId` - 23 edges
8. `BackendRuntimeInfo` - 23 edges
9. `ProbeDisplayList` - 22 edges
10. `Result` - 20 edges

## Surprising Connections (you probably didn't know these)
- `Obiectiv observabil` --references--> `NotationCatalog`  [INFERRED]
  docs/tasks/S00.6.md → spikes/catalog-probe/Models/CatalogModels.cs
- `7. Evaluarea Porții Stage 00 (`M0`)` --references--> `ProbeDisplayList`  [INFERRED]
  docs/notation-catalog.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.2.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Obiectiv observabil` --references--> `EditorShellController`  [INFERRED]
  docs/tasks/S01.2.md → src/ByzWrite.Application/Editing/EditorShellController.cs
- `Obiectiv observabil` --references--> `EditorShellController`  [INFERRED]
  docs/tasks/S01.3.md → src/ByzWrite.Application/Editing/EditorShellController.cs

## Import Cycles
- None detected.

## Communities (90 total, 16 thin omitted)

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
Nodes (16): App, InputProbeController, ActiveNodeIndex, ActiveParagraphIndex, DocumentRevision, EventLog, IsComposing, Mode (+8 more)

### Community 5 - "Stage 02 — Model semantic, contracte și Undo/Redo"
Cohesion: 0.14
Nodes (13): S01.1 — Soluție, reguli de build și teste de arhitectură, S01.2 — Fereastra aplicației, S01.3 — Composition root și servicii, S01.4 — CI Windows și macOS (build + teste headless), S02.1 — Tipurile de document (strict imutabile), S02.2 — Catalog și validatori, S02.3 — Contracte C#/JSON, S02.4 — Tranzacții de editare (+5 more)

### Community 6 - "inspect_ez_fonts.py"
Cohesion: 0.22
Nodes (5): extract_cmap(), get_glyph_bbox(), get_name_record(), inspect_font(), main()

### Community 7 - "Stage 08 — Audiție instrumentală de bază"
Cohesion: 0.14
Nodes (13): S08.1 — Interpretare minimă, S08.2 — Sinteză PCM și două voci, S08.3 — Transport și highlight, S08.4 — Play from neume, S08.5 — Dispozitive și editare în timpul audiției, S09.1 — Specificația muzicală, S09.2 — Profiluri de scară și stare, S09.3 — Mărturii și ftorale (+5 more)

### Community 8 - "Stage 13 — Performanță, robustețe și consistență"
Cohesion: 0.14
Nodes (13): S13.1 — Benchmark reprezentativ, S13.2 — Optimizări măsurate, S13.3 — Recuperare și concurență, S13.4 — Platforme, tastatură și accesibilitate, S13.5 — Pilot cu cărți reale, S14.1 — Pachete desktop, S14.2 — Semnare și distribuire, S14.3 — Testul final înghețat (+5 more)

### Community 9 - "3. Politici și algoritmi"
Cohesion: 0.22
Nodes (8): 1. Contracte între module, 2. Tipuri comune, 3.1 Layout, 3.2 Audiție și pornire din mijloc, 3.3 AI, 3.4 Persistență, 3. Politici și algoritmi, Contracte și politici de execuție — ByzWrite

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

### Community 18 - "OperationId"
Cohesion: 0.15
Nodes (8): Criterii de acceptare, Status implementare — ByzWrite, IOperationLogger, OperationId, CompositionRoot, StubOperationLogger, NullOperationLogger, Instance

### Community 19 - "Task: S00.2 — Probă de fonturi, compunere psaltică și text"
Cohesion: 0.22
Nodes (8): Comenzi de verificare, Constrângeri tehnice critice (din `ez-glyph-dump.json`), Context verificat, Criterii de acceptare, Obiectiv observabil, Raport final, Scop, Task: S00.2 — Probă de fonturi, compunere psaltică și text

### Community 20 - "LoadedFont"
Cohesion: 0.11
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

### Community 24 - "font-probe/Models/FontProfileModels.cs"
Cohesion: 0.07
Nodes (27): Pași, FontProfileLoader, CmapMode, LegacyAscii, SymbolPua, Unicode, CompositionStrategy, GeometricAnchors (+19 more)

### Community 25 - "ArchitectureTests.cs"
Cohesion: 0.12
Nodes (10): ByzWrite.Infrastructure, ByzWrite.IntegrationTests, ByzWrite.UnitTests.Architecture, ByzWrite.Playback, ByzWrite.Layout, ByzWrite.Application, ApplicationAssemblyMarker, InfrastructureAssemblyMarker (+2 more)

### Community 26 - "Regex"
Cohesion: 0.23
Nodes (3): CatalogValidator, ProfileValidator, LogSanitizer

### Community 28 - "ByzWrite.sln"
Cohesion: 0.25
Nodes (6): Microsoft.NET.Sdk, Avalonia.Headless.XUnit, Microsoft.NET.Test.Sdk, xunit.runner.visualstudio, xunit.v3, Microsoft.NET.Sdk

### Community 31 - "DisplayListControl"
Cohesion: 0.20
Nodes (7): ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe, Chosen Composition Strategy: `GeometricAnchors`, Commands, Observations for `S00.4` (Platform Dependencies), Platform Verification Status, DisplayListControl, DisplayList

### Community 33 - "LoadedFont"
Cohesion: 0.07
Nodes (17): Program, FontLoader, TextFont, LoadedFont, ActualSha256, CmapMode, FamilyName, FilePath (+9 more)

### Community 34 - "4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)"
Cohesion: 0.20
Nodes (9): 2. Arhitectura de input în Avalonia (`S3`, `S04.1`, `S04.5`), 3. Diferențe de platformă: Windows vs. macOS (`R01`, `S00.5`), 4.1 `Neume Mode` (`F9`), 4.2 `Ison Mode` (`F10`), 4.3 `Free Text Mode` (`F11` — confirmat), 4.4 `Lyrics Mode` (`F12`), 4.5 Scurtături globale și navigare, 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`) (+1 more)

### Community 35 - "Result"
Cohesion: 0.07
Nodes (17): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.1 — Soluție, reguli de build și teste de arhitectură, DiagnosticSeverity, Error (+9 more)

### Community 36 - "InputModels.cs"
Cohesion: 0.19
Nodes (6): ByzWrite.Spikes.InputProbe.Models, IProbeNode, Id, ProbeNeumeNode, ProbeParagraph, ProbeTextNode

### Community 37 - "MainWindowShellTests.cs"
Cohesion: 0.26
Nodes (5): ByzWrite.Desktop.Views, ByzWrite.DesktopTests.Stubs, ByzWrite.DesktopTests, ByzWrite.Desktop.Composition, ByzWrite.IntegrationTests.Composition

### Community 38 - "PlacementMode"
Cohesion: 0.33
Nodes (6): PlacementMode, Advance, AnchorToBase, BackstrikeFromBaseEnd, BackstrikeFromBaseOrigin, OpenTypeMark

### Community 39 - "InputProbeController.HandleKeyDown"
Cohesion: 0.36
Nodes (3): HeadlessProbeRunner, InputProbeReport, ScenarioResult

### Community 40 - "Fact"
Cohesion: 0.16
Nodes (3): IntegrationSmokeTests, ArchitectureRuleValidator, ArchitectureTests

### Community 41 - "UiStrings"
Cohesion: 0.07
Nodes (53): Context verificat, Criterii de acceptare, Scop, Task: S01.2 — Fereastra aplicației, UiStrings, AppTitle, DocumentStatusNone, EmptyDocumentModeHintPrefix (+45 more)

### Community 42 - "FontProbe.csproj"
Cohesion: 0.25
Nodes (7): net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4), Avalonia.Themes.Fluent (12.1.4), HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 43 - "3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)"
Cohesion: 0.12
Nodes (16): 1. Legenda statusului pe 4 axe, 2. Corecturi de denumire față de proba experimentală `S00.2`, 3.1 Semne de interval de bază (`IntervalBase` — 10 semne), 3.2 Semne de interval compuse (`IntervalCompound` — 6 semne), 3.3 Semne temporale (`TimeSign` — 7 semne), 3.4 Semne calitative (`QualitySign` — 5 semne), 3.5 Ftorale (`Fthora` — 4 semne), 3.6 Mărturii (`Martyria` — 7 semne) (+8 more)

### Community 44 - "IBackendRuntimeRegistry"
Cohesion: 0.33
Nodes (4): IBackendRuntimeRegistry, CompositionRootTests, StubAudioBackendService, StubBackendRuntimeRegistry

### Community 45 - "ByzWrite — S00.5 Input, Modes & IME Probe"
Cohesion: 0.40
Nodes (4): ByzWrite — S00.5 Input, Modes & IME Probe, Checklist verificare manuală (Windows / macOS), Rulare Headless (verificare automată), Rulare Interactivă (Desktop)

### Community 46 - "PlatformProbe.csproj"
Cohesion: 0.17
Nodes (11): HarfBuzzSharp, Microsoft.Extensions.DependencyInjection.Abstractions, Microsoft.Extensions.Logging.Abstractions, PDFtoImage, SkiaSharp, SoundFlow, net10.0, HarfBuzzSharp (8.3.1.3) (+3 more)

### Community 47 - "IssueOwner"
Cohesion: 0.50
Nodes (4): IssueOwner, Author, Engineering, Joint

### Community 48 - "IssueSeverity"
Cohesion: 0.29
Nodes (7): IssueSeverity, BlockerForM0, Info, RequiredBeforeM5, RequiredBeforeS03, RequiredBeforeS09, RequiredBeforeS11

### Community 49 - "DisplaySupportStatus"
Cohesion: 0.10
Nodes (20): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, DisplaySupportStatus, MappedUnverified, Planned, Unsupported (+12 more)

### Community 50 - "CatalogModels.cs"
Cohesion: 0.13
Nodes (15): CatalogIssue, CatalogLoader, CatalogSignEntry, CatalogTier, ExtendedPlanned, MinimalVertical, CompatibilityRules, EzReference (+7 more)

### Community 51 - "catalog-probe/Models/FontProfileModels.cs"
Cohesion: 0.07
Nodes (28): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, ColorRole, Accent, PrimaryInk, RubricRed (+20 more)

### Community 52 - "ByzWrite.Application.Editing"
Cohesion: 0.17
Nodes (6): ByzWrite.UnitTests.Editing, ByzWrite.Desktop.Resources, ByzWrite.Application.Editing, ByzWrite.Desktop.ViewModels, ByzWrite.UnitTests.TestDoubles, ViewModelBase

### Community 53 - "ClusterComposer.Compose"
Cohesion: 0.16
Nodes (9): GuideLine, MeasuredInlineItem, PositionedGlyphRun, ProbeSummary, ComponentSpec, ComposedCluster, ProbeClusterSpec, ProbeSceneBuilder (+1 more)

### Community 54 - "Diagnostic"
Cohesion: 0.12
Nodes (7): Diagnostic, Code, Message, Severity, SourceId, Result, ResultTests

### Community 55 - "IFileSystemService"
Cohesion: 0.27
Nodes (4): ByzWrite.Infrastructure.Storage, IFileSystemService, LocalFileSystemService, StubFileSystemService

### Community 56 - "SignCategory"
Cohesion: 0.18
Nodes (11): SignCategory, Accidental, Fthora, IntervalBase, IntervalCompound, IsonIndicator, Martyria, MeasureAndBreath (+3 more)

### Community 57 - "AnchorRole"
Cohesion: 0.12
Nodes (15): AnchorRole, Above, Below, BottomRight, Center, Ison, Left, Lyrics (+7 more)

### Community 58 - "CatalogProbe.csproj"
Cohesion: 0.40
Nodes (4): net10.0, HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 60 - "SubFontRole"
Cohesion: 0.15
Nodes (12): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, SubFontRole, Fthora, Ison (+4 more)

### Community 65 - "ByzWrite.Spikes.FontProbe.Models"
Cohesion: 0.05
Nodes (21): ByzWrite.Spikes.FontProbe, ByzWrite.Spikes.InputProbe, ByzWrite.Spikes.FontProbe.UI, ByzWrite.Spikes.FontProbe.Models, ByzWrite.Spikes.FontProbe.Rendering, ByzWrite.Spikes.CatalogProbe.Models, ByzWrite.Spikes.FontProbe.Export, ByzWrite.Spikes.InputProbe.UI (+13 more)

### Community 69 - "Task: S00.5 — Input și taste"
Cohesion: 0.29
Nodes (6): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.5 — Input și taste

### Community 74 - "MainWindowShellTests.MainWindow_renders_all_menus_empty_document_area_and_collapsible_side_panel"
Cohesion: 0.12
Nodes (6): App, Services, MainWindow, CompositionStartupTests, DesktopSmokeTests, MainWindowShellTests

### Community 75 - "MainViewModel"
Cohesion: 0.12
Nodes (15): MainViewModel, ActiveMode, ActiveModeDescription, ActiveModeLabel, ActiveModeStatusText, DocumentRevision, DocumentStatusText, HasOpenDocument (+7 more)

### Community 76 - "Obiectiv observabil"
Cohesion: 0.10
Nodes (20): ByzWrite.Infrastructure.Pdf, ByzWrite.Infrastructure.Audio, Context verificat, Obiectiv observabil, Scop, Task: S01.3 — Composition root și servicii, BackendRuntimeRegistry, IAudioBackendService (+12 more)

### Community 77 - "EditorShellState"
Cohesion: 0.19
Nodes (5): Obiectiv observabil, EditorShellState, Empty, IEditorShellController, CurrentState

### Community 78 - "SemanticRole"
Cohesion: 0.29
Nodes (7): SemanticRole, AttachedComponent, BaseNeume, IsonIndicator, MartyriaBase, MartyriaComponent, StandaloneMark

### Community 81 - "EditorMode"
Cohesion: 0.24
Nodes (6): EditorMode, FreeText, Ison, Lyrics, Neume, MainViewModelTests

### Community 82 - "ByzWrite.Application.Logging"
Cohesion: 0.23
Nodes (6): ByzWrite.Application.Logging, ByzWrite.Infrastructure.Fonts, ByzWrite.Infrastructure.Logging, ByzWrite.Infrastructure.DependencyInjection, ByzWrite.UnitTests.Logging, LogSanitizerTests

### Community 83 - "OperationId"
Cohesion: 0.20
Nodes (4): StructuredOperationLogger, StructuredOperationLoggerTests, InMemoryLogger, Entries

### Community 84 - "ClusterComposer.Compose"
Cohesion: 0.08
Nodes (27): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, AnchorRole, Above, Below, BottomRight (+19 more)

### Community 85 - "ProbeDisplayList"
Cohesion: 0.10
Nodes (14): Context verificat, Criterii de acceptare, Obiectiv observabil, Task: S00.4 — Alegerea dependențelor și probe PDF / Audio, Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil (+6 more)

### Community 86 - "Task: S01.4 — CI Windows și macOS (build + teste headless)"
Cohesion: 0.33
Nodes (5): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.4 — CI Windows și macOS (build + teste headless)

### Community 88 - "EditorShellController"
Cohesion: 0.24
Nodes (3): EditorShellController, CurrentState, EditorShellControllerTests

### Community 90 - "ProbeTextInputMethodClient"
Cohesion: 0.12
Nodes (8): Controller, ProbeTextInputMethodClient, CursorRectangle, Selection, SupportsPreedit, SupportsSurroundingText, SurroundingText, TextViewVisual

### Community 93 - "ByzWrite.Desktop.csproj"
Cohesion: 0.18
Nodes (10): Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, AvaloniaUI.DiagnosticsSupport, CommunityToolkit.Mvvm, Microsoft.Extensions.DependencyInjection, Microsoft.Extensions.Logging, Microsoft.Extensions.Logging.Console (+2 more)

### Community 94 - "ByzWrite.UnitTests.csproj"
Cohesion: 0.33
Nodes (5): NetArchTest.Rules, Microsoft.NET.Test.Sdk, xunit.runner.visualstudio, xunit.v3, Microsoft.NET.Sdk

### Community 95 - "ByzWrite.IntegrationTests.csproj"
Cohesion: 0.18
Nodes (8): Microsoft.NET.Sdk, Microsoft.NET.Sdk, Microsoft.NET.Sdk, Avalonia.Headless.XUnit, Microsoft.NET.Test.Sdk, xunit.runner.visualstudio, xunit.v3, Microsoft.NET.Sdk

### Community 97 - "system_collections_immutable"
Cohesion: 0.21
Nodes (5): ByzWrite.Application.Services, ByzWrite.Core.Results, ByzWrite.Infrastructure.Recognition, ByzWrite.UnitTests.Results, DefaultRecognitionBackendService

### Community 99 - "InputProbe.csproj"
Cohesion: 0.29
Nodes (6): Avalonia.Fonts.Inter, net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4), Avalonia.Themes.Fluent (12.1.4), Microsoft.NET.Sdk

## Knowledge Gaps
- **259 isolated node(s):** `Microsoft.NET.Sdk`, `Neume`, `Ison`, `FreeText`, `Lyrics` (+254 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 597 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **16 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `InputProbeController` connect `InputProbeController` to `MainWindow`, `LoadedFont`, `InputModels.cs`, `Task: S00.5 — Input și taste`, `InputProbeController.HandleKeyDown`, `Fact`, `EditorMode`, `ProbeTextInputMethodClient`, `EditorInputSurface`, `InputProbeController.HandleKeyDown`?**
  _High betweenness centrality (0.096) - this node is a cross-community bridge._
- **Are the 14 inferred relationships involving `InputProbeController` (e.g. with `Obiectiv observabil` and `App.App()`) actually correct?**
  _`InputProbeController` has 14 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Microsoft.NET.Sdk`, `Neume`, `Ison` to the rest of the system?**
  _259 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Stage 11 — Recunoaștere AI: evaluare și alegerea abordării` be split into smaller, more focused modules?**
  _Cohesion score 0.09090909090909091 - nodes in this community are weakly interconnected._
- **Why does `MainViewModel` connect `MainViewModel` to `MainWindowShellTests.MainWindow_renders_all_menus_empty_document_area_and_collapsible_side_panel`, `Obiectiv observabil`, `EditorShellState`, `IBackendRuntimeRegistry`, `EditorMode`, `CatalogModels.cs`, `OperationId`, `LoadedFont`, `ByzWrite.Application.Editing`, `EditorShellController`, `BackendRuntimeInfo`?**
  _High betweenness centrality (0.082) - this node is a cross-community bridge._
- **Are the 2 inferred relationships involving `UiStrings` (e.g. with `Criterii de acceptare` and `Status implementare — ByzWrite`) actually correct?**
  _`UiStrings` has 2 INFERRED edges - model-reasoned connections that need verification._
- **Should `Stage 05 — Salvare, recuperare și proiecte portabile` be split into smaller, more focused modules?**
  _Cohesion score 0.1 - nodes in this community are weakly interconnected._