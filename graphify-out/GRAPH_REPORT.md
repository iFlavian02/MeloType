# Graph Report - ByzWrite  (2026-12-03)

## Corpus Check
- 78 files · ~87,938 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 15 file(s) not represented in the graph (top: .axaml 6, .TTF 4, .ttf 2)

## Summary
- 946 nodes · 1663 edges · 72 communities (62 shown, 10 thin omitted)
- Extraction: 91% EXTRACTED · 9% INFERRED · 0% AMBIGUOUS · INFERRED: 145 edges (avg confidence: 0.87)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `e9461359`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Stage 11 — Recunoaștere AI: evaluare și alegerea abordării
- Stage 05 — Salvare, recuperare și proiecte portabile
- App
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
- ByzWrite.Spikes.FontProbe.Models
- Task: S00.2 — Probă de fonturi, compunere psaltică și text
- LoadedFont
- EditorInputSurface.cs
- DualToneAudioProbe.cs
- ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio
- font-probe/Models/FontProfileModels.cs
- ProbeDisplayList
- FontLoader
- ProbeTextInputMethodClient
- ByzWrite.csproj
- SubFontRole
- Task: S00.4 — Alegerea dependențelor și probe PDF / Audio
- ProbeDisplayList
- MainWindow
- LoadedFont
- 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)
- NotationFontProfile
- DisplayListControl.cs
- AnchorRole
- ContextualVariantRule
- WidthClass
- avalonia
- ByzWrite.ViewModels
- App.OnFrameworkInitializationCompleted
- 3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)
- Program.Main
- ByzWrite — S00.5 Input, Modes & IME Probe
- MainWindow
- IssueSeverity
- SpecimenRenderer.RenderMinimalSpecimen
- DisplaySupportStatus
- CatalogModels.cs
- catalog-probe/Models/FontProfileModels.cs
- ProbeSceneBuilder.Build
- PositionedGlyphRun
- ClusterComposer.Compose
- ImmutableArray
- SignCategory
- AnchorRole
- SpecimenRenderer.cs
- SemanticRole
- SubFontRole
- Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0)
- CmapMode
- PlacementMode
- EditingSupportStatus
- ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe
- AdvancePolicy
- ColorRole
- WidthClass
- ColorRole
- CoordinateUnit
- ByzWrite — `CatalogProbe` (`S00.6`)

## God Nodes (most connected - your core abstractions)
1. `InputProbeController` - 70 edges
2. `LoadedFont` - 29 edges
3. `LoadedFont` - 27 edges
4. `ProbeDisplayList` - 22 edges
5. `ProbeTextInputMethodClient` - 20 edges
6. `EditorInputSurface` - 19 edges
7. `NotationFontProfile` - 17 edges
8. `SignMapping` - 17 edges
9. `AnchorRole` - 17 edges
10. `FontLoader` - 16 edges

