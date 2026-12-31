# Ground Truth Annotation, Normalization, and Review Protocol (`S11.2`)

## 1. Purpose and Scope

This document defines the canonical structured ground truth format, annotation rules, accents-preserving Romanian and polytonic Greek lyric normalization policy, and manual review/disagreement tracking protocol for Stage 11 (`S11.2`–`S11.6`) and `S14.3`.

- **Ground truth JSON schema:** [`docs/contracts/recognition-ground-truth.schema.json`](../../docs/contracts/recognition-ground-truth.schema.json) (`schemaVersion: "1.0.0"`)
- **Proposal JSON schema:** [`docs/contracts/transcription-proposal.schema.json`](../../docs/contracts/transcription-proposal.schema.json) (`contractVersion: "1.0.0"`)
- **Normalizer & validator:** `ByzWrite.Core.Contracts.RecognitionTextNormalizer`, `RecognitionGroundTruthValidator`, `TranscriptionContractValidator`
- **Latest report:** [`reports/s11.2-ground-truth-report.md`](reports/s11.2-ground-truth-report.md) · [`reports/s11.2-ground-truth-report.json`](reports/s11.2-ground-truth-report.json)

## 2. Annotated Element Categories

Every ground truth record binds a `referenceProposal` (`TranscriptionProposal` v1.0.0) to a corpus region and records `ImagePixelsTopLeft` bounding boxes (`x >= 0`, `y >= 0`, `width > 0`, `height > 0`, clamped inside `[0, imageWidthPx] × [0, imageHeightPx]`):

1. **Symbols & Clusters:** `BaseSignId` from `Assets/notation/catalog-v1.json`. `martyria.*` signs must NEVER be stored as `NeumeCluster.BaseSignId`.
2. **Reading Order:** Strictly non-negative, unique `lineIndex` per line and unique shared `orderIndex` across both `clusters` and `martyrias` within each line (left-to-right).
3. **Attachments & Compatibility:** Every `TranscriptionComponentProposal` records `signId`, `semanticRole`, `anchorRole`, and its own pixel `bounds`. Catalog rules enforce `CanBeComponent`, `SemanticRole`, `AllowedAnchorRoles`, `RequiredBaseCategories`, `MaxPerCluster`, and `MutuallyExclusiveWith`.
4. **Fthoras:** Annotated as attached components on the owning cluster (`fthora.*` signs, with `anchorRole` and pixel `bounds`).
5. **Martyrias:** Annotated in `line.martyrias` with `noteSignId` (`MartyriaBase`), optional `modeSignId` (`MartyriaComponent`), `targetPitch`, `musicalRole` (`SectionOpening`, `Verification`, `ScaleReset`, `Cadence`), and pixel `bounds`.
6. **Ison:** Annotated as `cluster.isonChange` (`Set` requires `pitch` and optional non-stop `ison.*` sign; `Stop` forbids `pitch` and allows only `ison.stop`). When visually present, the indicator glyph box is recorded in `auxiliaryBounds` (`kind: "IsonIndicator"`).
7. **Lyrics & Inline Free Text:** Cluster syllables are stored in `cluster.lyrics` (use `null` when absent, never whitespace) and their pixel box is recorded in `auxiliaryBounds` (`kind: "Lyrics"`). Non-syllable inline text/rubrics are recorded in `auxiliaryBounds` (`kind: "InlineFreeText"` or `"Rubric"`).
8. **Unknown Regions:** Unreadable or ambiguous marks remain explicit in `referenceProposal.unknowns` with a `reason` and pixel `bounds` rather than being guessed.

## 3. Accents-Preserving RO/EL Normalization Policy (`v1.0.0`)

Implemented in `ByzWrite.Core.Contracts.RecognitionTextNormalizer`.

### 3.1 Primary Metric Mode (`PrimaryAccentsPreserving`) — Mandatory for Ground Truth & Primary CER

