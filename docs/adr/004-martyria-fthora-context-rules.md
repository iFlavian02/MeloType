# ADR 004: Martyria, Fthora, Accidental, and Ison Context Rules (`S09.3`)

- **Status:** Accepted (`S09.3`)
- **Date:** `2026-12-29`
- **Stage:** `S09.3` ([`tasks/S09.3.md`](../../tasks/S09.3.md))
- **References:** [`docs/music-semantics.md`](../music-semantics.md) · [`ADR-002`](002-extended-musical-semantics.md) · [`ADR-003`](003-scale-profiles-and-interpretation-state.md) · [`CT-04`](../planning/contracts.md#ct-04-playback)

---

## 1. Context

`S09.1` approved the semantic rules for martyria roles (`SEM-MART`), the 12 standard fthoras (`SEM-FTH`), the 6 single-cluster accidentals (`SEM-ACC`), and sustained ison behavior across scale changes (`SEM-ISON`). `S09.2` introduced immutable `ScaleDefinition`, `ScaleProfileRegistry`, `MusicalInterpretationState`, and `ExtendedScoreInterpreter`. `S09.3` applies those approved context rules in `ExtendedScoreInterpreter` while keeping `UseMinimalProfile: true` behavior identical to `MinimalScoreInterpreter` and keeping chroai (`fthora.zygos`, `fthora.kliton`, `fthora.spathi`) explicitly unsupported.

---

## 2. Decisions

1. **Diagnostic code (`ByzWrite.Core.Validation.DiagnosticCodes`):**
   - Added `PlaybackMartyriaMismatch = "PLAYBACK_MARTYRIA_MISMATCH"`.
   - `Assets/notation/catalog-v1.json` remains unchanged in `S09.3` (catalog status updates and coverage reporting belong to `S09.5`).

2. **Immutable context rule contracts (`ByzWrite.Playback.Contracts.ExtendedContextRules`):**
   - Added strictly immutable records `FthoraRule` and `AccidentalRule`.
   - Added `ExtendedContextRules` containing the 12 approved fthoras (`ApprovedFthoras`), 6 approved single-cluster accidentals (`ApprovedAccidentals`), and 3 pending chroai (`PendingChroaSignIds`), plus `TryGetFthoraRule`, `TryGetAccidentalRule`, `IsPendingChroa`, and `TryGetMartyriaModeScaleProfileId`.
   - `TryGetMartyriaModeScaleProfileId` currently returns `false` because standard note-martyria components in `catalog-v1.json` do not distinguish chromatic/enharmonic genera, preventing a chromatic section's `BaseScale` from being clobbered.

3. **Interpretation state helpers (`ByzWrite.Playback.Contracts.MusicalInterpretationState`):**
   - Added `WithBaseAndActiveScale(ScaleDefinition)` to update both `BaseScale` and `ActiveScale` on beat-0 `SectionStart` / opening martyrias while leaving `ActiveIsonFrequencyHz` untouched.
   - Added `WithFthoraModulation(ScaleDefinition, int targetStepInOctave, double continuousFrequencyHz)` to handle same-degree and cross-degree (parallagi) fthoras by preserving sounding frequency, renaming the logical step within the current octave, re-anchoring `EffectiveReferenceA4Hz`, and preserving active ison state unchanged per `IsonScaleChangeBehavior.HoldPhysicalFrequency`.

4. **Extended interpreter rules (`ByzWrite.Playback.Interpretation.ExtendedScoreInterpreter`):**
   - All `S09.3` behavior is gated behind `!opts.UseMinimalProfile`; `MinimalScoreInterpreter` and `MinimalPlaybackProfile` remain untouched.
   - **Martyria roles:** Consume 0 beats and emit 0 events.
     - `SectionOpening` sets opening pitch at beat 0 unless `InitialPitchOverride` is set (and recomputes beat-0 implicit `AllowImplicitStart` ison if no explicit `InitialIsonPitch`); if placed mid-section (`CursorBeat > 0`), it checks pitch without jumping.
     - `Verification` and `Cadence` are check-only and emit `PLAYBACK_MARTYRIA_MISMATCH` on mismatch without modifying pitch, scale, anchor, or ison.
     - `ScaleReset` resets `ActiveScale` to `BaseScale` (or resolved mode scale) while preserving `ActiveIsonFrequencyHz` and never jumping pitch silently.
   - **Fthoras & accidentals:**
     - Continuous frequency is captured *before* single-cluster accidental cents so accidentals never shift `EffectiveReferenceA4Hz`.
     - Fthoras apply on the host cluster's reached note (final sub-note for compound clusters) and persist until overridden, reset, or end of section.
     - On single-note clusters, fthoras apply before explicit/component `IsonChange` on the same cluster so a co-located `IsonChange.Set` computes Hz in the newly active scale and anchor, while an already active ison without an explicit change holds its physical Hz unbroken.
     - Pending chroai (`fthora.zygos`, `fthora.kliton`, `fthora.spathi`) emit `PLAYBACK_UNSUPPORTED_SIGN` and leave state unchanged.
   - **Base reference restoration:** `Compile` tracks `baseReferenceA4Hz` so explicit `MusicContextNode(PitchReset)` after a transposing parallagi fthora restores the section's base reference plane unless a custom `ReferenceHz` is provided.

---

## 3. Consequences

- `PlayFrom` across same-degree and cross-degree fthoras and held physical ison spans matches full-section compilation identically.
- Contradictory martyrias surface as `PLAYBACK_MARTYRIA_MISMATCH` warnings without silently corrupting pitch.
- `S09.4` (rhythmic/neighbor signs and `time.korona`) and `S09.5` (quality no-ops, extended ison indicators, catalog status updates, and coverage report) can build directly on `ExtendedScoreInterpreter`.
