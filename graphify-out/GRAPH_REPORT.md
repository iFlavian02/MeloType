# Graph Report - ByzWrite  (2026-12-03)

## Corpus Check
- 103 files · ~90,593 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 21 file(s) not represented in the graph (top: .axaml 6, .TTF 4, .props 4)

## Summary
- 1094 nodes · 1904 edges · 84 communities (72 shown, 12 thin omitted)
- Extraction: 92% EXTRACTED · 8% INFERRED · 0% AMBIGUOUS · INFERRED: 151 edges (avg confidence: 0.87)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `d3640f5b`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Stage 11 — Recunoaștere AI: evaluare și alegerea abordării
- Stage 05 — Salvare, recuperare și proiecte portabile
- ViewLocator.cs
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
- EditorInputSurface.cs
- Task: S00.2 — Probă de fonturi, compunere psaltică și text
- LoadedFont
- EditorMode
- DualToneAudioProbe.cs
- ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio
- NotationFontProfile
- ArchitectureTests.cs
- FontLoader
- ProbeTextInputMethodClient
- ByzWrite.Desktop.csproj
- SubFontRole
- Task: S00.4 — Alegerea dependențelor și probe PDF / Audio
- DisplayListControl
- MainWindow
- LoadedFont
- 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)
- Result
- InputModels.cs
- AnchorRole
- ImmutableArray
- InputProbeController.HandleKeyDown
- Fact
- EditorInputSurface
- FontProbe.csproj
- 3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)
- Program.Main
- ByzWrite — S00.5 Input, Modes & IME Probe
- PlatformProbe.csproj
- IssueSeverity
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
- PlaybackSupportStatus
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
- DesktopSmokeTests.cs
- MainViewModel
- ByzWrite.Core.Results
- ResultTests
- Task: S00.5 — Input și taste
- SemanticRole
- DisplaySupportStatus
- CmapMode
- ViewLocator
- App
- MainWindow

## God Nodes (most connected - your core abstractions)
1. `InputProbeController` - 70 edges
2. `LoadedFont` - 29 edges
3. `LoadedFont` - 27 edges
4. `ProbeDisplayList` - 22 edges
5. `ProbeTextInputMethodClient` - 20 edges
6. `EditorInputSurface` - 19 edges
7. `Diagnostic` - 17 edges
8. `AnchorRole` - 17 edges
9. `SignMapping` - 17 edges
10. `NotationFontProfile` - 17 edges

## Surprising Connections (you probably didn't know these)
- `Schema de scurtături remapabile (`ShortcutMap`)` --references--> `ShortcutMap`  [INFERRED]
  docs/input-map.md → spikes/input-probe/Models/InputModels.cs