1. Remove invisible format characters: soft hyphen (`U+00AD`), ZWSP (`U+200B`), ZWNJ (`U+200C`), ZWJ (`U+200D`), BOM (`U+FEFF`).
2. Normalize Unicode to **NFC** (`NormalizationForm.FormC`).
   - Preserves all Romanian diacritics: `ă â î ș ț Ă Â Î Ș Ț`.
   - Preserves all Greek monotonic and polytonic accents, breathings, perispomeni, varia, and iota subscripts (e.g., `Κύ-`, `ἐ-`, `λέ-`, `τῷ`, `Θεῷ`, `Ἅ-`, `ἅ-`, `Ἰ-`, `χῶν`, `ἡ-`, `μῶν`).
   - Unifies decomposed combining sequences into canonical composed code points.
3. Canonicalize legacy Romanian cedilla letters to standard comma-below:
   - `ş` (`U+015F`) → `ș` (`U+0219`), `Ş` (`U+015E`) → `Ș` (`U+0218`)
   - `ţ` (`U+0163`) → `ț` (`U+021B`), `Ţ` (`U+0162`) → `Ț` (`U+021A`)
4. Canonicalize hyphen variants (`U+2010`, `U+2011`) to ASCII `-` (`U+002D`).
5. Replace NBSP (`U+00A0`) and whitespace runs with a single ASCII space and trim leading/trailing whitespace.
6. **Never** strip diacritics/accents, **never** lowercase, and **never** remove syllable hyphens (`-`).

### 3.2 Diagnostic-Only Mode (`DiagnosticDiacriticFolded`) — Secondary Breakdown Only

Decomposes to NFD, strips `UnicodeCategory.NonSpacingMark`, recomposes NFC, lowercases with invariant culture, and folds Greek final sigma (`ς` → `σ`). This mode may ONLY be reported as a secondary diagnostic error breakdown (e.g., via `DiffersOnlyByDiacriticsOrCase`) and must **never** replace the primary accents-preserving metric.

## 4. Manual Review and Disagreement Tracking

1. Every draft reference starts as `DraftUnreviewed`.
2. Automated validation rejects any unreviewed reference when `requireReviewedApproval = true` (`GT_UNREVIEWED_REFERENCE`, `GT_INCOMPLETE_REVIEW`, `GT_UNRESOLVED_DISAGREEMENT`).
3. Visual overlays (`render-overlays`) draw color-coded bounding boxes and labels over each crop so reviewers inspect symbols, clusters, order, attachments, fthoras, martyrias, isons, lyrics, and inline rubrics against actual rendered pixels.
4. Any discrepancy between the draft and visual/catalog ground truth is logged in `review.corrections` with `correctionId`, `category`, `disposition` (`Corrected`, `KeptOriginal`, `DeferredOpen`), `initialSummary`, `resolvedSummary`, and `rationale`.
5. `review.disagreementCount` must equal `corrections.length`, and `review.correctionCount` must equal the number of entries with `disposition == "Corrected"` (`GT_REVIEW_COUNT_MISMATCH`).
6. No `DeferredOpen` entries may remain on a `ReviewedApproved` record.

## 5. CLI Commands

From repository root:

```powershell
# Generate deterministic synthetic Dev & Validation crops and draft ground truth JSONs
tools/recognition-lab/bin/Release/net10.0/ByzWrite.RecognitionLab.exe generate-synthetic-passages `
  --repo-root . `
  --drafts-dir <drafts-dir>

# Render visual bounding-box overlays for manual inspection
tools/recognition-lab/bin/Release/net10.0/ByzWrite.RecognitionLab.exe render-overlays `
  --manifest tools/recognition-lab/corpus/manifest.json `
  --repo-root . `
  --out-dir <overlays-dir>

# Validate all referenced ground truth files, catalog invariants, review metadata, and pixel ink
tools/recognition-lab/bin/Release/net10.0/ByzWrite.RecognitionLab.exe validate-ground-truth `
  --manifest tools/recognition-lab/corpus/manifest.json `
  --catalog Assets/notation/catalog-v1.json `
  --repo-root . `
  --verify-ink `
  --out-md tools/recognition-lab/reports/s11.2-ground-truth-report.md `
  --out-json tools/recognition-lab/reports/s11.2-ground-truth-report.json
```
