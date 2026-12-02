# Graph Report - ByzWrite  (2026-12-03)

## Corpus Check
- 112 files · ~92,140 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 22 file(s) not represented in the graph (top: .axaml 6, .TTF 4, .props 4)

## Summary
- 1222 nodes · 2165 edges · 96 communities (82 shown, 14 thin omitted)
- Extraction: 92% EXTRACTED · 8% INFERRED · 0% AMBIGUOUS · INFERRED: 181 edges (avg confidence: 0.87)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `4943e46c`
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
- ProbeDisplayList
- MainWindow
- LoadedFont
- 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)
- Result
- InputModels.cs
- AnchorRole
- SignMapping
- InputProbeController.HandleKeyDown
- Fact
- UiStrings
- FontProbe.csproj
- 3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)
- Program.Main
- ByzWrite — S00.5 Input, Modes & IME Probe
- PlatformProbe.csproj
- IssueStatus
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
- SpecimenRenderer.RenderMinimalSpecimen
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
- Fact
- EditorShellController
- SemanticRole
- DisplaySupportStatus
- EditorMode
- App
- MainWindow
- WidthClass
- DisplayListRenderer
- Program.Main
- Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0)
- EditorShellControllerTests.SwitchMode_without_document_updates_mode_and_preserves_document_state
- PlacementMode
- ByzWrite.Application.Editing
- Task: S01.2 — Fereastra aplicației
- CoordinatePoint
- ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe
- ColorRole
- CatalogTier

## God Nodes (most connected - your core abstractions)
1. `InputProbeController` - 70 edges
2. `UiStrings` - 55 edges
3. `MainViewModel` - 30 edges
4. `LoadedFont` - 29 edges
5. `LoadedFont` - 27 edges
6. `ProbeDisplayList` - 22 edges
7. `ProbeTextInputMethodClient` - 20 edges
8. `EditorInputSurface` - 19 edges
9. `NotationFontProfile` - 17 edges
10. `AnchorRole` - 17 edges

## Surprising Connections (you probably didn't know these)
- `Criterii de acceptare` --references--> `UiStrings`  [INFERRED]
  docs/tasks/S01.2.md → src/ByzWrite.Desktop/Resources/UiStrings.cs
- `7. Evaluarea Porții Stage 00 (`M0`)` --references--> `ProbeDisplayList`  [INFERRED]
  docs/notation-catalog.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.2.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.4.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.6.md → spikes/font-probe/Models/ProbeDisplayList.cs

## Import Cycles
- None detected.

## Communities (96 total, 14 thin omitted)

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
Cohesion: 0.24
Nodes (3): ByzWrite.Spikes.InputProbe.UI, ByzWrite.Spikes.InputProbe.Services, ByzWrite.Spikes.InputProbe.Models

### Community 19 - "Task: S00.2 — Probă de fonturi, compunere psaltică și text"
Cohesion: 0.22
Nodes (8): Comenzi de verificare, Constrângeri tehnice critice (din `ez-glyph-dump.json`), Context verificat, Criterii de acceptare, Obiectiv observabil, Raport final, Scop, Task: S00.2 — Probă de fonturi, compunere psaltică și text

### Community 20 - "LoadedFont"
Cohesion: 0.13
Nodes (12): FontRegistry, TextFont, LoadedFont, CmapMode, FamilyName, FilePath, FontId, HbFace (+4 more)

### Community 21 - "EditorMode"
Cohesion: 0.15
Nodes (11): EditorMode, FreeText, Ison, Lyrics, Neume, KeyChord, ShortcutMap, Preset (+3 more)

### Community 22 - "DualToneAudioProbe.cs"
Cohesion: 0.11
Nodes (6): ByzWrite.Spikes.PlatformProbe, DualToneAudioProbe, DualToneAudioReport, PdfRasterProbe, PdfRasterReport, Program

### Community 23 - "ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio"
Cohesion: 0.20
Nodes (9): 1. Context, 2. Decision Summary, 3. Mandatory Invariant: Unified Shaping (Editor = PDF), 4. Exact APIs Consumed, 5. Native Assets & Supported Platforms Matrix, 6. Licensing Audit, 7. Rejected Alternatives, 8. Verification Evidence (+1 more)

### Community 24 - "NotationFontProfile"
Cohesion: 0.21
Nodes (7): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos, LicensingMetadata, NotationFontProfile, ProfileMetrics

### Community 25 - "ArchitectureTests.cs"
Cohesion: 0.12
Nodes (10): ByzWrite.Infrastructure, ByzWrite.IntegrationTests, ByzWrite.UnitTests.Architecture, ByzWrite.Playback, ByzWrite.Layout, ByzWrite.Application, ApplicationAssemblyMarker, InfrastructureAssemblyMarker (+2 more)

