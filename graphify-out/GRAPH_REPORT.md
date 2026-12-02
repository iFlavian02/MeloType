# Graph Report - ByzWrite  (2026-12-03)

## Corpus Check
- 138 files · ~94,704 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 22 file(s) not represented in the graph (top: .axaml 6, .TTF 4, .props 4)

## Summary
- 1410 nodes · 2676 edges · 104 communities (87 shown, 17 thin omitted)
- Extraction: 91% EXTRACTED · 9% INFERRED · 0% AMBIGUOUS · INFERRED: 233 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `a5880ff7`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Stage 11 — Recunoaștere AI: evaluare și alegerea abordării
- Stage 05 — Salvare, recuperare și proiecte portabile
- ViewModelBase.cs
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
- ByzWrite.Application.Editing
- Task: S00.2 — Probă de fonturi, compunere psaltică și text
- LoadedFont
- EditorMode
- DualToneAudioProbe.cs
- ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio
- NotationFontProfile
- ArchitectureTests.cs
- Regex
- ProbeTextInputMethodClient
- ByzWrite.sln
- SubFontRole
- Task: S00.4 — Alegerea dependențelor și probe PDF / Audio
- DisplayListControl
- MainWindow
- LoadedFont
- 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)
- Result
- InputModels.cs
- AnchorRole
- font-probe/Models/FontProfileModels.cs
- InputProbeController.HandleKeyDown
- Fact
- UiStrings
- FontProbe.csproj
- 3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)
- Program.Main
- ByzWrite — S00.5 Input, Modes & IME Probe
- PlatformProbe.csproj
- CatalogIssue
- IssueSeverity
- DisplaySupportStatus
- CatalogModels.cs
- catalog-probe/Models/FontProfileModels.cs
- ProbeSceneBuilder.Build
- PositionedGlyphRun
- Diagnostic
- Task: S01.1 — Soluție, reguli de build și teste de arhitectură
- SignCategory
- AnchorRole
- CatalogProbe.csproj
- SpecimenRenderer.cs
- SubFontRole
- CompositionStrategy
- CmapMode
- PlacementMode
- EditingSupportStatus
- avalonia
- AdvancePolicy
- ColorRole
- WidthClass
- DisplayListControl.cs
- CoordinateUnit
- ByzWrite — `CatalogProbe` (`S00.6`)
- system_collections_immutable
- MainWindowShellTests.cs
- MainWindowShellTests.MainWindow_renders_all_menus_empty_document_area_and_collapsible_side_panel
- MainViewModel
- BackendRuntimeInfo
- EditorShellState
- SemanticRole
- DisplaySupportStatus
- EditorMode
- byzwrite_core_results
- OperationId
- ClusterComposer.Compose
- ProbeDisplayList
- Program.Main
- Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0)
- EditorShellController
- StructuredOperationLogger
- InputProbeController.Log
- PdfRasterProbe.cs
- CompositionRoot.BuildServiceProvider
- ByzWrite.Desktop.csproj
- ByzWrite.UnitTests.csproj
- ByzWrite.IntegrationTests.csproj
- ArchitectureTests.cs
- ByzWrite.Core.Results
- InMemoryLogger
- InputProbe.csproj
- ByzWrite — Corpus și Fixtures (`S00.1`)
- Task: S01.1 — Soluție, reguli de build și teste de arhitectură
- Program

## God Nodes (most connected - your core abstractions)
1. `InputProbeController` - 70 edges
2. `UiStrings` - 55 edges
3. `MainViewModel` - 36 edges
4. `LoadedFont` - 29 edges
5. `LoadedFont` - 27 edges
6. `OperationId` - 23 edges
7. `BackendRuntimeInfo` - 23 edges
8. `ProbeDisplayList` - 22 edges
9. `ProbeTextInputMethodClient` - 20 edges
10. `ByzWrite.Application.Services` - 19 edges

