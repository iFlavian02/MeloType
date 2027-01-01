# ADR: Recognition Provider Selection and Rollout (`S11.5`)

- **Status:** Proposed / **Conditional (`S11.6` Harness Ready — `PendingHumanMeasurement`)**
- **Date:** `2027-01-01`
- **Stage:** `S11.5` ([`tasks/S11.5.md`](../../tasks/S11.5.md)) · `S11.6` ([`tasks/S11.6.md`](../../tasks/S11.6.md))
- **Tracks:** [`ADR-006`](../planning/decisions.md#adr-006)
- **References:**
  - [`CT-05` Imports and recognition](../planning/contracts.md#ct-05-imports-and-recognition)
  - [`ADR-004` Recognition experiment data](../planning/decisions.md#adr-004)
  - [`tools/recognition-lab/reports/s11.5-provider-comparison.md`](../../tools/recognition-lab/reports/s11.5-provider-comparison.md)
  - [`tools/recognition-lab/reports/s11.5-provider-comparison.json`](../../tools/recognition-lab/reports/s11.5-provider-comparison.json)
  - [`tools/recognition-lab/reports/s11.3-online-baseline.md`](../../tools/recognition-lab/reports/s11.3-online-baseline.md)
  - [`tools/recognition-lab/reports/s11.3-online-baseline-single.md`](../../tools/recognition-lab/reports/s11.3-online-baseline-single.md)
  - [`tools/recognition-lab/reports/s11.4-specialized-experiment.md`](../../tools/recognition-lab/reports/s11.4-specialized-experiment.md)
  - [`tools/recognition-lab/reports/s11.6-utility-study.md`](../../tools/recognition-lab/reports/s11.6-utility-study.md)
  - [`tools/recognition-lab/reports/s11.6-utility-study.json`](../../tools/recognition-lab/reports/s11.6-utility-study.json)
  - [`tools/recognition-lab/UTILITY_PROTOCOL.md`](../../tools/recognition-lab/UTILITY_PROTOCOL.md)

---

## 1. Context

Stage 11 evaluates how ByzWrite should transcribe rectangular crops of Byzantine chant into reviewed, editable `TranscriptionProposal` v1.0.0 fragments:

- **S11.3** implemented and ran an online multimodal baseline (`OnlineMultimodalTranscriptionProvider` using Google Gemini `generateContent`).
- **S11.4** implemented and evaluated a zero-leakage, offline 5-stage `.NET 10 + SkiaSharp + HarfBuzzSharp` specialized local pipeline (`local-specialized-omr-v1`).
- **S11.5** compares both candidates **only on identical, fielded, source-isolated splits**, reports per-category and relation F1, `ison`/`martyria`/`fthora` coverage, accents-preserving RO/EL lyrics CER, exact match, latency, correction burden, modality/language strata (including zeros), `ADR-004` eligibility strata, unsupported cases, and operating tradeoffs.

All results below remain **explicitly conditional** until **S11.6** measures paired human manual entry vs. import+correction time (target: `>= 30%` median saved time, or an author-approved narrowed scope). No production DI wiring or Desktop UI changes are made in S11.5; adoption belongs to Stage 12 (`S12`).

---

## 2. Measured Evidence (Report `s11.5_20270101_002134`)

### 2.1 Full Comparable `Validation` Split (`validation_full_4r`, `n = 4`, synthetic EZ Psaltica)

| Provider | Schema | Catalog | Exact | Base SER (S/I/D) | Comp F1 | Fthora F1 | Martyria F1 | Ison F1 | Rel F1 (all) | Primary CER | Folded CER (diag) | Latency (mean/med/p95) | Corr. Edits | Proxy Corr. (s)* | Human Corr. (s) | Est. Cost |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Online baseline (`gemini-helium`) | 0/4 | 0/4 | 0/0 | n/a | n/a | n/a | n/a | n/a | n/a | n/a | n/a | 72,336 / 36,433 / 112,267 ms | n/a (unusable) | n/a | Pending S11.6 | n/a |
| Specialized local (`.NET 10`) | 4/4 | 4/4 | 0/4 | 25.8% (3/5/0) | 87.5% | 66.7% | 28.6% | 100.0% | 74.3% | 12.6% | 9.0% | 102 / 54 / 169 ms | 55 (13.8/r) | 36.0 s* | Pending S11.6 | $0.0000 |

*\*Analytical edit-count proxy (`AnalyticalEditProxyPendingS116`): `2.5s`/base edit, `1.5s`/component edit, `3.0s`/martyria edit, `2.0s`/ison edit, `2.0s`/syllable edit, `3.5s`/unknown review item. Total across 4 regions: `144.0 s` (`47.5 + 37.0 + 28.5 + 31.0`). Does **not** replace measured human timing in S11.6.*

#### Per-Category Sign F1 (Specialized Local, `validation_full_4r`)

| Category | Ref | Hyp | TP | Precision | Recall | F1 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `IntervalBase` | 28 | 36 | 28 | 77.8% | 100.0% | 87.5% |
| `IntervalCompound` | 3 | 0 | 0 | 0.0% | 0.0% | 0.0% |
| `TimeSign` | 9 | 9 | 9 | 100.0% | 100.0% | 100.0% |
| `QualitySign` | 4 | 4 | 3 | 75.0% | 75.0% | 75.0% |
| `Fthora` | 3 | 3 | 2 | 66.7% | 66.7% | 66.7% |
| `Martyria` | 7 | 3 | 3 | 100.0% | 42.9% | 60.0% |
| `IsonIndicator` | 6 | 6 | 6 | 100.0% | 100.0% | 100.0% |

#### Structural Relation F1 (Specialized Local, `validation_full_4r`)

| Relation | Ref | Hyp | TP | Precision | Recall | F1 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `ComponentAttachment` | 16 | 16 | 14 | 87.5% | 87.5% | 87.5% |
| `ClusterIsonBinding` | 6 | 6 | 6 | 100.0% | 100.0% | 100.0% |
| `ClusterLyricAlignment` | 31 | 31 | 21 | 67.7% | 67.7% | 67.7% |
| `MartyriaLinePlacement` | 4 | 3 | 1 | 33.3% | 25.0% | 28.6% |
| `AllRelations` | 57 | 56 | 42 | 75.0% | 73.7% | 74.3% |

#### Special Feature Coverage (`Ison` / `Martyria` / `Fthora`, `validation_full_4r`)

| Feature | Regions w/ Feature | Ref | Hyp | TP | Recall Coverage | Precision | F1 | Catalog Signs (`TargetV1`) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `Ison` | 3 | 6 | 6 | 6 | 100.0% | 100.0% | 100.0% | 12 (8) |
| `Martyria` | 3 | 4 | 3 | 1 | 25.0% | 33.3% | 28.6% | 38 (7) |
| `Fthora` | 2 | 3 | 3 | 2 | 66.7% | 66.7% | 66.7% | 18 (4) |

*(On `validation_full_4r`, Online baseline produced 0/4 usable proposals due to `MAX_TOKENS` thinking exhaustion: `32,768` thinking tokens, `0` output tokens.)*

### 2.2 Single-Sample Live Diagnostic Overlap (`validation_live_overlap_1r_diag`, `n = 1`, non-decisive)

> **Caveat:** Single-sample diagnostic overlap only (`reg_synth_val_ro_martyria_ison_01`). Per S11.5 protocol, never choose a provider from a single example.

| Provider | Schema | Catalog | Exact | Base SER (S/I/D) | Comp F1 | Fthora F1 | Martyria F1 | Ison F1 | Rel F1 (all) | Primary CER | Latency | Corr. Edits | Proxy Corr. (s)* |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Online baseline (`gemini-helium`) | 1/1 | 1/1 | 0/1 | 28.6% (2/0/0) | 80.0% | 100.0% | 100.0% | 100.0% | 96.6% | 0.0% | 7,518 ms | 3 | 6.5 s* |
| Specialized local (`.NET 10`) | 1/1 | 1/1 | 0/1 | 14.3% (0/1/0) | 100.0% | 100.0% | 0.0% | 100.0% | 75.9% | 14.8% | 169 ms | 16 | 47.5 s* |

### 2.3 Strata Coverage (PDF / Photo / RO / EL / Eligibility)

- **By Modality (`corpus` total vs `Validation` split):**
  - `PdfDigital`: `2` in corpus (`Quarantined`/`Dev`), **`0` in `Validation`** (`NotMeasured_ZeroSamplesInSplit`).
  - `PdfScanned`: **`0` in corpus**, **`0` in `Validation`** (`NotMeasured_ZeroSamplesInSplit`).
  - `Photo`: **`0` in corpus**, **`0` in `Validation`** (`NotMeasured_ZeroSamplesInSplit`).
  - `ClipboardSnippet`: `2` in corpus, `1` in `Validation` — Specialized local `1/1` valid, `50.0%` SER, `47.1%` Rel F1, `21.4%` Primary CER, `54 ms`; Online `0/1` usable (`107,789 ms`).
  - `SyntheticRender`: `8` in corpus, `3` in `Validation` — Specialized local `3/3` valid, `22.2%` SER, `79.2%` Rel F1, `11.3%` Primary CER, `118 ms`; Online `0/3` usable (`60,519 ms`).
- **By Language (`Validation` split, Specialized local):**
  - `ro` (`2` regions): `26.7%` SER, `80.0%` Rel F1, `12.5%` Primary CER, `109 ms`.
  - `el` (`1` region): `16.7%` SER, `77.8%` Rel F1, `9.8%` Primary CER, `136 ms`.
  - `ro+el` (`1` region): `50.0%` SER, `47.1%` Rel F1, `21.4%` Primary CER, `54 ms`.
- **By `ADR-004` Eligibility:**
  - `OnlineEligible` (`11` materialized regions, `9` reviewed GT): head-to-head comparable on `Validation` (`n = 4`).
  - `LocalOnlyPrivate` (`REM.1` real author scores, `0` reviewed GT crops yet, `2` unlabeled in-memory PDFium probes on `melodos-base`): Online `BlockedFailClosed` (`0%` coverage); Specialized local `ExecutedOfflineLocal` (`0` HTTP calls, `0` text/images persisted).
  - `LocalOnlyRestricted` (`1` quarantined rotated reference chart): Online `BlockedFailClosed` (`0%` coverage); Specialized local `1/1` valid offline.

---

## 3. Conditional Decision

1. **Recommended Default Candidate (Primary, Offline-First, Scoped, Conditional):**
   - **Specialized local `.NET 10` pipeline (`local-specialized-omr-v1`)**
   - Scope: clean digital/snippet passages matching a configured font profile (`ez-psaltica`).
   - Cost: `$0.00` per request (local CPU).
   - Privacy: `100%` offline, full `ADR-004` compliance for `LocalOnlyPrivate` and `LocalOnlyRestricted` documents.
   - Packaging: zero additional runtime or Python dependency (pure `.NET 10 + SkiaSharp + HarfBuzzSharp`).

2. **Optional Secondary Candidate (Opt-In, BYOK, Disabled by Default):**
   - **Online multimodal API (`OnlineMultimodalTranscriptionProvider`)**
   - Scope: strictly user-authorized `ADR-004` transfer-eligible passages (`EligibleSynthetic` or `EligiblePublishedExplicit`).
   - Preconditions before enabling in `S12.5`: constrain thinking/output token budgets, pin a published model ID with known pricing, store keys strictly in the OS credential store (never in `.psbook` or logs), and re-verify full `Validation` schema+catalog validity.

3. **Deferred Candidate (Not V1):**
   - **Python runtime & supervised neural OMR training (CRNN/YOLO/Transformer)**
   - Deferred until `>= 50–100` manually reviewed real author score crops exist across `>= 2` music font families (e.g., `ez-psaltica` and `melodos-base`).

---

## 4. Cost, Privacy, and Operating Tradeoffs

| Provider | Offline | `ADR-004` Private Coverage | Cost | Packaging | Key Risk |
| --- | --- | --- | --- | --- | --- |
| Specialized local (`.NET 10`) | Yes | `100%` local (`0` HTTP) | `$0.00` / request | Pure `.NET 10` (no Python) | Unseen font domain shift (`melodos-base`), untested on scanned PDF/photo |
| Online multimodal API (BYOK) | No | `0%` (fail-closed blocked) | Variable per token | Zero local weights; OS credential store needed | Thinking-token truncation (`0/4` valid on full Validation), `7.5–72.3 s` latency |
| Python neural OMR | Yes (if bundled) | `100%` local | `$0.00` inference; training TBD | Heavy (Python worker + ML weights + IPC) | `0` real author GT crops; high overfitting risk |

---

## 5. Unsupported Cases & Explicit Limitations

- **`PdfScanned` (`0` samples) and `Photo` (`0` samples):** untested; cannot claim support until `REM.1` / `S10.4` crops are reviewed.
- **`PdfDigital` in `Validation` (`0` samples):** only quarantined/Dev probes exist; accuracy on real digital PDFs is unmeasured.
- **Unseen music fonts (`melodos-base`):** `ez-template-structural-ocr-v1` uses `ez-psaltica` templates and emits high unknown counts (`111` and `589` unknowns on 2 unlabeled in-memory probes).
- **Real author score GT (`0` samples):** `REM.1` ground truth is pending; all comparable metrics reflect synthetic `EZ Psaltica` renders.
- **Compound intervals (`IntervalCompound`):** `0.0%` F1 (`0/3`) on `Validation`; martyria placement is `28.6%` F1 (`1/4`).
- **Online thinking-token truncation:** `gemini-helium` truncated `4/4` full `Validation` requests.
- **Human correction time (`Pending S11.6`):** only analytical edit-count proxy seconds exist today.
- **Handwritten historical manuscripts:** explicitly out of V1 thesis release scope.

---

## 6. Consequences & Conditions for `S11.6` and `S12`

- **`S11.6` Utility Gate Status:** **`PendingHumanMeasurement` (`gatePassed = false`, `S12AdoptionGateStatus = BlockedPendingS11_6HumanMeasurement`)** — report [`s11.6-utility-study.md`](../../tools/recognition-lab/reports/s11.6-utility-study.md).
  - The offline paired alternating-order harness (`prepare-utility-study`, `run-utility-trial`, `record-utility-trial`, `evaluate-utility-study`) is built and verified on all `4/4` `Validation` passages (`2` `ManualFirst`, `2` `ImportFirst`, `alternating = true`, `balanced = true`).
  - Automated importer & `.psbook` round-trip self-verification passed **`4/4`** (`gtRoundTripAllExact = true`; real local provider latencies `21.2–54.5 ms`, `6–14` imported inline nodes, `2–8` unknowns, `12–16` pre-correction edits vs GT).
  - **6 prototype workflow differences** vs. planned `S12` (`S12.1_AsyncJobLifecycle`, `S12.2_LayeredReviewValidation`, `S12.3_SideBySideBboxPreview`, `S12.4_AtomicBookmarkInsertion`, `S12.5_ProviderDistributionConfig`, `S10_CropPreparationExcluded`) are recorded verbatim in the utility report.
  - **No human timing measurements are fabricated.** The author must complete the timed paired session using `ByzWrite.Desktop` per [`UTILITY_PROTOCOL.md`](../../tools/recognition-lab/UTILITY_PROTOCOL.md) before unlocking `S12.5`/`S12.6` or claiming **`M4`**.
- Keep all provider DI wiring and Desktop UI integration inside **`S12`**.
- If the completed `S11.6` session misses the `>= 30%` median saved-time target, the author must either approve a narrowed supported scope (`ApprovedNarrowedScope` with rationale) or keep recognition explicitly as research-in-progress (`MissedTargetResearchRemaining`).