### Community 26 - "FontLoader"
Cohesion: 0.09
Nodes (11): ByzWrite.Spikes.CatalogProbe.Models, ByzWrite.Spikes.FontProbe.Export, ByzWrite.Spikes.CatalogProbe, ByzWrite.Spikes.CatalogProbe.Services, CatalogLoader, FontProfileLoader, Program, CatalogValidator (+3 more)

### Community 27 - "ProbeTextInputMethodClient"
Cohesion: 0.06
Nodes (16): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.5 — Input și taste, EditorInputSurface, Controller (+8 more)

### Community 28 - "ByzWrite.Desktop.csproj"
Cohesion: 0.07
Nodes (32): Avalonia, Avalonia.Desktop, Avalonia.Fonts.Inter, Avalonia.Themes.Fluent, AvaloniaUI.DiagnosticsSupport, CommunityToolkit.Mvvm, NetArchTest.Rules, net10.0 (+24 more)

### Community 29 - "SubFontRole"
Cohesion: 0.15
Nodes (12): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, SubFontRole, Fthora, Ison (+4 more)

### Community 30 - "Task: S00.4 — Alegerea dependențelor și probe PDF / Audio"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Obiectiv observabil, Task: S00.4 — Alegerea dependențelor și probe PDF / Audio

### Community 31 - "ProbeDisplayList"
Cohesion: 0.25
Nodes (5): Status implementare — ByzWrite, ProbeDisplayList, Observations for `S00.4` (Platform Dependencies), DisplayListControl, DisplayList

### Community 33 - "LoadedFont"
Cohesion: 0.11
Nodes (13): FontLoader, TextFont, LoadedFont, ActualSha256, CmapMode, FamilyName, FilePath, FontId (+5 more)

### Community 34 - "4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)"
Cohesion: 0.15
Nodes (12): 1. Moduri de editare și comutare (`R02`, `R03`, `S00.5`), 2. Arhitectura de input în Avalonia (`S3`, `S04.1`, `S04.5`), 3. Diferențe de platformă: Windows vs. macOS (`R01`, `S00.5`), 4.1 `Neume Mode` (`F9`), 4.2 `Ison Mode` (`F10`), 4.3 `Free Text Mode` (`F11` — confirmat), 4.4 `Lyrics Mode` (`F12`), 4.5 Scurtături globale și navigare (+4 more)

### Community 35 - "Result"
Cohesion: 0.14
Nodes (6): Result, Result, Error, IsFailure, IsSuccess, Value

### Community 36 - "InputModels.cs"
Cohesion: 0.25
Nodes (5): IProbeNode, Id, ProbeNeumeNode, ProbeParagraph, ProbeTextNode

### Community 37 - "AnchorRole"
Cohesion: 0.20
Nodes (10): AnchorRole, Above, Below, BottomRight, Center, Ison, Left, Lyrics (+2 more)

### Community 38 - "SignMapping"
Cohesion: 0.21
Nodes (7): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, ContextualVariantRule, GlyphRef, SignMapping

### Community 39 - "InputProbeController.HandleKeyDown"
Cohesion: 0.36
Nodes (3): HeadlessProbeRunner, InputProbeReport, ScenarioResult

### Community 41 - "UiStrings"
Cohesion: 0.08
Nodes (49): UiStrings, AppTitle, DocumentStatusNone, EmptyDocumentModeHintPrefix, EmptyDocumentShortcutHint, EmptyDocumentSubtitle, EmptyDocumentTitle, MenuEdit (+41 more)

### Community 42 - "FontProbe.csproj"
Cohesion: 0.25
Nodes (7): net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4), Avalonia.Themes.Fluent (12.1.4), HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 43 - "3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)"
Cohesion: 0.12
Nodes (16): 1. Legenda statusului pe 4 axe, 2. Corecturi de denumire față de proba experimentală `S00.2`, 3.1 Semne de interval de bază (`IntervalBase` — 10 semne), 3.2 Semne de interval compuse (`IntervalCompound` — 6 semne), 3.3 Semne temporale (`TimeSign` — 7 semne), 3.4 Semne calitative (`QualitySign` — 5 semne), 3.5 Ftorale (`Fthora` — 4 semne), 3.6 Mărturii (`Martyria` — 7 semne) (+8 more)

### Community 44 - "Program.Main"
Cohesion: 0.24
Nodes (3): App, Program, TestAppBuilder

