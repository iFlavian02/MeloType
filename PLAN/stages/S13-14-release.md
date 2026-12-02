# Stages 13–14 — Performanță, robustețe și versiune de licență

Citește înainte: `../acceptance-criteria.md`, `../architecture.md`.

---

## Stage 13 — Performanță, robustețe și consistență

**Dependențe:** `Stages 07–12`. Optimizările critice descoperite mai devreme se pot corecta imediat; raportul complet este aici.

### S13.1 — Benchmark reprezentativ
* Definește fixture-uri de 1, 20 și 200+ pagini cu densitate de semne, lungimi de silabe, fonturi și imagini documentate. Notează hardware, OS, build Release și numărul nodurilor.
* **Verificare:** rezultate repetabile pentru open/save, scroll, input, reflow, seek și export; nu compara doar numărul de pagini.

### S13.2 — Optimizări măsurate
* Profilează, apoi limitează cacheuri, elimină alocările inutile per tastă și reduce recalcularea layoutului (partajarea structurală este deja pregătită prin imutabilitatea din `S02.1`).
* **Verificare:** aceleași teste de corectitudine și golden tests înainte/după; optimizarea nu schimbă aranjarea documentului.

### S13.3 — Recuperare și concurență
* Testează close în timpul save/export/AI, disc plin, job anulat și document schimbat în background.
* **Verificare:** salvarea precedentă rămâne validă; niciun worker nu publică rezultate pe o sesiune închisă; erorile nu se pierd în taskuri neobservate.

### S13.4 — Platforme, tastatură și accesibilitate
* Verifică Windows/Mac, DPI, fonturi, meniuri, `Cmd`/`Ctrl`, dead keys și focus. Suprafața custom expune nume și roluri utile pentru elementele vizibile; toolbarul rămâne navigabil prin tastatură.
* **Verificare:** workflow fără mouse pentru introducerea de bază și raport explicit al limitărilor de accesibilitate.

### S13.5 — Pilot cu cărți reale
* Autorul redactează și corectează o cântare nouă și un fragment de carte.
* **Verificare:** lista de defecte distinge erori blocante, muzicale și cosmetice; fonturile suplimentare sunt adăugate doar cu profile și golden tests, nu prin acceptarea oricărui TTF.

---

## Stage 14 — Distribuire, evaluare de licență și versiune stabilă

**Dependențe:** `Stage 13` și criteriile din `../acceptance-criteria.md`.

### S14.1 — Pachete desktop
* Produce pachet Windows x64 (`.exe`/`.msi`) și macOS ARM64; macOS Intel se adaugă dacă există țintă și testare disponibilă. Include dependențele native și fonturile redistribuibile.
* **Verificare:** instalare pe sisteme fără SDK .NET și, pentru varianta online, fără Python.

### S14.2 — Semnare și distribuire
* Documentează pașii și costurile constatate pentru certificate/notarizare la momentul lansării. Pentru distribuire publică, pregătește și testează pachetele semnate conform platformei. Pentru demonstrație locală fără certificat, descrie exact limitarea.

### S14.3 — Testul final înghețat
* Îngheață datasetul și configurația înainte de rulare; compară baseline, soluție finală și muncă manuală.
* **Verificare:** rezultate reproductibile, exemple de erori și limitări, medii/mediane și distribuții; nicio selecție doar a cazurilor reușite.

### S14.4 — Documentație și demonstrație
* Scrie ghid de utilizare, arhitectură, decizii, scheme, algoritmi, teste și contribuții personale. Pregătește demo offline pentru editor/audiție și un rezultat AI salvat, etichetat ca înregistrat, dacă rețeaua lipsește.
* **Verificare:** cineva poate rula și deschide exemplul din `README` fără acces la calculatorul dezvoltatorului.

### S14.5 — Release candidate
* Îngheață funcțiile, rezolvă defectele blocante, rulează matricea de acceptare (inclusiv verificare completă pe Mac) și păstrează tag/version/changelog.
* **Verificare:** artefactele corespund sursei etichetate; problemele cunoscute sunt declarate; planul etapelor viitoare nu este confundat cu funcționalitate livrată.
* **Poarta M5:** versiune de licență completă, verificată și ambalată.
