# ByzWrite — Extended Musical Semantics Specification (`S09.1`)

- **Version:** `1.0`
- **Date:** `2026-12-29`
- **Status:** Author-Approved Subset + Pending Evidence
- **Routing:** [PLAN.md](../PLAN.md) · [S09.1](../tasks/S09.1.md) · [CT-04 Playback](planning/contracts.md#ct-04-playback) · [ADR-005](planning/decisions.md#adr-005) · [ADR-002](adr/002-extended-musical-semantics.md)
- **Related:** [Notation Catalog](notation-catalog.md) · [Fixtures](fixtures.md) · [Custom Scales & Initial Martyrias](../SCALES_AND_MARTYRIAS.md)

This document records the author-approved reference rules for extended musical interpretation in `ByzWrite.Playback` (`S09.2`–`S09.5`). Every implemented rule must trace to an approved section and worked example below. Items marked **Pending Author Evidence** must not be guessed or silently interpreted; consumers emit `PLAYBACK_UNSUPPORTED_SIGN` and wait for author approval.

---

## 1. Governance, Approval Matrix & Consumer Gating

| Rule ID | Domain | Approval Status | Author Decision | Consumer Task | Unapproved / Fallback Behavior |
| --- | --- | --- | --- | --- | --- |
| `SEM-SCALE` | 1881 72-moria scales & 12-TET minimal profile | **Approved** | A1 (2026-12-29) | S09.2 | Unknown `ScaleProfileRef` falls back with `PLAYBACK_SIMPLIFIED_SCALE_FALLBACK` |
| `SEM-REG` | 7-step Euclidean register crossing | **Approved** | A1 (2026-12-29) | S09.2 | Reject invalid step names with `PLAYBACK_INVALID_PITCH` |
| `SEM-MART` | Martyria roles (`SectionOpening`, `Verification`, `Cadence`, `ScaleReset`) | **Approved** | A5 (2026-12-29) | S09.3 | Mismatch emits `PLAYBACK_MARTYRIA_MISMATCH`; never resets pitch silently |
| `SEM-FTH` | 12 standard fthoras (same-degree & transposing parallagi) | **Approved** | A3 (2026-12-29) | S09.3 | Chroai (`zygos`, `kliton`, `spathi`) remain pending (`PLAYBACK_UNSUPPORTED_SIGN`) |
| `SEM-ACC` | 6 accidentals (`diesis`/`yfesis` 1x–3x, single-cluster scope) | **Approved** | A3 (2026-12-29) | S09.3 | Unknown accidental emits `PLAYBACK_UNSUPPORTED_SIGN` |
| `SEM-ISON` | Active ison holds physical Hz across scale changes | **Approved** | A2 (2026-12-29) | S09.3 | `RetuneToScaleDegree` is a non-default variant only |
| `SEM-RHY` | Prolongations, `gorgon`, `hyporrhoe` + `gorgon`, `digorgon`, `trigorgon`, dotted gorgons, `argon`, `korona` dialog | **Approved** | A4 (2026-12-29) | S09.4 | `time.diargon` remains pending (`PLAYBACK_UNSUPPORTED_SIGN`) |
| `SEM-QUAL` | 10 quality signs as ornamental-only no-ops in playback | **Approved** | A5 (2026-12-29) | S09.5 | Preserved visually/semantically; reported transparently in coverage |
| `SEM-CHROA` | Chroai: `fthora.zygos`, `fthora.kliton`, `fthora.spathi` | **Pending Author Evidence** | — | Blocked | Emit `PLAYBACK_UNSUPPORTED_SIGN` |
| `SEM-TEMPO` | `time.diargon`, `tempo.agogi` | **Pending Author Evidence** | — | Blocked | Emit `PLAYBACK_UNSUPPORTED_SIGN` |

**Gating rule:** No consumer task (`S09.2`–`S09.5`) may implement a rule listed as `Pending Author Evidence` without updating this specification and recording explicit author approval.

---

## 2. Scales, Intervals, Tuning Profiles & Registers (`SEM-SCALE`, `SEM-REG`)

### 2.1 Conversion Formula

Let a scale define 7 cumulative moria offsets from `Ni`: `moria[0..6]` with `1 octave = 72 moria = 1200 cents` (`1 morion = 1200.0 / 72.0 = 50/3 cents`).
Given an integer `absoluteStep` where `0 = Ni (octave 0)` and Euclidean division `(octave, step) = FloorDivRem(absoluteStep, 7)`:

```text
stepCents     = moria[step] * 1200.0 / 72.0
anchorCents   = referenceAnchorMoria * 1200.0 / 72.0
centsFromRef  = (octave * 1200.0) + stepCents - anchorCents
frequencyHz   = effectiveReferenceA4Hz * 2^(centsFromRef / 1200.0)
```

For `12-TET`, `stepCents = semitones[step] * 100.0` and `anchorCents = 900.0` (`Ke = A4`).

### 2.2 Canonical Scale Profiles

Shared acoustic reference plane: `ReferenceA4Hz = 440.0 Hz` corresponds to natural diatonic `Ke`, so natural `Di = -12 moria = 391.9954 Hz` across all four 1881 Patriarchal Committee 72-moria scales.

#### Minimal 12-TET Diatonic (`profile.minimal.diatonic.v1`) — S08.1 baseline preserved

Intervals (semitones): `2-2-1-2-2-2-1`. Anchor `Ke = 54` moria (`900 cents`).

| Index | Step | Moria | `dMoria` (from A4) | Cents | `dCents` | Hz (`A4 = 440.0`) |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 0 | `Ni` | 0 | -54 | 0.0000 | -900.0000 | 261.6256 |
| 1 | `Pa` | 12 | -42 | 200.0000 | -700.0000 | 293.6648 |
| 2 | `Vu` | 24 | -30 | 400.0000 | -500.0000 | 329.6276 |
| 3 | `Ga` | 30 | -24 | 500.0000 | -400.0000 | 349.2282 |
| 4 | `Di` | 42 | -12 | 700.0000 | -200.0000 | 391.9954 |
| 5 | `Ke` | 54 | 0 | 900.0000 | 0.0000 | 440.0000 |
| 6 | `Zo` | 66 | +12 | 1100.0000 | +200.0000 | 493.8833 |

#### Diatonic 72-moria — 1881 Patriarchal Committee (`scale.diatonic.byz72`)

Intervals (moria): `12-10-8-12-12-10-8` (sum = `72`). A4 anchor at `54` moria (`Ke`).

| Index | Step | Moria | `dMoria` (from A4) | Cents | `dCents` | Hz (`A4 = 440.0`) |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 0 | `Ni` | 0 | -54 | 0.0000 | -900.0000 | 261.6256 |
| 1 | `Pa` | 12 | -42 | 200.0000 | -700.0000 | 293.6648 |
| 2 | `Vu` | 22 | -32 | 366.6667 | -533.3333 | 323.3416 |
| 3 | `Ga` | 30 | -24 | 500.0000 | -400.0000 | 349.2282 |
| 4 | `Di` | 42 | -12 | 700.0000 | -200.0000 | 391.9954 |
| 5 | `Ke` | 54 | 0 | 900.0000 | 0.0000 | 440.0000 |
| 6 | `Zo` | 64 | +10 | 1066.6667 | +166.6667 | 484.4650 |

#### Soft Chromatic 72-moria — 1881 (`scale.chromatic.soft.byz72`)

Intervals (moria): `8-14-8-12-8-14-8` (sum = `72`). A4 anchor at `54` moria (so `Di = 42 - 54 = -12` moria = `391.9954 Hz`; `Ni, Vu, Ga, Di, Zo` align with Diatonic while `Pa` and `Ke` drop by `4` moria).

| Index | Step | Moria | `dMoria` (from A4) | Cents | `dCents` | Hz (`A4 = 440.0`) |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 0 | `Ni` | 0 | -54 | 0.0000 | -900.0000 | 261.6256 |
| 1 | `Pa` | 8 | -46 | 133.3333 | -766.6667 | 282.5712 |
| 2 | `Vu` | 22 | -32 | 366.6667 | -533.3333 | 323.3416 |
| 3 | `Ga` | 30 | -24 | 500.0000 | -400.0000 | 349.2282 |
| 4 | `Di` | 42 | -12 | 700.0000 | -200.0000 | 391.9954 |
| 5 | `Ke` | 50 | -4 | 833.3333 | -66.6667 | 423.3785 |
| 6 | `Zo` | 64 | +10 | 1066.6667 | +166.6667 | 484.4650 |

> **Important:** Do **not** anchor Soft Chromatic at `Ke = 50 -> 440.0 Hz`, because that would shift `Di` to `407.3849 Hz` and break continuity with Diatonic on `Ni/Vu/Ga/Di/Zo`.

#### Hard Chromatic 72-moria — 1881 (`scale.chromatic.hard.byz72`)

Intervals (moria): `Ni-Pa:4, Pa-Vu:6, Vu-Ga:20, Ga-Di:4, Di-Ke:12, Ke-Zo:6, Zo-Ni':20` (standard Plagal II tetrachords `6-20-4` on `Pa–Di` and `Ke–Pa'` with disjunctive tone `12` on `Di–Ke`; sum = `72`). A4 anchor at `46` moria (`Ke`; so `Di = 34 - 46 = -12` moria = `391.9954 Hz`; `Pa, Di, Ke` align with Diatonic).

| Index | Step | Moria | `dMoria` (from A4) | Cents | `dCents` | Hz (`A4 = 440.0`) |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 0 | `Ni` | 0 | -46 | 0.0000 | -766.6667 | 282.5712 |
| 1 | `Pa` | 4 | -42 | 66.6667 | -700.0000 | 293.6648 |
| 2 | `Vu` | 10 | -36 | 166.6667 | -600.0000 | 311.1270 |
| 3 | `Ga` | 30 | -16 | 500.0000 | -266.6667 | 377.1874 |
| 4 | `Di` | 34 | -12 | 566.6667 | -200.0000 | 391.9954 |
| 5 | `Ke` | 46 | 0 | 766.6667 | 0.0000 | 440.0000 |
| 6 | `Zo` | 52 | +6 | 866.6667 | +100.0000 | 466.1638 |

#### Enharmonic 72-moria — 1881 (`scale.enharmonic.byz72`)

Intervals (moria): `12-12-6-12-12-6-12` (sum = `72`). A4 anchor at `54` moria (`Ke`; `Ni, Pa, Ga, Di, Ke` align with Diatonic; `Vu +2` moria, `Zo -4` moria).

| Index | Step | Moria | `dMoria` (from A4) | Cents | `dCents` | Hz (`A4 = 440.0`) |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 0 | `Ni` | 0 | -54 | 0.0000 | -900.0000 | 261.6256 |
| 1 | `Pa` | 12 | -42 | 200.0000 | -700.0000 | 293.6648 |
| 2 | `Vu` | 24 | -30 | 400.0000 | -500.0000 | 329.6276 |
| 3 | `Ga` | 30 | -24 | 500.0000 | -400.0000 | 349.2282 |
| 4 | `Di` | 42 | -12 | 700.0000 | -200.0000 | 391.9954 |
| 5 | `Ke` | 54 | 0 | 900.0000 | 0.0000 | 440.0000 |
| 6 | `Zo` | 60 | +6 | 1000.0000 | +100.0000 | 466.1638 |

### 2.3 `scale.diatonic.default` Resolution & Register Crossing

- When `UseMinimalProfile == true`, `scale.diatonic.default` resolves to `profile.minimal.diatonic.v1` (12-TET).
- When `UseMinimalProfile == false` (extended profile), `scale.diatonic.default` resolves to `scale.diatonic.byz72` (1881 72-moria).
- Register crossing uses Euclidean floor division: `FloorDivRem(absoluteStep, 7)`:
  - Stepping `+1` from `Zo (octave 0, absoluteStep 6)` produces `Ni (octave +1, absoluteStep 7)` at exactly `2 × Hz(Ni, 0)`.
  - Stepping `-1` from `Ni (octave 0, absoluteStep 0)` produces `Zo (octave -1, absoluteStep -1)` at exactly `0.5 × Hz(Zo, 0)`.

### 2.4 Variants vs Conventions

- **Chosen convention:** 1881 Patriarchal Committee 72-moria scales on a shared natural `Di/A4` reference plane, plus preserved 12-TET minimal profile.
- **Documented non-default variants (out of S09.2–S09.5 default scope):**
  - Chrysanthos 1832 68-moria scale system (`12-9-7-12-12-9-7`).
  - Just intonation ratios (`9/8`, `10/9`, `16/15`).
  - Trochos (wheel) pentachord/tetrachord equivalence instead of octave periodicity.
  - Pa-anchored Soft Chromatic (where `Ke` shifts differently relative to `Pa`).
- Switching playback profile does not mutate stored `SignId` values or saved `.psbook` notation.

### 2.5 Worked Example — `FX-SEM-01` (Diatonic 72-moria vs 12-TET & Register Crossings)

- **Context:** `initialPitch = Zo (octave 0)`, `scale = scale.diatonic.default`, `tempo = 72 BPM`, `ison = disabled`, `ReferenceA4Hz = 440.0`.
- **Sequence:** `c1: neume.ison`, `c2: neume.oligon`, `c3: neume.apostrophos`, `c4: neume.chamilis`, `c5: neume.elafron`, `c6: neume.apostrophos`.

| Event | Source | Step (Oct) | Start–Dur (beats) | Hz (`scale.diatonic.byz72`) | Hz (`profile.minimal.diatonic.v1`) |
| ---: | --- | --- | --- | ---: | ---: |
| 0 | `c1` | `Zo (0)` | `0` – `1` | 484.4650 | 493.8833 |
| 1 | `c2` | `Ni (+1)` | `1` – `1` | 523.2511 | 523.2511 |
| 2 | `c3` | `Zo (0)` | `2` – `1` | 484.4650 | 493.8833 |
| 3 | `c4` | `Vu (0)` | `3` – `1` | 323.3416 | 329.6276 |
| 4 | `c5` | `Ni (0)` | `4` – `1` | 261.6256 | 261.6256 |
| 5 | `c6` | `Zo (-1)` | `5` – `1` | 242.2325 | 246.9417 |

---

## 3. Martyria Roles & Initial Martyrias (`SEM-MART`)

**Core anti-pattern prohibition:** *A martyria never blindly resets pitch.* Interpretation depends strictly on `MartyriaNode.MusicalRole`.

| `MartyriaRole` | Duration | Effect on Pitch | Effect on Scale | On Mismatch with `TargetPitch` |
| --- | ---: | --- | --- | --- |
| `SectionOpening` | `0` beats | Sets initial pitch at beat `0` unless `ScoreInterpretationOptions.InitialPitchOverride` is provided | Sets initial scale when paired with mode sign or `MusicContextNode` | Not applicable (sets opening state) |
| `Verification` | `0` beats | **None (check-only)** | **None** | Emit warning `PLAYBACK_MARTYRIA_MISMATCH`; preserve compiled pitch & scale |
| `Cadence` | `0` beats | **None (check-only)** | **None** | Emit warning `PLAYBACK_MARTYRIA_MISMATCH`; preserve compiled pitch & scale |
| `ScaleReset` | `0` beats | **None** unless paired with explicit `MusicContextNode(PitchReset)` | Explicitly resets active scale to mode sign's scale or section base scale | Emit warning `PLAYBACK_MARTYRIA_MISMATCH`; do not jump pitch silently |

- **Alignment with `SCALES_AND_MARTYRIAS.md` Step 5:** Initial martyria presets define both the starting scale (`ScaleProfileRef`) and starting note (`PitchDescriptor`) so notation and playback share one source of truth.
- **Diagnostic code:** `PLAYBACK_MARTYRIA_MISMATCH` will be added to `DiagnosticCodes` in `S09.3`.
- **Duration:** Martyrias consume `0` beats and emit `0` audio events.

### 3.1 Worked Examples — `FX-SEM-02`, `FX-SEM-03`, `FX-SEM-04`

#### `FX-SEM-02` — Check-only Verification Match
- **Context:** `scale.diatonic.byz72`, `initialPitch = Pa (0)`, `ison = disabled`.
- **Sequence:** `c1: neume.oligon` (`Vu`, 0..1), `c2: neume.oligon` (`Ga`, 1..2), `m1: MartyriaNode(Verification, target=Ga (0))`, `c3: neume.oligon` (`Di`, 2..3).
- **Expected:** 3 melody events (`Vu 323.3416`, `Ga 349.2282`, `Di 391.9954 Hz`); **0 diagnostics**.

#### `FX-SEM-03` — Check-only Verification Mismatch (Pitch Preserved)
- **Context:** `scale.diatonic.byz72`, `initialPitch = Pa (0)`, `ison = disabled`.
- **Sequence:** `c1: neume.oligon` (`Vu`, 0..1), `m1: MartyriaNode(Verification, target=Di (0))`, `c2: neume.oligon` (`Ga`, 1..2).
- **Expected:** Warning `PLAYBACK_MARTYRIA_MISMATCH` on `m1` (expected `Di (0)`, actual `Vu (0)`). Melody events remain **`Vu 323.3416`** (0..1) and **`Ga 349.2282`** (1..2) — **NOT** jumped to `Di`/`Ke`.

#### `FX-SEM-04` — `SectionOpening` and `ScaleReset`
- **Context:** Section starts with `initialPitch = Pa (0)`, `scale = scale.diatonic.byz72`.
- **Sequence:** `m0: MartyriaNode(SectionOpening, target=Di (0))` (at beat 0, no override), `c1: neume.ison` (`Di`), `c2: neume.ison + fthora.chromatic_hard_di` (Hard Chromatic `Di`), `c3: neume.apostrophos` (Hard Chromatic `Ga = 377.1874`), `c4: neume.oligon` (Hard Chromatic `Di = 391.9954`), `m1: MartyriaNode(ScaleReset, target=Di (0))`, `c5: neume.apostrophos` (Diatonic `Ga = 349.2282 Hz`).
- **Expected:** `m0` sets opening pitch to `Di (0)`. `m1` resets active scale back to `scale.diatonic.byz72`, verifies `Di (0)` matches with 0 diagnostics, so `c5` sounds at Diatonic `Ga = 349.2282 Hz`.

---

## 4. Fthora Modulation & Accidental Scope (`SEM-FTH`, `SEM-ACC`)

### 4.1 Approved Fthora Table (12 Standard Signs)

Every approved fthora persists from the note reached by its host cluster until overridden by another fthora, `MartyriaRole.ScaleReset`, `MusicContextNode` (`ScaleChange` / `PitchReset`), or the end of the `MusicSection`.

| `SignId` | Target Scale | Target Step | Role |
| --- | --- | --- | --- |
| `fthora.diatonic_ni` | `scale.diatonic.byz72` | `Ni` | Diatonic |
| `fthora.diatonic_pa` | `scale.diatonic.byz72` | `Pa` | Diatonic |
| `fthora.diatonic_vu` | `scale.diatonic.byz72` | `Vu` | Diatonic |
| `fthora.diatonic_ga` | `scale.diatonic.byz72` | `Ga` | Diatonic |
| `fthora.diatonic_di` | `scale.diatonic.byz72` | `Di` | Diatonic |
| `fthora.diatonic_ke` | `scale.diatonic.byz72` | `Ke` | Diatonic |
| `fthora.diatonic_zo` | `scale.diatonic.byz72` | `Zo` | Diatonic |
| `fthora.chromatic_soft_ni` | `scale.chromatic.soft.byz72` | `Ni` | Soft Chromatic |
| `fthora.chromatic_soft_di` | `scale.chromatic.soft.byz72` | `Di` | Soft Chromatic |
| `fthora.chromatic_hard_pa` | `scale.chromatic.hard.byz72` | `Pa` | Hard Chromatic |
| `fthora.chromatic_hard_di` | `scale.chromatic.hard.byz72` | `Di` | Hard Chromatic |
| `fthora.enharmonic_ajemi` | `scale.enharmonic.byz72` | `Ga` | Enharmonic |

- **Same-degree fthora** (host cluster lands on the same degree as `TargetStep`): switches active scale while preserving continuous sounding Hz on the host note.
- **Cross-degree / transposing (parallagi) fthora** (host cluster lands on a different degree than `TargetStep`): preserves continuous sounding Hz on the host note, renames the logical step to `TargetStep`, and recomputes `effectiveReferenceAnchorHz` so subsequent intervals follow the new scale and degree name.
- **Multi-note clusters:** When a fthora is attached to a compound multi-note cluster, it applies at the final reached note unless an explicit component anchor indicates otherwise (validated in `S09.3` / `S09.4`).

### 4.2 Approved Accidental Table (6 Signs — Single-Cluster Scope)

Accidentals apply **only** to their attached host cluster and do **not** persist to the following cluster.

| `SignId` | Moria Offset | Cents Offset | Scope |
| --- | ---: | ---: | --- |
| `accidental.diesis` | `+2` | `+33.3333` | Host cluster only |
| `accidental.diesis_double` | `+4` | `+66.6667` | Host cluster only |
| `accidental.diesis_triple` | `+6` | `+100.0000` | Host cluster only |
| `accidental.yfesis` | `-2` | `-33.3333` | Host cluster only |
| `accidental.yfesis_double` | `-4` | `-66.6667` | Host cluster only |
| `accidental.yfesis_triple` | `-6` | `-100.0000` | Host cluster only |

### 4.3 Pending Chroai (Blocked)

The following chroai are **Pending Author Evidence** and must emit `PLAYBACK_UNSUPPORTED_SIGN`:
- `fthora.zygos` (variant definitions differ on exact `Di`/`Ga`/`Vu` attraction and range)
- `fthora.kliton` (variant definitions differ on `Di`/`Ga`/`Pa` attraction)
- `fthora.spathi` (variant definitions differ on `Ke`/`Zo`/`Ga` attraction and upper/lower application)

### 4.4 Worked Examples — `FX-SEM-05`, `FX-SEM-06`, `FX-SEM-07`

#### `FX-SEM-05` — Same-Degree Hard Chromatic Fthora + `PlayFrom` Equivalence
- **Context:** `scale.diatonic.byz72`, `initialPitch = Di (0)`, `ison = disabled`.
- **Sequence:** `c1: neume.ison` (`Di`), `c2: neume.ison + fthora.chromatic_hard_di` (`Di`), `c3: neume.apostrophos` (`Ga`), `c4: neume.apostrophos` (`Vu`).
- **Expected:**
  - `c1`: `Di (0)`, Diatonic, `391.9954 Hz` (0..1)
  - `c2`: `Di (0)`, Hard Chromatic, `391.9954 Hz` (1..2, continuous Hz)
  - `c3`: `Ga (0)`, Hard Chromatic, `377.1874 Hz` (2..3)
  - `c4`: `Vu (0)`, Hard Chromatic, `311.1270 Hz` (3..4)
  - `PlayFrom(c3)` must start at `377.1874 Hz` (Hard Chromatic `Ga`) and proceed to `311.1270 Hz`.

#### `FX-SEM-06` — Cross-Degree Transposing (Parallagi) Fthora
- **Context:** `scale.diatonic.byz72`, `initialPitch = Di (0)`, `ison = disabled`, `effectiveReferenceA4Hz = 440.0`.
- **Sequence:** `c1: neume.ison` (`Di`), `c2: neume.ison + fthora.diatonic_pa` (renames `Di` to `Pa`, continuous Hz), `c3: neume.oligon` (`Vu`), `c4: neume.oligon` (`Ga`), `c5: neume.elafron` (`Pa`), `c6: neume.apostrophos` (`Ni`).
- **Computation:** `c2` stays at `391.9954 Hz`. New `effectiveReferenceA4Hz = 391.9954 / 2^(-42/72) = 587.3295 Hz`.
- **Expected:**
  - `c1`: `Di (0)`, `391.9954 Hz`
  - `c2`: `Pa (0)`, `391.9954 Hz` (anchor updated to `587.3295 Hz`)
  - `c3`: `Vu (0)`, `431.6092 Hz`
  - `c4`: `Ga (0)`, `466.1638 Hz`
  - `c5`: `Pa (0)`, `391.9954 Hz`
  - `c6`: `Ni (0)`, `349.2282 Hz`

#### `FX-SEM-07` — Single-Cluster Accidental Scope
- **Context:** `scale.diatonic.byz72`, `initialPitch = Ga (0)`, `ison = disabled`.
- **Sequence:** `c1: neume.ison + accidental.diesis`, `c2: neume.ison`.
- **Expected:**
  - `c1`: `Ga (0) + 2 moria` (`dMoria = -22`) = **`356.0175 Hz`**
  - `c2`: `Ga (0)` (unmodified) = **`349.2282 Hz`**

---

## 5. Active Ison Across Scale Changes (`SEM-ISON`)

### 5.1 Author-Approved Default Rule: `HoldPhysicalFrequency`

When a fthora, `MusicContextChangeKind.ScaleChange`, or `MartyriaRole.ScaleReset` occurs while an ison voice is active:
1. The active ison **holds its previous physical frequency (Hz) unchanged** — it does **not** retune automatically to the new scale's degree.
2. The active ison span remains unbroken across the scale change unless interrupted by an explicit `IsonChange.Set`, `IsonChange.Stop`, `TempoChange` (which splits spans at the same physical Hz), or the end of the section.
3. Any subsequent explicit `IsonChange.Set(pitch)` after the scale change computes its Hz in the **newly active scale and effective reference anchor**.
4. `PlayFrom(nodeId)` after a fthora restores the exact held physical ison Hz alongside the modulated melody scale/anchor.
5. Extended ison indicators `ison.low_di`, `ison.low_ke`, and `ison.high_zo` map to `Di (-1)`, `Ke (-1)`, and `Zo (+1)` respectively when catalog support is enabled in `S09.5`.

### 5.2 Non-Default Variant

- `IsonScaleChangeBehavior.RetuneToScaleDegree` (retuning the active ison to the new scale's degree at the scale-change beat by splitting the span) is **NOT the default** and is only documented as a potential future opt-in profile.

### 5.3 Worked Example — `FX-SEM-08` (Ison Held Across Fthora, Then Explicitly Reset)

- **Context:** `scale.diatonic.byz72`, `initialPitch = Di (0)`, `IsonPolicy(isEnabled: true, initialIsonPitch: Vu (0))`, `tempo = 72 BPM`.
- **Sequence:**
  - `c1: neume.ison` (beat 0..1)
  - `c2: neume.ison + fthora.chromatic_hard_di` (beat 1..2)
  - `c3: neume.apostrophos` (beat 2..3)
  - `c4: neume.apostrophos + ison.vu` (beat 3..4; explicit `IsonChange.Set(Vu (0))`)
- **Expected:**
  - Melody: `c1 = 391.9954 Hz` (Diat. `Di`), `c2 = 391.9954 Hz` (Hard Chrom. `Di`), `c3 = 377.1874 Hz` (Hard Chrom. `Ga`), `c4 = 311.1270 Hz` (Hard Chrom. `Vu`).
  - Ison span 0 (beats `0`–`3`): **`323.3416 Hz`** (Diatonic `Vu`, held **unbroken** across `c2` fthora!).
  - Ison span 1 (beats `3`–`4`): **`311.1270 Hz`** (Hard Chromatic `Vu`, recomputed on explicit `IsonChange.Set`).
  - `PlayFrom(c3)`: melody starts at `377.1874 Hz` (beat 0 relative); ison starts immediately at **`323.3416 Hz`** (beats `0`–`1` relative), then switches to **`311.1270 Hz`** (beats `1`–`2` relative).

---

## 6. Rhythm, Neighbor Effects, Compound Groups & Korona (`SEM-RHY`)

### 6.1 Rational Timing & Anti-Rounding Invariant

All beat positions and durations use exact `RationalBeat` (`numerator / denominator`). Sample frame endpoints are computed from cumulative exact beats via `TimelineSampleMap` (`Round(cumulativeSeconds * sampleRateHz)`), never by summing rounded integer frame lengths, preventing cumulative drift across long scores. Every emitted `PerformanceEvent` must have `DurationBeats > 0`.

### 6.2 Prolongation Signs

| `SignId` | Duration Delta | Scope |
| --- | --- | --- |
| `time.klasma` | `+1` beat | Host cluster final note (base `1` -> `2`) |
| `time.hapli` | `+1` beat | Host cluster final note (base `1` -> `2`) |
| `time.dipli` | `+2` beats | Host cluster final note (base `1` -> `3`) |
| `time.tripli` | `+3` beats | Host cluster final note (base `1` -> `4`) |

### 6.3 Neighbor-Affecting & Compound Temporal Signs (Author-Approved)

| Sign / Combination | Affected Notes | Exact Rational Durations | Total Beats |
| --- | --- | --- | ---: |
| `time.gorgon` on single-note cluster `N` | `prev`, `N` | `prev -= 1/2`, `N = 1/2` (if `prev` was `1`: `1/2 + 1/2`; if `prev` was `2`: `3/2 + 1/2`) | `prev_orig` |
| `neume.hyporrhoe` (plain) | `hyp[0]`, `hyp[1]` (same `SourceNodeId`) | `1 + 1` | `2` |
| **`neume.hyporrhoe` + `time.gorgon`** | `prev`, `hyp[0]`, `hyp[1]` | **`prev = 1/2`, `hyp[0] = 1/2`, `hyp[1] = 1`** | `2` |
| `time.digorgon` | `prev`, `cur`, `next` | `1/3 + 1/3 + 1/3` | `1` |
| `time.trigorgon` | `prev`, `cur`, `next1`, `next2` | `1/4 + 1/4 + 1/4 + 1/4` | `1` |
| `time.gorgon_dotted_left` | `prev`, `cur` | `3/4 + 1/4` | `1` |
| `time.digorgon_dotted` | `prev`, `cur`, `next` | `1/2 + 1/4 + 1/4` | `1` |
| **`time.argon`** (on `oligon` + `kentemata`) | `prev`, `kentemata`, `oligon` | **`prev = 1/2`, `kentemata = 1/2`, `oligon = 2`** (`1` base + `1` from argon) | `3` |
| **`time.korona`** | Host cluster final note | `base + addedBeats` (**UI dialog prompts user for `addedBeats`, minimum `1`**) | `>= 2` |

- **Korona UI & persistence note:** Inserting or editing `time.korona` opens a small UI dialog prompting the user for how many beats to add (`KoronaSemantics.MinimumAddedBeats = 1`, `KoronaSemantics.DefaultAddedBeats = 1`). In `S09.4`, persist this value semantically on the cluster/component (e.g., optional parameter on `SignComponent` or `time.korona` metadata) and fall back to `+1` beat if unspecified in legacy snapshots.
- **Boundary & negative-duration guard:** If a neighbor-stealing sign (`gorgon`, `digorgon`, `trigorgon`, `argon`, dotted variants) lacks a required preceding or following note in the section, or stealing `1/2` beat would produce a duration `<= 0`, emit `PLAYBACK_INVALID_DURATION` and do not emit negative or zero-length events.

### 6.4 Compound Interval Signs

All `MinimalVertical` compound neumes (`oligon_kentima_below (+2)`, `oligon_kentima_above (+3)`, `oligon_hypsili (+4)`, `oligon_kentemata_below ([+1, +1])`, `oligon_kentemata_above ([+1, +1])`, `elafron_apostrophos (-3)`) and unambiguous `ExtendedPlanned` interval leaps (`oligon_hypsili_left (+5)`, `oligon_kentima_hypsili_right (+6)`, `oligon_kentima_hypsili_left (+7)`, `oligon_double_hypsili (+8)`, `oligon_kentima_double_hypsili (+9)`, `petaste_kentima_below (+2)`, `petaste_kentima_above (+3)`, `petaste_hypsili_right (+4)`, `petaste_hypsili_left (+5)`, `chamilis_apostrophos (-5)`, `chamilis_elafron (-6)`, `chamilis_elafron_apostrophos (-7)`, `double_chamilis (-8)`, `apostrophos_double ([-1, -1])`) preserve their step deltas/sequences and emit all sub-notes with the host cluster's `SourceNodeId`.

- **Approved compound sign `neume.oligon_kentemata_hypsili`:** Always sings **hypsili first**, then **kentemata** (`+1`, single step). Right-side (default): `[+4, +1]`; left-side: `[+5, +1]`. Default duration is `1` beat for hypsili + `1` beat for kentemata (`2` beats total). With `time.gorgon` on kentemata: `1/2` beat for hypsili + `1/2` beat for kentemata (`1` beat total; does not steal from the preceding note).

### 6.5 Variants vs Conventions

- **Chosen conventions:** Author-explicit rules for `hyporrhoe + gorgon` (`1/2, 1/2, 1`), `argon` (`1/2, 1/2, 2`), and user-prompted `korona` (`>= 1` added beat).
- **Documented non-default variants:**
  - Some textbooks divide `hyporrhoe + gorgon` as `1/2 + 1/2` inside `hyporrhoe` alone (not adopted).
  - Some textbooks define `argon` as `1/2 + 1 + 1/2` (not adopted — author chose `prev 1/2 + kentemata 1/2 + oligon 2`).
  - Dotted-right gorgon (`1/4 + 3/4`) and middle/right-dotted digorgon are not yet in `catalog-v1.json`.

### 6.6 Worked Examples — `FX-SEM-09`, `FX-SEM-10`, `FX-SEM-11`, `FX-SEM-12`

#### `FX-SEM-09` — Gorgon on Plain and Prolonged Preceding Note
- Sequence: `c1: ison` (base 1), `c2: oligon + gorgon`, `c3: ison + klasma` (base 2), `c4: apostrophos + gorgon`.
- Expected beats: `c1: 0 (1/2)`, `c2: 1/2 (1/2)`, `c3: 1 (3/2)`, `c4: 5/2 (1/2)`. Total = `3` beats.

#### `FX-SEM-10` — Hyporrhoe Plain vs Hyporrhoe + Gorgon
- Plain (`c1: ison`, `c2: hyporrhoe`): `c1: 0 (1)`, `c2[0]: 1 (1)`, `c2[1]: 2 (1)`. Total = `3` beats.
- With gorgon (`c1: ison`, `c2: hyporrhoe + gorgon`): **`c1: 0 (1/2)`**, **`c2[0]: 1/2 (1/2)`**, **`c2[1]: 1 (1)`**. Total = **`2`** beats. Both `c2[0]` and `c2[1]` carry `SourceNodeId = c2`.

#### `FX-SEM-11` — Digorgon, Trigorgon, Dotted Gorgon & Dotted Digorgon
- `digorgon` (`c1, c2+digorgon, c3`): `0 (1/3)`, `1/3 (1/3)`, `2/3 (1/3)`. Total = `1` beat.
- `trigorgon` (`c1, c2+trigorgon, c3, c4`): `0 (1/4)`, `1/4 (1/4)`, `1/2 (1/4)`, `3/4 (1/4)`. Total = `1` beat.
- `gorgon_dotted_left` (`c1, c2+gorgon_dotted_left`): `0 (3/4)`, `3/4 (1/4)`. Total = `1` beat.
- `digorgon_dotted` (`c1, c2+digorgon_dotted, c3`): `0 (1/2)`, `1/2 (1/4)`, `3/4 (1/4)`. Total = `1` beat.

#### `FX-SEM-12` — Argon & Korona
- `argon` (`c1: ison`, `c2: oligon_kentemata_above + argon` [emits `kentemata`, `oligon`]):
  - `c1`: `0 (1/2)`
  - `c2[0]` (`kentemata`): `1/2 (1/2)`
  - `c2[1]` (`oligon`): `1 (2)`
  - Total = `3` beats. Both `c2[0]` and `c2[1]` carry `SourceNodeId = c2`.
- `korona` (`c1: ison + korona(addedBeats=2)`): `0 (3)`. With minimum / default (`addedBeats=1`): `0 (2)`.

---

## 7. Quality Signs (`SEM-QUAL`)

All 10 quality signs in `catalog-v1.json` are **approved as ornamental-only / no-op for instrumental playback** (`QualityPlaybackPolicy.OrnamentalNoOp`):

- `quality.vareia`
- `quality.psifiston`
- `quality.omalon`
- `quality.antikenoma`
- `quality.heteron`
- `quality.endofonon`
- `quality.yfen_upper`
- `quality.yfen_lower`
- `quality.tromikon`
- `quality.strepton`

They are preserved in the semantic document, displayed identically in editor and PDF, do not alter pitch, duration, or intensity during playback, and are explicitly listed as `Ornamental (No Playback Effect)` in the `S09.5` coverage report.

### 7.1 Worked Example — `FX-SEM-13`
- Sequence: `c1: neume.oligon + quality.psifiston`, `c2: neume.apostrophos + quality.vareia`.
- Expected: Identical events (pitch, start, duration, intensity) to bare `c1: neume.oligon`, `c2: neume.apostrophos`, with zero unsupported-sign warnings under the extended profile.

---

## 8. Pending Author Evidence & Downstream Handoffs

### 8.1 Unresolved / Pending Items

1. `fthora.zygos`, `fthora.kliton`, `fthora.spathi` — exact attraction rules and persistence scope pending author confirmation.
2. `time.diargon` — exact rhythmic distribution pending author confirmation.
3. `tempo.agogi` — exact BPM multiplier mapping for modifiers (`s/S/a/A/z/X/Z`) pending author confirmation.
4. `neume.oligon_kentemata_hypsili` — sub-note decomposition and rhythmic split pending author confirmation.
5. `S00.1` real author score fixtures (`FX-RO-SYL`, `FX-EL-SYL`, `FX-ISON`, `FX-MARTYRIA`, `FX-FTHORA`, `FX-MIXED-LINE`) and EZ `INSTRUCTIONS.doc` / `martyrias.doc` (`ISS-CAT-001`, `ISS-CAT-002`).
6. Expressive vocal rendering of quality ornaments remains out of v1 instrumental scope (post-release).

### 8.2 Downstream Task Handoffs

- **`S09.2` (Scale profiles):** Implement `ScaleDefinition` registry for all 5 approved profiles (`ApprovedScaleProfileIds`), 72-moria-to-Hz conversion, Euclidean register crossing, and `scale.diatonic.default` switching. Preserve `MinimalPlaybackProfile` unchanged.
- **`S09.3` (Martyria & fthora):** Add `DiagnosticCodes.PlaybackMartyriaMismatch`, implement `MartyriaRole` handling, 12 approved fthoras (same-degree & parallagi), 6 single-cluster accidentals, and `IsonScaleChangeBehavior.HoldPhysicalFrequency` with `PlayFrom` proof.
- **`S09.4` (Rhythm & compound groups):** Add semantic storage for `korona` `addedBeats` (`>= 1`) and its UI prompt dialog; implement `gorgon`, `hyporrhoe + gorgon` (`1/2, 1/2, 1`), `digorgon`, `trigorgon`, `gorgon_dotted_left`, `digorgon_dotted`, `argon` (`1/2, 1/2, 2`), and exact `RationalBeat` / sample endpoint verification.
- **`S09.5` (Coverage report & seek):** Publish editing vs playback coverage report distinguishing `Supported`, `OrnamentalNoOp`, and `PendingAuthorEvidence` signs; verify `.psbook` save remains allowed for unsupported playback signs; verify seek equivalence across `FX-SEM-01`–`FX-SEM-13`.
