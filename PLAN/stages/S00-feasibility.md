# Stage 00 — Exemple, riscuri și decizii verificabile

**Dependențe:** cerințele din `../acceptance-criteria.md`.
**Rezultat:** probe mici și decizii pentru construirea aplicației. Codul experimental stă în `spikes/`, nu este integrat automat în producție.

## S00.1 — Corpus și inventar
* **Intrare:** pagini reale de la autor; dacă lipsesc, lista de exemple de obținut.
* **Livrabil:** `docs/fixtures.md` și inventar de semne/combinații, cu exemple românești, grecești, ison, mărturii, ftorale și rând mixt.
* **Verificare:** fiecare exemplu are proveniență, imagine și transcriere de referință verificată; datele sintetice sunt etichetate separat. Nu se inventează reguli muzicale pentru a închide taskul.

## S00.2 — Probă de fonturi, compunere psaltică și text
* **Intrare:** cel puțin un font candidat și exemplele `S00.1`.
* **Livrabil:** probă de compunere a 10–20 de combinații reprezentative, silabe românești/grecești, un rând mixt și un export PDF de probă. Documentează explicit mecanismul fontului: **ancore geometrice JSON** (pentru fonturi PUA/legacy), **OpenType GPOS/GSUB** prin HarfBuzz, sau **hibrid**.
* **Verificare:** semnele combinate se aliniază și accentul grecesc nu se pierde; geometria PDF coincide cu randarea pe ecran; capturi pe Windows și, când este disponibil, Mac (lipsa testului Mac rămâne explicită).

## S00.3 — Probă AI timpurie
* **Intrare:** un subset mic (10–20 de regiuni diverse).
* **Livrabil:** baseline de recunoaștere fără UI, cu output structurat și erori pe categorii.
* **Verificare:** comparație manuală cu referința, inclusiv relațiile dintre semne. Exemplele expuse modelului/promptului nu intră ulterior în testul blind (`Stage 11`).

## S00.4 — Alegerea dependențelor
* **Intrare:** rezultate font/PDF și o probă de sunet.
* **Livrabil:** `docs/adr/001-platform-dependencies.md` cu versiuni exacte, API-urile folosite, active native pentru Windows/macOS și licențe. Se aleg explicit: motor de shaping, rasterizator PDF, backend PDF vectorial și ieșire audio PCM.
* **Constrângere obligatorie (shaping unificat):** editorul și backend-ul PDF trebuie să consume **aceleași glyph ID-uri și poziții rezolvate de HarfBuzz** (ex. prin `SkiaSharp` `SKDocument.CreatePdf` sau echivalent care acceptă glyph positioning direct), fără re-shaping separat al textului brut în PDF.
* **Verificare:** aceeași mostră este desenată și exportată identic, un PDF poate fi randat și două tonuri simultane pot fi redate.

## S00.5 — Input și taste
* **Intrare:** descrierea workflow-ului și proba Avalonia.
* **Livrabil:** `docs/input-map.md`, probă de text cu diacritice/dead keys și comutare de mod. `F11 = Free Text` este confirmat; propunere pentru restul: `F9` Neume, `F10` Ison, `F12` Lyrics, remapabile.
* **Verificare:** funcționează și butoanele toolbar; pe Mac se documentează folosirea `Fn` dacă OS interceptează F-keys.

## S00.6 — Înghețarea primului catalog
* **Intrare:** `S00.1–S00.5`.
* **Livrabil:** catalog minim vertical și catalog extins planificat, cu status separat pentru editare, afișare, audiție și AI.
* **Verificare:** autorul poate identifica fiecare semn prin nume și exemplu; fiecare necunoscut are issue explicit.
* **Poarta stage-ului (M0):** fără un font validat (cu strategie de compunere clară) și un rând mixt funcțional cu export PDF identic, nu începe editorul complet.
