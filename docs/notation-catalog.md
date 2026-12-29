# ByzWrite — Catalogul de Notație Psaltică v1.0.0 (`S00.6` / Poarta `M0`)

> **Versiune catalog:** `1.0.0` ([`Assets/notation/catalog-v1.json`](../Assets/notation/catalog-v1.json))  
> **Schema catalog:** [`docs/contracts/notation-catalog.schema.json`](contracts/notation-catalog.schema.json)  
> **Profil font EZ înghețat:** `ez-psaltica` `1.0.0` ([`Assets/notation/profiles/ez-psaltica-v1.json`](../Assets/notation/profiles/ez-psaltica-v1.json))  
> **Foaie specimen generată:** [`spikes/catalog-probe/out/catalog-minimal-specimen.pdf`](../spikes/catalog-probe/out/catalog-minimal-specimen.pdf)  
> **Status:** Înghețat pentru `Stage 01–08` (`M0` trecut pe Windows; excepțiile non-blocante sunt consemnate explicit în §7–§8).

---

## 1. Legenda statusului pe 4 axe

Fiecare semn din catalog are **4 statusuri independente**, conform `S00.6`:

| Axă | Valori posibile | Semnificație |
| --- | --- | --- |
| **Editare** (`editing`) | `Supported` · `Planned` · `PendingSpec` · `Unsupported` | Poate fi inserat/șters/selectat în `DocumentSnapshot` și `EditorSession`. |
| **Afișare** (`display`) | `Validated` · `MappedUnverified` · `Planned` · `Unsupported` | `Validated` = testat vizual în probă (`S00.2`); `MappedUnverified` = glyph rezolvat în TTF (`glyphId != 0`), calibrare fină de ancore/golden tests în `S03.3`. |
| **Audiție** (`playback`) | `MinimalProfile` · `ExtendedProfile` · `OrnamentalNoOp` · `PlannedS09` · `NotApplicable` · `PendingSpec` | `MinimalProfile` = inclus în compilarea de bază (`S08.1`); `ExtendedProfile` = inclus în compilarea extinsă pe 72 moria (`S09.2`–`S09.5`); `OrnamentalNoOp` = semn calitativ aprobat fără efect la audiție (`SEM-QUAL`); `PendingSpec` = în așteptarea aprobării autorului. Vezi raportul complet în [`docs/playback-coverage.md`](playback-coverage.md). |
| **AI** (`ai`) | `TargetV1` · `PlannedExtended` · `OutOfScopeV1` | Țintă pentru evaluarea de recunoaștere (`Stage 11–12`). |

---

## 2. Corecturi de denumire față de proba experimentală `S00.2`

Pe baza inspecției directe a [`Assets/fonts/EZ-CharacterTables.pdf`](../Assets/fonts/EZ-CharacterTables.pdf) și [`spikes/font-inspect/ez-glyph-dump.json`](../spikes/font-inspect/ez-glyph-dump.json), catalogul înghețat v1.0.0 face următoarele clarificări față de etichetele provizorii din `spikes/font-probe/ez-probe-profile.json`:

1. **`EZ Psaltica '2'`**: redenumit din provizoriul `neume.oligon_kentemata_below` în **`neume.oligon_kentima_below`** (un singur *kentima* dedesubt = `+2` trepte), iar **`neume.oligon_kentemata_below`** desemnează corect `EZ Psaltica 'o'` (două *kentemata* dedesubt = `[+1, +1]`).
2. **`EZ Psaltica '{'` / `'['`**: reclasificat din provizoriul `quality.omalon` în **`quality.psifiston`**, iar **`quality.omalon`** desemnează corect `EZ Psaltica ']'` (confirmare finală cu `INSTRUCTIONS.doc` în `ISS-CAT-001`).
3. **`EZ Fthora 'f'/'F'/'a'/'A'`**: redenumit din provizoriul `fthora.diatonic_pa_below` în **`fthora.diatonic_pa`**, cu variante contextuale pentru deasupra/dedesubt și baze înguste.

---

## 3. Catalogul Minim Vertical (`MinimalVertical` — 49 semne)

Toate cele **49 de semne** de mai jos au mapare completă în [`ez-psaltica-v1.json`](../Assets/notation/profiles/ez-psaltica-v1.json) și `glyphId != 0` verificat prin HarfBuzz.

### 3.1 Semne de interval de bază (`IntervalBase` — 10 semne)

