# ADR 006: Playback Coverage Classification, Quality No-Ops, and Seek Verification (`S09.5`)

- **Status:** Accepted (`S09.5` / Milestone `M3` Windows Verification)
- **Date:** `2026-12-29`
- **Stage:** `S09.5` ([`tasks/S09.5.md`](../../tasks/S09.5.md))
- **References:** [`docs/music-semantics.md`](../music-semantics.md) · [`docs/playback-coverage.md`](../playback-coverage.md) · [`ADR-002`](002-extended-musical-semantics.md) · [`ADR-005`](005-rhythm-and-compound-note-groups.md) · [`CT-04`](../planning/contracts.md#ct-04-playback)

---

## 1. Context

Stages `S09.1`–`S09.4` approved and implemented the extended musical semantics subset (72-moria scales, register crossings, martyria roles, 12 fthoras, 6 single-cluster accidentals, held physical ison across scale changes, prolongations, neighbor-affecting temporal modifiers, user-prompted `time.korona`, and 14 extended compound intervals). `S09.5` completes the extended catalog classification, handles the 10 approved quality signs and 3 extended ison indicators, publishes editing vs. playback coverage in code/docs/UI, and verifies `PlayFrom` seek equivalence and latency.

---

## 2. Decisions

1. **Extend `PlaybackSupportStatus` (`ByzWrite.Core` & schema):**
   - Added `ExtendedProfile = 4` and `OrnamentalNoOp = 5` to `PlaybackSupportStatus` and `docs/contracts/notation-catalog.schema.json`.
   - Reclassified all 78 previously `PlannedS09` entries in `Assets/notation/catalog-v1.json` (preserving `schemaVersion = "1.0.0"`, `catalogVersion = "1.0.0"`, `113` total signs, `49 MinimalVertical`, `64 ExtendedPlanned`, `28 MinimalProfile`, `7 NotApplicable`, and `10 openIssues`):
     - `62 ExtendedProfile`
     - `10 OrnamentalNoOp` (all 10 approved quality signs)
     - `6 PendingSpec` (`neume.oligon_kentemata_hypsili`, `time.diargon`, `fthora.zygos`, `fthora.kliton`, `fthora.spathi`, `tempo.agogi`)
     - `0 PlannedS09` remaining.

2. **Complete approved extended interpretation (`ByzWrite.Playback`):**
   - Added `QualityPlaybackPolicy QualityPolicy = QualityPlaybackPolicy.OrnamentalNoOp` to `ScoreInterpretationOptions`.
   - Added `ApprovedQualitySignIds` and `ApprovedExtendedIsonIndicators` (`ison.low_di` -> `Di -1`, `ison.low_ke` -> `Ke -1`, `ison.high_zo` -> `Zo +1`) to `ExtendedContextRules`.
   - Minimal-profile branches in `MinimalScoreInterpreter` and `ExtendedScoreInterpreter` check `is not (MinimalProfile or NotApplicable)` so `S08.1` diagnostic parity is preserved unchanged.
   - `DocumentValidator` and `PsbookProjectStore` never block saving editable or pending-playback signs.

3. **Immutable coverage reporting & Desktop playback controls:**
   - Added `PlaybackCoverageClassification`, `SignCoverageEntry`, `CategoryCoverageSummary`, and `PlaybackCoverageReport` (all strictly immutable and checked by `ArchitectureTests`) plus `PlaybackCoverageReporter`.
   - Published `docs/playback-coverage.md` (verified against `PlaybackCoverageReporter.FormatMarkdown` by unit test).
   - Added backward-compatible `PlaybackCoordinator.PlayOrResumeAsync` / `PlayFromAsync` overloads accepting `(ScaleProfileRef? scaleProfileOverride, bool useMinimalProfile, CancellationToken)`.
   - Wired Desktop `MainViewModel` and `MainWindow.axaml` to default playback to `Diatonic (72-moria)` (`UseMinimalProfile: false`), switch scale profiles live without mutating saved notation, and expose a compact **Coverage** flyout showing per-category and pending-author-evidence breakdowns.

4. **Checkpoint decision (empirical profiling):**
   - Benchmarked `ExtendedScoreInterpreter.Compile` + `PerformanceTimeline.PlayFrom(n2490)` on a 2,500-cluster extended section (2,702 events; dense fthoras, accidentals, `hyporrhoe + gorgon`, quality signs, and ison changes) in Release mode (30 runs after warm-up):
     - **Compile:** median `4.06 ms`, p95 `19.90 ms`, max `39.40 ms`
     - **PlayFrom:** median `1.68 ms`, p95 `5.78 ms`, max `6.89 ms`
     - **Total (Compile + PlayFrom):** median **`6.16 ms`**, p95 **`25.68 ms`**, max `41.07 ms`
   - Because p95 (`25.68 ms`) is well under the `50 ms` interactive target, **no state-checkpoint cache is added** in `S09.5`, keeping the interpretation pipeline simple, deterministic, and single-source-of-truth.

---

## 3. Consequences

- All 113 catalog signs have explicit, machine-verified editing vs. playback status with zero `PlannedS09` placeholders remaining.
- `PlayFrom` equivalence is proven across all `FX-SEM-01`–`FX-SEM-13` families, combined multi-family scores, and a 2,500-cluster extended section.
- Pending-author-evidence signs remain clearly reported in both compilation diagnostics and the UI coverage flyout, and stay fully savable in `.psbook`.
