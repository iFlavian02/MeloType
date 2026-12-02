# Graph Report - ByzWrite  (2026-12-02)

## Corpus Check
- 43 files · ~57,557 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 13 file(s) not represented in the graph (top: .axaml 4, .TTF 4, .ttf 2)

## Summary
- 464 nodes · 691 edges · 33 communities (31 shown, 2 thin omitted)
- Extraction: 94% EXTRACTED · 6% INFERRED · 0% AMBIGUOUS · INFERRED: 39 edges (avg confidence: 0.88)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `cf78801b`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Stage 11 — Recunoaștere AI: evaluare și alegerea abordării
- Stage 05 — Salvare, recuperare și proiecte portabile
- Avalonia XAML & Namespaces
- Stage 04 — Editor interactiv și cele patru moduri
- ByzWrite.csproj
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
- ProbeDisplayList
- LoadedFont
- ClusterComposer.Compose
- FontProfileModels.cs
- NotationFontProfile
- SignMapping
- AnchorRole
- ProfileValidator
- WidthClass
- FontProbe.csproj
- SubFontRole
- ContextualVariantRule
- PlacementMode
- CompositionStrategy

## God Nodes (most connected - your core abstractions)
1. `LoadedFont` - 29 edges
2. `ProbeDisplayList` - 19 edges
3. `AnchorRole` - 17 edges
4. `NotationFontProfile` - 17 edges
5. `SignMapping` - 17 edges
6. `FontRegistry` - 15 edges
7. `PositionedGlyphRun` - 13 edges
8. `ByzWrite.Spikes.FontProbe.Models` - 12 edges
9. `ProfileValidator` - 11 edges
10. `ClusterComposer` - 11 edges

## Surprising Connections (you probably didn't know these)
- `Obiectiv observabil` --references--> `NotationFontProfile`  [INFERRED]
  docs/tasks/S00.2.md → spikes/font-probe/Models/FontProfileModels.cs
