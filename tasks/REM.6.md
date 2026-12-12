# REM.6 — Collect Windows and Mac feasibility and M1 evidence

**Objective.** Collect Windows and Mac feasibility and M1 evidence.

**Requires.** None.

**References.** [CT-01](../docs/planning/contracts.md#ct-01-editing-and-change-notification)

## Code context

Paths beginning with a module name are under `src/ByzWrite.<module>/`.

- Read and change around spikes/platform-probe, spikes/input-probe, .github/workflows/ci.yml, tests/ByzWrite.DesktopTests.

## Requirements

- R1. P1 when Mac available. Collect real Mac proof for font/UI parity, text composition, F9–F12 and native interception, save/recover and smoke PDF/audio probes. Identify exact CI run and deployment target. User supplies access to Mac hardware.

## Acceptance and verification

- AC1 [R1]. Record actual build/test/publish evidence separately from interactive findings, and Windows comparison when relevant. Run the four-mode/Undo/save-load M1 path. Missing access stays open.
