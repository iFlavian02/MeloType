# ByzWrite — Corpus și Fixtures (`S00.1`)

> **Status:** Initial scaffold (`S00.1` in progress).
> **Regulă `S00.1`:** Fiecare exemplu de scor real trebuie să aibă proveniență, imagine și transcriere de referință verificată. Datele sintetice se etichetează separat. Nu se inventează reguli muzicale.

---

## 1. Materiale de referință EZ disponibile în repository

### 1.1 Fonturi EZ (`Assets/fonts/`)

| Fișier | Family | Subfamily | UnitsPerEm | Ascender / Descender (`hhea`) | Codepoints mapate (`cmap`) | Backstrike (`advance <= 0`) | GPOS / GSUB |
| --- | --- | --- | ---: | ---: | ---: | ---: | --- |
| `Assets/fonts/EZ Psaltica.TTF` | `EZ Psaltica` | `Regular` | 2048 | 3948 / 81 | 108 | 17 | `false` / `false` |
| `Assets/fonts/EZ Fthora.TTF` | `EZ Fthora` | `Regular` | 2048 | 3971 / 351 | 99 | 93 | `false` / `false` |
| `Assets/fonts/EZ Special-I.TTF` | `EZ Special-I` | `Regular` | 2048 | 4157 / 250 | 100 | 25 | `false` / `false` |
| `Assets/fonts/EZ Special-II.TTF` | `EZ Special-II` | `Regular` | 2048 | 4605 / 219 | 87 | 41 | `false` / `false` |
| `Assets/fonts/EZ Oxeia.ttf` | `EZ Oxeia` | `Regular` | 2048 | 3948 / 81 | 108 | 38 | `false` / `false` |
| `Assets/fonts/EZ Omega.ttf` | `EZ Omega` | `Normal` | 2048 | 1936 / -513 | 339 | 18 | `false` / `false` |

* **Dump brut metrici și mapări:** [`spikes/font-inspect/ez-glyph-dump.json`](../spikes/font-inspect/ez-glyph-dump.json) (generat cu [`spikes/font-inspect/inspect_ez_fonts.py`](../spikes/font-inspect/inspect_ez_fonts.py)).
* **Notă tehnică (`S00.2`):** Niciunul dintre cele 6 fonturi EZ nu conține tabele OpenType `GPOS` sau `GSUB`; compunerea semnelor se bazează pe metrici de avans (`advanceWidth <= 0` pentru semnele backstrike) și poziționare explicită.

### 1.2 Documentație EZ

| Material | Locație așteptată | Status în repo | Note |
| --- | --- | --- | --- |
| `EZ-CharacterTables.pdf` | `Assets/fonts/EZ-CharacterTables.pdf` | **Prezent** (194,226 bytes) | Tabelele de caractere ale pachetului EZ |
| `INSTRUCTIONS.doc` | `docs/reference/ez-package/INSTRUCTIONS.doc` | **Lipsă** | Neîncărcat încă în repo (`docs/reference/ez-package/` nu există) |
| `martyrias.doc` | `docs/reference/ez-package/martyrias.doc` | **Lipsă** | Neîncărcat încă în repo (`docs/reference/ez-package/` nu există) |

---

## 2. Fixtures reale necesare de la autor (`S00.1`)

Următoarele exemple reale (pagini sau decupaje de partitură) sunt necesare pentru a închide `S00.1` și a alimenta `S00.2` (probă de fonturi) și `S00.3` (probă AI timpurie):

| ID Fixture | Categorie | Cerință | Proveniență | Imagine | Transcriere de referință | Status |
| --- | --- | --- | --- | --- | --- | --- |
| `FX-RO-SYL` | Silabe românești + neume | Cuvinte/silabe românești cu diacritice (`ă, â, î, ș, ț`) aliniate sub neume simple și compuse | *lipsă* | *lipsă* | *lipsă* | `needed` |
| `FX-EL-SYL` | Silabe grecești + neume | Silabe grecești cu accente politonice aliniate sub neume | *lipsă* | *lipsă* | *lipsă* | `needed` |
| `FX-ISON` | Ison | Notație de ison (schimbări de ison pe parcursul rândului) | *lipsă* | *lipsă* | *lipsă* | `needed` |
| `FX-MARTYRIA` | Mărturii | Mărturii diatonice / cromatice / enarmonice (inclusiv mărturii de început și intermediare) | *lipsă* | *lipsă* | *lipsă* | `needed` |
| `FX-FTHORA` | Ftorale | Ftorale aplicate pe neume și reveniri | *lipsă* | *lipsă* | *lipsă* | `needed` |
| `FX-MIXED-LINE` | Rând mixt text + neume | Rând care combină text liber (indicații, glas, titlu/rubrică) cu secțiune muzicală | *lipsă* | *lipsă* | *lipsă* | `needed` |

