# Recognition Corpus and Evaluation Protocol (`S11.1`)

## 1. Purpose and Scope

This protocol governs how ByzWrite grows, splits, labels, audits, and freezes its Byzantine chant recognition corpus for Stage 11 (`S11.1`–`S11.6`) and the final frozen evaluation (`S14.3`). Production adoption remains scoped to Stage 12 (`S12`).

- **Canonical manifest schema:** [`docs/contracts/recognition-corpus-manifest.schema.json`](../../docs/contracts/recognition-corpus-manifest.schema.json)
- **Ground truth protocol:** [`GROUND_TRUTH_PROTOCOL.md`](GROUND_TRUTH_PROTOCOL.md)
- **Online baseline protocol:** [`ONLINE_BASELINE_PROTOCOL.md`](ONLINE_BASELINE_PROTOCOL.md)
- **Specialized local experiment protocol:** [`SPECIALIZED_EXPERIMENT_PROTOCOL.md`](SPECIALIZED_EXPERIMENT_PROTOCOL.md)
- **Provider comparison protocol:** [`COMPARISON_PROTOCOL.md`](COMPARISON_PROTOCOL.md)
- **Utility study protocol:** [`UTILITY_PROTOCOL.md`](UTILITY_PROTOCOL.md)
- **Canonical auditor & contracts:** `ByzWrite.Core.Contracts.RecognitionCorpusAuditor` / `RecognitionCorpusManifest`
- **Working manifest:** [`corpus/manifest.json`](corpus/manifest.json)
- **Latest audit report:** [`reports/s11.1-corpus-audit.md`](reports/s11.1-corpus-audit.md) · [`reports/s11.1-corpus-audit.json`](reports/s11.1-corpus-audit.json)
- **Latest ground truth report:** [`reports/s11.2-ground-truth-report.md`](reports/s11.2-ground-truth-report.md) · [`reports/s11.2-ground-truth-report.json`](reports/s11.2-ground-truth-report.json)
- **Latest utility study report:** [`reports/s11.6-utility-study.md`](reports/s11.6-utility-study.md) · [`reports/s11.6-utility-study.json`](reports/s11.6-utility-study.json)

## 2. Growth Target and Stratification

- Initial working target: **100–200 regions** across diverse books/sources, modalities (`PdfDigital`, `PdfScanned`, `Photo`, `ClipboardSnippet`, `SyntheticRender`), languages (`ro`, `el`, polytonic Greek), and notation categories (`SimpleNeumes`, `CompoundNeumes`, `LyricsRo`, `LyricsElPolytonic`, `Ison`, `Martyria`, `Fthora`, `MixedTextAndMusic`, `RedRubric`).
- Annotation capacity and real-source availability (`REM.1`) govern actual growth. Shortfalls are surfaced explicitly as audit warnings (`CORPUS_BELOW_TARGET_SIZE`, `CORPUS_MISSING_REAL_SOURCES`, `CORPUS_INSUFFICIENT_FONT_DIVERSITY`) rather than hidden.

## 3. Source-Isolated Splits (Assigned Before Tuning)

Every source (`sourceId` and optional `sourceDocumentSha256`) is assigned to exactly one split **before** prompt tuning, model selection, or post-processing:

| Split | Purpose | Rules |
| --- | --- | --- |
| `Dev` | Prompt iteration, rule debugging, candidate development | Never reused in `Validation`, `Test`, or `FrozenFinalS14`. |
| `Validation` | Model/provider comparison and threshold selection (`S11.3`–`S11.5`) | Source- and page-isolated from `Dev`, `Test`, and `FrozenFinalS14`. |
| `Test` | Blind Stage 11 reporting | Never marked `usedInTuningOrProbe`. Synthetic regions emit a warning and never replace real blind test evidence. |
| `FrozenFinalS14` | Untouched final thesis evaluation (`S14.3`) | Real sources only, never synthetic, never `usedInTuningOrProbe`, never `exposedToOnlineProvider`. |
| `Quarantined` | Historical probes (`S00.2`, `S00.3`, `REM.2`) and reference charts | Excluded from blind metrics and tuning claims. |

Crops taken from the same page or the same source document hash must never appear in different splits (`CORPUS_SOURCE_SPLIT_LEAK`, `CORPUS_PAGE_SPLIT_LEAK`, `CORPUS_REGION_SPLIT_MISMATCH`).

