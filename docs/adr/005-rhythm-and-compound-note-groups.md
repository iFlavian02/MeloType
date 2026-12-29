# ADR 005: Rhythmic Signs, Neighbor Effects, Compound Note Groups, and Korona Persistence (`S09.4`)

- **Status:** Accepted (`S09.4`)
- **Date:** `2026-12-29`
- **Stage:** `S09.4` ([`tasks/S09.4.md`](../../tasks/S09.4.md))
- **References:** [`docs/music-semantics.md`](../music-semantics.md) · [`ADR-002`](002-extended-musical-semantics.md) · [`ADR-003`](003-scale-profiles-and-interpretation-state.md) · [`ADR-004`](004-martyria-fthora-context-rules.md) · [`CT-04`](../planning/contracts.md#ct-04-playback)

---

## 1. Context

`S09.1` approved the rhythmic rules (`SEM-RHY`), including additive prolongations, neighbor-affecting temporal modifiers (`gorgon`, `hyporrhoe + gorgon`, `digorgon`, `trigorgon`, `gorgon_dotted_left`, `digorgon_dotted`, `argon`), user-prompted `time.korona` (`addedBeats >= 1`), and 14 extended compound interval neumes. `S09.4` implements these rules in `ExtendedScoreInterpreter` while keeping `UseMinimalProfile: true` behavior identical to `MinimalScoreInterpreter` and keeping pending signs (`time.diargon`, `tempo.agogi`, `neume.oligon_kentemata_hypsili`) explicitly unsupported.

---

## 2. Decisions

1. **Semantic storage for `time.korona` (`ByzWrite.Core`):**
   - Added optional `int? AddedBeats { get; init; }` to `SignComponent` (defaults to `null` for backward compatibility).
   - `BookDocumentJsonCodec` emits `"addedBeats"` only when non-null and validates integer format on read.
   - `DocumentValidator` rejects `AddedBeats < 1` with `DiagnosticCodes.ContractInvalidFieldValue`.

2. **Immutable temporal & compound rule contracts (`ByzWrite.Playback.Contracts.ExtendedTemporalRules`):**
   - Added `TemporalModifierKind`, `ProlongationRule`, `TemporalModifierRule`, and `CompoundIntervalRule` (strictly immutable).
   - Added lookup tables for the 4 prolongations (`klasma`, `hapli`, `dipli`, `tripli`), 6 neighbor modifiers (`gorgon`, `digorgon`, `trigorgon`, `gorgon_dotted_left`, `digorgon_dotted`, `argon`), 14 approved extended compound signs, and pending signs (`time.diargon`, `tempo.agogi`, `neume.oligon_kentemata_hypsili`).
   - `Assets/notation/catalog-v1.json` remains unchanged in `S09.4` (catalog playback status updates and coverage reporting belong to `S09.5`).

3. **Three-pass extended interpretation (`ExtendedScoreInterpreter.CompileExtended`):**
   - **Pass 1:** Semantic, scale, martyria, fthora, accidental, and cluster decoding into ordered `ExtendedTimelineOp` records and `MelodyNoteDraft`s (preserving all `S09.2`/`S09.3` invariants).
   - **Pass 2:** Exact `RationalBeat` neighbor and compound temporal resolution across `MelodyNoteDraft`s, guarding boundaries and preventing negative/zero durations (`PLAYBACK_INVALID_DURATION` warning + safe fallback).
   - **Pass 3:** Cumulative exact `RationalBeat` assignment and ison span materialization, keeping ison transitions and `PlayFrom` aligned with neighbor-shortened notes.

4. **Single-division rational sample mapping (`TimelineSampleMap`):**
   - Updated `BuildTempoMap` and `BeatToFrame` to compute `((double)delta.Numerator * 60.0 * sampleRateHz) / ((double)delta.Denominator * tempoBpm)` directly from `RationalBeat` deltas rather than multiplying repeating-fraction doubles, eliminating cumulative sample rounding drift over long scores.

5. **Korona duration prompt UI (`ByzWrite.Application` + `ByzWrite.Desktop`):**
   - Added `IKoronaDurationPromptService`, `AvaloniaKoronaDurationPromptService`, `EditorInputController.KoronaPromptRequested`, `EditorSession.UpdateComponentAddedBeatsOnActiveCluster`, and an inline edit button on Korona entries in the active-cluster inspector.
   - Headless callers without a prompt service continue to attach `time.korona` with `AddedBeats = null` (interpreted as `+1` beat).

---

## 3. Consequences

- All approved temporal combinations and compound groups preserve exact `RationalBeat` durations and `SourceNodeId` attribution with zero cumulative sample drift across long fixtures.
- `UseMinimalProfile: true` remains 100% identical to `MinimalScoreInterpreter`.
- `S09.5` can focus on quality-sign ornamental no-ops, extended ison indicators, catalog status updates, and the editing vs playback coverage report.