---

## 3. Date sintetice (etichetate separat)

| ID Fixture | Etichetă | Conținut | Locație / Generator | Note |
| --- | --- | --- | --- | --- |
| `FX-SYNTH-S002-COMBOS` | `[SYNTHETIC]` | 15 clustere reprezentative EZ (`EZ Psaltica`, `EZ Fthora`, `EZ Special-I`, `EZ Special-II`, `EZ Oxeia`) cu variante contextuale (`klasma a/A/Z/z`, `omalon {/[`, `gorgon s/S/x`, `fthora d/D/2`, `martyria c+C`, `ison C/V`) | [`spikes/font-probe/Services/ProbeSceneBuilder.cs`](../spikes/font-probe/Services/ProbeSceneBuilder.cs) + [`spikes/font-probe/ez-probe-profile.json`](../spikes/font-probe/ez-probe-profile.json) | Nu intră în setul blind AI (`Stage 11`) |
| `FX-SYNTH-S002-TEXT` | `[SYNTHETIC]` | Silabe românești (`ă â î ș ț / Ă Â Î Ș Ț`), silabe grecești politonice (`Κύ-ρι-ε, ἐ-λέ-η-σον ψυ-χῶν ἡ-μῶν`) și rând mixt `neume -> "(Glas 1 — ș/ț, τῷ Θεῷ)" -> neume` | [`spikes/font-probe/Services/ProbeSceneBuilder.cs`](../spikes/font-probe/Services/ProbeSceneBuilder.cs) | Randat cu `Times New Roman` (`notdefCount = 0`) |
| `FX-SYNTH-S075-BOOK-25P` | `[SYNTHETIC]` | Carte reprezentativă de 26 pagini (12 capitole, 24 intrări TOC, rânduri mixte, diacritice RO, greacă politonică, semne compuse + componente + mărturii + ftorale + ison, imagini PNG inline & decorație 3:1/1:1, ajustări manuale `VisualOverrides`, margini pare/impare oglindite, antet/subsol și numere de pagină) | [`tests/ByzWrite.IntegrationTests/Layout/BookAuthoringFixtureBuilder.cs`](../tests/ByzWrite.IntegrationTests/Layout/BookAuthoringFixtureBuilder.cs) (`BuildRepresentativeAuthorBook`) | Profil permis `licensed-fixture-chant` (OFL-1.1 `Inter-Regular.ttf`) + `Times New Roman` (`fsType = 0x0008`, `0` `.notdef`) |
| `FX-SYNTH-S075-BOOK-200P` | `[SYNTHETIC]` | Carte reprezentativă de 242 pagini (24 capitole, 48 intrări TOC până la pagina 233, convergență TOC pe 3 cifre, cache LRU pagini limitat, `.psbook` mutat și redeschis, export PDF vectorial complet 242 pagini și paritate PDFium) | [`tests/ByzWrite.IntegrationTests/Layout/BookAuthoringFixtureBuilder.cs`](../tests/ByzWrite.IntegrationTests/Layout/BookAuthoringFixtureBuilder.cs) (`BuildLargeRepresentativeBook`) | Profil permis `licensed-fixture-chant` (OFL-1.1 `Inter-Regular.ttf`) + `Times New Roman` (`fsType = 0x0008`, `0` `.notdef`) |

---

## 4. Evidență Poartă M2 (`S07.5` — Windows / macOS)

### 4.1 Profil compatibil permis utilizat în editor și PDF

* **Notație muzicală:** `licensed-fixture-chant` (construit din `Inter-Regular.ttf`, SIL OFL-1.1, extras din `Avalonia.Fonts.Inter`, cu `allowPdfEmbedding = true` în [`tests/ByzWrite.IntegrationTests/Pdf/LicensedFixtureFontHarness.cs`](../tests/ByzWrite.IntegrationTests/Pdf/LicensedFixtureFontHarness.cs)).
* **Text Unicode:** `Times New Roman` (`OS/2 fsType = 0x0008`, încorporare permisă, `0` `.notdef` pe română și greacă politonică).

### 4.2 Rezultate verificate pe Windows (Release)

