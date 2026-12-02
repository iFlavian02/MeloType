# PLAN — ByzWrite (Editor de documente și muzică psaltică)

Versiunea 1.1 · termen: vara 2028

Scop: aplicație desktop Windows/macOS, în C#/.NET 10 cu Avalonia, pentru redactarea cărților cu notație psaltică modernă, text și imagini decorative; audiție melodie + ison; transcriere asistată din PDF și imagini în elemente editabile.

Acest folder este organizat modular pentru a minimiza încărcarea de context a agenților de cod. **Nu încărca întreg folderul `PLAN/` în același timp.**

## 1. Ghid de rutare pentru agentul de cod

La fiecare task, citește strict fișierele necesare:

| Ce faci acum | Fișiere obligatorii de citit |
| --- | --- |
| Început de sesiune / alegere task | `status.md` + fișierul corespunzător din `stages/` |
| Modificări în `Core` / structură soluție | `architecture.md` + `domain-model.md` |
| Implementare interfețe / layout / audio / AI / storage | `contracts.md` + `architecture.md` |
| Implementare editor interactiv / input / Undo / selecție | `edge-cases.md` + `domain-model.md` + `stages/S03-04-editor.md` |
| Verificare cerințe, jaloane sau criterii de acceptare | `acceptance-criteria.md` |

### Harta fișierelor

* `status.md` — progresul curent (`not started` / `in progress` / `blocked` / `done`) pentru fiecare step.
* `architecture.md` — decizii tehnice, proiecte (`ByzWrite.*`), dependențe, cele 3 reprezentări, reguli de imutabilitate și erori.
* `domain-model.md` — modelul semantic (`BookDocument`), paragraf mixt, `MusicSection`, ancore, fonturi și poziționare.
* `contracts.md` — interfețe între module, tipuri comune și politici de execuție (layout, audiție, AI, persistență).
* `edge-cases.md` — matricea de cazuri limită pentru `EditorSession`, navigare, `Backspace`/`Delete`, `Paste`, `Undo`/reflow.
* `acceptance-criteria.md` — cerințe R01–R15, jaloane M0–M5, calendar, matrice de acceptare, puncte deschise, extensii și surse.
* `stages/` — planul de execuție pas cu pas:
  * `S00-feasibility.md` — Stage 00 (probe, corpus, alegere dependențe)
  * `S01-02-core.md` — Stage 01–02 (schelet repo, model semantic, contracte, Undo/Redo)
  * `S03-04-editor.md` — Stage 03–04 (fonturi, randare rând, golden tests, cele 4 moduri)
  * `S05-07-book-pdf.md` — Stage 05–07 (salvare `.psbook`, paginare 200+ pagini, stiluri, cuprins, PDF)
  * `S08-09-playback.md` — Stage 08–09 (audiție de bază + interpretare muzicală extinsă)
  * `S10-12-ai.md` — Stage 10–12 (import PDF/foto, evaluare AI, integrare în editor)
  * `S13-14-release.md` — Stage 13–14 (benchmark, robustețe, distribuire, evaluare licență)

## 2. Reguli anti-drift și protocol de implementare

Modelul primește un singur step sau substep. Contractele sunt date de plan; modelul implementează, nu redefinește produsul.

### Reguli stricte (valabile în toate stage-urile)

1. **Namespace înghețat:** folosește `ByzWrite` încă din `S01.1`; nu introduce nume temporare de tip placeholder.
2. **Nu slăbi testele:** este interzisă modificarea sau ștergerea testelor existente ori relaxarea aserțiunilor pentru a face un task nou să treacă.
3. **Fără cod neterminat:** nu lăsa `// TODO`, `NotImplementedException` sau stub-uri în codul de producție (adaptoarele fake trăiesc strict în proiectele de teste).
4. **Buget de diff și commit atomic:** modifică strict fișierele necesare step-ului/substep-ului curent; fără refactorizări necerute în module adiacente. Un substep = un commit verificat.
5. **Presupuneri explicite:** orice presupunere necesară se notează în raportul final și nu schimbă silențios formatul fișierelor sau modelul semantic.
6. **Decizii arhitecturale prin ADR:** deciziile care pot schimba arhitectura se înregistrează în `docs/adr/` (problemă, opțiuni, alegere, probă, consecințe, migrare).
7. **Definiția lui „Done”:** un step este `done` în `status.md` doar după îndeplinirea criteriilor de acceptare și rularea comenzilor de verificare, nu doar când codul compilează.

### Template de task (`docs/tasks/<ID>.md`)

Înainte de cod, se creează `docs/tasks/<ID>.md` cu referințe exacte din `PLAN/`:

```text
Task: <Sxx.y — titlu>

Context verificat:
- Stages/steps deja finalizate: <ID-uri și rezultate>
- Fișiere din PLAN/ de citit: <căi exacte + secțiuni>
- Fișiere reale din repo de citit: <căi>
- Fixture de intrare și rezultat așteptat: <căi și explicație>

Obiectiv observabil:
<Un comportament sau o componentă verificabilă.>

Scop:
- Modificări permise: <comportamente și module>
- Nu modifica: <contracte și module fără legătură>
- Dependențe noi: numai cele deja decise în ADR, altfel justifică întâi.

Pași:
1. Citește regulile repo-ului, secțiunile relevante din PLAN/ și codul existent.
2. Verifică precondițiile; nu inventa tipuri neimplementate.
3. Implementează schimbarea minimă completă prin interfețele convenite.
4. Rulează build-ul și verificările relevante pentru task.
5. Actualizează PLAN/status.md și notează orice limitare rămasă.

Criterii de acceptare:
- <Intrare concretă → rezultat concret>
- <Caz de margine>
- <Invariante care trebuie păstrate>

Comenzi de verificare:
<Comenzi reale din repository, fixate după Stage 01.>

Raport final:
- Comportamentul implementat și fișierele modificate.
- Verificări rulate, rezultate și verificări care nu au putut fi rulate.
- Decizii sau limitări noi.
- Următorul ID permis de dependențe.
```

Exemplu de divizare: `S04.3` poate fi împărțit în `S04.3a` (`SetLyrics` și navigare headless), `S04.3b` (câmp UI și focus) și `S04.3c` (`Space`/IME și testele de workflow), folosind exact același model de date.
