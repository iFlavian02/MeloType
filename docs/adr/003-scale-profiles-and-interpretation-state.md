# ADR 003: Scale Profiles and Musical Interpretation State (`S09.2`)

- **Status:** Accepted (`S09.2`)
- **Date:** `2026-12-29`
- **Stage:** `S09.2` ([`tasks/S09.2.md`](../../tasks/S09.2.md))
- **References:** [`docs/music-semantics.md`](../music-semantics.md) · [`ADR-002`](002-extended-musical-semantics.md) · [`CT-04`](../planning/contracts.md#ct-04-playback)

---

## 1. Context

`S09.1` approved the 1881 Patriarchal Committee 72-moria scale definitions (`scale.diatonic.byz72`, `scale.chromatic.soft.byz72`, `scale.chromatic.hard.byz72`, `scale.enharmonic.byz72`) on a shared natural `Di/A4` reference plane alongside the preserved `S08.1` 12-TET minimal profile (`profile.minimal.diatonic.v1`). `S09.2` needs strictly immutable representations for scale definitions, profile lookup, interpretation state, and non-mutating profile switching without breaking `S08.1` simplified compiler behavior.

---

## 2. Decisions

1. **Core convenience presets (`ByzWrite.Core.Documents.ScaleProfileRef`):**
   - Added static immutable presets matching `ApprovedScaleProfileIds` (`MinimalDiatonic12Tet`, `DiatonicByz72`, `SoftChromaticByz72`, `HardChromaticByz72`, `EnharmonicByz72`) while preserving `DiatonicDefault`.
   - Zero dependency added from `ByzWrite.Core` to `ByzWrite.Playback`.

2. **Scale and interpretation state contracts (`ByzWrite.Playback.Contracts`):**
   - `ScaleDefinition`: strictly immutable 7-step scale record supporting `EqualTemperament12`, `Patriarchal72Moria`, and `CustomCents`, Euclidean `FloorDivRem` register crossing, Hz conversion, explicit `ReferenceHz` anchoring, and continuous-Hz re-anchoring (`ComputeReanchoredReferenceA4Hz`).
   - `ScaleProfileRegistry`: strictly immutable registry seeded with the 5 canonical profiles (`Default`), supporting `WithScale`/`WithScales` for custom scales, `scale.diatonic.default` switching based on `useMinimalProfile`, and `GetFallbackScale`.
   - Soft Chromatic (`scale.chromatic.soft.byz72`) is anchored at `54` moria (`900 cents`), placing `Di = -12 moria = 391.9954 Hz` on the shared reference plane (not `Ke = 50 -> 440.0 Hz`).
   - `MusicalInterpretationState`: strictly immutable compilation state holding `BaseScale`, `ActiveScale`, `CurrentAbsoluteStep`, `EffectiveReferenceA4Hz`, `CurrentTempoBpm`, `CursorBeat`, and active ison span state. `WithActiveScale` preserves `ActiveIsonFrequencyHz` unchanged per `IsonScaleChangeBehavior.HoldPhysicalFrequency`.
   - `ScoreInterpretationOptions`: added trailing optional `ScaleProfileRef? ScaleProfileOverride = null` so playback profile choice never mutates stored document symbols.

3. **Interpreter separation (`ByzWrite.Playback.Interpretation` & `ByzWrite.Infrastructure`):**
   - Preserved `MinimalPlaybackProfile` and `MinimalScoreInterpreter` unchanged so the `S08.1` minimal-only contract and tests remain intact (including rejecting `UseMinimalProfile = false` with `PLAYBACK_UNSUPPORTED_PROFILE`).
   - Added `ExtendedScoreInterpreter` implementing `IScoreInterpreter` over `ScaleProfileRegistry` and `MusicalInterpretationState`, supporting both `UseMinimalProfile = true` (regression parity with `MinimalScoreInterpreter`) and `UseMinimalProfile = false` (extended scale profiles).
   - Updated `CatalogBackedScoreInterpreter` to delegate to `ExtendedScoreInterpreter`.

---

## 3. Consequences

- `S09.3` (martyria roles, fthoras, accidentals, ison-across-scale-change rules) and `S09.4` (rhythm and compound note groups) can build directly on `ExtendedScoreInterpreter`, `ScaleDefinition.ComputeReanchoredReferenceA4Hz`, and `MusicalInterpretationState`.
- Switching playback profile leaves saved `.psbook` notation and `SignId` values completely unchanged.
- Unknown scale profiles emit `PLAYBACK_SIMPLIFIED_SCALE_FALLBACK` and fall back deterministically (`MinimalDiatonic12Tet` in minimal mode, `DiatonicByz72` in extended mode).