## Surprising Connections (you probably didn't know these)
- `7. Evaluarea Porții Stage 00 (`M0`)` --references--> `ProbeDisplayList`  [INFERRED]
  docs/notation-catalog.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.2.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.4.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.6.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Criterii de acceptare` --references--> `UiStrings`  [INFERRED]
  docs/tasks/S01.2.md → src/ByzWrite.Desktop/Resources/UiStrings.cs

## Import Cycles
- None detected.

## Communities (104 total, 17 thin omitted)

### Community 0 - "Stage 11 — Recunoaștere AI: evaluare și alegerea abordării"
Cohesion: 0.09
Nodes (21): S10.1 — Vizualizator PDF, S10.2 — Fotografii și snip-uri, S10.3 — Coordonatele selecției, S10.4 — Pregătirea imaginii, S10.5 — Cererea și bookmarkul, S11.1 — Dataset și protocol, S11.2 — Ground truth structurat, S11.3 — Baseline multimodal (+13 more)

### Community 1 - "Stage 05 — Salvare, recuperare și proiecte portabile"
Cohesion: 0.10
Nodes (19): S05.1 — Serializare versionată, S05.2 — Save/Open/Save As, S05.3 — Migrații și validarea arhivei, S05.4 — Autosave și recovery, S05.5 — Resurse și fonturi lipsă, S06.1 — Ruperea rândurilor, S06.2 — Paginare A4, S06.3 — Pagini virtualizate (+11 more)

### Community 3 - "Stage 04 — Editor interactiv și cele patru moduri"
Cohesion: 0.13
Nodes (14): S03.1 — Resolver de fonturi, S03.2 — Text shaping (HarfBuzz), S03.3 — Compoziție de cluster + Golden Tests geometrice, S03.4 — Rând mixt și spațiere + Golden Tests, S03.5 — Preview, hit-test și randare headless PNG, S04.1 — Controller de input și caret, S04.2 — Neume Mode, S04.3 — Lyrics Mode (+6 more)

### Community 4 - "InputProbeController"
Cohesion: 0.09
Nodes (17): App, InputProbeController, ActiveNodeIndex, ActiveParagraphIndex, DocumentRevision, EventLog, IsComposing, Mode (+9 more)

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

### Community 18 - "ByzWrite.Application.Editing"
Cohesion: 0.16
Nodes (4): ByzWrite.UnitTests.Editing, ByzWrite.Desktop.Resources, ByzWrite.Application.Editing, ByzWrite.UnitTests.TestDoubles

### Community 19 - "Task: S00.2 — Probă de fonturi, compunere psaltică și text"
Cohesion: 0.17
Nodes (11): Comenzi de verificare, Constrângeri tehnice critice (din `ez-glyph-dump.json`), Context verificat, Criterii de acceptare, Obiectiv observabil, Pași, Raport final, Scop (+3 more)

### Community 20 - "LoadedFont"
Cohesion: 0.12
Nodes (12): FontRegistry, TextFont, LoadedFont, CmapMode, FamilyName, FilePath, FontId, HbFace (+4 more)

### Community 21 - "EditorMode"
Cohesion: 0.11
Nodes (15): ByzWrite.Spikes.InputProbe.Models, 1. Moduri de editare și comutare (`R02`, `R03`, `S00.5`), Reguli de paritate Toolbar ↔ Tastatură și `EC13`, Schema de scurtături remapabile (`ShortcutMap`), EditorMode, FreeText, Ison, Lyrics (+7 more)

### Community 23 - "ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio"
Cohesion: 0.20
Nodes (9): 1. Context, 2. Decision Summary, 3. Mandatory Invariant: Unified Shaping (Editor = PDF), 4. Exact APIs Consumed, 5. Native Assets & Supported Platforms Matrix, 6. Licensing Audit, 7. Rejected Alternatives, 8. Verification Evidence (+1 more)

### Community 24 - "NotationFontProfile"
Cohesion: 0.18
Nodes (7): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos, GlyphRef, NotationFontProfile, ProfileMetrics

### Community 25 - "ArchitectureTests.cs"
Cohesion: 0.12
Nodes (10): ByzWrite.Infrastructure, ByzWrite.IntegrationTests, ByzWrite.Playback, ByzWrite.Layout, ByzWrite.Application, ApplicationAssemblyMarker, InfrastructureAssemblyMarker, LayoutAssemblyMarker (+2 more)

### Community 26 - "Regex"
Cohesion: 0.23
Nodes (3): CatalogValidator, ProfileValidator, LogSanitizer

### Community 27 - "ProbeTextInputMethodClient"
Cohesion: 0.06
Nodes (15): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.5 — Input și taste, EditorInputSurface, Controller (+7 more)

### Community 28 - "ByzWrite.sln"
Cohesion: 0.19
Nodes (7): Microsoft.NET.Sdk, Microsoft.NET.Sdk, Avalonia.Headless.XUnit, Microsoft.NET.Test.Sdk, xunit.runner.visualstudio, xunit.v3, Microsoft.NET.Sdk

### Community 29 - "SubFontRole"
Cohesion: 0.15
Nodes (12): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, SubFontRole, Fthora, Ison (+4 more)

### Community 30 - "Task: S00.4 — Alegerea dependențelor și probe PDF / Audio"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Obiectiv observabil, Task: S00.4 — Alegerea dependențelor și probe PDF / Audio

### Community 31 - "DisplayListControl"
Cohesion: 0.20
Nodes (7): ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe, Chosen Composition Strategy: `GeometricAnchors`, Commands, Observations for `S00.4` (Platform Dependencies), Platform Verification Status, DisplayListControl, DisplayList

### Community 33 - "LoadedFont"
Cohesion: 0.07
Nodes (18): Program, ValidationSummary, FontLoader, TextFont, LoadedFont, ActualSha256, CmapMode, FamilyName (+10 more)

### Community 34 - "4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)"
Cohesion: 0.20
Nodes (9): 2. Arhitectura de input în Avalonia (`S3`, `S04.1`, `S04.5`), 3. Diferențe de platformă: Windows vs. macOS (`R01`, `S00.5`), 4.1 `Neume Mode` (`F9`), 4.2 `Ison Mode` (`F10`), 4.3 `Free Text Mode` (`F11` — confirmat), 4.4 `Lyrics Mode` (`F12`), 4.5 Scurtături globale și navigare, 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`) (+1 more)

