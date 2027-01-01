# Provider Comparison & Operating Tradeoffs Protocol (`S11.5`)

## 1. Scope and Fairness Rules

- Compare providers **only on identical, fielded, source-isolated splits** (enforced by `RecognitionComparisonEvaluator.ValidateComparableSplit`).
- `Test` and `FrozenFinalS14` are strictly blocked (`CORPUS_BLIND_SPLIT_CONTAMINATED`).
- Single-sample live overlaps (`n = 1`) are labeled `IsFullSplit: false` and diagnostic only; never choose a provider from a single example.
- Results remain **explicitly conditional** (`ConditionalPendingS11_6`) until `S11.6` measures paired human manual entry vs. import+correction time (target: `>= 30%` median saved time or author-approved narrowed scope).

## 2. Metrics Computed

- **Wire Schema & Catalog Validity:** kept strictly distinct from musical/textual correctness.
- **Base Neume Sequence Errors:** Levenshtein `S / I / D` and `SER`.
- **Per-Category Sign F1:** multiset precision/recall/F1 across all `SignCategory` values resolved from `Assets/notation/catalog-v1.json`.
- **Structural Relation F1:** `ComponentAttachment`, `ClusterIsonBinding`, `ClusterLyricAlignment`, `MartyriaLinePlacement`, and micro-averaged `AllRelations`.
- **Special Feature Coverage:** `Ison`, `Martyria`, and `Fthora` (regions containing feature, Ref/Hyp/TP, recall coverage with `null` when Ref=0, precision, F1, and catalog `Total / TargetV1` counts).
- **Lyrics CER:** primary accents-preserving NFC (`ro` diacritics, `el` polytonic) plus secondary diagnostic folded CER.
- **Fragment Exact Match:** strict cluster/component/lyric/ison/martyria/unknown equality.
- **Latency & Correction Effort:** mean/median/p95 latency, exact edit-operation counts, transparent analytical proxy seconds (`AnalyticalEditProxyPendingS116`), and optional measured human timing (`--correction-log`, populated in `S11.6`).

## 3. Strata Always Published (Including Zeros)

- **By Modality:** `PdfDigital`, `PdfScanned`, `Photo`, `ClipboardSnippet`, `SyntheticRender`.
- **By Language:** `ro`, `el`, `ro+el`.
- **By ADR-004 Eligibility:** `OnlineEligible` vs `LocalOnlyPrivate` vs `LocalOnlyRestricted`.

## 4. CLI Usage

```powershell
dotnet run --project tools/recognition-lab/ByzWrite.RecognitionLab.csproj -c Release -- compare-providers `
  --manifest tools/recognition-lab/corpus/manifest.json `
  --catalog Assets/notation/catalog-v1.json `
  --repo-root . `
  --split Validation `
  --out-md tools/recognition-lab/reports/s11.5-provider-comparison.md `
  --out-json tools/recognition-lab/reports/s11.5-provider-comparison.json
```
