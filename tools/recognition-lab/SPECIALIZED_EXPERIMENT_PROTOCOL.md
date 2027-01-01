# Specialized Local Recognition Experiment Protocol (`S11.4`)

## 1. Purpose and Decision

S11.3 baseline evidence warranted evaluating a specialized local candidate on **both utility and coverage**:

1. **Utility gap on Validation:**
   - Full Validation online baseline (`s11.3-online-baseline.json`, `gemini-helium`, 4 eligible regions): `0/4` schema valid (`TRANSCRIPTION_RESPONSE_TRUNCATED`), `0/4` catalog valid, mean latency `72.3 s`.
   - Single-sample live run (`s11.3-online-baseline-single.json`, `reg_synth_val_ro_martyria_ison_01`): `1/1` schema & catalog valid, `0/1` fragment exact match, Base Neume SER `28.6%`, Component Attachment F1 `80.0%`, latency `7.5 s`.
2. **ADR-004 privacy & coverage gap:**
   - Online providers fail closed (`0%` coverage) on `LocalOnlyPrivate` real author scores (`REM.1` / `tools/recognition-lab/private-local/TEST OXIA.pdf`) and `LocalOnlyRestricted` reference charts.

**Runtime choice:** Pure `.NET 10 + SkiaSharp + HarfBuzzSharp` local pipeline (`0` HTTP calls, `$0.00` cost, **no Python required**). Production editor integration remains deferred to Stage 12 (`S12`).

- **Experiment report schema:** [`docs/contracts/recognition-specialized-experiment.schema.json`](../../docs/contracts/recognition-specialized-experiment.schema.json) (`schemaVersion: "1.0.0"`)
- **Output proposal contract:** [`docs/contracts/transcription-proposal.schema.json`](../../docs/contracts/transcription-proposal.schema.json) (`contractVersion: "1.0.0"`, unchanged)
- **Latest report:** [`reports/s11.4-specialized-experiment.md`](reports/s11.4-specialized-experiment.md) · [`reports/s11.4-specialized-experiment.json`](reports/s11.4-specialized-experiment.json)

## 2. Five-Stage Local Pipeline Architecture

1. **Stage 1 — Color Separation & Region Segmentation (`ByzantineRegionSegmenter`)**
   - Separates rubric-red ink from black ink (optional ablation toggle), extracts 8-connected components, splits horizontal bands into `IsonTop`, `Music`, and `Lyric` rows, suppresses inline free-text rubric runs, and groups multi-CC martyria and small-mark pairs.
2. **Stage 2 — Template-Based Detection & Classification (`ByzantineSymbolClassifier`)**
   - Matches normalized `24×24` component bitmaps against **zero-leakage synthetic editor-rendered templates** generated solely from `Assets/notation/catalog-v1.json`, `Assets/notation/profiles/ez-psaltica-v1.json` (rendered via `glyphId` positioned runs), and bundled `NotoSerif-Regular.ttf`.
   - Emits explicit `TranscriptionUnknown` when confidence falls below threshold (`0.55`).
3. **Stage 3 — Attachment, Compound Fusion & Ison Binding (`ClusterAttachmentResolver`)**
   - Attempts compound-neume fusion (`IntervalCompound`), attaches `time.*`/`quality.*`/`fthora.*`/`accidental.*` components to nearest base clusters with catalog compatibility checks, and binds `IsonZone` indicators to `IsonChange`.
4. **Stage 4 — Accents-Preserving RO/EL Syllable OCR (`AccentsPreservingLyricOcr`)**
   - Groups lyric CCs into syllables and grapheme columns (attaching diacritics and Greek leading breathing marks), enforces per-syllable script coherence (Latin vs Greek), and strictly normalizes output via `RecognitionTextNormalizer.NormalizePrimary` (NFC, accents preserved).
5. **Stage 5 — Structure Assembly & Validation (`StructureProposalAssembler`)**
   - Orders clusters and martyrias left-to-right with shared unique `orderIndex`, infers `MartyriaRole` and `HasLeadingContext`, and validates against `catalog-v1.json` (demoting invalid items to `TranscriptionUnknown` when structure constraints are enabled).

## 3. Component Ablation Protocol

Every experiment evaluates the full pipeline alongside 4 single-component ablations on the exact same split:

| Variant ID | Disabled Component | Purpose |
| --- | --- | --- |
| `full_pipeline` | `none` | Reference 5-stage pipeline |
| `no_color_separation` | `color_separation` | Measures value of black vs rubric-red channel separation |
| `no_attachment` | `attachment_stage` | Measures value of component attachment, compound fusion, and ison binding |
| `no_lyric_ocr` | `lyric_ocr` | Measures value of accents-preserving RO/EL syllable OCR |
| `no_structure_constraints` | `structure_constraints` | Measures value of rubric filtering, martyria/dot grouping, and catalog repair |

## 4. Zero-Leakage & Label Sufficiency Gate

- Templates are synthesized exclusively from the notation catalog, font profile, and bundled Unicode text font. Validation and Dev ground-truth JSONs are **never** read by the recognizer.
- **No large neural training or Python setup** is started until `REM.1` provides sufficient manually reviewed real author crops across at least 2 music fonts (target `>= 50–100` real crops).

## 5. ADR-004 Private Local-Only Stratum

- Private real author PDFs (`tools/recognition-lab/private-local/TEST OXIA.pdf`) and `LocalOnlyRestricted` reference charts are processed **100% locally in memory**.
- No private pixels, proposals, raw text, or absolute file paths are written to disk or reports. Only sanitized aggregate telemetry (line/cluster/component/martyria/ison/unknown counts, schema/catalog validity, mean confidence, latency, and unseen-font domain-shift notes) is persisted.

## 6. CLI Command

```powershell
tools/recognition-lab/bin/Release/net10.0/ByzWrite.RecognitionLab.exe run-specialized-experiment `
  --manifest tools/recognition-lab/corpus/manifest.json `
  --catalog Assets/notation/catalog-v1.json `
  --repo-root . `
  --split Validation `
  --out-md tools/recognition-lab/reports/s11.4-specialized-experiment.md `
  --out-json tools/recognition-lab/reports/s11.4-specialized-experiment.json `
  --proposals-dir tools/recognition-lab/reports/proposals-s11.4
```