### Community 35 - "Result"
Cohesion: 0.16
Nodes (6): Result, Result, Error, IsFailure, IsSuccess, Value

### Community 36 - "InputModels.cs"
Cohesion: 0.25
Nodes (5): IProbeNode, Id, ProbeNeumeNode, ProbeParagraph, ProbeTextNode

### Community 37 - "AnchorRole"
Cohesion: 0.20
Nodes (10): AnchorRole, Above, Below, BottomRight, Center, Ison, Left, Lyrics (+2 more)

### Community 38 - "font-probe/Models/FontProfileModels.cs"
Cohesion: 0.11
Nodes (17): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, ContextualCondition, ContextualVariantRule, CoordinatePoint, CoordinateUnit (+9 more)

### Community 39 - "InputProbeController.HandleKeyDown"
Cohesion: 0.36
Nodes (3): HeadlessProbeRunner, InputProbeReport, ScenarioResult

### Community 41 - "UiStrings"
Cohesion: 0.06
Nodes (55): Context verificat, Criterii de acceptare, Scop, Task: S01.3 — Composition root și servicii, Status implementare — ByzWrite, CompositionRoot, UiStrings, AppTitle (+47 more)

### Community 42 - "FontProbe.csproj"
Cohesion: 0.25
Nodes (7): net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4), Avalonia.Themes.Fluent (12.1.4), HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 43 - "3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)"
Cohesion: 0.12
Nodes (16): 1. Legenda statusului pe 4 axe, 2. Corecturi de denumire față de proba experimentală `S00.2`, 3.1 Semne de interval de bază (`IntervalBase` — 10 semne), 3.2 Semne de interval compuse (`IntervalCompound` — 6 semne), 3.3 Semne temporale (`TimeSign` — 7 semne), 3.4 Semne calitative (`QualitySign` — 5 semne), 3.5 Ftorale (`Fthora` — 4 semne), 3.6 Mărturii (`Martyria` — 7 semne) (+8 more)

### Community 45 - "ByzWrite — S00.5 Input, Modes & IME Probe"
Cohesion: 0.40
Nodes (4): ByzWrite — S00.5 Input, Modes & IME Probe, Checklist verificare manuală (Windows / macOS), Rulare Headless (verificare automată), Rulare Interactivă (Desktop)

