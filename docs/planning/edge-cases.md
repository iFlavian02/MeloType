# Edge cases

[Original EC01–EC16 scenarios and mandatory outcomes](../../PLAN/edge-cases.md) are normative. The acceptance matrix maps every case to current evidence and future integrations.

## EC14 Background layout

EditorSession has revision and cancellation unit coverage. Production publication of async page geometry remains pending. Exercise Undo/Redo, revision transitions and same-revision settings/preview races in [S06.6](../../tasks/S06.6.md). Reject expired outputs from prior sessions even with equal revision numbers.

## EC15 Editing during playback

Semantic edits stop playback at or before publication. Viewport and selection changes retain playback. [S08.5](../../tasks/S08.5.md) owns device/lifecycle regression.

## EC17 Unfit geometry

A too-wide indivisible item occupies its own diagnosed line. A too-tall item or infeasible keep group must leave the page loop able to make forward progress. Expose diagnostics and preserve item identity. [ADR-002](decisions.md#adr-002) · [S06.2](../../tasks/S06.2.md)
