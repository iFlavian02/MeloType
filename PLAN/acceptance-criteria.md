# Cerințe, jaloane și criterii de acceptare — ByzWrite

## 1. Cerințe confirmate și limite

| ID | Cerință pentru aplicație |
| --- | --- |
| R01 | Windows și macOS; engleză implicit; interfață pregătită pentru traduceri. |
| R02 | Workflow inspirat de Melodos: Neume, Ison, Free Text, Lyrics, comutare prin F9–F12 și toolbar. |
| R03 | F11 introduce text imediat după poziția muzicală curentă; pot urma alte neume pe același rând. Enter începe paragraf nou. |
| R04 | Text liber cu font, mărime, culoare și aliniere; paragrafe, titluri și imagini decorative. |
| R05 | Silaba se scrie sub neuma selectată; Space confirmă și avansează; Space pe câmp gol avansează fără să insereze text. |
| R06 | Silaba este centrată automat; spațierea notei față de vecini crește dacă silaba o cere. |
| R07 | Poziționare automată, cu ajustări manuale pentru semne și ison. |
| R08 | O singură voce de ison, menținută până la schimbare sau oprire explicită. |
| R09 | Audiție instrumentală cu melodie + ison, inclusiv pornire de la orice neumă. Mai întâi redare simplificată, apoi scări și ftorale. |
| R10 | Import PDF clar, fotografie sau snip; selecție dreptunghiulară; recunoaștere neume, silabe românești/grecești, ison, mărturii și ftorale. |
| R11 | Rezultatul AI devine notație editabilă. Alegerea model local/API rămâne condiționată de experimente. |
| R12 | Format propriu (`.psbook`), salvare/redeschidere și export PDF. |
| R13 | Cărți de 200+ pagini; paginare automată, întreruperi manuale, capitole și titluri ținute lângă conținut. |
| R14 | Cuprins opțional la creare și modificabil ulterior. |
| R15 | Notație psaltică modernă; alegere între fonturile muzicale compatibile, plus fonturi de text. |

**În afara scopului curent:** tabele, coloane, note de subsol, manuscrise istorice, colaborare în timp real, conturi și sincronizare cloud.
**Propuneri implicite de implementare:** preview înaintea inserării AI; Undo/Redo; salvare de recuperare; tempo și înălțime inițială configurabile; volume separate; antete/subsoluri simple și margini pare/impare.
**Notă AI:** „Recunoaște tot” este obiectivul de acoperire al categoriilor moderne, nu o promisiune de precizie universală. Catalogul efectiv și rezultatele pe fiecare categorie vor fi publicate în aplicație și în evaluarea licenței.

## 2. Ordine de lucru, jaloane și calendar orientativ

Ordinea recomandată: `S00 → S01 → S02 → S03 → S04 → S05 → S06 → S07 → S08`. După `S08` pot alterna `S09` (muzică) și `S10–S12` (AI). `S13` și `S14` cer integrarea ambelor. Experimentul AI `S00.3` începe devreme.

| Jalon | Ce trebuie demonstrat | Stages | Verificare macOS |
| --- | --- | --- | --- |
| M0 — Fezabilitate | Font, rând mixt, input, PDF și sunet în probe; primul rezultat AI măsurat | 00 | Capturi dacă există acces (altfel notat explicit) |
| M1 — Editor minim | O pagină scrisă în cele 4 moduri, Undo și save/load | 01–05 | CI headless + verificare UI reală pe Mac |
| M2 — Carte utilizabilă | Paginare, stiluri, capitole, cuprins și export PDF | 06–07 | CI headless + verificare UI/PDF pe Mac |
| M3 — Audiție | Melodie+ison și PlayFrom; apoi interpretare muzicală extinsă | 08–09 | CI headless |
| M4 — Transcriere asistată | Selecție, recunoaștere, corectare și inserare editabilă | 10–12 | CI headless |
| M5 — Versiune de licență | 200+ pagini, teste pe ambele platforme, evaluare AI și pachete | 13–14 | Verificare completă UI/audio/export pe Mac |

| Perioadă | Țintă orientativă |
| --- | --- |
| Noiembrie–decembrie 2026 | Probe, corpus inițial, contracte și setup |
| Ianuarie–martie 2027 | Editorul minim și salvarea |
| Aprilie–iunie 2027 | Paginare, cărți, PDF și primul test real de utilizare |
| Iulie–septembrie 2027 | Audiție de bază, import PDF și extinderea datasetului |
| Octombrie–decembrie 2027 | Scări/ftorale și provider AI evaluat; integrare |
| Ianuarie–martie 2028 | Acoperire, performanță, teste Mac și pilot |
| Aprilie–mai 2028 | Evaluare finală și redactarea lucrării |
| Iunie–vara 2028 | Înghețare funcții, corecturi, pachete și demonstrație |