### Community 46 - "PlatformProbe.csproj"
Cohesion: 0.17
Nodes (11): HarfBuzzSharp, Microsoft.Extensions.DependencyInjection.Abstractions, Microsoft.Extensions.Logging.Abstractions, PDFtoImage, SkiaSharp, SoundFlow, net10.0, HarfBuzzSharp (8.3.1.3) (+3 more)

### Community 47 - "CatalogIssue"
Cohesion: 0.20
Nodes (9): CatalogIssue, IssueOwner, Author, Engineering, Joint, IssueStatus, Deferred, Open (+1 more)

### Community 48 - "IssueSeverity"
Cohesion: 0.29
Nodes (7): IssueSeverity, BlockerForM0, Info, RequiredBeforeM5, RequiredBeforeS03, RequiredBeforeS09, RequiredBeforeS11

### Community 49 - "DisplaySupportStatus"
Cohesion: 0.18
Nodes (10): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, PlaybackSupportStatus, MinimalProfile, NotApplicable, PendingSpec (+2 more)

### Community 50 - "CatalogModels.cs"
Cohesion: 0.18
Nodes (8): CatalogSignEntry, CatalogTier, ExtendedPlanned, MinimalVertical, CompatibilityRules, EzReference, MinimalPlaybackHint, ShortcutHint

### Community 51 - "catalog-probe/Models/FontProfileModels.cs"
Cohesion: 0.24
Nodes (5): FontProfileLoader, LicensingMetadata, NotationFontProfile, ProfileMetrics, SignMapping

### Community 52 - "ProbeSceneBuilder.Build"
Cohesion: 0.44
Nodes (3): ComponentSpec, ProbeClusterSpec, ProbeSceneBuilder

### Community 53 - "PositionedGlyphRun"
Cohesion: 0.27
Nodes (3): PositionedGlyphRun, ComposedCluster, ShapedTextResult

### Community 54 - "Diagnostic"
Cohesion: 0.22
Nodes (5): Diagnostic, Code, Message, Severity, SourceId

### Community 55 - "Task: S01.1 — Soluție, reguli de build și teste de arhitectură"
Cohesion: 0.20
Nodes (7): Obiectiv observabil, DiagnosticSeverity, Error, Info, Warning, Unit, Value

### Community 56 - "SignCategory"
Cohesion: 0.18
Nodes (11): SignCategory, Accidental, Fthora, IntervalBase, IntervalCompound, IsonIndicator, Martyria, MeasureAndBreath (+3 more)

### Community 57 - "AnchorRole"
Cohesion: 0.20
Nodes (10): AnchorRole, Above, Below, BottomRight, Center, Ison, Left, Lyrics (+2 more)

### Community 58 - "CatalogProbe.csproj"
Cohesion: 0.40
Nodes (4): net10.0, HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 59 - "SpecimenRenderer.cs"
Cohesion: 0.21
Nodes (4): ByzWrite.Spikes.CatalogProbe.Models, ByzWrite.Spikes.FontProbe.Export, ByzWrite.Spikes.CatalogProbe, ByzWrite.Spikes.CatalogProbe.Services

### Community 60 - "SubFontRole"
Cohesion: 0.29
Nodes (7): SubFontRole, Fthora, Ison, LyricsText, Martyria, PrimaryNotation, Special

### Community 61 - "CompositionStrategy"
Cohesion: 0.50
Nodes (4): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos

### Community 62 - "CmapMode"
Cohesion: 0.33
Nodes (5): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor

### Community 63 - "PlacementMode"
Cohesion: 0.20
Nodes (8): ContextualVariantRule, GlyphRef, PlacementMode, Advance, AnchorToBase, BackstrikeFromBaseEnd, BackstrikeFromBaseOrigin, OpenTypeMark

### Community 64 - "EditingSupportStatus"
Cohesion: 0.40
Nodes (5): EditingSupportStatus, PendingSpec, Planned, Supported, Unsupported

### Community 65 - "avalonia"
Cohesion: 0.19
Nodes (5): ByzWrite.Spikes.InputProbe, ByzWrite.Desktop, ByzWrite.Spikes.InputProbe.UI, ByzWrite.Spikes.InputProbe.Services, Program

### Community 66 - "AdvancePolicy"
Cohesion: 0.50
Nodes (4): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance

