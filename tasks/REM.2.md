# REM.2 — Finish the early structured recognition probe

**Objective.** Finish the early structured recognition probe.

**Requires.** [REM.1](REM.1.md).

**References.** [CT-01](../docs/planning/contracts.md#ct-01-editing-and-change-notification) · [ADR-004](../docs/planning/decisions.md#adr-004)

## Code context

Paths beginning with a module name are under `src/ByzWrite.<module>/`.

- Read and change around docs/fixtures.md, docs/contracts/transcription-proposal.schema.json, proposed tools/recognition-lab.

## Requirements

- R1. P1 before S11.3. Pick 10–20 diverse eligible examples for a UI-free structured probe. Preserve local-only handling, and use online trials only for eligible synthetic/explicitly published samples. The author supplies approved access/credentials if an online run is needed. A private held-out set remains untouched.

## Acceptance and verification

- AC1 [R1]. Compare with manually reviewed truth including relations, report errors by category, record model/config and quarantine all exposed samples from blind test. Record current access/eligibility blocker if still unavailable.