## 4. Duplicate and Synthetic Labeling

- **Exact duplicates:** Regions sharing the same SHA-256 (`contentSha256`) across different splits fail audit (`CORPUS_DUPLICATE_ACROSS_SPLITS`). Same-split exact duplicates must declare `duplicateStatus: "ExactDuplicate"`, a valid `duplicateOfRegionId`, and a shared `duplicateGroupId` (`CORPUS_UNLABELED_DUPLICATE`, `CORPUS_INVALID_DUPLICATE_REF`).
- **Near duplicates:** Regions with matching `perceptualHash` or shared `duplicateGroupId` across different splits fail audit (`CORPUS_NEAR_DUPLICATE_ACROSS_SPLITS`, `CORPUS_DUPLICATE_ACROSS_SPLITS`). Re-rasterizations of the same page (e.g., direct PNG vs PDFium raster) are labeled `NearDuplicate` in the same `duplicateGroupId`.
- **Synthetic data:** Must declare `originKind: "SyntheticGenerated"` and a non-empty `syntheticGeneratorId`. Synthetic regions may supplement `Dev`/`Validation` or training, but cannot enter `FrozenFinalS14` (`CORPUS_FROZEN_SPLIT_CONTAMINATED`) and emit a warning in `Test` (`CORPUS_SYNTHETIC_IN_TEST_SPLIT`).

## 5. Unseen-Font Isolation

- When at least **2** distinct materialized music font families are available, hold out at least one font family (`unseenFontHoldout: true`) strictly outside `Dev`.
- Any `unseenFontHoldout` source appearing in `Dev` or sharing a `musicFontFamily` with any `Dev` source fails audit (`CORPUS_UNSEEN_FONT_LEAK`).
- Until real secondary fonts arrive from `REM.1`, the auditor emits `CORPUS_INSUFFICIENT_FONT_DIVERSITY`.

## 6. ADR-004 Online Transfer Eligibility (Fail-Closed)

Every source and region carries an explicit `OnlineTransferEligibility`:

| Value | Online transfer allowed? | Requirements |
| --- | --- | --- |
| `LocalOnlyPrivate` | **No** | Default for real author scores (`REM.1`). Never committed, never sent online. |
| `LocalOnlyRestricted` | **No** | Default for published/reference materials without explicit transfer authorization. |
| `EligibleSynthetic` | **Yes** | Synthetic origin only (`originKind == SyntheticGenerated`). |
| `EligiblePublishedExplicit` | **Yes** | Published real source with both `licenseOrPermission` and `transferAuthorizationRef`. |

- Regions cannot escalate eligibility above their parent source (`CORPUS_ELIGIBILITY_ESCALATION`).
- Any region marked `exposedToOnlineProvider: true` without permitted eligibility fails audit (`CORPUS_UNAUTHORIZED_ONLINE_EXPOSURE`).
- The CLI `check-online-eligibility` command fails closed if the manifest audit fails.

## 7. Untouched `S14.3` Reservations

At least **2** untouched real author sources are pre-reserved for `FrozenFinalS14`:

- `src_real_s14_frozen_01` (`Split: FrozenFinalS14`, `IsReservedForS14FrozenFinal: true`, `LocalOnlyPrivate`)
- `src_real_s14_frozen_02` (`Split: FrozenFinalS14`, `IsReservedForS14FrozenFinal: true`, `UnseenFontHoldout: true`, `LocalOnlyPrivate`)

They remain `ReservedPendingAuthorAsset` until real files are supplied locally under `REM.1`.

## 8. CLI Commands

From repository root:

```powershell
# Compute SHA-256 and byte length for a local file
dotnet run --project tools/recognition-lab/ByzWrite.RecognitionLab.csproj -c Release -- hash-file --path <file>

# Audit manifest and verify materialized files on disk
dotnet run --project tools/recognition-lab/ByzWrite.RecognitionLab.csproj -c Release -- audit `
  --manifest tools/recognition-lab/corpus/manifest.json `
  --repo-root . `
  --verify-files `
  --out-md tools/recognition-lab/reports/s11.1-corpus-audit.md `
  --out-json tools/recognition-lab/reports/s11.1-corpus-audit.json

