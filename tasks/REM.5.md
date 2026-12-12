# REM.5 — Enforce the existing Desktop composition dependency rule

**Objective.** Enforce the existing Desktop composition dependency rule.

**Requires.** None.

**References.** [CT-01](../docs/planning/contracts.md#ct-01-editing-and-change-notification)

## Code context

Paths beginning with a module name are under `src/ByzWrite.<module>/`.

- Read and change around tests/ByzWrite.UnitTests/Architecture/ArchitectureTests.cs, Desktop/Composition/SkiaLinePreviewPainter.cs, Desktop/Controls.

## Requirements

- R1. P2. Clarify and test the allowed Desktop composition adapter boundary, including the existing painter. Current enforcement covers Views/ViewModels and misses Controls and other namespaces. Preserve Core semantic type access used by Desktop and document exact allowance. Move code only for a demonstrated violation of the agreed boundary.

## Acceptance and verification

- AC1 [R1]. Prove a negative case outside Desktop Composition is caught and approved CompositionRoot/painter references pass. Run architecture tests and headless rendering checks. If stricter direction needs code movement, document decision separately.
