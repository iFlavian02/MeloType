# Contracts

## CT-01 Editing and change notification

[DocumentReducer](../../src/ByzWrite.Core/Editing/DocumentReducer.cs) applies all-or-nothing EditTransaction and returns the new snapshot, ChangeSet, undo data and remapping. Validate section contiguity and catalog compatibility. Propagate diagnostics without mutating the old snapshot. [EditorSession](../../src/ByzWrite.Application/Editing/EditorSession.cs) manages identity/revision, caret, preview, Undo/Redo and layout job cancellation. A Save As can rebind DocumentId with SessionId and revision retained.

## CT-02 Layout, display and overflow

[ILayoutEngine](../../src/ByzWrite.Layout/Contracts/ILayoutEngine.cs) defines the async destination contract with PageSettings, optional ChangeSet and cancellation. [SingleLineLayoutEngine](../../src/ByzWrite.Layout/Lines/SingleLineLayoutEngine.cs) currently lays out an entire active paragraph with explicit rows and no width-based wrapping. Reuse shaping, font identity, component geometry and affinity maps. S06 must preserve stable source spans, unified pt positions, all vertical ink extents and actual left/right extents when deciding breaks. See [layout policies](../../PLAN/contracts.md) §3.1 and [ADR-002](decisions.md#adr-002).

Cache hit keys must reflect layout inputs, including compatible resolved fonts, resource/settings changes and the known base revision. Test incremental equivalence with the full path. Desktop uses page-local transforms and bounded visible rendering. Page glyph commands and image/decoration references need an explicit, immutable interchange that satisfies screen and PDF. Extend contract types where the existing glyph-only records cannot express needed data.

## CT-03 Package, resource and export

[IProjectStore](../../src/ByzWrite.Application/Contracts/IProjectStore.cs), [package schema](../contracts/project-manifest.schema.json) and [document schema](../contracts/book-document.schema.json) describe portable ZIP files with document, manifest and supported assets. Keep session IDs, Undo and view/layout caches out of saved files. Legacy 0.9 migration is explicit and requires Save As. Reject future versions, unsafe archives and missing required references. Save As is an independent document and carries required resources.

[IPdfExporter](../../src/ByzWrite.Layout/Contracts/IPdfExporter.cs) is a future production integration point. Existing identical-export preflight covers unavailable resources. S07 must additionally enforce permitted embedding or separately authorized vector outlines and identify affected fonts. Approval to redistribute, embed in packages, embed PDF fonts and render outlines are distinct evidence. The view and exporter consume the same shaped glyphs, font binaries and positions. [ADR-003](decisions.md#adr-003)

## CT-04 Playback

[Playback contracts](../../src/ByzWrite.Playback/Contracts) define compile, audio device stream and rational timing. Treat device sample position as ground truth for highlight. PlayFrom compiles prior context, starts at the selected source event and restores an already active ison. Stop on semantic edit, retain across scroll and selection, and report unsupported musical symbols. [Playback policies](../../PLAN/contracts.md) §3.2.

## CT-05 Imports and recognition

[Application ports and importer](../../src/ByzWrite.Application/Contracts), [transcription schemas](../contracts) and [Core transcription validator](../../src/ByzWrite.Core/Contracts/TranscriptionContractValidator.cs) are canonical. Request, proposal, Insert bookmark and package schema have separate lifecycles. Provider returns a proposal, then validation and review precede one edit transaction. Bookmark keeps identity, revision and logical neighbors, never reused pixels. Unknowns and missing starting context require explicit handling. [Data eligibility](decisions.md#adr-004) · [AI policies](../../PLAN/contracts.md) §3.3.