### Community 45 - "ByzWrite — S00.5 Input, Modes & IME Probe"
Cohesion: 0.40
Nodes (4): ByzWrite — S00.5 Input, Modes & IME Probe, Checklist verificare manuală (Windows / macOS), Rulare Headless (verificare automată), Rulare Interactivă (Desktop)

### Community 46 - "PlatformProbe.csproj"
Cohesion: 0.29
Nodes (6): PDFtoImage (5.2.1), SoundFlow (1.4.2), net10.0, HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 47 - "IssueStatus"
Cohesion: 0.50
Nodes (4): IssueStatus, Deferred, Open, Resolved

### Community 48 - "IssueSeverity"
Cohesion: 0.15
Nodes (12): CatalogIssue, IssueOwner, Author, Engineering, Joint, IssueSeverity, BlockerForM0, Info (+4 more)

### Community 49 - "DisplaySupportStatus"
Cohesion: 0.18
Nodes (10): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, PlaybackSupportStatus, MinimalProfile, NotApplicable, PendingSpec (+2 more)

### Community 50 - "CatalogModels.cs"
Cohesion: 0.25
Nodes (6): CatalogSignEntry, CompatibilityRules, EzReference, MinimalPlaybackHint, NotationCatalog, ShortcutHint

### Community 51 - "catalog-probe/Models/FontProfileModels.cs"
Cohesion: 0.25
Nodes (4): LicensingMetadata, NotationFontProfile, ProfileMetrics, SignMapping

### Community 52 - "ProbeSceneBuilder.Build"
Cohesion: 0.26
Nodes (5): GuideLine, ProbeSummary, ComponentSpec, ProbeClusterSpec, ProbeSceneBuilder

### Community 53 - "PositionedGlyphRun"
Cohesion: 0.23
Nodes (6): Pași, PositionedGlyphRun, ClusterComposer, ComposedCluster, ShapedTextResult, TextShaper

### Community 54 - "Diagnostic"
Cohesion: 0.20
Nodes (5): Diagnostic, Code, Message, Severity, SourceId

### Community 55 - "Task: S01.1 — Soluție, reguli de build și teste de arhitectură"
Cohesion: 0.11
Nodes (13): ByzWrite.Core.Results, Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S01.1 — Soluție, reguli de build și teste de arhitectură, DiagnosticSeverity (+5 more)

### Community 56 - "SignCategory"
Cohesion: 0.18
Nodes (11): SignCategory, Accidental, Fthora, IntervalBase, IntervalCompound, IsonIndicator, Martyria, MeasureAndBreath (+3 more)

### Community 57 - "AnchorRole"
Cohesion: 0.20
Nodes (10): AnchorRole, Above, Below, BottomRight, Center, Ison, Left, Lyrics (+2 more)

### Community 58 - "CatalogProbe.csproj"
Cohesion: 0.40
Nodes (4): net10.0, HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), Microsoft.NET.Sdk

### Community 59 - "SpecimenRenderer.RenderMinimalSpecimen"
Cohesion: 0.23
Nodes (3): SpecimenGlyphRun, SpecimenRenderer, SpecimenRenderResult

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
Cohesion: 0.40
Nodes (5): EditingSupportStatus, PendingSpec, Planned, Supported, Unsupported

### Community 65 - "avalonia"
Cohesion: 0.29
Nodes (3): ByzWrite.Spikes.InputProbe, ByzWrite.Desktop, Program

### Community 66 - "AdvancePolicy"
Cohesion: 0.25
Nodes (6): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, ContextualVariantRule, GlyphRef

### Community 67 - "ColorRole"
Cohesion: 0.50
Nodes (4): ColorRole, Accent, PrimaryInk, RubricRed

### Community 68 - "WidthClass"
Cohesion: 0.33
Nodes (5): ContextualCondition, WidthClass, Medium, Narrow, Wide

### Community 70 - "CoordinateUnit"
Cohesion: 0.33
Nodes (4): CoordinatePoint, CoordinateUnit, Em, Pt

### Community 72 - "system_collections_immutable"
Cohesion: 0.14
Nodes (6): ByzWrite.Spikes.FontProbe.Models, ByzWrite.Spikes.FontProbe.Rendering, ByzWrite.Spikes.FontProbe.Services, ByzWrite.UnitTests.Results, MeasuredInlineItem, Program

### Community 73 - "MainWindowShellTests.cs"
Cohesion: 0.20
Nodes (4): ByzWrite.UnitTests.Editing, ByzWrite.Desktop.Views, ByzWrite.Desktop.Resources, ByzWrite.DesktopTests