# Fail-closed online eligibility listing (ADR-004)
dotnet run --project tools/recognition-lab/ByzWrite.RecognitionLab.csproj -c Release -- check-online-eligibility `
  --manifest tools/recognition-lab/corpus/manifest.json

# Generate synthetic Dev/Validation crops & drafts, render overlays, and validate ground truth (S11.2)
dotnet run --project tools/recognition-lab/ByzWrite.RecognitionLab.csproj -c Release -- generate-synthetic-passages --repo-root . --drafts-dir <drafts-dir>
dotnet run --project tools/recognition-lab/ByzWrite.RecognitionLab.csproj -c Release -- render-overlays --manifest tools/recognition-lab/corpus/manifest.json --repo-root . --out-dir <overlays-dir>
dotnet run --project tools/recognition-lab/ByzWrite.RecognitionLab.csproj -c Release -- validate-ground-truth `
  --manifest tools/recognition-lab/corpus/manifest.json `
  --catalog Assets/notation/catalog-v1.json `
  --repo-root . `
  --verify-ink `
  --out-md tools/recognition-lab/reports/s11.2-ground-truth-report.md `
  --out-json tools/recognition-lab/reports/s11.2-ground-truth-report.json

# Run online multimodal baseline on eligible Validation samples (S11.3; fail-closed without auth/key)
dotnet run --project tools/recognition-lab/ByzWrite.RecognitionLab.csproj -c Release -- run-online-baseline `
  --manifest tools/recognition-lab/corpus/manifest.json `
  --catalog Assets/notation/catalog-v1.json `
  --repo-root . `
  --split Validation `
  --authorize-online-transfer `
  --out-md tools/recognition-lab/reports/s11.3-online-baseline.md `
  --out-json tools/recognition-lab/reports/s11.3-online-baseline.json

# Run specialized local 5-stage experiment, comparison, ablation & private local-only probe (S11.4; offline, $0)
dotnet run --project tools/recognition-lab/ByzWrite.RecognitionLab.csproj -c Release -- run-specialized-experiment `
  --manifest tools/recognition-lab/corpus/manifest.json `
  --catalog Assets/notation/catalog-v1.json `
  --repo-root . `
  --split Validation `
  --out-md tools/recognition-lab/reports/s11.4-specialized-experiment.md `
  --out-json tools/recognition-lab/reports/s11.4-specialized-experiment.json `
  --proposals-dir tools/recognition-lab/reports/proposals-s11.4

# Compare providers on fielded comparable splits, strata, coverage & operating tradeoffs (S11.5)
dotnet run --project tools/recognition-lab/ByzWrite.RecognitionLab.csproj -c Release -- compare-providers `
  --manifest tools/recognition-lab/corpus/manifest.json `
  --catalog Assets/notation/catalog-v1.json `
  --repo-root . `
  --split Validation `
  --out-md tools/recognition-lab/reports/s11.5-provider-comparison.md `
  --out-json tools/recognition-lab/reports/s11.5-provider-comparison.json

# Prepare & evaluate S11.6 paired alternating-order utility study (see UTILITY_PROTOCOL.md)
dotnet run --project tools/recognition-lab/ByzWrite.RecognitionLab.csproj -c Release -- prepare-utility-study `
  --manifest tools/recognition-lab/corpus/manifest.json `
  --catalog Assets/notation/catalog-v1.json `
  --repo-root . `
  --split Validation `
  --out-dir tools/recognition-lab/utility-sessions/s11.6-val

dotnet run --project tools/recognition-lab/ByzWrite.RecognitionLab.csproj -c Release -- run-utility-trial `
  --session tools/recognition-lab/utility-sessions/s11.6-val/session-log.json `
  --catalog Assets/notation/catalog-v1.json `
  --repo-root .

dotnet run --project tools/recognition-lab/ByzWrite.RecognitionLab.csproj -c Release -- evaluate-utility-study `
  --session tools/recognition-lab/utility-sessions/s11.6-val/session-log.json `
  --harness-check tools/recognition-lab/utility-sessions/s11.6-val/harness-self-check.json `
  --out-md tools/recognition-lab/reports/s11.6-utility-study.md `
  --out-json tools/recognition-lab/reports/s11.6-utility-study.json
```