## Surprising Connections (you probably didn't know these)
- `7. Evaluarea Porții Stage 00 (`M0`)` --references--> `ProbeDisplayList`  [INFERRED]
  docs/notation-catalog.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.6.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.4.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Schema de scurtături remapabile (`ShortcutMap`)` --references--> `ShortcutMap`  [INFERRED]
  docs/input-map.md → spikes/input-probe/Models/InputModels.cs
- `Obiectiv observabil` --references--> `NotationCatalog`  [INFERRED]
  docs/tasks/S00.6.md → spikes/catalog-probe/Models/CatalogModels.cs

## Import Cycles
- None detected.

## Communities (72 total, 10 thin omitted)

### Community 0 - "Stage 11 — Recunoaștere AI: evaluare și alegerea abordării"
Cohesion: 0.09
Nodes (21): S10.1 — Vizualizator PDF, S10.2 — Fotografii și snip-uri, S10.3 — Coordonatele selecției, S10.4 — Pregătirea imaginii, S10.5 — Cererea și bookmarkul, S11.1 — Dataset și protocol, S11.2 — Ground truth structurat, S11.3 — Baseline multimodal (+13 more)

### Community 1 - "Stage 05 — Salvare, recuperare și proiecte portabile"
Cohesion: 0.10
Nodes (19): S05.1 — Serializare versionată, S05.2 — Save/Open/Save As, S05.3 — Migrații și validarea arhivei, S05.4 — Autosave și recovery, S05.5 — Resurse și fonturi lipsă, S06.1 — Ruperea rândurilor, S06.2 — Paginare A4, S06.3 — Pagini virtualizate (+11 more)

### Community 2 - "App"
Cohesion: 0.16
Nodes (3): App, ByzWrite, Program

### Community 3 - "Stage 04 — Editor interactiv și cele patru moduri"
Cohesion: 0.13
Nodes (14): S03.1 — Resolver de fonturi, S03.2 — Text shaping (HarfBuzz), S03.3 — Compoziție de cluster + Golden Tests geometrice, S03.4 — Rând mixt și spațiere + Golden Tests, S03.5 — Preview, hit-test și randare headless PNG, S04.1 — Controller de input și caret, S04.2 — Neume Mode, S04.3 — Lyrics Mode (+6 more)

### Community 4 - "InputProbeController"
Cohesion: 0.05
Nodes (38): App, EditorMode, FreeText, Ison, Lyrics, Neume, IProbeNode, Id (+30 more)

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

### Community 19 - "Task: S00.2 — Probă de fonturi, compunere psaltică și text"
Cohesion: 0.25
Nodes (7): Comenzi de verificare, Constrângeri tehnice critice (din `ez-glyph-dump.json`), Criterii de acceptare, Obiectiv observabil, Raport final, Scop, Task: S00.2 — Probă de fonturi, compunere psaltică și text

### Community 20 - "LoadedFont"
Cohesion: 0.13
Nodes (12): FontRegistry, TextFont, LoadedFont, CmapMode, FamilyName, FilePath, FontId, HbFace (+4 more)

### Community 21 - "EditorInputSurface.cs"
Cohesion: 0.24
Nodes (3): ByzWrite.Spikes.InputProbe.UI, ByzWrite.Spikes.InputProbe.Services, ByzWrite.Spikes.InputProbe.Models

### Community 22 - "DualToneAudioProbe.cs"
Cohesion: 0.10
Nodes (6): ByzWrite.Spikes.PlatformProbe, DualToneAudioProbe, DualToneAudioReport, PdfRasterProbe, PdfRasterReport, Program

### Community 23 - "ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio"
Cohesion: 0.20
Nodes (9): 1. Context, 2. Decision Summary, 3. Mandatory Invariant: Unified Shaping (Editor = PDF), 4. Exact APIs Consumed, 5. Native Assets & Supported Platforms Matrix, 6. Licensing Audit, 7. Rejected Alternatives, 8. Verification Evidence (+1 more)

### Community 24 - "font-probe/Models/FontProfileModels.cs"
Cohesion: 0.19
Nodes (11): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, ContextualVariantRule, CoordinatePoint, CoordinateUnit, Em (+3 more)

### Community 26 - "FontLoader"
Cohesion: 0.09
Nodes (10): Obiectiv observabil, CatalogLoader, NotationCatalog, FontProfileLoader, Program, CatalogValidator, ValidationSummary, FontLoader (+2 more)

### Community 27 - "ProbeTextInputMethodClient"
Cohesion: 0.05
Nodes (16): Comenzi de verificare, Context verificat, Criterii de acceptare, Obiectiv observabil, Scop, Task: S00.5 — Input și taste, EditorInputSurface, Controller (+8 more)

### Community 28 - "ByzWrite.csproj"
Cohesion: 0.09
Nodes (22): net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4), Avalonia.Themes.Fluent (12.1.4), Microsoft.NET.Sdk, net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4) (+14 more)

### Community 29 - "SubFontRole"
Cohesion: 0.15
Nodes (12): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor, SubFontRole, Fthora, Ison (+4 more)

### Community 30 - "Task: S00.4 — Alegerea dependențelor și probe PDF / Audio"
Cohesion: 0.40
Nodes (4): Context verificat, Criterii de acceptare, Obiectiv observabil, Task: S00.4 — Alegerea dependențelor și probe PDF / Audio

### Community 31 - "ProbeDisplayList"
Cohesion: 0.22
Nodes (6): Context verificat, Status implementare — ByzWrite, ProbeDisplayList, Observations for `S00.4` (Platform Dependencies), DisplayListControl, DisplayList

### Community 33 - "LoadedFont"
Cohesion: 0.13
Nodes (11): LoadedFont, ActualSha256, CmapMode, FamilyName, FilePath, FontId, HbFace, HbFont (+3 more)

### Community 34 - "4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)"
Cohesion: 0.15
Nodes (12): 1. Moduri de editare și comutare (`R02`, `R03`, `S00.5`), 2. Arhitectura de input în Avalonia (`S3`, `S04.1`, `S04.5`), 3. Diferențe de platformă: Windows vs. macOS (`R01`, `S00.5`), 4.1 `Neume Mode` (`F9`), 4.2 `Ison Mode` (`F10`), 4.3 `Free Text Mode` (`F11` — confirmat), 4.4 `Lyrics Mode` (`F12`), 4.5 Scurtături globale și navigare (+4 more)

### Community 35 - "NotationFontProfile"
Cohesion: 0.14
Nodes (10): Pași, CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos, LicensingMetadata, NotationFontProfile, ProfileLoader (+2 more)

### Community 37 - "AnchorRole"
Cohesion: 0.20
Nodes (10): AnchorRole, Above, Below, BottomRight, Center, Ison, Left, Lyrics (+2 more)

### Community 38 - "ContextualVariantRule"
Cohesion: 0.33
Nodes (6): PlacementMode, Advance, AnchorToBase, BackstrikeFromBaseEnd, BackstrikeFromBaseOrigin, OpenTypeMark

### Community 39 - "WidthClass"
Cohesion: 0.33
Nodes (5): ContextualCondition, WidthClass, Medium, Narrow, Wide

### Community 40 - "avalonia"
Cohesion: 0.26
Nodes (4): ByzWrite.Spikes.FontProbe, ByzWrite.Spikes.InputProbe, ByzWrite.Spikes.FontProbe.Rendering, Program

### Community 41 - "ByzWrite.ViewModels"
Cohesion: 0.32
Nodes (4): ByzWrite.ViewModels, MainViewModel, Greeting, ViewModelBase

### Community 43 - "3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)"
Cohesion: 0.12
Nodes (16): 1. Legenda statusului pe 4 axe, 2. Corecturi de denumire față de proba experimentală `S00.2`, 3.1 Semne de interval de bază (`IntervalBase` — 10 semne), 3.2 Semne de interval compuse (`IntervalCompound` — 6 semne), 3.3 Semne temporale (`TimeSign` — 7 semne), 3.4 Semne calitative (`QualitySign` — 5 semne), 3.5 Ftorale (`Fthora` — 4 semne), 3.6 Mărturii (`Martyria` — 7 semne) (+8 more)

### Community 44 - "Program.Main"
Cohesion: 0.25
Nodes (3): ByzWrite.Spikes.FontProbe.Export, App, GeometryReportWriter

### Community 45 - "ByzWrite — S00.5 Input, Modes & IME Probe"
Cohesion: 0.40
Nodes (4): ByzWrite — S00.5 Input, Modes & IME Probe, Checklist verificare manuală (Windows / macOS), Rulare Headless (verificare automată), Rulare Interactivă (Desktop)

### Community 47 - "IssueSeverity"
Cohesion: 0.12
Nodes (16): CatalogIssue, IssueOwner, Author, Engineering, Joint, IssueSeverity, BlockerForM0, Info (+8 more)

### Community 48 - "SpecimenRenderer.RenderMinimalSpecimen"
Cohesion: 0.28
Nodes (3): SpecimenGlyphRun, SpecimenRenderer, SpecimenRenderResult

### Community 49 - "DisplaySupportStatus"
Cohesion: 0.12
Nodes (15): AiSupportStatus, OutOfScopeV1, PlannedExtended, TargetV1, DisplaySupportStatus, MappedUnverified, Planned, Unsupported (+7 more)

### Community 50 - "CatalogModels.cs"
Cohesion: 0.20
Nodes (8): CatalogSignEntry, CatalogTier, ExtendedPlanned, MinimalVertical, CompatibilityRules, EzReference, MinimalPlaybackHint, ShortcutHint

### Community 51 - "catalog-probe/Models/FontProfileModels.cs"
Cohesion: 0.19
Nodes (7): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos, LicensingMetadata, NotationFontProfile, ProfileMetrics

### Community 52 - "ProbeSceneBuilder.Build"
Cohesion: 0.29
Nodes (5): GuideLine, ProbeSummary, ComponentSpec, ProbeClusterSpec, ProbeSceneBuilder

### Community 53 - "PositionedGlyphRun"
Cohesion: 0.26
Nodes (3): MeasuredInlineItem, PositionedGlyphRun, ShapedTextResult

### Community 55 - "ImmutableArray"
Cohesion: 0.25
Nodes (5): ContextualCondition, ContextualVariantRule, CoordinatePoint, GlyphRef, SignMapping

### Community 56 - "SignCategory"
Cohesion: 0.18
Nodes (11): SignCategory, Accidental, Fthora, IntervalBase, IntervalCompound, IsonIndicator, Martyria, MeasureAndBreath (+3 more)

### Community 57 - "AnchorRole"
Cohesion: 0.20
Nodes (10): AnchorRole, Above, Below, BottomRight, Center, Ison, Left, Lyrics (+2 more)

### Community 58 - "SpecimenRenderer.cs"
Cohesion: 0.36
Nodes (3): ByzWrite.Spikes.CatalogProbe.Models, ByzWrite.Spikes.CatalogProbe, ByzWrite.Spikes.CatalogProbe.Services

### Community 59 - "SemanticRole"
Cohesion: 0.29
Nodes (7): SemanticRole, AttachedComponent, BaseNeume, IsonIndicator, MartyriaBase, MartyriaComponent, StandaloneMark

### Community 60 - "SubFontRole"
Cohesion: 0.29
Nodes (7): SubFontRole, Fthora, Ison, LyricsText, Martyria, PrimaryNotation, Special

### Community 61 - "Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0)"
Cohesion: 0.33
Nodes (5): Comenzi de verificare, Context verificat, Criterii de acceptare, Scop, Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0)

### Community 62 - "CmapMode"
Cohesion: 0.33
Nodes (5): CmapMode, LegacyAscii, SymbolPua, Unicode, SubFontDescriptor

### Community 63 - "PlacementMode"
Cohesion: 0.33
Nodes (6): PlacementMode, Advance, AnchorToBase, BackstrikeFromBaseEnd, BackstrikeFromBaseOrigin, OpenTypeMark

### Community 64 - "EditingSupportStatus"
Cohesion: 0.40
Nodes (5): EditingSupportStatus, PendingSpec, Planned, Supported, Unsupported

### Community 65 - "ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe"
Cohesion: 0.40
Nodes (4): ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe, Chosen Composition Strategy: `GeometricAnchors`, Commands, Platform Verification Status

### Community 66 - "AdvancePolicy"
Cohesion: 0.50
Nodes (4): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance

### Community 67 - "ColorRole"
Cohesion: 0.50
Nodes (4): ColorRole, Accent, PrimaryInk, RubricRed

### Community 68 - "WidthClass"
Cohesion: 0.50
Nodes (4): WidthClass, Medium, Narrow, Wide

### Community 69 - "ColorRole"
Cohesion: 0.50
Nodes (4): ColorRole, Accent, PrimaryInk, RubricRed

### Community 70 - "CoordinateUnit"
Cohesion: 0.67
Nodes (3): CoordinateUnit, Em, Pt

## Knowledge Gaps
- **187 isolated node(s):** `MinimalVertical`, `ExtendedPlanned`, `IntervalBase`, `IntervalCompound`, `TimeSign` (+182 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 454 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **10 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `InputProbeController` connect `InputProbeController` to `MainWindow`, `SpecimenRenderer.RenderMinimalSpecimen`, `ProbeTextInputMethodClient`, `EditorInputSurface.cs`?**
  _High betweenness centrality (0.161) - this node is a cross-community bridge._
- **Are the 14 inferred relationships involving `InputProbeController` (e.g. with `Obiectiv observabil` and `App.App()`) actually correct?**
  _`InputProbeController` has 14 INFERRED edges - model-reasoned connections that need verification._
- **What connects `MinimalVertical`, `ExtendedPlanned`, `IntervalBase` to the rest of the system?**
  _187 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Stage 11 — Recunoaștere AI: evaluare și alegerea abordării` be split into smaller, more focused modules?**
  _Cohesion score 0.09090909090909091 - nodes in this community are weakly interconnected._
- **Why does `ProbeDisplayList` connect `ProbeDisplayList` to `DisplayListDrawOp`, `3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)`, `Program.Main`, `ByzWrite.Spikes.FontProbe.Models`, `Task: S00.2 — Probă de fonturi, compunere psaltică și text`, `ProbeSceneBuilder.Build`, `PositionedGlyphRun`, `ImmutableArray`, `ProbeDisplayList`, `Task: S00.6 — Înghețarea primului catalog (Poartă Stage 00 / M0)`, `Task: S00.4 — Alegerea dependențelor și probe PDF / Audio`?**
  _High betweenness centrality (0.102) - this node is a cross-community bridge._
- **Are the 7 inferred relationships involving `ProbeDisplayList` (e.g. with `7. Evaluarea Porții Stage 00 (`M0`)` and `Context verificat`) actually correct?**
  _`ProbeDisplayList` has 7 INFERRED edges - model-reasoned connections that need verification._
- **Should `Stage 05 — Salvare, recuperare și proiecte portabile` be split into smaller, more focused modules?**
  _Cohesion score 0.1 - nodes in this community are weakly interconnected._