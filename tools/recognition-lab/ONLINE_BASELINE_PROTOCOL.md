# Online Multimodal Baseline Protocol (`S11.3`)

## 1. Purpose and Scope

This document defines the Stage 11.3 online multimodal baseline runner, structured-output contract, ADR-004 fail-closed transfer/authorization guardrails, telemetry/spend accounting, and separation between **wire schema validity**, **catalog validity**, and **musical/textual correctness**.

Production editor integration remains scoped to **Stage 12 (`S12`)**. The desktop app stays offline-first and unconfigured by default.

- **Run manifest JSON schema:** [`docs/contracts/recognition-baseline-run.schema.json`](../../docs/contracts/recognition-baseline-run.schema.json) (`schemaVersion: "1.0.0"`)
- **Output proposal contract:** [`docs/contracts/transcription-proposal.schema.json`](../../docs/contracts/transcription-proposal.schema.json) (`contractVersion: "1.0.0"`)
- **Provider implementation:** `ByzWrite.Infrastructure.Recognition.OnlineMultimodalTranscriptionProvider`
- **Evaluator & codec:** `ByzWrite.Core.Contracts.RecognitionProposalEvaluator`, `RecognitionBaselineRunJsonCodec`
- **Latest report:** [`reports/s11.3-online-baseline.md`](reports/s11.3-online-baseline.md) · [`reports/s11.3-online-baseline.json`](reports/s11.3-online-baseline.json)

## 2. Fail-Closed ADR-004 Guardrails

Before issuing **any** HTTP request, both `OnlineMultimodalTranscriptionProvider` and `OnlineBaselineRunner` enforce:

1. **Corpus manifest audit:** Fails closed (`BlockedFailClosed`) if `RecognitionCorpusAuditor.ParseAndAudit(..., verifyMaterializedFiles: true)` reports any error.
2. **Protected splits:** `FrozenFinalS14` and blind `Test` splits are unconditionally refused during S11.3 baseline runs.
3. **Sample & source eligibility:** Only `EligibleSynthetic` and `EligiblePublishedExplicit` (with non-empty `transferAuthorizationRef`) are permitted. `LocalOnlyPrivate` and `LocalOnlyRestricted` fail closed with `TRANSCRIPTION_NOT_ELIGIBLE_ONLINE`.
4. **Explicit authorization:** Requires `BYZWRITE_ONLINE_TRANSFER_AUTHORIZED=true` (or `--authorize-online-transfer`) **and** a non-empty authorization reference (`BYZWRITE_ONLINE_TRANSFER_AUTH_REF`). Missing authorization fails closed with `TRANSCRIPTION_MISSING_AUTHORIZATION`.
5. **Credentials:** Requires a non-empty, non-placeholder API key (`GEMINI_API_KEY` or `OPENAI_API_KEY`). Missing/placeholder keys fail closed with `TRANSCRIPTION_MISSING_CREDENTIALS`.
6. **Spend & request caps:** Stops cleanly with `TRANSCRIPTION_BUDGET_EXCEEDED` once `--max-requests` or `--max-cost-usd` is reached.

## 3. Secrets and `.env` Setup

1. Copy `.env.example` to `.env` (already gitignored).
2. Set `GEMINI_API_KEY=<your-key>`.
3. Set `BYZWRITE_ONLINE_TRANSFER_AUTHORIZED=true` (or pass `--authorize-online-transfer` on the CLI).
4. API keys are sent strictly in HTTP headers (`x-goog-api-key` for Gemini, `Authorization: Bearer` for OpenAI-compatible) — **never** in query strings, manifests, logs, or reports. All error snippets pass through `LogSanitizer.Sanitize`.

## 4. Schema Validity vs Correctness

The baseline report explicitly separates four distinct layers:

1. **Transport OK:** HTTP 2xx envelope received within timeout and retry cap.
2. **Wire Schema Valid:** Parsed cleanly into `TranscriptionProposal` v1.0.0 with matching `requestId`, `contractVersion`, and `notationCatalogVersion`.
3. **Catalog Valid:** Passed `TranscriptionContractValidator.ValidateProposalAgainstCatalog` against `Assets/notation/catalog-v1.json` (no invented `SignId`s, valid roles/anchors/martyrias/ison/lyrics).
4. **Musical & Textual Correctness (vs reviewed ground truth):**
   - Base neume Sequence Error Rate (SER) with exact substitutions/insertions/deletions
   - Component attachment F1 and Fthora F1
   - Martyria F1 and Ison change F1
   - Primary RO/EL lyrics CER (**accents-preserving NFC** per `GROUND_TRUTH_PROTOCOL.md`)
   - Diagnostic folded lyrics CER (**secondary breakdown only**, never replaces primary metric)
   - Fragment exact-match rate

Valid JSON matching the contract schema is **never** treated as a correct transcription.

## 5. CLI Commands

From repository root:

```powershell
# Run online multimodal baseline on eligible Validation samples (reads .env)
dotnet run --project tools/recognition-lab/ByzWrite.RecognitionLab.csproj -c Release -- run-online-baseline `
  --manifest tools/recognition-lab/corpus/manifest.json `
  --catalog Assets/notation/catalog-v1.json `
  --repo-root . `
  --split Validation `
  --authorize-online-transfer `
  --out-md tools/recognition-lab/reports/s11.3-online-baseline.md `
  --out-json tools/recognition-lab/reports/s11.3-online-baseline.json `
  --proposals-dir tools/recognition-lab/reports/proposals-s11.3

# Re-evaluate previously saved proposal JSONs offline (0 API calls, $0 spend)
dotnet run --project tools/recognition-lab/ByzWrite.RecognitionLab.csproj -c Release -- evaluate-proposals `
  --manifest tools/recognition-lab/corpus/manifest.json `
  --catalog Assets/notation/catalog-v1.json `
  --proposals-dir tools/recognition-lab/reports/proposals-s11.3 `
  --repo-root . `
  --split Validation `
  --out-md tools/recognition-lab/reports/s11.3-online-baseline.md `
  --out-json tools/recognition-lab/reports/s11.3-online-baseline.json
```