- `7. Evaluarea Porții Stage 00 (`M0`)` --references--> `ProbeDisplayList`  [INFERRED]
  docs/notation-catalog.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.4.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.6.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Obiectiv observabil` --references--> `Diagnostic`  [INFERRED]
  docs/tasks/S01.1.md → src/ByzWrite.Core/Results/Diagnostic.cs

## Import Cycles
- None detected.

## Communities (84 total, 12 thin omitted)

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
Cohesion: 0.10
Nodes (16): GraphemeHelper, InputProbeController, ActiveNodeIndex, ActiveParagraphIndex, DocumentRevision, EventLog, IsComposing, Mode (+8 more)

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

### Community 18 - "EditorInputSurface.cs"
Cohesion: 0.20
Nodes (3): ByzWrite.Spikes.InputProbe.UI, ByzWrite.Spikes.InputProbe.Services, ByzWrite.Spikes.InputProbe.Models

### Community 19 - "Task: S00.2 — Probă de fonturi, compunere psaltică și text"
Cohesion: 0.12
Nodes (12): Comenzi de verificare, Constrângeri tehnice critice (din `ez-glyph-dump.json`), Context verificat, Criterii de acceptare, Obiectiv observabil, Raport final, Scop, Task: S00.2 — Probă de fonturi, compunere psaltică și text (+4 more)

### Community 20 - "LoadedFont"
Cohesion: 0.13
Nodes (12): FontRegistry, TextFont, LoadedFont, CmapMode, FamilyName, FilePath, FontId, HbFace (+4 more)

### Community 21 - "EditorMode"
Cohesion: 0.14
Nodes (12): EditorMode, FreeText, Ison, Lyrics, Neume, KeyChord, ProbeEventLogEntry, ShortcutMap (+4 more)

### Community 22 - "DualToneAudioProbe.cs"
Cohesion: 0.07
Nodes (10): ByzWrite.Spikes.PlatformProbe, ByzWrite.Spikes.FontProbe.Export, CatalogLoader, FontProfileLoader, GeometryReportWriter, DualToneAudioProbe, DualToneAudioReport, PdfRasterProbe (+2 more)

### Community 23 - "ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio"
Cohesion: 0.15
Nodes (10): 1. Context, 2. Decision Summary, 3. Mandatory Invariant: Unified Shaping (Editor = PDF), 4. Exact APIs Consumed, 5. Native Assets & Supported Platforms Matrix, 6. Licensing Audit, 7. Rejected Alternatives, 8. Verification Evidence (+2 more)

### Community 24 - "NotationFontProfile"
Cohesion: 0.15
Nodes (10): Pași, CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos, LicensingMetadata, NotationFontProfile, ProfileLoader (+2 more)

### Community 25 - "ArchitectureTests.cs"
Cohesion: 0.11
Nodes (11): ByzWrite.Infrastructure, ByzWrite.IntegrationTests, ByzWrite.UnitTests.Architecture, ByzWrite.Playback, ByzWrite.Layout, ByzWrite.Application, ApplicationAssemblyMarker, InfrastructureAssemblyMarker (+3 more)

### Community 26 - "FontLoader"
Cohesion: 0.12
Nodes (10): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0), NotationCatalog, CatalogValidator (+2 more)

### Community 27 - "ProbeTextInputMethodClient"
Cohesion: 0.12
Nodes (8): Controller, ProbeTextInputMethodClient, CursorRectangle, Selection, SupportsPreedit, SupportsSurroundingText, SurroundingText, TextViewVisual

### Community 28 - "ByzWrite.Desktop.csproj"
Cohesion: 0.07
Nodes (32): Avalonia, Avalonia.Desktop, Avalonia.Fonts.Inter, Avalonia.Themes.Fluent, AvaloniaUI.DiagnosticsSupport, CommunityToolkit.Mvvm, NetArchTest.Rules, net10.0 (+24 more)

### Community 29 - "SubFontRole"
Cohesion: 0.29
Nodes (7): SubFontRole, Fthora, Ison, LyricsText, Martyria, PrimaryNotation, Special

### Community 30 - "Task: S00.4 — Alegerea dependențelor și probe PDF / Audio"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Obiectiv observabil, Task: S00.4 — Alegerea dependențelor și probe PDF / Audio

### Community 31 - "DisplayListControl"
Cohesion: 0.20
Nodes (7): ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe, Chosen Composition Strategy: `GeometricAnchors`, Commands, Observations for `S00.4` (Platform Dependencies), Platform Verification Status, DisplayListControl, DisplayList

### Community 33 - "LoadedFont"
Cohesion: 0.07
Nodes (20): ByzWrite.Spikes.CatalogProbe.Models, ByzWrite.Spikes.CatalogProbe, ByzWrite.Spikes.CatalogProbe.Services, Program, FontLoader, TextFont, LoadedFont, ActualSha256 (+12 more)

### Community 34 - "4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)"
Cohesion: 0.15
Nodes (12): 1. Moduri de editare și comutare (`R02`, `R03`, `S00.5`), 2. Arhitectura de input în Avalonia (`S3`, `S04.1`, `S04.5`), 3. Diferențe de platformă: Windows vs. macOS (`R01`, `S00.5`), 4.1 `Neume Mode` (`F9`), 4.2 `Ison Mode` (`F10`), 4.3 `Free Text Mode` (`F11` — confirmat), 4.4 `Lyrics Mode` (`F12`), 4.5 Scurtături globale și navigare (+4 more)

### Community 35 - "Result"
Cohesion: 0.15
Nodes (6): Result, Result, Error, IsFailure, IsSuccess, Value

### Community 36 - "InputModels.cs"
Cohesion: 0.25
Nodes (5): IProbeNode, Id, ProbeNeumeNode, ProbeParagraph, ProbeTextNode

### Community 37 - "AnchorRole"
Cohesion: 0.13
Nodes (14): AnchorRole, Above, Below, BottomRight, Center, Ison, Left, Lyrics (+6 more)

### Community 38 - "ImmutableArray"
Cohesion: 0.10
Nodes (22): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, ColorRole, Accent, PrimaryInk, RubricRed (+14 more)

### Community 39 - "InputProbeController.HandleKeyDown"
Cohesion: 0.38
Nodes (3): HeadlessProbeRunner, InputProbeReport, ScenarioResult

### Community 42 - "FontProbe.csproj"
Cohesion: 0.25
Nodes (7): net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4), Avalonia.Themes.Fluent (12.1.4), HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 43 - "3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)"
Cohesion: 0.12
Nodes (16): 1. Legenda statusului pe 4 axe, 2. Corecturi de denumire față de proba experimentală `S00.2`, 3.1 Semne de interval de bază (`IntervalBase` — 10 semne), 3.2 Semne de interval compuse (`IntervalCompound` — 6 semne), 3.3 Semne temporale (`TimeSign` — 7 semne), 3.4 Semne calitative (`QualitySign` — 5 semne), 3.5 Ftorale (`Fthora` — 4 semne), 3.6 Mărturii (`Martyria` — 7 semne) (+8 more)

### Community 44 - "Program.Main"
Cohesion: 0.16
Nodes (4): App, App, Program, TestAppBuilder

### Community 45 - "ByzWrite — S00.5 Input, Modes & IME Probe"
Cohesion: 0.40
Nodes (4): ByzWrite — S00.5 Input, Modes & IME Probe, Checklist verificare manuală (Windows / macOS), Rulare Headless (verificare automată), Rulare Interactivă (Desktop)

### Community 46 - "PlatformProbe.csproj"
Cohesion: 0.29
Nodes (6): PDFtoImage (5.2.1), SoundFlow (1.4.2), net10.0, HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 47 - "IssueSeverity"
Cohesion: 0.20
Nodes (9): CatalogIssue, IssueOwner, Author, Engineering, Joint, IssueStatus, Deferred, Open (+1 more)

### Community 48 - "IssueSeverity"
Cohesion: 0.29
Nodes (7): IssueSeverity, BlockerForM0, Info, RequiredBeforeM5, RequiredBeforeS03, RequiredBeforeS09, RequiredBeforeS11

### Community 49 - "DisplaySupportStatus"
Cohesion: 0.33
Nodes (5): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, SupportStatus

### Community 50 - "CatalogModels.cs"
Cohesion: 0.18
Nodes (8): CatalogSignEntry, CatalogTier, ExtendedPlanned, MinimalVertical, CompatibilityRules, EzReference, MinimalPlaybackHint, ShortcutHint

### Community 51 - "catalog-probe/Models/FontProfileModels.cs"
Cohesion: 0.24
Nodes (5): GlyphRef, LicensingMetadata, NotationFontProfile, ProfileMetrics, SignMapping

### Community 52 - "ProbeSceneBuilder.Build"
Cohesion: 0.35
Nodes (4): ProbeSummary, ComponentSpec, ProbeClusterSpec, ProbeSceneBuilder

### Community 53 - "PositionedGlyphRun"
Cohesion: 0.22
Nodes (4): PositionedGlyphRun, ClusterComposer, ComposedCluster, ShapedTextResult

### Community 54 - "Diagnostic"
Cohesion: 0.20
Nodes (5): Diagnostic, Code, Message, Severity, SourceId

### Community 55 - "Task: S01.1 — Soluție, reguli de build și teste de arhitectură"
Cohesion: 0.17
Nodes (10): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.1 — Soluție, reguli de build și teste de arhitectură, DiagnosticSeverity, Error (+2 more)

### Community 56 - "SignCategory"
Cohesion: 0.18
Nodes (11): SignCategory, Accidental, Fthora, IntervalBase, IntervalCompound, IsonIndicator, Martyria, MeasureAndBreath (+3 more)

### Community 57 - "AnchorRole"
Cohesion: 0.20
Nodes (10): AnchorRole, Above, Below, BottomRight, Center, Ison, Left, Lyrics (+2 more)

### Community 58 - "CatalogProbe.csproj"
Cohesion: 0.40
Nodes (4): net10.0, HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 59 - "PlaybackSupportStatus"
Cohesion: 0.33
Nodes (5): PlaybackSupportStatus, MinimalProfile, NotApplicable, PendingSpec, PlannedS09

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
Cohesion: 0.33
Nodes (6): PlacementMode, Advance, AnchorToBase, BackstrikeFromBaseEnd, BackstrikeFromBaseOrigin, OpenTypeMark

### Community 64 - "EditingSupportStatus"
Cohesion: 0.33
Nodes (5): EditingSupportStatus, PendingSpec, Planned, Supported, Unsupported

### Community 65 - "avalonia"
Cohesion: 0.29
Nodes (3): ByzWrite.Spikes.InputProbe, ByzWrite.Desktop, Program

### Community 66 - "AdvancePolicy"
Cohesion: 0.33
Nodes (5): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, ContextualVariantRule

### Community 67 - "ColorRole"
Cohesion: 0.50
Nodes (4): ColorRole, Accent, PrimaryInk, RubricRed

### Community 68 - "WidthClass"
Cohesion: 0.33
Nodes (5): ContextualCondition, WidthClass, Medium, Narrow, Wide

### Community 69 - "DisplayListControl.cs"
Cohesion: 0.20
Nodes (4): ByzWrite.Spikes.FontProbe, ByzWrite.Spikes.FontProbe.UI, ByzWrite.Spikes.FontProbe.Rendering, Program

### Community 70 - "CoordinateUnit"
Cohesion: 0.40
Nodes (4): CoordinatePoint, CoordinateUnit, Em, Pt

### Community 73 - "DesktopSmokeTests.cs"
Cohesion: 0.22
Nodes (3): ByzWrite.Desktop.Views, ByzWrite.DesktopTests, ByzWrite.UnitTests.Results

### Community 74 - "MainViewModel"
Cohesion: 0.31
Nodes (4): MainViewModel, Greeting, MainWindow, DesktopSmokeTests

### Community 75 - "ByzWrite.Core.Results"
Cohesion: 0.25
Nodes (3): ByzWrite.Core.Results, Unit, Value

### Community 77 - "Task: S00.5 — Input și taste"
Cohesion: 0.29
Nodes (6): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.5 — Input și taste

### Community 78 - "SemanticRole"
Cohesion: 0.29
Nodes (7): SemanticRole, AttachedComponent, BaseNeume, IsonIndicator, MartyriaBase, MartyriaComponent, StandaloneMark

### Community 79 - "DisplaySupportStatus"
Cohesion: 0.33
Nodes (5): DisplaySupportStatus, MappedUnverified, Planned, Unsupported, Validated

### Community 80 - "CmapMode"
Cohesion: 0.33
Nodes (5): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor

## Knowledge Gaps
- **230 isolated node(s):** `Microsoft.NET.Sdk`, `Microsoft.NET.Sdk`, `Code`, `Message`, `Severity` (+225 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 521 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **12 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `InputProbeController` connect `InputProbeController` to `MainWindow`, `LoadedFont`, `InputModels.cs`, `InputProbeController.HandleKeyDown`, `Fact`, `EditorInputSurface`, `Task: S00.5 — Input și taste`, `App`, `EditorInputSurface.cs`, `EditorMode`, `ProbeTextInputMethodClient`?**
  _High betweenness centrality (0.128) - this node is a cross-community bridge._
- **Are the 14 inferred relationships involving `InputProbeController` (e.g. with `Obiectiv observabil` and `App.App()`) actually correct?**
  _`InputProbeController` has 14 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Microsoft.NET.Sdk`, `Microsoft.NET.Sdk`, `Code` to the rest of the system?**
  _230 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Stage 11 — Recunoaștere AI: evaluare și alegerea abordării` be split into smaller, more focused modules?**
  _Cohesion score 0.09090909090909091 - nodes in this community are weakly interconnected._
- **Why does `ProbeDisplayList` connect `Task: S00.2 — Probă de fonturi, compunere psaltică și text` to `ImmutableArray`, `system_collections_immutable`, `DisplayListDrawOp`, `3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)`, `Program.Main`, `ProbeSceneBuilder.Build`, `PositionedGlyphRun`, `DualToneAudioProbe.cs`, `ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio`, `FontLoader`, `Task: S00.4 — Alegerea dependențelor și probe PDF / Audio`, `DisplayListControl`?**
  _High betweenness centrality (0.064) - this node is a cross-community bridge._
- **Are the 7 inferred relationships involving `ProbeDisplayList` (e.g. with `7. Evaluarea Porții Stage 00 (`M0`)` and `Context verificat`) actually correct?**
  _`ProbeDisplayList` has 7 INFERRED edges - model-reasoned connections that need verification._
- **Should `Stage 05 — Salvare, recuperare și proiecte portabile` be split into smaller, more focused modules?**
  _Cohesion score 0.1 - nodes in this community are weakly interconnected._