* **Build Release:** `dotnet build ByzWrite.sln -c Release --no-restore -p:UseSharedCompilation=false -m:1` — `0 Warning(s), 0 Error(s)`.
* **Suite de teste:**
  * `ByzWrite.UnitTests`: **258 / 258 passed**.
  * `ByzWrite.DesktopTests`: **40 / 40 passed** (inclusiv testul end-to-end M2 [`BookAuthoringAndM2GateDesktopTests`](../tests/ByzWrite.DesktopTests/BookAuthoringAndM2GateDesktopTests.cs): redactare 12 capitole / 24 intrări TOC / 20–30 pagini cu profil compatibil permis, salvare `.psbook`, ștergere surse imagini + mutare pachet, redeschidere și export PDF vectorial).
  * `ByzWrite.IntegrationTests`: **63 / 64 passed** — toate testele `S07.5` / `S07.4` au trecut; singurul eșec este regresia preexistentă urmărită în `REM.3` (`LocalRecoveryStoreTests.Forced_close_after_autosave_recovers_edits_and_assets_without_overwriting_original`: `Expected NewerThanOriginal, Actual SupersededByNewerManualSave`).
* **Măsurători `BookReopenAndPdfFidelityTests` (PDFium via `PDFtoImage` vs `SkiaDisplayListRenderer` la 144 DPI, toleranță antialiasing simetrică `1 px`):**
  * **Carte 26 pagini (`FX-SYNTH-S075-BOOK-25P`):** `26` pagini, `24` intrări TOC convergente, renumerotare verificată după inserare `PageBreakBlock` (`13 -> 14`), `maxInkDeltaPx = 1`, `maxDiffPct = 0.0011%`, `pdfBytes = 2,107,809`, `/FontFile2` încorporat, `0` capturi bitmap de pagină întreagă, paritate `MediaBox`/PDFium `<= 1.0 pt`, paritate origini glyph `<= 0.5 pt`, cerneală roșie rubrică prezentă în editor și PDF.
  * **Carte 242 pagini (`FX-SYNTH-S075-BOOK-200P`):** `242` pagini, `48` intrări TOC convergente (`maxTocPage = 233`, 3 cifre), cache LRU pagini limitat (`<= 8`), `maxInkDeltaPx = 1`, `maxDiffPct = 0.0023%` (paginile `121` și `241`: `0 diffPx / 0.0000%`), `pdfBytes = 2,615,140`, `/FontFile2` încorporat, `0` capturi bitmap de pagină întreagă, paritate `MediaBox`/PDFium `<= 1.0 pt`, cerneală roșie rubrică prezentă.
  * **Profil implicit `ez-psaltica`:** blocat explicit la export PDF cu `EXPORT_BLOCKED_FORBIDDEN_FONT` (PDF-ul anterior rămâne intact), conform `ADR-003`.

### 4.3 Elemente externe / lacune deschise pentru M2

1. **Carte reală de la autor (20–30 pagini) (`S00.1` / `REM.1`):** încă în așteptare; fixture-urile `[SYNTHETIC]` de mai sus acoperă verificarea tehnică provizorie.
2. **Acord de licență pentru fonturile EZ (`REM.7` / `ADR-003` / `ISS-CAT-006`):** neconfirmat încă; `ez-psaltica` rămâne blocat explicit la export PDF.
3. **Verificare UI și cititor PDF independent pe hardware macOS real (`REM.6` / `ADR-007` / `ISS-CAT-009`):** în așteptarea accesului fizic la un Mac.
4. **Selecție UI de font muzical/text (`REM.8`):** urmărit separat în [`tasks/REM.8.md`](../tasks/REM.8.md).

---

## 5. Fixture-uri de referință aprobate de autor (`S09.1` — [`docs/music-semantics.md`](music-semantics.md))

Toate exemplele de mai jos sunt etichetate `[SYNTHETIC / AUTHOR-APPROVED]`; fixture-urile reale din `S00.1` (§2) rămân `needed`.

