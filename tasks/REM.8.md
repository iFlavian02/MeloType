# REM.8 — Expose compatible music and text font selection

**Objective.** Authors select a usable notation profile or text face through the editor, and the choice survives save and reopen.

**Requires.** None.

**References.** [DM-03](../docs/planning/domain-model.md#dm-03-caret-anchors-and-fonts) · [CT-03](../docs/planning/contracts.md#ct-03-package-resource-and-export).

## Code context

- Read [IFontResolver](../src/ByzWrite.Layout/Contracts/IFontResolver.cs), [MainViewModel](../src/ByzWrite.Desktop/ViewModels/MainViewModel.cs), [FreeTextStyleModel](../src/ByzWrite.Application/Editing/FreeTextStyleModel.cs), and the existing font, persistence and Free Text tests.

## Requirements

- R1. Use the existing compatible-profile enumeration for notation choices and installed faces for free text. Connect selections to existing style/edit transactions and refresh geometry. Preserve semantic SignIds, lyrics, ison, manual offsets and Undo. Keep unavailable or incompatible profiles out of the selectable list and retain missing-font diagnostics for existing documents.

## Scope limits

P1 before M2. Use compatible, permitted test fixtures. Font rights and profile authoring are covered by REM.7.

## Acceptance and verification

- AC1 [R1]. Choose a compatible music profile and a different text face, Undo and redo, reopen the package and verify exact profile/font identity with stable semantic data. Try an arbitrary or missing music font and confirm it cannot silently replace the score. Extend headless DesktopTests and relevant resolver/storage tests.