### Community 67 - "ColorRole"
Cohesion: 0.50
Nodes (4): ColorRole, Accent, PrimaryInk, RubricRed

### Community 68 - "WidthClass"
Cohesion: 0.33
Nodes (5): ContextualCondition, WidthClass, Medium, Narrow, Wide

### Community 70 - "CoordinateUnit"
Cohesion: 0.40
Nodes (4): CoordinatePoint, CoordinateUnit, Em, Pt

### Community 72 - "system_collections_immutable"
Cohesion: 0.22
Nodes (4): ByzWrite.Spikes.FontProbe, ByzWrite.Spikes.FontProbe.Models, ByzWrite.Spikes.FontProbe.Rendering, ByzWrite.Spikes.FontProbe.Services

### Community 73 - "MainWindowShellTests.cs"
Cohesion: 0.26
Nodes (6): ByzWrite.Desktop.Views, ByzWrite.Desktop.ViewModels, ByzWrite.DesktopTests.Stubs, ByzWrite.DesktopTests, ByzWrite.Desktop.Composition, ByzWrite.IntegrationTests.Composition

### Community 74 - "MainWindowShellTests.MainWindow_renders_all_menus_empty_document_area_and_collapsible_side_panel"
Cohesion: 0.18
Nodes (4): MainWindow, CompositionStartupTests, DesktopSmokeTests, MainWindowShellTests

### Community 75 - "MainViewModel"
Cohesion: 0.12
Nodes (15): MainViewModel, ActiveMode, ActiveModeDescription, ActiveModeLabel, ActiveModeStatusText, DocumentRevision, DocumentStatusText, HasOpenDocument (+7 more)

### Community 76 - "BackendRuntimeInfo"
Cohesion: 0.05
Nodes (29): ByzWrite.Application.Services, ByzWrite.Infrastructure.Fonts, ByzWrite.Infrastructure.Audio, Obiectiv observabil, IOperationLogger, BackendRuntimeInfo, BackendRuntimeRegistry, IAudioBackendService (+21 more)

### Community 77 - "EditorShellState"
Cohesion: 0.13
Nodes (9): Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.2 — Fereastra aplicației, EditorShellState, Empty, IEditorShellController (+1 more)

### Community 78 - "SemanticRole"
Cohesion: 0.29
Nodes (7): SemanticRole, AttachedComponent, BaseNeume, IsonIndicator, MartyriaBase, MartyriaComponent, StandaloneMark

### Community 79 - "DisplaySupportStatus"
Cohesion: 0.40
Nodes (5): DisplaySupportStatus, MappedUnverified, Planned, Unsupported, Validated

### Community 81 - "EditorMode"
Cohesion: 0.19
Nodes (6): EditorMode, FreeText, Ison, Lyrics, Neume, MainViewModelTests

### Community 82 - "byzwrite_core_results"
Cohesion: 0.16
Nodes (8): ByzWrite.Application.Logging, ByzWrite.Infrastructure.Recognition, ByzWrite.Infrastructure.Logging, ByzWrite.Infrastructure.DependencyInjection, ByzWrite.UnitTests.Logging, ByzWrite.Infrastructure.Storage, InfrastructureServiceCollectionExtensions, LogSanitizerTests

### Community 83 - "OperationId"
Cohesion: 0.24
Nodes (3): OperationId, NullOperationLogger, Instance

### Community 84 - "ClusterComposer.Compose"
Cohesion: 0.18
Nodes (10): ColorRole, Accent, PrimaryInk, RubricRed, SignMapping, WidthClass, Medium, Narrow (+2 more)

### Community 85 - "ProbeDisplayList"
Cohesion: 0.24
Nodes (5): GuideLine, MeasuredInlineItem, ProbeDisplayList, ProbeSummary, DisplayListRenderer

### Community 86 - "Program.Main"
Cohesion: 0.25
Nodes (3): App, GeometryReportWriter, Program

### Community 87 - "Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0)"
Cohesion: 0.17
Nodes (8): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0), CatalogLoader, NotationCatalog

### Community 88 - "EditorShellController"
Cohesion: 0.22
Nodes (3): EditorShellController, CurrentState, EditorShellControllerTests

