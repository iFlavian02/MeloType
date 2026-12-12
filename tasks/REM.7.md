# REM.7 — Resolve permitted compatible font coverage for book PDF and packages

**Objective.** Resolve permitted compatible font coverage for book PDF and packages.

**Requires.** None.

**References.** [CT-01](../docs/planning/contracts.md#ct-01-editing-and-change-notification) · [ADR-003](../docs/planning/decisions.md#adr-003)

## Code context

Paths beginning with a module name are under `src/ByzWrite.<module>/`.

- Read and change around Assets/notation/profiles/ez-psaltica-v1.json, docs/notation-catalog.md, docs/adr/001-platform-dependencies.md.

## Requirements

- R1. P1 before shipping a representative PDF/package. Author supplies EZ permission evidence or a legitimate compatible candidate. Verify rights separately for redistributing, package embedding, PDF embedding and outlines. Do not infer permission from probe success. Verify glyph/anchor coverage if a new profile is needed.

## Acceptance and verification

- AC1 [R1]. Record provenance and permitted operations per face. Demonstrate mixed notation geometry with the permitted profile, or keep the identified release restriction and diagnostic explicit under ADR-003.
