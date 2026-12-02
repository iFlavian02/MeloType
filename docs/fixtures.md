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
