# ByzWrite

## Product

Chant authors write a mixed score, correct it by hand, audition melody with one ison voice, save a portable book and export matching PDF. A separate workflow takes a rectangular region from a PDF, photo or clipboard snippet through recognition and review into editable notation.

The thesis release targets summer 2028, Windows and macOS, with an English default and localizable UI. Keep the desktop editor offline-capable, support representative 200+ page books, and choose recognition only after measured evaluation. Tables, columns, footnotes, historical manuscripts, accounts, realtime collaboration and cloud sync are outside release scope. The stack is .NET 10, Avalonia, HarfBuzz and Skia.

## Implement one task

For “Implement S06.1 following PLAN.md”:

1. Read [AGENTS.md](AGENTS.md) and derive the stage prefix from the task ID.
2. Open only `plans/S06.md` and `tasks/S06.1.md`, substituting the requested ID. Load only their referenced sections and affected code.
3. Check actual dependencies and evidence. Report a precise blocker if a prerequisite is unavailable. Historical baseline tasks are read-only evidence. Use the linked remediation task for a gap.
4. Implement the requested outcome on the current stage branch. Use a fresh session per substantial task. Pass only task ID, constraints, code and checks if delegation is authorized.
5. Run the task checks and relevant regression suites. Evaluate the stage gate when integrating the stage. Record completed IDs and verification evidence in the stage branch or PR. Report failures and pending manual checks.

## Roadmap

| Stage | Outcome | Specification |
| --- | --- | --- |
| S00 | Feasibility and notation catalog · baseline | [Stage](plans/S00.md) |
| S01 | Solution, shell and CI · baseline | [Stage](plans/S01.md) |
| S02 | Immutable semantic model and transactions · baseline | [Stage](plans/S02.md) |
| S03 | Font resolution and mixed rows · baseline | [Stage](plans/S03.md) |
| S04 | Four editor modes and interactions · baseline | [Stage](plans/S04.md) |
| S05 | Portable persistence and recovery · baseline | [Stage](plans/S05.md) |
| S06 | Wrap and paginate long scores · next | [Stage](plans/S06.md) |
| S07 | Finish a book and export matching PDF | [Stage](plans/S07.md) |
| S08 | Listen to melody and ison | [Stage](plans/S08.md) |
| S09 | Validate extended musical interpretation | [Stage](plans/S09.md) |
| S10 | Select and prepare a PDF or image passage | [Stage](plans/S10.md) |
| S11 | Measure and choose a recognition approach | [Stage](plans/S11.md) |
| S12 | Review and insert recognition as editable notation | [Stage](plans/S12.md) |
| S13 | Harden the integrated editor for release | [Stage](plans/S13.md) |
| S14 | Package and demonstrate the thesis release | [Stage](plans/S14.md) |
| REM | Prioritized baseline remediation | [Tasks](plans/REM.md) |

## References

[Architecture](docs/planning/architecture.md) · [Domain](docs/planning/domain-model.md) · [Contracts](docs/planning/contracts.md) · [Conventions](docs/planning/conventions.md) · [Edge cases](docs/planning/edge-cases.md) · [Acceptance and coverage](docs/planning/acceptance-criteria.md) · [Decisions](docs/planning/decisions.md) · [Migration report](docs/planning/migration-report.md)

[Original plan and historical statuses](PLAN/README.md) remain available for provenance. Use this file for execution routing.
