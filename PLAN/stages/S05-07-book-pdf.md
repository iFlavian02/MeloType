# Stages 05–07 — Persistență, paginare 200+ pagini și export PDF

Citește înainte: `../contracts.md`, `../domain-model.md`, `../edge-cases.md` (`EC14`).

---

## Stage 05 — Salvare, recuperare și proiecte portabile

**Dependențe:** `Stage 04`.

### S05.1 — Serializare versionată
* Implementează `document.json`, `manifest.json` și resursele arhivei `.psbook`.
* **Verificare:** save→load păstrează ID-uri, relații, stiluri și ajustări; cacheurile și ViewModels nu sunt serializate.

### S05.2 — Save/Open/Save As
* Leagă dialogurile de fișiere și salvarea atomică. `Save As` creează o copie independentă a pachetului la noua cale, cu toate resursele necesare; `sessionId` este separat de `DocumentId`.
* **Verificare:** eroare simulată în timpul scrierii lasă originalul valid.

### S05.3 — Migrații și validarea arhivei
* Adaugă un fixture de versiune veche și migrare explicită; limitează extragerea resurselor și respinge căi care ies din pachet (zip-slip).
* **Verificare:** arhiva incompletă, versiunea viitoare și referințele lipsă produc mesaje distincte; fișierul nu este suprascris accidental.

### S05.4 — Autosave și recovery
* Implementează snapshot de recuperare după editări, în background, cu `DocumentRevision` și cale originală.
* **Verificare:** închiderea forțată permite recuperare la următoarea pornire; un autosave vechi nu înlocuiește o salvare manuală mai nouă.

### S05.5 — Resurse și fonturi lipsă
* Include imaginile în pachet și păstrează identificarea fonturilor.
* **Verificare:** documentul cu imagine se deschide după mutarea fișierului; un font indisponibil este raportat înainte de exportul prezentat drept identic.
* **Poarta M1:** o pagină redactată complet în cele 4 moduri, Undo, save/load și verificare UI pe Mac (sau notă explicită dacă lipsește accesul).

---

## Stage 06 — Rânduri, paginare și documente lungi

**Dependențe:** `Stage 05`.

### S06.1 — Ruperea rândurilor
* Extinde layoutul de rând la paragrafe, cu reguli pentru text, clustere și întreruperi manuale.
* **Verificare:** nu rupe grupurile/silabele; un cuvânt prea lung urmează politica de overflow și nu blochează aplicația.

### S06.2 — Paginare A4
* Adaugă margini, înălțime rând, împărțirea paragrafelor lungi, `PageBreakBlock` și `keep-with-next`.
* **Verificare:** adăugarea unui paragraf împinge muzica pe pagina următoare fără schimbarea asocierilor; un element prea înalt produce diagnostic finit.

### S06.3 — Pagini virtualizate
* Introduce indexul de pagini și randarea vizibilă cu overscan limitat.
* **Verificare:** document sintetic de 200+ pagini poate fi parcurs fără câte un control per glyph; numărul paginilor desenate rămâne limitat de viewport.

### S06.4 — Reflow incremental și anulare
* Folosește `ChangeSet` pentru invalidare, `DocumentSnapshot` imutabil pentru worker și anularea calculelor depășite (`EC14`).
* **Verificare:** o editare locală este comparată cu rezultatul unui reflow complet; rezultatele coincid. Un rezultat vechi nu repoziționează caretul în versiunea nouă.

### S06.5 — Navigare peste rânduri și pagini
* Completează hit-test, selecție extinsă, scroll-to-caret și navigare după coordonata vizuală dorită.
* **Verificare:** tastele și mouse-ul traversează rânduri mixte și pagini, inclusiv la zoom diferit, fără pierderea clusterului selectat.

---

## Stage 07 — Funcții de carte și export PDF

**Dependențe:** `Stage 06`.

### S07.1 — Stiluri și capitole
* Adaugă stiluri `Heading`/`Body`/`Rubric`/`Music`, outline și `StartNewChant` separat de capitol.
* **Verificare:** stilul unui titlu schimbă toate titlurile care îl moștenesc, fără modificarea textului și fără resetarea automată a isonului la simplul `PageBreak`.

### S07.2 — Decorații și pagină
* Implementează `InlineImage`/`DecorationBlock`, antet/subsol simplu, număr de pagină și margini pare/impare.
* **Verificare:** imaginea păstrează proporțiile, resursele se salvează și paginile nu taie conținutul. Nu adăuga text wrapping în jurul imaginilor.

### S07.3 — Cuprins opțional
* Adaugă opțiunea în `New Project` și `Document Settings`; generează intrări din `HeadingLevel` și ancore stabile.
* **Verificare:** renumerotarea după inserare este corectă. Rezervă spațiu pentru coloana numerelor și iterează layoutul până la stabilizare; pune limită de iterații cu diagnostic dacă nu converge.

### S07.4 — Export vectorial PDF (glyph-uri unificate)
* Implementează `IPdfExporter` direct pe display list-ul calculat (glyph ID-uri HarfBuzz + poziții exacte în `pt`), cu fonturi compatibile. Pentru fonturi care nu pot fi încorporate, folosește o politică explicită validată: outlines dacă este permis sau diagnostic.
* **Verificare:** numărul paginilor, dimensiunile și pozițiile coincid cu editorul; PDF-ul este vectorial, nu captură bitmap.

### S07.5 — Verificare de carte
* Construiește un document real de 20–30 de pagini și unul de 200+ pagini cu conținut reprezentativ.
* **Verificare:** exportul se deschide într-un cititor independent, se inspectează paginile cu text mixt, greacă, semne compuse, cuprins și ajustări manuale. Compară geometric randări (cu toleranță antialiasing), nu doar hashuri de imagini.
* **Poarta M2:** editorul poate produce și redeschide o carte utilizabilă (inclusiv verificare pe Mac), înainte ca AI-ul să fie integrat.