- `Context verificat` --references--> `ProbeDisplayList`  [INFERRED]
  docs/tasks/S00.2.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Status implementare — ByzWrite` --references--> `ProbeDisplayList`  [INFERRED]
  PLAN/status.md → spikes/font-probe/Models/ProbeDisplayList.cs
- `Pași` --references--> `DisplayListRenderer`  [INFERRED]
  docs/tasks/S00.2.md → spikes/font-probe/Rendering/DisplayListRenderer.cs
- `Pași` --references--> `ClusterComposer`  [INFERRED]
  docs/tasks/S00.2.md → spikes/font-probe/Services/ClusterComposer.cs

## Import Cycles
- None detected.

## Communities (33 total, 2 thin omitted)

### Community 0 - "Stage 11 — Recunoaștere AI: evaluare și alegerea abordării"
Cohesion: 0.09
Nodes (21): S10.1 — Vizualizator PDF, S10.2 — Fotografii și snip-uri, S10.3 — Coordonatele selecției, S10.4 — Pregătirea imaginii, S10.5 — Cererea și bookmarkul, S11.1 — Dataset și protocol, S11.2 — Ground truth structurat, S11.3 — Baseline multimodal (+13 more)

### Community 1 - "Stage 05 — Salvare, recuperare și proiecte portabile"
Cohesion: 0.10
Nodes (19): S05.1 — Serializare versionată, S05.2 — Save/Open/Save As, S05.3 — Migrații și validarea arhivei, S05.4 — Autosave și recovery, S05.5 — Resurse și fonturi lipsă, S06.1 — Ruperea rândurilor, S06.2 — Paginare A4, S06.3 — Pagini virtualizate (+11 more)

### Community 2 - "Avalonia XAML & Namespaces"
Cohesion: 0.11
Nodes (8): App, ByzWrite.ViewModels, Program, MainWindow, MainViewModel, Greeting, ViewModelBase, MainWindow

### Community 3 - "Stage 04 — Editor interactiv și cele patru moduri"
Cohesion: 0.13
Nodes (14): S03.1 — Resolver de fonturi, S03.2 — Text shaping (HarfBuzz), S03.3 — Compoziție de cluster + Golden Tests geometrice, S03.4 — Rând mixt și spațiere + Golden Tests, S03.5 — Preview, hit-test și randare headless PNG, S04.1 — Controller de input și caret, S04.2 — Neume Mode, S04.3 — Lyrics Mode (+6 more)

### Community 4 - "ByzWrite.csproj"
Cohesion: 0.22
Nodes (8): net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4), Avalonia.Themes.Fluent (12.1.4), Microsoft.NET.Sdk, Avalonia.Fonts.Inter (12.1.4), AvaloniaUI.DiagnosticsSupport (2.2.3), CommunityToolkit.Mvvm (8.4.2)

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

### Community 10 - "DisplayListDrawOp"
Cohesion: 0.08
Nodes (10): ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe, Chosen Composition Strategy: `GeometricAnchors`, Commands, Observations for `S00.4` (Platform Dependencies), Platform Verification Status, DisplayListControl, DisplayList, DisplayListDrawOp (+2 more)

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

### Community 18 - "ByzWrite.Spikes.FontProbe.Models"
Cohesion: 0.08
Nodes (10): ByzWrite.Spikes.FontProbe, ByzWrite.Spikes.FontProbe.UI, ByzWrite.Spikes.FontProbe.Models, ByzWrite.Spikes.FontProbe.Rendering, ByzWrite.Spikes.FontProbe.Export, ByzWrite.Views, ByzWrite.Spikes.FontProbe.Services, ByzWrite (+2 more)

### Community 19 - "ProbeDisplayList"
Cohesion: 0.08
Nodes (16): Comenzi de verificare, Constrângeri tehnice critice (din `ez-glyph-dump.json`), Context verificat, Criterii de acceptare, Obiectiv observabil, Raport final, Scop, Task: S00.2 — Probă de fonturi, compunere psaltică și text (+8 more)

### Community 20 - "LoadedFont"
Cohesion: 0.08
Nodes (16): CmapMode, LegacyAscii, SymbolPua, Unicode, FontRegistry, TextFont, LoadedFont, CmapMode (+8 more)

### Community 21 - "ClusterComposer.Compose"
Cohesion: 0.21
Nodes (6): PositionedGlyphRun, ComponentSpec, ComposedCluster, ProbeClusterSpec, ProbeSceneBuilder, ShapedTextResult

### Community 22 - "FontProfileModels.cs"
Cohesion: 0.15
Nodes (7): CoordinatePoint, CoordinateUnit, Em, Pt, LicensingMetadata, ProfileMetrics, SubFontDescriptor

### Community 23 - "NotationFontProfile"
Cohesion: 0.25
Nodes (4): Pași, GlyphRef, NotationFontProfile, ProfileLoader

### Community 24 - "SignMapping"
Cohesion: 0.22
Nodes (6): ColorRole, Accent, PrimaryInk, RubricRed, SignMapping, ClusterComposer

### Community 25 - "AnchorRole"
Cohesion: 0.20
Nodes (10): AnchorRole, Above, Below, BottomRight, Center, Ison, Left, Lyrics (+2 more)

### Community 27 - "WidthClass"
Cohesion: 0.31
Nodes (5): ContextualCondition, WidthClass, Medium, Narrow, Wide

### Community 28 - "FontProbe.csproj"
Cohesion: 0.25
Nodes (7): HarfBuzzSharp (8.3.1.3), SkiaSharp (3.119.4), net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4), Avalonia.Themes.Fluent (12.1.4), Microsoft.NET.Sdk

### Community 29 - "SubFontRole"
Cohesion: 0.29
Nodes (7): SubFontRole, Fthora, Ison, LyricsText, Martyria, PrimaryNotation, Special

### Community 30 - "ContextualVariantRule"
Cohesion: 0.33
Nodes (5): AdvancePolicy, ExplicitEm, UseFontAdvance, ZeroAdvance, ContextualVariantRule

### Community 31 - "PlacementMode"
Cohesion: 0.33
Nodes (6): PlacementMode, Advance, AnchorToBase, BackstrikeFromBaseEnd, BackstrikeFromBaseOrigin, OpenTypeMark

### Community 32 - "CompositionStrategy"
Cohesion: 0.50
Nodes (4): CompositionStrategy, GeometricAnchors, Hybrid, OpenTypeGpos

## Knowledge Gaps
- **65 isolated node(s):** `net10.0`, `Avalonia (12.1.4)`, `Avalonia.Desktop (12.1.4)`, `Avalonia.Themes.Fluent (12.1.4)`, `Avalonia.Fonts.Inter (12.1.4)` (+60 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 253 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **2 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `ByzWrite.Spikes.FontProbe.Models` connect `ByzWrite.Spikes.FontProbe.Models` to `ProbeDisplayList`, `ClusterComposer.Compose`, `FontProfileModels.cs`?**
  _High betweenness centrality (0.103) - this node is a cross-community bridge._
- **Are the 4 inferred relationships involving `ProbeDisplayList` (e.g. with `Context verificat` and `Obiectiv observabil`) actually correct?**
  _`ProbeDisplayList` has 4 INFERRED edges - model-reasoned connections that need verification._
- **What connects `net10.0`, `Avalonia (12.1.4)`, `Avalonia.Desktop (12.1.4)` to the rest of the system?**
  _65 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Stage 11 — Recunoaștere AI: evaluare și alegerea abordării` be split into smaller, more focused modules?**
  _Cohesion score 0.09090909090909091 - nodes in this community are weakly interconnected._
- **Why does `ProbeDisplayList` connect `ProbeDisplayList` to `DisplayListDrawOp`, `ClusterComposer.Compose`, `NotationFontProfile`?**
  _High betweenness centrality (0.079) - this node is a cross-community bridge._
- **Are the 2 inferred relationships involving `NotationFontProfile` (e.g. with `Obiectiv observabil` and `Pași`) actually correct?**
  _`NotationFontProfile` has 2 INFERRED edges - model-reasoned connections that need verification._
- **Should `Stage 05 — Salvare, recuperare și proiecte portabile` be split into smaller, more focused modules?**
  _Cohesion score 0.1 - nodes in this community are weakly interconnected._