# Stages 01–02 — Schelet, model semantic, contracte și Undo/Redo

Citește înainte: `../architecture.md`, `../domain-model.md`, `../contracts.md`.

---

## Stage 01 — Repository și schelet executabil

**Dependențe:** `S00.4–S00.6`.

### S01.1 — Soluție, reguli de build și teste de arhitectură
* Creează proiectele `ByzWrite.*` din `../architecture.md`, `global.json`, versiuni centrale de pachete (`Directory.Packages.props`) și convenții de cod.
* Adaugă `Result<T, Diagnostic>` în `ByzWrite.Core` și teste automate de arhitectură (`NetArchTest` sau echivalent) în `ByzWrite.UnitTests` care interzic referințele nepermise.
* **Verificare:** `dotnet restore`, `dotnet build` și `dotnet test` rulează dintr-un checkout curat; testul de arhitectură pică dacă se introduce o referință ilegală în `Core`.

### S01.2 — Fereastra aplicației
* Creează meniurile `File`/`Edit`/`View`/`Playback`/`Tools`, toolbarul de moduri, zona goală de document și panou lateral pliabil. Textul UI este în resurse, engleză implicit.
* **Verificare:** schimbarea modului este vizibilă fără document și nu modifică conținut.

### S01.3 — Composition root și servicii
* Înregistrează serviciile prin constructor injection; folosește adaptoare fake doar în teste/demo. Logurile au ID-uri de operații și erori fără chei API sau textul documentului.
* **Verificare:** aceeași fereastră pornește cu backenduri stub și cu cele alese, fără service locator în `Core`.

### S01.4 — CI Windows și macOS (build + teste headless)
* Configurează pipeline CI pentru Windows și macOS care rulează `build`, `ByzWrite.UnitTests` și `ByzWrite.IntegrationTests` (headless), și generează artefacte desktop pentru ambele ținte.
* **Verificare:** build și teste headless verzi pe ambele OS-uri în CI. Testarea UI interactivă reală pe Mac este poartă la jaloanele `M1`, `M2` și `M5` (nu blochează `Stage 01`); absența ei în `S01` rămâne raportată explicit.

---

## Stage 02 — Model semantic, contracte și Undo/Redo

**Dependențe:** `Stage 01`, catalogul `S00.6`.

### S02.1 — Tipurile de document (strict imutabile)
* Implementează tipurile din `../domain-model.md` ca `sealed record` / `readonly record struct` cu `ImmutableArray`/`ImmutableList`, ID-uri stabile și constructori/fabrici.
* **Livrabil:** `ByzWrite.Core/Documents` și fixture mixt cu două secțiuni muzicale.
* **Verificare:** se poate reprezenta `neume → text → neume` într-un singur paragraf, fără coordonate de pagină; tipurile nu expun colecții mutabile.

### S02.2 — Catalog și validatori
* Implementează verificările de ID-uri, referințe, stiluri, secțiuni și combinații de semne.
* **Verificare:** combinațiile imposibile și secțiunile `A → B → A` sunt detectate prin coduri de diagnostic; documentele valide nu sunt „reparate” arbitrar.

### S02.3 — Contracte C#/JSON
* Fixează interfețele din `../contracts.md`, schema de document și schema AI în `docs/contracts/` și cod. Exemplarele valide/invalide devin fixture-uri.
* **Verificare:** validatoarele disting versiune nesuportată, câmp lipsă și `SignId` necunoscut. Schemele AI și ale proiectului sunt separate și versionate separat.

### S02.4 — Tranzacții de editare
* Implementează `Insert`/`Delete`/`ReplaceText`, `InsertCluster`, `SetLyrics`, `SetIson`, `UpdateComponent`, `SetStyle`, `Split`/`MergeParagraph` și `StartNewChant`. Rezultatul include `ChangeSet` și `DocumentRevision` incrementată.
* **Verificare:** o tranzacție invalidă nu aplică parțial operații; selecțiile și ancorele sunt remapate determinist; cazurile `EC01–EC09` din `../edge-cases.md` sunt acoperite la nivel de reducer.

### S02.5 — Istoric Undo/Redo
* Implementează istoricul pe tranzacții, gruparea textului tastat și limite de memorie configurabile. Schimbarea modului, clickul, `Space` de navigare și mutarea caretului nu creează editări.
* **Verificare:** Undo/Redo repetat restabilește modelul și poziția utilă a cursorului; o editare nouă după Undo invalidează ramura Redo.

### S02.6 — Clipboard intern
* Definește fragmentul semantic cu stiluri și referințe de resurse, plus fallback plain text. Paste remapează ID-uri și rezolvă contextul secțiunii de destinație (`EC08–EC09`).
* **Verificare:** copiere de neume cu silabe/ison și text mixt, inclusiv de două ori în același document, fără ID-uri duplicate.