### Community 91 - "PdfRasterProbe.cs"
Cohesion: 0.24
Nodes (3): ByzWrite.Infrastructure.Pdf, PdfRasterProbe, PdfRasterReport

### Community 93 - "ByzWrite.Desktop.csproj"
Cohesion: 0.18
Nodes (10): Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, AvaloniaUI.DiagnosticsSupport, CommunityToolkit.Mvvm, Microsoft.Extensions.DependencyInjection, Microsoft.Extensions.Logging, Microsoft.Extensions.Logging.Console (+2 more)

### Community 94 - "ByzWrite.UnitTests.csproj"
Cohesion: 0.25
Nodes (6): NetArchTest.Rules, Microsoft.NET.Sdk, Microsoft.NET.Test.Sdk, xunit.runner.visualstudio, xunit.v3, Microsoft.NET.Sdk

### Community 95 - "ByzWrite.IntegrationTests.csproj"
Cohesion: 0.25
Nodes (6): Microsoft.NET.Sdk, Avalonia.Headless.XUnit, Microsoft.NET.Test.Sdk, xunit.runner.visualstudio, xunit.v3, Microsoft.NET.Sdk

### Community 98 - "InMemoryLogger"
Cohesion: 0.33
Nodes (3): StructuredOperationLoggerTests, InMemoryLogger, Entries

### Community 99 - "InputProbe.csproj"
Cohesion: 0.29
Nodes (6): Avalonia.Fonts.Inter, net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4), Avalonia.Themes.Fluent (12.1.4), Microsoft.NET.Sdk

### Community 100 - "ByzWrite — Corpus și Fixtures (`S00.1`)"
Cohesion: 0.33
Nodes (6): 1.1 Fonturi EZ (`Assets/fonts/`), 1.2 Documentație EZ, 1. Materiale de referință EZ disponibile în repository, 2. Fixtures reale necesare de la autor (`S00.1`), 3. Date sintetice (etichetate separat), ByzWrite — Corpus și Fixtures (`S00.1`)

### Community 101 - "Task: S01.1 — Soluție, reguli de build și teste de arhitectură"
Cohesion: 0.33
Nodes (5): Comenzi de verificare, Context verificat, Criterii de acceptare, Scop, Task: S01.1 — Soluție, reguli de build și teste de arhitectură

## Knowledge Gaps
- **259 isolated node(s):** `CurrentState`, `Services`, `Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent` (+254 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 570 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **17 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `InputProbeController` connect `InputProbeController` to `MainWindow`, `LoadedFont`, `InputModels.cs`, `InputProbeController.HandleKeyDown`, `Fact`, `InputProbeController.HandleKeyDown`, `EditorMode`, `InputProbeController.Log`, `ProbeTextInputMethodClient`?**
  _High betweenness centrality (0.120) - this node is a cross-community bridge._
- **Are the 14 inferred relationships involving `InputProbeController` (e.g. with `Obiectiv observabil` and `App.App()`) actually correct?**
  _`InputProbeController` has 14 INFERRED edges - model-reasoned connections that need verification._
- **What connects `CurrentState`, `Services`, `Avalonia` to the rest of the system?**
  _259 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Stage 11 — Recunoaștere AI: evaluare și alegerea abordării` be split into smaller, more focused modules?**
  _Cohesion score 0.09090909090909091 - nodes in this community are weakly interconnected._
- **Why does `MainViewModel` connect `MainViewModel` to `MainWindowShellTests.MainWindow_renders_all_menus_empty_document_area_and_collapsible_side_panel`, `BackendRuntimeInfo`, `EditorShellState`, `EditorMode`, `ByzWrite.Application.Editing`, `LoadedFont`, `EditorShellController`, `NotationFontProfile`, `CompositionRoot.BuildServiceProvider`?**
  _High betweenness centrality (0.099) - this node is a cross-community bridge._
- **Are the 2 inferred relationships involving `UiStrings` (e.g. with `Criterii de acceptare` and `Status implementare — ByzWrite`) actually correct?**
  _`UiStrings` has 2 INFERRED edges - model-reasoned connections that need verification._
- **Should `Stage 05 — Salvare, recuperare și proiecte portabile` be split into smaller, more focused modules?**
  _Cohesion score 0.1 - nodes in this community are weakly interconnected._