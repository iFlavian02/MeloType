# REM.4 — Make recovery package and metadata publication interruption-safe

**Objective.** Make recovery package and metadata publication interruption-safe.

**Requires.** [REM.3](REM.3.md).

**References.** [CT-01](../docs/planning/contracts.md#ct-01-editing-and-change-notification)

## Code context

Paths beginning with a module name are under `src/ByzWrite.<module>/`.

- Read and change around Infrastructure/Storage/LocalRecoveryStore.cs, Application/Contracts/IRecoveryStore.cs, Core/Contracts/RecoverySnapshotModels.cs.

## Requirements

- R1. P1. Fault-inject interruption between package and metadata replacements. Determine whether pairing can surface mismatched revisions, lose the last usable recovery or expose stale saved metadata. If reproduced, commit a validated generation consistently and retain compatible reads of existing recovery data.

## Acceptance and verification

- AC1 [R1]. Verify previous or new complete generation after each simulated interruption and restart, with all assets and original file intact. Exercise autosave/manual-save ordering and cleanup. Extend IntegrationTests Storage.
