# REM.3 — Stabilize the S05 recovery freshness regression

**Objective.** Stabilize the S05 recovery freshness regression.

**Requires.** None.

**References.** [CT-01](../docs/planning/contracts.md#ct-01-editing-and-change-notification)

## Code context

Paths beginning with a module name are under `src/ByzWrite.<module>/`.

- Read and change around Infrastructure/Storage/PsbookProjectStore.cs, Infrastructure/Storage/LocalRecoveryStore.cs, tests/ByzWrite.IntegrationTests/Storage/LocalRecoveryStoreTests.cs.

## Requirements

- R1. P0. Reproduce the fixed recovery clock versus live save clock ordering. Use consistent controlled times or derive the recovery timestamp from an observed save timestamp. Keep newer-manual-save precedence and existing assertions. Treat any residual production fault separately from fixture setup.

## Acceptance and verification

- AC1 [R1]. Run the forced-close case with a wall clock after 2026-12-10 and run the complete integration suite. Verify actionable recovery and suppression of stale snapshots. This baseline exception does not block layout.
