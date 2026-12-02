# Graph Report - ByzWrite  (2026-11-23)

## Corpus Check
- Corpus is ~8,603 words - fits in a single context window. You may not need a graph.

## Summary
- 110 nodes · 125 edges · 14 communities (9 shown, 5 thin omitted)
- Extraction: 91% EXTRACTED · 9% INFERRED · 0% AMBIGUOUS · INFERRED: 11 edges (avg confidence: 0.9)
- Token cost: 0 input · 0 output

## Community Hubs (Navigation)
- Document Model & Storage
- Editor Modes & Neumes
- Avalonia XAML & Namespaces
- Desktop App & Window
- Project SDK & NuGet
- Layered Solution Architecture
- MVVM ViewModels
- Layout & Audio Playback
- AI Transcription Pipeline
- Delivery Milestones M0-M5
- ViewLocator Data Template
- .NET 10 LTS Policy
- Plan & Neanes Reference
- AI Recognition Lab

## God Nodes (most connected - your core abstractions)
1. `NeumeCluster` - 7 edges
2. `DocumentSnapshot` - 6 edges
3. `ILayoutEngine` - 6 edges
4. `App` - 5 edges
5. `Psaltic.Infrastructure` - 5 edges
6. `Psaltic.Desktop` - 5 edges
7. `EditorSession` - 5 edges
8. `ViewLocator` - 4 edges
9. `ByzWrite.ViewModels` - 4 edges
10. `MainViewModel` - 4 edges

## Surprising Connections (you probably didn't know these)
- `MainViewModel` --inherits--> `ViewModelBase`  [EXTRACTED]
  ViewModels/MainViewModel.cs → ViewModels/ViewModelBase.cs

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Three Synchronized Document Representations** — plan_tehnic_editor_psaltic_documentsnapshot, plan_tehnic_editor_psaltic_layoutsnapshot, plan_tehnic_editor_psaltic_performancetimeline, plan_tehnic_editor_psaltic_documentrevision [EXTRACTED 1.00]
- **Melodos-Inspired Four Editor Modes** — plan_tehnic_editor_psaltic_editorsession, plan_tehnic_editor_psaltic_neume_mode, plan_tehnic_editor_psaltic_ison_mode, plan_tehnic_editor_psaltic_free_text_mode, plan_tehnic_editor_psaltic_lyrics_mode [EXTRACTED 1.00]
- **AI-Assisted Transcription Proposal & Import Flow** — plan_tehnic_editor_psaltic_ipdfrasterizer, plan_tehnic_editor_psaltic_itranscriptionprovider, plan_tehnic_editor_psaltic_transcriptionrequest, plan_tehnic_editor_psaltic_transcriptionproposal, plan_tehnic_editor_psaltic_insertionbookmark, plan_tehnic_editor_psaltic_transcriptionimporter [EXTRACTED 1.00]

## Communities (14 total, 5 thin omitted)

### Community 0 - "Document Model & Storage"
Cohesion: 0.15
Nodes (13): assets/notation, BookDocument, ChangeSet, DocumentReducer.Apply, DocumentSnapshot, DocumentValidator.Validate, ILayoutEngine, IProjectStore (+5 more)

### Community 1 - "Editor Modes & Neumes"
Cohesion: 0.16
Nodes (14): EditorSession, FlowParagraph, Free Text Mode (F11), INotationMetrics, Ison Mode (F10), IsonChange, Lyrics Mode (F12), Neume Mode (F9) (+6 more)

### Community 3 - "Desktop App & Window"
Cohesion: 0.20
Nodes (3): App, Program, MainWindow

### Community 4 - "Project SDK & NuGet"
Cohesion: 0.22
Nodes (8): net10.0, Avalonia (12.1.4), Avalonia.Desktop (12.1.4), Avalonia.Fonts.Inter (12.1.4), Avalonia.Themes.Fluent (12.1.4), AvaloniaUI.DiagnosticsSupport (2.2.3), CommunityToolkit.Mvvm (8.4.2), Microsoft.NET.Sdk

### Community 5 - "Layered Solution Architecture"
Cohesion: 0.39
Nodes (9): Avalonia UI Framework, Psaltic.Application, Psaltic.Core, Psaltic.Desktop, Psaltic.Infrastructure, Psaltic.Layout, Psaltic.Playback, S2 — Avalonia custom controls (+1 more)

### Community 6 - "MVVM ViewModels"
Cohesion: 0.32
Nodes (4): ByzWrite.ViewModels, MainViewModel, Greeting, ViewModelBase

### Community 7 - "Layout & Audio Playback"
Cohesion: 0.25
Nodes (6): IAudioOutput, IPdfExporter, IScoreInterpreter, LayoutSnapshot, PerformanceEvent, PerformanceTimeline

### Community 8 - "AI Transcription Pipeline"
Cohesion: 0.29
Nodes (7): InsertionBookmark, IPdfRasterizer, ITranscriptionProvider, TranscriptionImporter, TranscriptionProposal, TranscriptionRequest, TranscriptionUnknown

### Community 9 - "Delivery Milestones M0-M5"
Cohesion: 0.40
Nodes (6): M0 — Fezabilitate (Stage 00), M1 — Editor minim (Stages 01–05), M2 — Carte utilizabilă (Stages 06–07), M3 — Audiție (Stages 08–09), M4 — Transcriere asistată (Stages 10–12), M5 — Versiune de licență (Stages 13–14)

## Knowledge Gaps
- **34 isolated node(s):** `net10.0`, `Avalonia (12.1.4)`, `Avalonia.Desktop (12.1.4)`, `Avalonia.Themes.Fluent (12.1.4)`, `Avalonia.Fonts.Inter (12.1.4)` (+29 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 49 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **5 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `DocumentSnapshot` connect `Document Model & Storage` to `Layout & Audio Playback`?**
  _High betweenness centrality (0.074) - this node is a cross-community bridge._
- **Are the 2 inferred relationships involving `ILayoutEngine` (e.g. with `INotationMetrics` and `ITextShaper`) actually correct?**
  _`ILayoutEngine` has 2 INFERRED edges - model-reasoned connections that need verification._
- **What connects `net10.0`, `Avalonia (12.1.4)`, `Avalonia.Desktop (12.1.4)` to the rest of the system?**
  _34 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Why does `NeumeCluster` connect `Editor Modes & Neumes` to `Document Model & Storage`?**
  _High betweenness centrality (0.066) - this node is a cross-community bridge._
- **Why does `ILayoutEngine` connect `Document Model & Storage` to `Editor Modes & Neumes`, `Layout & Audio Playback`?**
  _High betweenness centrality (0.061) - this node is a cross-community bridge._