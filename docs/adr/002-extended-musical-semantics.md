# ADR 002: Extended Musical Semantics Subset (`S09.1`)

- **Status:** Partially Accepted (`S09.1` — Approved Subset + Pending Evidence)
- **Date:** `2026-12-29`
- **Stage:** `S09.1` ([`tasks/S09.1.md`](../../tasks/S09.1.md))
- **References:** [`docs/music-semantics.md`](../music-semantics.md) · [`ADR-005`](../planning/decisions.md#adr-005) · [`CT-04`](../planning/contracts.md#ct-04-playback)

---

## 1. Context

`ByzWrite.Playback` currently implements only the simplified `S08.1` diatonic 12-TET profile (`profile.minimal.diatonic.v1`). Stage `S09` requires author-approved musical reference rules before implementing extended scale profiles (`S09.2`), martyria and fthora context rules (`S09.3`), extended rhythmic/neighbor rules (`S09.4`), and coverage reporting (`S09.5`).

---

## 2. Author-Approved Decisions (`2026-12-29`)

1. **Primary extended tuning system (`A1`):** Adopt the **1881 Patriarchal Committee 72-moria** scale system (`scale.diatonic.byz72`, `scale.chromatic.soft.byz72`, `scale.chromatic.hard.byz72`, `scale.enharmonic.byz72`) on a shared natural `Di/A4` reference plane (`Di = -12 moria = 391.9954 Hz` at `A4 = 440.0 Hz`). Preserve `profile.minimal.diatonic.v1` (12-TET) for `UseMinimalProfile = true`.
2. **Active ison across scale changes (`A2`):** Default to **`IsonScaleChangeBehavior.HoldPhysicalFrequency`**. An active ison holds its previous physical Hz unchanged across fthoras, `ScaleChange`, and `ScaleReset` until the next explicit `IsonChange` (`Set`/`Stop`), `TempoChange`, or end of section.
3. **Fthora and accidental scope (`A3`):** Approve the 12 standard fthoras (persistent until overridden/reset; continuous Hz for both same-degree and cross-degree parallagi modulations) and 6 accidentals (`diesis`/`yfesis` 1x–3x, single-cluster scope only).
4. **Rhythm, neighbors, compound groups & korona (`A4`):** Approve prolongations (`klasma`, `hapli`, `dipli`, `tripli`), `gorgon`, `digorgon`, `trigorgon`, `gorgon_dotted_left`, `digorgon_dotted`, plain `hyporrhoe` (`1 + 1`), **`hyporrhoe + gorgon` (`prev 1/2, hyp[0] 1/2, hyp[1] 1`)**, **`argon` (`prev 1/2, kentemata 1/2, oligon 2`)**, and **`korona`** prompting the user for added beats (minimum `1`).
5. **Martyria roles & quality signs (`A5`):** Approve `SectionOpening` (sets initial context at beat 0 unless overridden), `Verification`/`Cadence` (check-only; diagnose mismatch via `PLAYBACK_MARTYRIA_MISMATCH`, never reset pitch), and `ScaleReset` (resets scale without silently jumping pitch). All 10 quality signs are **ornamental-only no-ops** (`QualityPlaybackPolicy.OrnamentalNoOp`) in v1 instrumental playback.

---

## 3. Public Contract Additions (`ByzWrite.Playback.Contracts`)

Added in [`MusicSemanticsContracts.cs`](../../src/ByzWrite.Playback/Contracts/MusicSemanticsContracts.cs) with zero new dependencies:

- `ScaleTuningSystem` (`EqualTemperament12`, `Patriarchal72Moria`, `CustomCents`)
- `IsonScaleChangeBehavior` (`HoldPhysicalFrequency = 0`, `RetuneToScaleDegree = 1`)
- `QualityPlaybackPolicy` (`OrnamentalNoOp = 0`, `ReportUnsupported = 1`)
- `RuleApprovalStatus` (`Approved`, `PendingAuthorEvidence`, `Deferred`)
- `ApprovedScaleProfileIds` (6 canonical string constants)
- `KoronaSemantics` (`MinimumAddedBeats = 1`, `DefaultAddedBeats = 1`)

---

## 4. Rejected / Deferred Alternatives

- **Automatic ison retuning on scale change:** Rejected as default by the Author; retained only as non-default enum value `RetuneToScaleDegree`.
- **Chrysanthos 1832 68-moria as default:** Deferred as a potential non-default variant.
- **Intensity-accented quality signs (`Vareia`/`Psifiston`):** Rejected for v1 instrumental playback; all quality signs remain ornamental-only.
- **Textbooks' alternative `argon` (`1/2 + 1 + 1/2`) and `hyporrhoe + gorgon` (`1/2 + 1/2`):** Rejected in favor of the Author's explicit rules.

---

## 5. Pending Evidence (Blocking Specific Signs Only)

The following remain **Pending Author Evidence** and must emit `PLAYBACK_UNSUPPORTED_SIGN` until approved:
- Chroai: `fthora.zygos`, `fthora.kliton`, `fthora.spathi`
- `time.diargon`
- `tempo.agogi` exact BPM multiplier mapping
- `neume.oligon_kentemata_hypsili` sub-note rhythmic order
- `S00.1` real author score fixtures and EZ `INSTRUCTIONS.doc` / `martyrias.doc`