| `SignId` | Nume (RO / EN / EL) | Exemplu vizual & referință EZ | Status (`Edit / Display / Audio / AI`) | Issue-uri |
| --- | --- | --- | --- | --- |
| `neume.ison` | Ison / Ison / Ἴσον | Bară cu cârlig; `0` trepte (`ez_psaltica '0'`, `U+1D046`) | `Supported / Validated / MinimalProfile / TargetV1` | `ISS-CAT-003` |
| `neume.oligon` | Oligon / Oligon / Ὀλίγον | Bară orizontală; `+1` treaptă (`ez_psaltica '1'`, `U+1D047`) | `Supported / Validated / MinimalProfile / TargetV1` | `ISS-CAT-003` |
| `neume.petaste` | Petaste / Petaste / Πεταστή | Arc ascendent; `+1` treaptă (`ez_psaltica 'q'`, `U+1D049`) | `Supported / Validated / MinimalProfile / TargetV1` | `ISS-CAT-003` |
| `neume.kentemata` | Chentemata / Kentemata / Κεντήματα | Două liniuțe; `+1` treaptă (`ez_psaltica '`'`, `U+1D04B`) | `Supported / MappedUnverified / MinimalProfile / TargetV1` | `ISS-CAT-003`, `ISS-CAT-010` |
| `neume.kentima` | Chentima / Kentima / Κέντημα | Liniuță verticală; `+2` trepte (`ez_psaltica '~'`, `U+1D04A`) | `Supported / MappedUnverified / MinimalProfile / TargetV1` | `ISS-CAT-003`, `ISS-CAT-010` |
| `neume.apostrophos` | Apostrof / Apostrophos / Ἀπόστροφος | Curbă descendentă; `-1` treaptă (`ez_psaltica '!'`, `U+1D04E`) | `Supported / Validated / MinimalProfile / TargetV1` | `ISS-CAT-003` |
| `neume.hyporrhoe` | Iporoi / Hyporrhoe / Ὑπορροή | Dublu S descendent; `[-1, -1]` (`ez_psaltica 'Q'`, `U+1D050`) | `Supported / MappedUnverified / MinimalProfile / TargetV1` | `ISS-CAT-003`, `ISS-CAT-007`, `ISS-CAT-010` |
| `neume.elafron` | Elafron / Elafron / Ἐλαφρόν | Arc descendent; `-2` trepte (`ez_psaltica '@'`, `U+1D051`) | `Supported / Validated / MinimalProfile / TargetV1` | `ISS-CAT-003` |
| `neume.chamilis` | Hamili / Chamilis / Χαμηλή | Salt descendent; `-4` trepte (`ez_psaltica '$'`, `U+1D052`) | `Supported / Validated / MinimalProfile / TargetV1` | `ISS-CAT-003` |
| `neume.oxeia` | Oxia / Oxeia / Ὀξεῖα | Trăsătură oblică ascendentă; `+1` (`ez_oxeia '1'`, `U+1D048`) | `Supported / Validated / MinimalProfile / TargetV1` | `ISS-CAT-003` |

### 3.2 Semne de interval compuse (`IntervalCompound` — 6 semne)

| `SignId` | Nume (RO / EN / EL) | Exemplu vizual & referință EZ | Status (`Edit / Display / Audio / AI`) | Issue-uri |
| --- | --- | --- | --- | --- |
| `neume.oligon_kentima_below` | Oligon cu Chentima dedesubt / Oligon + Kentima Below | `+2` trepte (`ez_psaltica '2'`) | `Supported / Validated / MinimalProfile / TargetV1` | `ISS-CAT-003`, `ISS-CAT-005` |
| `neume.oligon_kentima_above` | Oligon cu Chentima deasupra / Oligon + Kentima Above | `+3` trepte (`ez_psaltica '3'`) | `Supported / Validated / MinimalProfile / TargetV1` | `ISS-CAT-003`, `ISS-CAT-005` |
| `neume.oligon_hypsili` | Oligon cu Ipsili / Oligon + Hypsili (Right) | `+4` trepte (`ez_psaltica '4'`) | `Supported / Validated / MinimalProfile / TargetV1` | `ISS-CAT-003`, `ISS-CAT-005` |
| `neume.oligon_kentemata_below` | Oligon cu Chentemata dedesubt / Oligon + Kentemata Below | `[+1, +1]` (`ez_psaltica 'o'`) | `Supported / MappedUnverified / MinimalProfile / TargetV1` | `ISS-CAT-003`, `ISS-CAT-005`, `ISS-CAT-010` |
| `neume.oligon_kentemata_above` | Oligon cu Chentemata deasupra / Oligon + Kentemata Above | `[+1, +1]` (`ez_psaltica 'O'`) | `Supported / MappedUnverified / MinimalProfile / TargetV1` | `ISS-CAT-003`, `ISS-CAT-005`, `ISS-CAT-010` |
| `neume.elafron_apostrophos` | Elafron cu Apostrof / Syneches Elafron | `-3` trepte (`ez_psaltica '#'`) | `Supported / MappedUnverified / MinimalProfile / TargetV1` | `ISS-CAT-003`, `ISS-CAT-005`, `ISS-CAT-010` |

### 3.3 Semne temporale (`TimeSign` — 7 semne)

| `SignId` | Nume (RO / EN / EL) | Exemplu vizual & referință EZ | Status (`Edit / Display / Audio / AI`) | Issue-uri |
| --- | --- | --- | --- | --- |
| `time.klasma` | Clasma / Klasma / Κλάσμα | Arc `+1` timp (`ez_psaltica 'a'/'A'/'Z'/'z'`, `ez_oxeia 'a'`) | `Supported / Validated / MinimalProfile / TargetV1` | `ISS-CAT-003` |
| `time.hapli` | Apli / Hapli / Ἁπλῆ | Un punct dedesubt, `+1` timp (`ez_psaltica ';'/':'`) | `Supported / MappedUnverified / MinimalProfile / TargetV1` | `ISS-CAT-003`, `ISS-CAT-010` |
| `time.dipli` | Dipli / Dipli / Διπλῆ | Două puncte dedesubt, `+2` timpi (`ez_psaltica 'k'/'K'`) | `Supported / MappedUnverified / MinimalProfile / TargetV1` | `ISS-CAT-003`, `ISS-CAT-010` |
| `time.gorgon` | Gorgon / Gorgon / Γοργόν | Cârlig diviziune `/2` (`ez_psaltica 's'/'S'/'x'/'X'`) | `Supported / Validated / MinimalProfile / TargetV1` | `ISS-CAT-003` |
| `time.digorgon` | Digorgon / Digorgon / Δίγοργον | Cârlig dublu `/3` (`ez_psaltica 'd'/'D'`) | `Supported / MappedUnverified / PlannedS09 / TargetV1` | `ISS-CAT-003`, `ISS-CAT-007`, `ISS-CAT-010` |
| `time.argon` | Argon / Argon / Ἀργόν | Cârlig `1/2 + 1 + 1/2` (`ez_psaltica 'g'`) | `Supported / MappedUnverified / PlannedS09 / TargetV1` | `ISS-CAT-003`, `ISS-CAT-007`, `ISS-CAT-010` |
| `time.korona` | Coroană / Korona / Κορώνα | Fermată roșie (`ez_special1 'l'`) | `Supported / Validated / PlannedS09 / TargetV1` | `ISS-CAT-003`, `ISS-CAT-007` |

### 3.4 Semne calitative (`QualitySign` — 5 semne)

| `SignId` | Nume (RO / EN / EL) | Exemplu vizual & referință EZ | Status (`Edit / Display / Audio / AI`) | Issue-uri |
| --- | --- | --- | --- | --- |
| `quality.vareia` | Varia / Vareia / Βαρεῖα | Bară oblică prefix (`ez_psaltica '\\'`) | `Supported / MappedUnverified / PlannedS09 / TargetV1` | `ISS-CAT-001`, `ISS-CAT-003`, `ISS-CAT-007`, `ISS-CAT-010` |
| `quality.psifiston` | Psifiston / Psifiston / Ψηφιστόν | Croșetă dedesubt (`ez_psaltica '{'/'['`) | `Supported / Validated / PlannedS09 / TargetV1` | `ISS-CAT-001`, `ISS-CAT-003`, `ISS-CAT-007` |
| `quality.omalon` | Omalon / Omalon / Ὁμαλόν | Linie ondulată dedesubt (`ez_psaltica ']'`) | `Supported / MappedUnverified / PlannedS09 / TargetV1` | `ISS-CAT-001`, `ISS-CAT-003`, `ISS-CAT-007`, `ISS-CAT-010` |
| `quality.antikenoma` | Antichenoma / Antikenoma / Ἀντικένωμα | Curbă dedesubt (`ez_psaltica '"''`) | `Supported / MappedUnverified / PlannedS09 / TargetV1` | `ISS-CAT-001`, `ISS-CAT-003`, `ISS-CAT-007`, `ISS-CAT-010` |
| `quality.heteron` | Eteron / Heteron / Ἕτερον | Legătură largă dedesubt (`ez_psaltica '''`) | `Supported / MappedUnverified / PlannedS09 / TargetV1` | `ISS-CAT-001`, `ISS-CAT-003`, `ISS-CAT-007`, `ISS-CAT-010` |

### 3.5 Ftorale (`Fthora` — 4 semne)

| `SignId` | Nume (RO / EN / EL) | Exemplu vizual & referință EZ | Status (`Edit / Display / Audio / AI`) | Issue-uri |
| --- | --- | --- | --- | --- |
| `fthora.diatonic_ni` | Ftoraua diatonică de Ni | Roșu rubric (`ez_fthora 'd'/'D'/'z'/'Z'`) | `Supported / Validated / PlannedS09 / TargetV1` | `ISS-CAT-003`, `ISS-CAT-007` |
| `fthora.diatonic_pa` | Ftoraua diatonică de Pa | Roșu rubric (`ez_fthora 'f'/'F'/'a'/'A'`) | `Supported / Validated / PlannedS09 / TargetV1` | `ISS-CAT-003`, `ISS-CAT-007` |
| `fthora.chromatic_soft_di` | Ftoraua cromatică moale de Di | Roșu rubric (`ez_fthora '5'/'%'/'t'/'T'`) | `Supported / MappedUnverified / PlannedS09 / TargetV1` | `ISS-CAT-003`, `ISS-CAT-007`, `ISS-CAT-010` |
| `fthora.chromatic_hard_di` | Ftoraua cromatică tare de Di | Roșu rubric (`ez_fthora '2'/'@'/'w'/'W'`) | `Supported / MappedUnverified / PlannedS09 / TargetV1` | `ISS-CAT-003`, `ISS-CAT-007`, `ISS-CAT-010` |

### 3.6 Mărturii (`Martyria` — 7 semne)

| `SignId` | Nume (RO / EN / EL) | Exemplu vizual & referință EZ | Status (`Edit / Display / Audio / AI`) | Issue-uri |
| --- | --- | --- | --- | --- |
| `martyria.ni_note` | Mărturie notă Ni | Litera Ni (`ez_psaltica 'c'`) | `Supported / Validated / PlannedS09 / TargetV1` | `ISS-CAT-002`, `ISS-CAT-003`, `ISS-CAT-007` |
| `martyria.ni_sign` | Semn mărturie Ni | Semn Plagal IV (`ez_psaltica 'C'`) | `Supported / Validated / PlannedS09 / TargetV1` | `ISS-CAT-002`, `ISS-CAT-007` |
| `martyria.pa_note` | Mărturie notă Pa | Litera Pa (`ez_psaltica 'v'`) | `Supported / MappedUnverified / PlannedS09 / TargetV1` | `ISS-CAT-002`, `ISS-CAT-003`, `ISS-CAT-007`, `ISS-CAT-010` |
| `martyria.pa_sign` | Semn mărturie Pa | Semn Glas 1 (`ez_psaltica 'V'`) | `Supported / MappedUnverified / PlannedS09 / TargetV1` | `ISS-CAT-002`, `ISS-CAT-007`, `ISS-CAT-010` |
| `martyria.di_note` | Mărturie notă Di | Litera Di (`ez_psaltica 'm'`) | `Supported / MappedUnverified / PlannedS09 / TargetV1` | `ISS-CAT-002`, `ISS-CAT-003`, `ISS-CAT-007`, `ISS-CAT-010` |
| `martyria.di_sign` | Semn mărturie Di | Semn Glas 4 (`ez_psaltica 'M'`) | `Supported / MappedUnverified / PlannedS09 / TargetV1` | `ISS-CAT-002`, `ISS-CAT-007`, `ISS-CAT-010` |
| `martyria.mode_pa` | Marturie de glas Pa | Semn compus Glas 1 (`ez_special2 'g'`) | `Supported / Validated / PlannedS09 / TargetV1` | `ISS-CAT-002`, `ISS-CAT-003`, `ISS-CAT-007` |

### 3.7 Indicatori de Ison (`IsonIndicator` — 8 semne, octava completă + Stop)

| `SignId` | Nume (RO / EN / EL) | Referință EZ (`ez_special2`) | Status (`Edit / Display / Audio / AI`) | Issue-uri |
| --- | --- | --- | --- | --- |
| `ison.ni` | Ison Ni / Ἴσον Νη | `'C'` / `'c'` | `Supported / Validated / MinimalProfile / TargetV1` | `ISS-CAT-003` |
| `ison.pa` | Ison Pa / Ἴσον Πα | `'V'` / `'v'` | `Supported / Validated / MinimalProfile / TargetV1` | `ISS-CAT-003` |
| `ison.vu` | Ison Vu / Ἴσον Βου | `'B'` / `'b'` | `Supported / MappedUnverified / MinimalProfile / TargetV1` | `ISS-CAT-003`, `ISS-CAT-010` |
| `ison.ga` | Ison Ga / Ἴσον Γα | `'N'` / `'n'` | `Supported / MappedUnverified / MinimalProfile / TargetV1` | `ISS-CAT-003`, `ISS-CAT-010` |
| `ison.di` | Ison Di / Ἴσον Δι | `'M'` / `'m'` | `Supported / Validated / MinimalProfile / TargetV1` | `ISS-CAT-003` |
| `ison.ke` | Ison Che / Ison Ke / Ἴσον Κε | `'<'` / `','` | `Supported / MappedUnverified / MinimalProfile / TargetV1` | `ISS-CAT-003`, `ISS-CAT-010` |
| `ison.zo` | Ison Zo / Ἴσον Ζω | `'>'` / `'.'` | `Supported / MappedUnverified / MinimalProfile / TargetV1` | `ISS-CAT-003`, `ISS-CAT-010` |
| `ison.stop` | Oprire ison (Melos) / Stop Ison | `'?'` / `'/'` (`(Μ)`) | `Supported / MappedUnverified / MinimalProfile / TargetV1` | `ISS-CAT-003`, `ISS-CAT-004`, `ISS-CAT-010` |

### 3.8 Măsuri și respirație (`MeasureAndBreath` — 2 semne)

| `SignId` | Nume (RO / EN / EL) | Referință EZ | Status (`Edit / Display / Audio / AI`) | Issue-uri |
| --- | --- | --- | --- | --- |
| `measure.single_bar` | Bară simplă de măsură / Single Measure Bar | `ez_psaltica 'J'` | `Supported / MappedUnverified / NotApplicable / TargetV1` | `ISS-CAT-003`, `ISS-CAT-010` |
| `measure.stavros` | Cruce (Stavros) / Breath Cross | `ez_psaltica '+'` | `Supported / MappedUnverified / NotApplicable / TargetV1` | `ISS-CAT-003`, `ISS-CAT-010` |

---

## 4. Catalogul Extins Planificat (`ExtendedPlanned` — 64 semne)

Toate semnele de mai jos sunt definite în [`Assets/notation/catalog-v1.json`](../Assets/notation/catalog-v1.json) cu `editing = Planned`, `display = MappedUnverified`, `playback = PlannedS09` (sau `NotApplicable` pentru bare/antete), `ai = PlannedExtended`, și au referințe EZ verificate (`glyphId != 0`):

* **`IntervalCompound` (15):** `oligon_hypsili_left` (`'5'`), `oligon_kentima_hypsili_right` (`'6'`), `oligon_kentima_hypsili_left` (`'7'`), `oligon_double_hypsili` (`'8'`), `oligon_kentima_double_hypsili` (`'9'`), `petaste_kentima_below` (`'w'`), `petaste_kentima_above` (`'e'`), `petaste_hypsili_right` (`'r'`), `petaste_hypsili_left` (`'t'`), `chamilis_apostrophos` (`'%'`), `chamilis_elafron` (`'^'`), `chamilis_elafron_apostrophos` (`'&'`), `double_chamilis` (`'*'`), `apostrophos_double` (`'_'`), `oligon_kentemata_hypsili` (`ez_special1 '0'`).
* **`TimeSign` (5):** `time.trigorgon` (`'f'/'F'`), `time.gorgon_dotted_left` (`'h'/'H'`), `time.digorgon_dotted` (`ez_special1 'd'/'D'`), `time.tripli` (`ez_special1 ';'/':'`), `time.diargon` (`'G'`).
* **`QualitySign` (5):** `quality.endofonon` (`ez_psaltica '}'`), `quality.yfen_upper` (`ez_special2 ':'`), `quality.yfen_lower` (`ez_special2 ';'`), `quality.tromikon` (`ez_oxeia 'v'`), `quality.strepton` (`ez_oxeia 'b'`).
* **`Fthora` (11):** `fthora.diatonic_vu` (`'g'/'G'`), `fthora.diatonic_ga` (`'h'/'H'`), `fthora.diatonic_di` (`'j'/'J'`), `fthora.diatonic_ke` (`'s'/'S'`), `fthora.diatonic_zo` (`'k'/'K'`), `fthora.chromatic_soft_ni` (`'u'`), `fthora.chromatic_hard_pa` (`'1'`), `fthora.enharmonic_ajemi` (`'4'`), `fthora.zygos` (`'6'`), `fthora.kliton` (`'y'`), `fthora.spathi` (`'0'`).
* **`Accidental` (6):** `accidental.diesis` (`'+'`), `accidental.diesis_double` (`'}'`), `accidental.diesis_triple` (`':'`), `accidental.yfesis` (`'_'`), `accidental.yfesis_double` (`'{'`), `accidental.yfesis_triple` (`'"'`).
* **`Martyria` (14):** `vu_note`/`vu_sign` (`'b'/'B'`), `ga_note`/`ga_sign` (`'n'/'N'`), `ke_note`/`ke_sign` (`','/'<'`), `zo_note`/`zo_sign` (`'.'/'>'`), `high_register_mark` (`'/'`), `low_di_note`/`low_di_sign` (`ez_special1 'm'/'M'`), `mode_header_ichos` (`ez_special2 'h'`), `mode_plagal_prefix` (`ez_special2 'H'`), `mode_vu` (`ez_special2 'G'`), `mode_di` (`ez_special2 't'`).
* **`IsonIndicator` (3):** `ison.low_di` (`'~'`), `ison.low_ke` (`'!'`), `ison.high_zo` (`EZ-CharacterTables.pdf` listează `'Z'`, nemapat în `EZ Special-II.TTF` — `Planned`).
* **`MeasureAndBreath` (3):** `measure.beat_divider` (`ez_psaltica 'j'`), `measure.double_bar` (`ez_oxeia 'u'`), `measure.breath_comma` (`ez_psaltica U+00BA`).
* **`TempoSign` (1):** `tempo.agogi` (`ez_special1 'x'`, modificatori `'s'/'S'/'a'/'A'/'z'/'X'/'Z'`).

---

## 5. Hartă provizorie de taste (`ISS-CAT-003`)

* **Moduri (`docs/input-map.md`):** `F9` Neume, `F10` Ison, `F11` Free Text *(confirmat)*, `F12` Lyrics.
* **`Neume Mode` (`PhysicalKey`, `[PROVISIONAL]`):**
  * `Digit0..Digit3`: `ison`, `oligon`, `petaste`, `apostrophos`
  * `Q/W/E/R/T/Y`: `kentemata`, `kentima`, `hyporrhoe`, `elafron`, `chamilis`, `oxeia`
  * `A/S/D/F/G/H`: `oligon_kentima_below`, `oligon_kentima_above`, `oligon_hypsili`, `oligon_kentemata_below`, `oligon_kentemata_above`, `elafron_apostrophos`
  * `Digit4/Z/X/Digit5/C/V/B`: `klasma`, `hapli`, `dipli`, `gorgon`, `digorgon`, `argon`, `korona`
  * `N/M/OemCloseBrackets/OemQuotes/OemComma`: `vareia`, `psifiston`, `omalon`, `antikenoma`, `heteron`
  * `Digit6..Digit9`: `fthora.diatonic_ni`, `diatonic_pa`, `chromatic_soft_di`, `chromatic_hard_di`
  * `U/I/O/P`: `martyria.ni_note`, `pa_note`, `di_note`, `mode_pa`
  * `Backslash` / `Equal`: `measure.single_bar`, `measure.stavros`
* **`Ison Mode` (`PhysicalKey`, `[PROVISIONAL]`):** `Digit1..Digit7` (`Ni..Zo`), `Digit0` (`ison.stop`).

---

## 6. Registru de necunoscute și issue-uri explicite (`openIssues`)

| Issue ID | Severitate | Owner | Rezumat și criteriu de închidere |
| --- | --- | --- | --- |
| `ISS-CAT-001` | `RequiredBeforeS03` | `Author` | Lipsă `INSTRUCTIONS.doc` pentru confirmarea semnelor calitative (`'{'/'['` vs `']'`), tempo și combinații extinse. |
| `ISS-CAT-002` | `RequiredBeforeS09` | `Author` | Lipsă `martyrias.doc` pentru mărturii complete (`Ke`, `Zo`, registre joase, ftorale cromatice/enarmonice). |
| `ISS-CAT-003` | `RequiredBeforeS03` | `Author` | Confirmarea/remaparea scurtăturilor provizorii de tastatură din `Neume Mode` și `Ison Mode`. |
| `ISS-CAT-004` | `RequiredBeforeS03` | `Author` | Politica de afișare pentru `ison.stop`: `(Μ)` Melos vizibil implicit vs opțiune ascunsă. |
| `ISS-CAT-005` | `RequiredBeforeS03` | `Joint` | Reprezentarea canonică a neumelor compuse (`BaseSignId` atomic vs descompunere `Base + Components`) pentru `S02.1` și AI. |
| `ISS-CAT-006` | `RequiredBeforeM5` | `Author` | Confirmarea licenței pachetului de fonturi EZ (`allowRedistribution`/`Embedding` rămân `false`) sau adăugarea unui font open-licensed. |
| `ISS-CAT-007` | `RequiredBeforeS09` | `Joint` | **Parțial rezolvat în `S09.1`:** [`docs/music-semantics.md`](music-semantics.md) aprobă scările 1881 (72 moria), rolurile de mărturii, 12 ftorale standard, 6 alterații, ison cu Hz menținut, ritmul/vecinii/korona și semnele calitative ornamentale. Rămân în așteptare: chroai (`zygos`/`kliton`/`spathi`), `time.diargon`, `tempo.agogi` și `neume.oligon_kentemata_hypsili`. |
| `ISS-CAT-008` | `RequiredBeforeS11` | `Author` | Primirea fixtures reale (`S00.1`) și reluarea probei AI timpurii (`S00.3`). |
| `ISS-CAT-009` | `RequiredBeforeM5` | `Engineering` | Verificare pe hardware macOS (fonturi politonice, captură PDF, `Fn+F9..F12`). |
| `ISS-CAT-010` | `RequiredBeforeS03` | `Engineering` | Calibrarea fină a ancorelor `em` și golden tests geometrice pereche (`S03.3`) pentru toate cele 49 semne `MinimalVertical`. |

---

## 7. Evaluarea Porții Stage 00 (`M0`)

Conform `PLAN/stages/S00-feasibility.md` și `PLAN/acceptance-criteria.md`:

| Criteriu M0 | Status | Evidență verificată |
| --- | --- | --- |
| Font validat cu strategie clară | **PASS** | `GeometricAnchors` validat (`S00.2`, `ez-psaltica-v1.json`, `0` `.notdef`, `ZeroAdvance` drift `= 0 pt`). |
| Rând mixt funcțional + PDF vectorial identic | **PASS** | `ProbeDisplayList` (`S00.2`) și `catalog-minimal-specimen.pdf` (`S00.6`), `SKTextBlobBuilder.AllocatePositionedRun`. |
| Rasterizare PDF și audio dual-tone | **PASS (Win)** | `PDFtoImage 5.2.1` + `SoundFlow 1.4.2` (`S00.4`, `docs/adr/001-platform-dependencies.md`). |
| Input `F9–F12`, toolbar și IME diacritice/politonice | **PASS (Win)** | `docs/input-map.md` + `spikes/input-probe/` (`10/10` scenarii trecute, `S00.5`). |
| Catalog minim vertical & extins înghețat | **PASS** | `catalog-v1.json` (49 + 64 semne), `ez-psaltica-v1.json` (100% acoperire), `CatalogProbe` verde. |
| Excepții cunoscute (non-blocante pentru `Stage 01`) | **Tracked** | `S00.1` fixtures reale (`ISS-CAT-008`), `S00.3` probă AI în pauză (`ISS-CAT-008`), verificare hardware macOS (`ISS-CAT-009`), licență EZ (`ISS-CAT-006`). |
