# Architecture

## ARCH-01 Component boundaries

| Owner | Current responsibility and allowed project dependencies |
| --- | --- |
| Core | Semantic records, validation, contracts, immutable transactions. BCL only. |
| Application | Session, input, Undo, workspace, autosave and ports. Core only. |
| Layout | Point geometry, row composition, fonts and hit-testing contracts. Core only. |
| Playback | Currently compilation, PCM output and timeline contracts. Core only. |
| Infrastructure | Package/archive, native font/rendering, PDF/audio/recognition adapters. May reference Core, Application, Layout and Playback. |
| Desktop | Avalonia shell and surface, input/IME adaptors, composition. Uses semantic IDs/types from Core and Application/Layout/Playback. Infrastructure restriction and test gap in [REM.5](../../tasks/REM.5.md). |

The solution and application roots are `ByzWrite.sln` and `src/ByzWrite.*`. Constructor injection starts at [CompositionRoot](../../src/ByzWrite.Desktop/Composition/CompositionRoot.cs) and [infrastructure registrations](../../src/ByzWrite.Infrastructure/DependencyInjection/InfrastructureServiceCollectionExtensions.cs). Production is a local modular desktop process. A separate local worker is conditional on recognition evidence. A public server or database has no release dependency.

## ARCH-02 From input to save and recovery

F9–F12 and the toolbar select a mode. Avalonia sends shortcuts via KeyDown and committed Unicode via TextInput/IME. EditorSession applies reducer transactions and updates selection, Undo and current snapshot. MainViewModel lays out the active paragraph via SingleLineLayoutEngine, and the surface draws the shaped display list. ProjectDocumentWorkspace coordinates file dialogs, documented package migration and Save/Save As through PsbookProjectStore. Save validates a temporary package before same-directory atomic replacement. A write failure keeps the old archive usable.

AutosaveCoordinator captures a snapshot under its session/generation rules and delegates to LocalRecoveryStore. On restart freshness determines whether to offer an actionable recovery. Recovery opens a dirty workspace and requires an explicit save. The package-and-metadata write has an interruption window and the clock regression has separate remediation. [REM.3](../../tasks/REM.3.md) · [REM.4](../../tasks/REM.4.md)

## ARCH-03 Derived data and asynchronous ownership

DocumentSnapshot is semantic and authoritative. LayoutSnapshot is the intended paged rendering/hit-test contract. The desktop path currently holds SingleLineLayoutResult with multiple explicit rows. PerformanceTimeline is the revision-bound audio representation. The production interpreter/transport remain pending. Layout and audio outputs are disposable derived data. Stable semantic IDs connect glyphs, carets and audio events.

In S06, Desktop schedules layout work across Application and Layout through their existing public APIs. The worker takes immutable data. Marshal publication to the UI owner and reject stale session/revision/generation results. Capture or synchronize font and cache inputs based on the code they use. Do not establish an Application-to-Layout project reference. S07 reuses this point display list for export.