| ID Fixture | Familie regulă | Referință | Consumator |
| --- | --- | --- | --- |
| `FX-SEM-01` | `SEM-SCALE`, `SEM-REG` — Diatonic 72-moria vs 12-TET & treceri de registru | [`music-semantics.md` §2.5](music-semantics.md#25-worked-example--fx-sem-01-diatonic-72-moria-vs-12-tet--register-crossings) | `S09.2` |
| `FX-SEM-02` | `SEM-MART` — Mărturie `Verification` cu potrivire exactă | [`music-semantics.md` §3.1](music-semantics.md#31-worked-examples--fx-sem-02-fx-sem-03-fx-sem-04) | `S09.3` |
| `FX-SEM-03` | `SEM-MART` — Mărturie `Verification` cu neconcordanță (diagnostic, fără reset pitch) | [`music-semantics.md` §3.1](music-semantics.md#31-worked-examples--fx-sem-02-fx-sem-03-fx-sem-04) | `S09.3` |
| `FX-SEM-04` | `SEM-MART` — `SectionOpening` și `ScaleReset` | [`music-semantics.md` §3.1](music-semantics.md#31-worked-examples--fx-sem-02-fx-sem-03-fx-sem-04) | `S09.3` |
| `FX-SEM-05` | `SEM-FTH` — Ftoraua cromatică tare pe aceeași treaptă + echivalență `PlayFrom` | [`music-semantics.md` §4.4](music-semantics.md#44-worked-examples--fx-sem-05-fx-sem-06-fx-sem-07) | `S09.3` |
| `FX-SEM-06` | `SEM-FTH` — Ftoraua diatonică transpozitoare (parallagi `Pa` pe `Di`) | [`music-semantics.md` §4.4](music-semantics.md#44-worked-examples--fx-sem-05-fx-sem-06-fx-sem-07) | `S09.3` |
| `FX-SEM-07` | `SEM-ACC` — Domeniu local pe un singur cluster (`accidental.diesis`) | [`music-semantics.md` §4.4](music-semantics.md#44-worked-examples--fx-sem-05-fx-sem-06-fx-sem-07) | `S09.3` |
| `FX-SEM-08` | `SEM-ISON` — Ison menținut la Hz fizic peste ftorală, apoi reset explicit + `PlayFrom` | [`music-semantics.md` §5.3](music-semantics.md#53-worked-example--fx-sem-08-ison-held-across-fthora-then-explicitly-reset) | `S09.3` |
| `FX-SEM-09` | `SEM-RHY` — `gorgon` pe notă simplă și pe notă prelungită (`klasma`) | [`music-semantics.md` §6.6](music-semantics.md#66-worked-examples--fx-sem-09-fx-sem-10-fx-sem-11-fx-sem-12) | `S09.4` |
| `FX-SEM-10` | `SEM-RHY` — `hyporrhoe` simplu (`1+1`) vs `hyporrhoe + gorgon` (`1/2, 1/2, 1`) | [`music-semantics.md` §6.6](music-semantics.md#66-worked-examples--fx-sem-09-fx-sem-10-fx-sem-11-fx-sem-12) | `S09.4` |
| `FX-SEM-11` | `SEM-RHY` — `digorgon`, `trigorgon`, `gorgon_dotted_left`, `digorgon_dotted` | [`music-semantics.md` §6.6](music-semantics.md#66-worked-examples--fx-sem-09-fx-sem-10-fx-sem-11-fx-sem-12) | `S09.4` |
| `FX-SEM-12` | `SEM-RHY` — `argon` (`1/2, 1/2, 2`) și `korona` (dialog `addedBeats >= 1`) | [`music-semantics.md` §6.6](music-semantics.md#66-worked-examples--fx-sem-09-fx-sem-10-fx-sem-11-fx-sem-12) | `S09.4` |
| `FX-SEM-13` | `SEM-QUAL` — Semne calitative ornamentale (fără efect la audiție) | [`music-semantics.md` §7.1](music-semantics.md#71-worked-example--fx-sem-13) | `S09.5` |

---

## 6. Evidență Poartă M3 (`S09.5` — Windows Release)

### 6.1 Acoperire editare vs. audiție (`docs/playback-coverage.md`)

* **Total semne catalog:** `113` (`0` rămase `PlannedS09`).
* **Editabile în UI (`MinimalVertical`):** `49` (`0` neinterpretate în profilul extins; `19` neinterpretate în profilul minim 12-TET).
* **Profil minim (`12-TET`):** `28` suportate.
* **Profil extins (`72-moria`):** `90` suportate + `10` ornamentale (`OrnamentalNoOp`, fără avertismente) + `7` `NotApplicable` + `6` `PendingSpec` (în așteptarea aprobării autorului: `neume.oligon_kentemata_hypsili`, `time.diargon`, `fthora.zygos`, `fthora.kliton`, `fthora.spathi`, `tempo.agogi`).
* **Persistență `.psbook`:** toate cele `113` semne (inclusiv cele `6` `PendingSpec` și `time.korona.AddedBeats`) se validează și se salvează/redeschid fără blocare.

### 6.2 Profiling seek & rezultate verificate pe Windows (Release)

* **Build Release:** `dotnet build ByzWrite.sln -c Release --no-restore -p:UseSharedCompilation=false -m:1` — `0 Warning(s), 0 Error(s)`.
* **Suite de teste:**
  * `ByzWrite.UnitTests`: **456 / 456 passed** (inclusiv `PlaybackCoverageAndSeekTests`: toate cele 113 semne verificate împotriva `ExtendedScoreInterpreter`, `FX-SEM-01`–`FX-SEM-13` + secțiune combinată + secțiune de 2.500 clustere cu echivalență `PlayFrom`).
  * `ByzWrite.DesktopTests`: **56 / 56 passed** (inclusiv schimbare scară `72-moria` vs `12-TET`, `PlayFrom` după `fthora.chromatic_hard_di` cu ison menținut fizic, și `PlaybackCoverageButton`).
  * `ByzWrite.IntegrationTests`: **70 / 71 passed** (inclusiv `PlaybackCoverageAndM3GateIntegrationTests`: salvare/redeschidere `.psbook`, compilare `CatalogBackedScoreInterpreter`, seek, sinteză PCM 2 voci și smoke check `SoundFlowAudioOutput`; singurul eșec este regresia preexistentă `REM.3` `LocalRecoveryStoreTests.Forced_close_after_autosave_recovers_edits_and_assets_without_overwriting_original`).
* **Benchmark `Compile` + `PlayFrom` (Release, 2.500 clustere / 2.702 evenimente, 30 rulări după warm-up):**
  * `Compile`: median **`4.06 ms`**, p95 **`19.90 ms`**, max `39.40 ms`.
  * `PlayFrom(n2490)`: median **`1.68 ms`**, p95 **`5.78 ms`**, max `6.89 ms`.
  * Total: median **`6.16 ms`**, p95 **`25.68 ms`**, max `41.07 ms` (< `50 ms`, fără necesitatea unui cache de checkpoint-uri).

### 6.3 Elemente externe / lacune deschise pentru M3

1. **Verificare CI/hardware macOS (`REM.6` / `ISS-CAT-009`):** rulează suitele headless în GitHub Actions pe `macos-latest`; testarea audio pe hardware Mac real rămâne în așteptare.
2. **Semne `PendingSpec` (6):** `neume.oligon_kentemata_hypsili`, `time.diargon`, `fthora.zygos`, `fthora.kliton`, `fthora.spathi`, `tempo.agogi` rămân neinterpretate explicit (`PLAYBACK_UNSUPPORTED_SIGN`) până la confirmarea autorului.
3. **Fixtures reale de la autor (`S00.1` / `REM.1`):** încă în așteptare.

---

## 7. Corpus de recunoaștere izolat pe surse și protocol (`S11.1`)

* **Schema canonică:** [`docs/contracts/recognition-corpus-manifest.schema.json`](contracts/recognition-corpus-manifest.schema.json) (`schemaVersion: "1.0.0"`).
* **Protocol și CLI:** [`tools/recognition-lab/PROTOCOL.md`](../tools/recognition-lab/PROTOCOL.md) și [`tools/recognition-lab/ByzWrite.RecognitionLab.csproj`](../tools/recognition-lab/ByzWrite.RecognitionLab.csproj) (`audit`, `check-online-eligibility`, `hash-file`).
* **Manifest de lucru:** [`tools/recognition-lab/corpus/manifest.json`](../tools/recognition-lab/corpus/manifest.json) (`corpusId: "byzwrite-recognition-corpus"`, `corpusVersion: "0.1.0"`).
* **Rapoarte de audit:** [`tools/recognition-lab/reports/s11.1-corpus-audit.md`](../tools/recognition-lab/reports/s11.1-corpus-audit.md) · [`tools/recognition-lab/reports/s11.1-corpus-audit.json`](../tools/recognition-lab/reports/s11.1-corpus-audit.json).
* **Dropzone privat local (`ADR-004`):** [`tools/recognition-lab/private-local/README.md`](../tools/recognition-lab/private-local/README.md) (gitignored).

### 7.1 Starea curentă auditată (`PASS`, `0` erori, `3` avertismente de limitare)

* **Surse:** `11` total (`3` materializate în repo, `8` rezervate: `2` sintetice de validare + `6` surse reale de la autor în așteptarea `REM.1`).
* **Regiuni materializate:** `5` total (`2` active în `Dev`, `3` în `Quarantined` — `0` reale active, `2` sintetice active).
* **Eligibilitate online (`ADR-004`):** `4` `EligibleSynthetic` (eligibile), `1` `LocalOnlyRestricted` (`reg_ref_ez_table_p0_rot90`, blocată la transfer online). Toate sursele reale rezervate sunt `LocalOnlyPrivate`.
* **Duplicate etichetate:** `1` `NearDuplicate` (`reg_synth_s002_probe_p0_pdf_raster` → `reg_synth_s002_probe_p0_direct`, grup `dup_s002_probe_p0`, ambele în `Quarantined`).
* **Rezervări neatinse pentru `S14.3`:** `2` surse (`src_real_s14_frozen_01`, `src_real_s14_frozen_02` cu `unseenFontHoldout: true`), ambele în `FrozenFinalS14` și `ReservedPendingAuthorAsset`.

### 7.2 Limitări explicite raportate de auditor

1. `CORPUS_BELOW_TARGET_SIZE`: `9` regiuni non-carantinate față de ținta de lucru `100–200`.
2. `CORPUS_MISSING_REAL_SOURCES`: `0` regiuni reale materializate în split-uri non-carantinate (`REM.1` în așteptare).
3. `CORPUS_INSUFFICIENT_FONT_DIVERSITY`: `1` singură familie de font muzical materializată (`ez-psaltica`); cel puțin `2` sunt necesare pentru evaluarea generalizării pe font nevăzut.

---

## 8. Ground Truth structurat și revizuit (`S11.2`)

* **Schema canonică:** [`docs/contracts/recognition-ground-truth.schema.json`](contracts/recognition-ground-truth.schema.json) (`schemaVersion: "1.0.0"`) și schema întărită [`docs/contracts/transcription-proposal.schema.json`](contracts/transcription-proposal.schema.json).
* **Protocol și normalizare RO/EL (accents-preserving NFC v1.0.0):** [`tools/recognition-lab/GROUND_TRUTH_PROTOCOL.md`](../tools/recognition-lab/GROUND_TRUTH_PROTOCOL.md).
* **Fișiere ground truth revizuite:** `tools/recognition-lab/corpus/ground-truth/*.gt.json` (`9` regiuni).
* **Rapoarte validate:** [`tools/recognition-lab/reports/s11.2-ground-truth-report.md`](../tools/recognition-lab/reports/s11.2-ground-truth-report.md) · [`tools/recognition-lab/reports/s11.2-ground-truth-report.json`](../tools/recognition-lab/reports/s11.2-ground-truth-report.json).

### 8.1 Acoperire și rezultate validate (`PASS`, `0` erori, `0` inkErrors, `1` avertisment)

* **Regiuni adnotate și revizuite (`ReviewedApproved`):** `9` regiuni across `3` surse (`src_synth_s002_probe`, `src_synth_s112_dev_passages`, `src_synth_s091_sem_val`), `3` split-uri (`Quarantined`: 2, `Dev`: 3, `Validation`: 4), `3` modalități (`SyntheticRender`: 6, `ClipboardSnippet`: 2, `PdfDigital`: 1), ambele limbi (`ro` cu diacritice complete `ă â î ș ț`, `el` politonic, și pasaje mixte `ro+el`).
* **Elemente structurate verificate:** `137` clustere, `76` componente atașate (`14` ftorale), `11` mărturii, `14` tranziții de ison, `137` silabe (`lyrics`), `151` cutii auxiliare (lyrics, ison indicators, inline rubrics).
* **Dezacorduri și corecții din revizuirea manuală pe overlay-uri:** `12` dezacorduri înregistrate (`8` corecții aplicate — 4 ajustări bounding box pe suprapunerea `C4.4`/`C4.5` în rândul mixt `probe.png` & PDF raster și 4 reclasificări `martyria` (`C13`, `MX1`) — și `4` observații păstrate `KeptOriginal`).
* **Limitări explicite:** `0` partituri reale de la autor sau fotografii/scanări reale adnotate încă (`REM.1` în așteptare).

---

## 9. Baseline multimodal online (`S11.3`)

* **Schema manifestului de rulare:** [`docs/contracts/recognition-baseline-run.schema.json`](contracts/recognition-baseline-run.schema.json) (`schemaVersion: "1.0.0"`).
* **Protocol și configurare `.env`:** [`tools/recognition-lab/ONLINE_BASELINE_PROTOCOL.md`](../tools/recognition-lab/ONLINE_BASELINE_PROTOCOL.md) (template `.env.example`; `.env` local este gitignored).
* **Rapoarte validate:** [`tools/recognition-lab/reports/s11.3-online-baseline.md`](../tools/recognition-lab/reports/s11.3-online-baseline.md) · [`tools/recognition-lab/reports/s11.3-online-baseline.json`](../tools/recognition-lab/reports/s11.3-online-baseline.json).
* **Control ADR-004 fail-closed:** `LocalOnlyPrivate` / `LocalOnlyRestricted`, split-urile `Test` / `FrozenFinalS14`, lipsa autorizării explicite sau lipsa cheii API (`GEMINI_API_KEY` / `OPENAI_API_KEY`) blochează execuția înainte de orice apel HTTP și produc manifeste sanitizate fără secrete.
* **Separarea validității de corectitudine:** validarea wire schema (`TranscriptionProposal` v1.0.0), validarea catalogului (`catalog-v1.json`) și corectitudinea muzicală/textuală (SER, F1 atașamente/ftorale/mărturii/ison, CER primar RO/EL cu accente păstrate și CER diagnostic pliat separat) sunt raportate distinct.

---

## 10. Candidat specializat local și ablații (`S11.4`)

* **Schema raportului:** [`docs/contracts/recognition-specialized-experiment.schema.json`](contracts/recognition-specialized-experiment.schema.json) (`schemaVersion: "1.0.0"`).
* **Protocol:** [`tools/recognition-lab/SPECIALIZED_EXPERIMENT_PROTOCOL.md`](../tools/recognition-lab/SPECIALIZED_EXPERIMENT_PROTOCOL.md).
* **Rapoarte validate:** [`tools/recognition-lab/reports/s11.4-specialized-experiment.md`](../tools/recognition-lab/reports/s11.4-specialized-experiment.md) · [`tools/recognition-lab/reports/s11.4-specialized-experiment.json`](../tools/recognition-lab/reports/s11.4-specialized-experiment.json) (`s11.4_20270101_000814`).
* **Runtime & zero-leakage:** pipeline local `.NET 10 + SkiaSharp + HarfBuzzSharp` în 5 etape (fără Python, `0` apeluri HTTP, `$0.00`), folosind exclusiv șabloane sintetice derivate din `catalog-v1.json`, `ez-psaltica-v1.json` (`214` șabloane notație) și `NotoSerif-Regular.ttf` (`339` șabloane text), fără acces la ground truth.

### 10.1 Comparație controlată pe suprapunerea eligibilă (`Validation`)

| Candidat | Suprapunere (n) | Schema | Catalog | Exact | Base SER | Comp F1 | Fthora F1 | Martyria F1 | Ison F1 | Primary CER | Folded CER (diag) | Latență medie | Cost |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Online baseline (`gemini-helium`, 4-region) | 4 | 0/4 (0.0%) | 0/4 (0.0%) | 0/0 (0.0%) | n/a | n/a | n/a | n/a | n/a | n/a | n/a | 72,336 ms | n/a |
| Specializat local (`.NET 10`, 4-region) | 4 | 4/4 (100.0%) | 4/4 (100.0%) | 0/4 (0.0%) | 25.8% | 87.5% | 66.7% | 28.6% | 100.0% | 12.6% | 9.0% | 102 ms | $0.0000 |
| Online baseline (`gemini-helium`, 1-region) | 1 | 1/1 (100.0%) | 1/1 (100.0%) | 0/1 (0.0%) | 28.6% | 80.0% | 100.0% | 100.0% | 100.0% | 0.0% | 0.0% | 7,518 ms | n/a |
| Specializat local (`.NET 10`, 1-region) | 1 | 1/1 (100.0%) | 1/1 (100.0%) | 0/1 (0.0%) | 14.3% | 100.0% | 100.0% | 0.0% | 100.0% | 14.8% | 14.8% | 169 ms | $0.0000 |

### 10.2 Ablații pe componente (`Validation`)

- `no_color_separation`: SER `+25.8 pp` (`51.6%`), Comp F1 `-23.5 pp`, Martyria F1 `-28.6 pp`, Ison F1 `-100.0 pp`, Primary CER `+30.6 pp`.
- `no_attachment`: Comp F1 `-87.5 pp`, Fthora F1 `-66.7 pp`, Ison F1 `-100.0 pp`.
- `no_lyric_ocr`: Primary CER `+87.4 pp` (`100.0%`).
- `no_structure_constraints`: Catalog valid `4/4 → 2/4`, SER `+3.2 pp`, Comp F1 `-22.6 pp`, Martyria F1 `-28.6 pp`.

### 10.3 Stratul privat local-only (`ADR-004`) și limite de etichetare

- **Online baseline:** `BlockedFailClosed` (`0%` acoperire pe `LocalOnlyPrivate` / `LocalOnlyRestricted`).
- **Specializat local:** `3/3` probe offline valide ca schemă și catalog (`reg_ref_ez_table_p0_rot90` și 2 pagini procesate strict în memorie din `TEST OXIA.pdf`, `melodos-base`), cu `0` imagini/text/căi private salvate.
- **Limitări explicite:** `0` regiuni reale cu ground truth revizuit (`REM.1` în așteptare); schimbarea de domeniu pe font nevăzut (`melodos-base` vs `ez-psaltica`) produce un număr ridicat de `unknowns` (`111` și `589`). Antrenarea neurală și adoptarea Python rămân amânate până la cel puțin `50–100` decupaje reale revizuite pe `>= 2` fonturi muzicale.

---

## 11. Comparația calității, acoperirii și decizia condițională de provider (`S11.5`)

* **Schema raportului:** [`docs/contracts/recognition-comparison-report.schema.json`](contracts/recognition-comparison-report.schema.json) (`schemaVersion: "1.0.0"`).
* **Protocol și CLI:** [`tools/recognition-lab/COMPARISON_PROTOCOL.md`](../tools/recognition-lab/COMPARISON_PROTOCOL.md) (`compare-providers`).
* **Rapoarte validate:** [`tools/recognition-lab/reports/s11.5-provider-comparison.md`](../tools/recognition-lab/reports/s11.5-provider-comparison.md) · [`tools/recognition-lab/reports/s11.5-provider-comparison.json`](../tools/recognition-lab/reports/s11.5-provider-comparison.json) (`s11.5_20270101_002134`).
* **ADR decizie provider:** [`docs/adr/recognition-provider.md`](adr/recognition-provider.md) (**ConditionalPendingS11_6**).

### 11.1 Rezumat pe splitul comparabil `Validation` (`n = 4`, sintetic `EZ Psaltica`)

* **Online baseline (`gemini-helium`):** `0/4` valid schemă/catalog (trunchiere `MAX_TOKENS` pe thinking tokens: `32,768` thinking / `0` output), latență medie `72,336 ms`.
* **Specializat local (`.NET 10`):** `4/4` valid schemă/catalog, `0/4` exact match, SER `25.8%` (`S=3, I=5, D=0`), `Comp F1 = 87.5%`, `Fthora F1 = 66.7%`, `Martyria F1 = 28.6%`, `Ison F1 = 100.0%`, `AllRelations F1 = 74.3%`, Primary CER `12.6%` (`9.0%` folded), `55` editări totale (`13.8/r`, proxy `36.0 s*`), latență medie `102 ms`, cost `$0.0000`.
* **Diagnostic `n = 1` (non-decisiv, `reg_synth_val_ro_martyria_ison_01`):** Online (`7,518 ms`, `0.0%` CER, `100%` Martyria F1, `28.6%` SER, `80.0%` Comp F1, `3` editări) vs. Local (`169 ms`, `14.8%` CER, `0.0%` Martyria F1, `14.3%` SER, `100.0%` Comp F1, `16` editări).

### 11.2 Straturi și cazuri neacoperite

* **Modalitate (`Validation`):** `PdfDigital = 0`, `PdfScanned = 0`, `Photo = 0`, `ClipboardSnippet = 1`, `SyntheticRender = 3`.
* **Limbă (`Validation`):** `ro = 2`, `el = 1`, `ro+el = 1`.
* **Eligibilitate `ADR-004`:** `OnlineEligible = 11` (`9` cu GT revizuit) vs. `LocalOnlyPrivate = 0` GT reale revizuite (`2` probe PDFium în memorie, font nevăzut `melodos-base`) și `LocalOnlyRestricted = 1` (grafic de referință).
* **Timp uman măsurat de corectare:** `Pending S11.6` (țintă `>= 30%` timp median economisit sau domeniu restrâns aprobat de autor).

---

## 12. Poarta de utilitate: introducere manuală vs. import + corectare (`S11.6`)

* **Schema raportului:** [`docs/contracts/recognition-utility-study.schema.json`](contracts/recognition-utility-study.schema.json) (`schemaVersion: "1.0.0"`).
* **Protocol și CLI:** [`tools/recognition-lab/UTILITY_PROTOCOL.md`](../tools/recognition-lab/UTILITY_PROTOCOL.md) (`prepare-utility-study`, `run-utility-trial`, `record-utility-trial`, `evaluate-utility-study`).
* **Rapoarte validate:** [`tools/recognition-lab/reports/s11.6-utility-study.md`](../tools/recognition-lab/reports/s11.6-utility-study.md) · [`tools/recognition-lab/reports/s11.6-utility-study.json`](../tools/recognition-lab/reports/s11.6-utility-study.json).
* **Stare curentă:** `PendingHumanMeasurement` (`gatePassed = false`, `S12AdoptionGateStatus = BlockedPendingS11_6HumanMeasurement`). Nu s-au fabricat timpi umani; rapoartele așteaptă sesiunea cronometrată a autorului în `ByzWrite.Desktop`.
* **Auto-verificare offline a harness-ului (`Validation`, `n = 4`, ordine alternată `2 ManualFirst / 2 ImportFirst`):** `4/4` execuții locale `SpecializedLocalTranscriptionProvider` reușite (`21.2–54.5 ms`), `4/4` importuri `TranscriptionImporter` valide (`6–14` noduri, `2–8` necunoscute, `12–16` editări pre-corectare vs. GT), `4/4` round-trip `.psbook` și proiecții exacte `BookDocumentProposalProjector` (`gtRoundTripAllExact = true`).
* **Diferențe prototip vs. `S12`:** 6 diferențe explicite (`S12.1_AsyncJobLifecycle`, `S12.2_LayeredReviewValidation`, `S12.3_SideBySideBboxPreview`, `S12.4_AtomicBookmarkInsertion`, `S12.5_ProviderDistributionConfig`, `S10_CropPreparationExcluded`) sunt serializate în fiecare raport.
