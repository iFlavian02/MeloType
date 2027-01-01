# Recognition Utility Study Protocol (`S11.6`)

## 1. Objective & Gate Rule

Measure whether assisted recognition (`import + correction`) actually saves author time relative to manual entry in `ByzWrite.Desktop`, without degrading verified final musical/textual quality.

- **Proposed target:** at least **30.0% median saved time** (`(manual - (providerLatency + correction)) / manual >= 0.30`) across paired passages, with **100%** of completed pairs passing final quality verification.
- **No fabricated timings:** Analytical proxy estimates from S11.5 (`AnalyticalEditProxyPendingS116`) are never substituted for human timing. Until human trials are completed, the gate remains `PendingHumanMeasurement` (`gatePassed: false`) and blocks `S12.5`/`S12.6` and `M4`.
- **On a missed target (`< 30%` median saved time):** Either the author explicitly approves a narrowed scope (`ApprovedNarrowedScope` with non-empty rationale and scope summary), or recognition remains `MissedTargetResearchRemaining` with further research needed.

## 2. Paired Alternating-Order Design

The harness pairs each reviewed `Validation` region with both conditions and strictly alternates execution order to control learning/fatigue effects:

| Pair ID | Region | Order | Modality | Languages |
| --- | --- | --- | --- | --- |
| `pair_01_reg_synth_val_ro_martyria_ison_01` | `reg_synth_val_ro_martyria_ison_01` | `ManualFirst` | `SyntheticRender` | `ro` |
| `pair_02_reg_synth_val_ro_rhythm_compound_01` | `reg_synth_val_ro_rhythm_compound_01` | `ImportFirst` | `SyntheticRender` | `ro` |
| `pair_03_reg_synth_val_el_fthora_chromatic_01` | `reg_synth_val_el_fthora_chromatic_01` | `ManualFirst` | `SyntheticRender` | `el` |
| `pair_04_reg_synth_val_mixed_ro_el_01` | `reg_synth_val_mixed_ro_el_01` | `ImportFirst` | `ClipboardSnippet` | `ro+el` |

Protected blind/frozen splits (`Test` and `FrozenFinalS14`) are strictly blocked fail-closed (`CORPUS_BLIND_SPLIT_CONTAMINATED`).

## 3. Running the Author-Timed Session

### Step A — Prepare workspaces (offline, real components)

Uses `SpecializedLocalTranscriptionProvider` (`local-specialized-omr-v1`), `TranscriptionImporter`, `EditorSession`, and `PsbookArchiveSerializer` to generate blank `.manual.psbook` and pre-imported `.import.psbook` workspaces plus `.import.review.md` checklists:

```powershell
dotnet run --project tools/recognition-lab/ByzWrite.RecognitionLab.csproj -c Release -- prepare-utility-study `
  --manifest tools/recognition-lab/corpus/manifest.json `
  --catalog Assets/notation/catalog-v1.json `
  --repo-root . `
  --split Validation `
  --out-dir tools/recognition-lab/utility-sessions/s11.6-val
```

### Step B — Execute each trial in alternating order

```powershell
dotnet run --project tools/recognition-lab/ByzWrite.RecognitionLab.csproj -c Release -- run-utility-trial `
  --session tools/recognition-lab/utility-sessions/s11.6-val/session-log.json `
  --catalog Assets/notation/catalog-v1.json `
  --repo-root . `
  --participant author-01
```

For each trial:
1. Open the printed `.psbook` in `ByzWrite.Desktop` alongside the source crop PNG (and `.import.review.md` for `ImportAndCorrect`).
2. Press `ENTER` to start the monotonic timer.
3. Enter (or correct) the passage to match the source crop, then save the `.psbook`.
4. Press `ENTER` to stop the timer.
5. The harness reloads the saved `.psbook` via `PsbookArchiveSerializer.Read`, projects it via `BookDocumentProposalProjector`, and validates catalog integrity, base neume SER, component/fthora/martyria/ison F1, and accents-preserving primary NFC RO/EL lyric CER against reviewed ground truth.
6. If quality fails, choose `[r]` to resume the timer and fix the discrepancies (elapsed time accumulates), or `[a]` to record the file as failed quality verification.

### Step C — Evaluate & export real timings back to S11.5

```powershell
dotnet run --project tools/recognition-lab/ByzWrite.RecognitionLab.csproj -c Release -- evaluate-utility-study `
  --session tools/recognition-lab/utility-sessions/s11.6-val/session-log.json `
  --harness-check tools/recognition-lab/utility-sessions/s11.6-val/harness-self-check.json `
  --out-md tools/recognition-lab/reports/s11.6-utility-study.md `
  --out-json tools/recognition-lab/reports/s11.6-utility-study.json `
  --out-correction-log tools/recognition-lab/utility-sessions/s11.6-val/correction-log.json `
  --require-gate-pass
```

Then re-run S11.5 with measured human correction times:

```powershell
dotnet run --project tools/recognition-lab/ByzWrite.RecognitionLab.csproj -c Release -- compare-providers `
  --manifest tools/recognition-lab/corpus/manifest.json `
  --catalog Assets/notation/catalog-v1.json `
  --repo-root . `
  --split Validation `
  --correction-log tools/recognition-lab/utility-sessions/s11.6-val/correction-log.json `
  --out-md tools/recognition-lab/reports/s11.5-provider-comparison.md `
  --out-json tools/recognition-lab/reports/s11.5-provider-comparison.json
```

### Optional — Author narrowed-scope approval (after a miss)

```powershell
dotnet run --project tools/recognition-lab/ByzWrite.RecognitionLab.csproj -c Release -- evaluate-utility-study `
  --session tools/recognition-lab/utility-sessions/s11.6-val/session-log.json `
  --author-decision ApprovedNarrowedScope `
  --approved-scope "<explicit supported scope>" `
  --decision-rationale "<rationale>" `
  --decided-by "<author>" `
  --out-md tools/recognition-lab/reports/s11.6-utility-study.md `
  --out-json tools/recognition-lab/reports/s11.6-utility-study.json `
  --require-gate-pass
```

## 4. Prototype Steps Differing from Planned S12

All 6 prototype-vs-S12 gaps (`S12.1_AsyncJobLifecycle`, `S12.2_LayeredReviewValidation`, `S12.3_SideBySideBboxPreview`, `S12.4_AtomicBookmarkInsertion`, `S12.5_ProviderDistributionConfig`, `S10_CropPreparationExcluded`) are serialized into every `session-log.json` and `s11.6-utility-study.json`/`.md` report so timing results are always interpreted with explicit workflow provenance.
