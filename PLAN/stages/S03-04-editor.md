# Stages 03–04 — Fonturi, randare rând și editor interactiv

Citește înainte: `../domain-model.md`, `../contracts.md`, `../edge-cases.md`.

---

## Stage 03 — Fonturi și randare deterministă pe un rând

**Dependențe:** `Stage 02`; dependențe grafice validate în `S00`.

### S03.1 — Resolver de fonturi
* Implementează încărcarea profilurilor `NotationFontProfile` (inclusiv strategia de compunere din `S00.2`) și identificarea versiunii/hashului fonturilor.
* **Verificare:** fontul muzical incompatibil este refuzat în picker; fontul lipsă produce diagnostic și fallback explicit, fără schimbarea semnificației.

### S03.2 — Text shaping (HarfBuzz)
* Implementează `ITextShaper` cu glyph ID-uri HarfBuzz, mapare `glyph ↔ grapheme` și cache limitat.
* **Verificare:** română, greacă politonică cu accente, ștergere de caractere compuse (`EC02`) și metrici stabile la rerandare. Măsurarea folosește același font efectiv ca desenarea.

### S03.3 — Compoziție de cluster + Golden Tests geometrice
* Implementează ancorele, componentele, silaba centrată și isonul pentru catalogul minim.
* **Verificare:** fiecare fixture are **snapshot JSON geometric** (bounding boxes și coordonate exacte ale fiecărei componente, silabe și ison) cu aserțiuni automate anti-coliziune și anti-regresie; layoutul include semnele deasupra/dedesubt, nu doar baza.

### S03.4 — Rând mixt și spațiere + Golden Tests
* Convertește `TextRun` și clustere în fragmente de rând cu display list independentă de UI (glyph ID-uri + poziții în `pt`).
* **Verificare:** o silabă lungă distanțează vecinii; textul liber continuă după ultimul cluster; un cluster nu se desface în glyph-uri independente la selecție; golden test JSON pe rând mixt.

### S03.5 — Preview, hit-test și randare headless PNG
* Desenează rândul într-un control de probă și produce hit-test pentru text, cluster și componente.
* Adaugă un test în `ByzWrite.IntegrationTests` care randează fixture-urile de rând mixt headless în PNG (Skia) și compară cu imagini de referință (toleranță controlată pentru antialiasing), pentru inspecție vizuală umană la final de stage.
* **Verificare:** clickul rămâne corect la zoom și DPI diferit; aceeași selecție logică este obținută la 75%, 100% și 150%.

---

## Stage 04 — Editor interactiv și cele patru moduri

**Dependențe:** `Stage 03`. Implementează integral cazurile limită din `../edge-cases.md`.

### S04.1 — Controller de input și caret
* Introduce `EditorSession` cu `Mode`, `Selection`, `Caret`, `DocumentRevision`. Caracterele vin din `TextInput`; `KeyDown` este pentru comenzi.
* **Verificare:** caretul nu intră în mijlocul unui grapheme și schimbarea modului păstrează poziția logică (`EC01–EC05`, `EC13`).

### S04.2 — Neume Mode
* Implementează paleta minimă, tastele mapate, inserarea grupului, adăugarea/înlocuirea componentelor și ștergerea.
* **Verificare:** combinațiile valide se produc prin comenzi `Core`; cele invalide au feedback; tastarea nu modifică lista direct din ViewModel.

### S04.3 — Lyrics Mode
* Implementează câmpul de silabă ancorat, commit și navigare `Space` (`EC10–EC12`). `SetLyrics` se aplică înainte de avans; când câmpul este gol nu se adaugă un spațiu în document. La ultima neumă caretul rămâne acolo și afișează sfârșitul; nu creează o neumă nouă.
* **Verificare:** lanțul `Doam → Space → ne → Space gol`, Undo și compunere de accente; `Space` nu întrerupe o compoziție IME activă.

### S04.4 — Ison Mode
* Permite `Set` și `Stop` pe cluster, deplasare la următorul cluster și ștergerea schimbării locale.
* **Verificare:** UI distinge lipsa marcajului, ison nou și oprire; nu creează a doua voce și nu copiază automat etichete vizibile pe fiecare neumă.

### S04.5 — Free Text Mode
* Implementează `F11` inline, text cu stiluri, `Enter` și `Shift+Enter`, selecție și integrarea IME/dead keys (adaptor `TextInputMethodClient` sau `TextBox` sincronizat, validat în probă, fără reconstruirea textului din key codes).
* **Verificare:** `neume → F11 → text → Neume Mode → neume`, pe același rând.

### S04.6 — Selecție, clipboard și ajustări
* Leagă selecția mixtă, cut/copy/paste, drag pentru semn/ison și `ResetPosition` (`EC06–EC09`, `EC16`).
* **Verificare:** drag de 100 de evenimente este un singur Undo (iar `Escape` anulează curat); modificarea vizuală nu schimbă pitch-ul; paste păstrează asocierile și resursele.
* **Poarta stage-ului:** autorul scrie manual un pasaj complet cu neume, silabe, ison și text, fără intervenții în JSON.