După M1 calendarul se recalibrează din timpul real consumat. În caz de întârziere, se amână fonturile suplimentare și detaliile cosmetice; nu se elimină integritatea salvării sau verificarea rezultatelor AI.

## 3. Criterii de acceptare și trasabilitate

| Scenariu | Acceptare observabilă | Cerințe / stages |
| --- | --- | --- |
| Editare mixtă | Neume → F11 → text → neume în același rând, cu Enter funcțional | R02–R04 / 02–04 |
| Lyrics | Space avansează; câmp gol nu inserează text; silaba rămâne ancorată după reflow | R05–R06 / 03–04, 06 |
| Ajustări | Semn/ison mutat manual, save/load, zoom și PDF păstrează ajustarea relativă | R07 / 03–07 |
| Ison | Continuă până la Set/Stop, fără a doua voce; starea se păstrează la seek | R08 / 04, 08–09 |
| Audiție | Pornirea de la orice cluster produce contextul corect pentru simbolurile suportate | R09 / 08–09 |
| Import | PDF clar, PNG/JPEG și clipboard image; crop corect la zoom/rotație | R10 / 10 |
| Recunoaștere | Categoriile cerute au acoperire și metrici raportate separat; corectare înainte de Insert | R10–R11 / 11–12 |
| Inserare AI | Rezultatul poate fi editat manual; un Undo anulează întregul import | R11 / 02, 12 |
| Persistență | Round-trip fără pierderi și original valid după save eșuat | R12 / 05 |
| PDF | Paginile și geometria corespund editorului (aceleași glyph-uri HarfBuzz), inclusiv greacă și neume compuse | R12 / 07 |
| Carte lungă | Navigare, editare locală și export pe fixture real/reprezentativ de 200+ pagini | R13 / 06–07, 13 |
| Cuprins | Se activează/dezactivează ulterior și se renumerotează după modificare | R14 / 07 |
| Fonturi | Schimbarea unui profil compatibil nu schimbă simbolurile sau semantica | R15 / 03, 13 |
| Platforme | Build, pornire, text compus, fișiere, audio și export pe Windows și Mac | R01 / 01, 13–14 |

**Ținte inițiale de performanță (de validat în `S13.1`):**
* Feedback local de tastare: `p95 < 50 ms`.
* Reflow al zonei vizibile după editare obișnuită: `p95 < 300 ms`.
* Primul viewport al unui document de 200 de pagini: `~3 secunde` pe mașina de referință.
* Exportul și AI sunt anulabile și nu blochează interfața.

## 4. Puncte deschise

| Punct | Rezolvare | Când devine necesar |
| --- | --- | --- |
| Font muzical principal și mecanism compunere | Autorul indică preferința; se verifică maparea (GPOS vs ancore JSON) și licența | `S00.2` |
| Catalog și scurtături pentru semne | Pagini reale + workflow descris de autor; tabel configurabil | `S00.1`, `S00.5–S00.6` |
| Backenduri PDF/audio/shaping | Probe și ADR cu versiuni exacte (shaping unificat editor/PDF) | `S00.4` |
| Reguli muzicale detaliate | Exemple de referință aprobate de autor | `S09.1` |
| Provider AI | Rezultate măsurate și cost/performanță | `S11.5` |
| Sisteme minime suportate | Intersecția .NET, Avalonia și dependențelor native | `S00.4`, `S14` |

## 5. Extensii după versiunea de licență

| Extensie | Punct de integrare | Investigație necesară |
| --- | --- | --- |
| Import `.mel` | Importer → `DocumentSnapshot`/fragment validat | Format real, exemple, acoperire și fidelitate |
| Voce care cântă | Timeline + Lyrics + aliniere foneme/durate | Model de singing synthesis, limbi, pronunție |
| Două voci de ison | `VoiceId` și evenimente multiple | Evoluție a schemei, UI, mixer și convenții de notare |
| Fonturi muzicale suplimentare | `NotationFontProfile` | Mapări, ancore, combinații și golden tests |
| Transcriere pagini/cărți întregi | Orchestrare de regiuni, review și import tranzacțional | Segmentare, continuitate de context |
| Melisme grafice / silabificare | Ancore Lyrics și span-uri explicite | Reguli de afișare și editare cu autorul |

## 6. Surse tehnice

* **S1 — .NET support policy:** `https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core` (.NET 10 LTS suportat până la 14 noiembrie 2028).
* **S2 — Avalonia custom controls:** `https://docs.avaloniaui.net/docs/custom-controls` (control personalizat prin `Render`/`DrawingContext`).
* **S3 — Avalonia Text Input and IME:** `https://docs.avaloniaui.net/docs/input-interaction/text-input` (separare `TextInput` vs `KeyDown` și IME).
* **S4 — Avalonia supported platforms:** `https://docs.avaloniaui.net/docs/supported-platforms` (suport Windows/macOS).
* **S5 — Neanes repository:** `https://github.com/neanes/neanes` (referință publică GPL-3.0; fără copiere de cod sau resurse).