### Community 74 - "MainWindowShellTests.MainWindow_renders_all_menus_empty_document_area_and_collapsible_side_panel"
Cohesion: 0.24
Nodes (3): MainWindow, DesktopSmokeTests, MainWindowShellTests

### Community 75 - "MainViewModel"
Cohesion: 0.10
Nodes (15): MainViewModel, ActiveMode, ActiveModeDescription, ActiveModeLabel, ActiveModeStatusText, DocumentRevision, DocumentStatusText, HasOpenDocument (+7 more)

### Community 76 - "Fact"
Cohesion: 0.21
Nodes (3): IntegrationSmokeTests, ArchitectureTests, ResultTests

### Community 77 - "EditorShellController"
Cohesion: 0.24
Nodes (7): Obiectiv observabil, EditorShellController, CurrentState, EditorShellState, Empty, IEditorShellController, CurrentState

### Community 78 - "SemanticRole"
Cohesion: 0.29
Nodes (7): SemanticRole, AttachedComponent, BaseNeume, IsonIndicator, MartyriaBase, MartyriaComponent, StandaloneMark

### Community 79 - "DisplaySupportStatus"
Cohesion: 0.40
Nodes (5): DisplaySupportStatus, MappedUnverified, Planned, Unsupported, Validated

### Community 81 - "EditorMode"
Cohesion: 0.27
Nodes (5): EditorMode, FreeText, Ison, Lyrics, Neume

### Community 84 - "WidthClass"
Cohesion: 0.31
Nodes (5): ContextualCondition, WidthClass, Medium, Narrow, Wide

### Community 87 - "Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0)"
Cohesion: 0.29
Nodes (6): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0)

### Community 89 - "PlacementMode"
Cohesion: 0.33
Nodes (6): PlacementMode, Advance, AnchorToBase, BackstrikeFromBaseEnd, BackstrikeFromBaseOrigin, OpenTypeMark

### Community 91 - "Task: S01.2 — Fereastra aplicației"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Scop, Task: S01.2 — Fereastra aplicației

### Community 92 - "CoordinatePoint"
Cohesion: 0.40
Nodes (4): CoordinatePoint, CoordinateUnit, Em, Pt

### Community 93 - "ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe"
Cohesion: 0.40
Nodes (4): ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe, Chosen Composition Strategy: `GeometricAnchors`, Commands, Platform Verification Status

### Community 94 - "ColorRole"
Cohesion: 0.50
Nodes (4): ColorRole, Accent, PrimaryInk, RubricRed

### Community 95 - "CatalogTier"
Cohesion: 0.67
Nodes (3): CatalogTier, ExtendedPlanned, MinimalVertical

## Knowledge Gaps
- **249 isolated node(s):** `Neume`, `Ison`, `FreeText`, `Lyrics`, `CurrentState` (+244 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 550 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **14 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `InputProbeController` connect `InputProbeController` to `MainWindow`, `InputModels.cs`, `InputProbeController.HandleKeyDown`, `Fact`, `SpecimenRenderer.RenderMinimalSpecimen`, `InputProbeController.HandleKeyDown`, `EditorInputSurface.cs`, `App`, `EditorMode`, `ProbeTextInputMethodClient`?**
  _High betweenness centrality (0.118) - this node is a cross-community bridge._
- **Are the 14 inferred relationships involving `InputProbeController` (e.g. with `Obiectiv observabil` and `App.App()`) actually correct?**
  _`InputProbeController` has 14 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Neume`, `Ison`, `FreeText` to the rest of the system?**
  _249 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Stage 11 — Recunoaștere AI: evaluare și alegerea abordării` be split into smaller, more focused modules?**
  _Cohesion score 0.09090909090909091 - nodes in this community are weakly interconnected._
- **Why does `ProbeDisplayList` connect `ProbeDisplayList` to `system_collections_immutable`, `DisplayListDrawOp`, `3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)`, `CatalogModels.cs`, `Task: S00.2 — Probă de fonturi, compunere psaltică și text`, `ProbeSceneBuilder.Build`, `PositionedGlyphRun`, `Program.Main`, `Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0)`, `DisplayListRenderer`, `Task: S00.4 — Alegerea dependențelor și probe PDF / Audio`?**
  _High betweenness centrality (0.096) - this node is a cross-community bridge._
- **Are the 2 inferred relationships involving `UiStrings` (e.g. with `Criterii de acceptare` and `Status implementare — ByzWrite`) actually correct?**
  _`UiStrings` has 2 INFERRED edges - model-reasoned connections that need verification._
- **Should `Stage 05 — Salvare, recuperare și proiecte portabile` be split into smaller, more focused modules?**
  _Cohesion score 0.1 - nodes in this community are weakly interconnected._