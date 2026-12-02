# Stages 08–09 — Audiție instrumentală și interpretare muzicală

Citește înainte: `../contracts.md` (secțiunea 3.2), `../domain-model.md`, `../edge-cases.md` (`EC15`).

---

## Stage 08 — Audiție instrumentală de bază

**Dependențe:** `Stage 04` și contractele `Stage 02`; în ordinea recomandată se face după `Stage 07`. Nu depinde de AI.

### S08.1 — Interpretare minimă
* Definește profilul simplificat, înălțimea inițială și regulile verificate pentru catalogul minim. Compilează documentul într-un `PerformanceTimeline` cu `SourceNodeId` și durate raționale.
* **Verificare:** fixture-uri cu rezultate calculate manual; simbolurile încă nesuportate produc diagnostic, nu sunt omise tacit.

### S08.2 — Sinteză PCM și două voci
* Implementează un timbru instrumental simplu, envelope cu atac/release și mix melodie+ison cu headroom.
* **Verificare:** frecvențe și durate controlate, start/stop fără note blocate, o voce de ison și volume independente. Dispozitivul audio este accesat numai prin `IAudioOutput`.

### S08.3 — Transport și highlight
* Adaugă `Play`/`Pause`/`Stop`, tempo, pitch inițial, volume și urmărire vizuală după samples redate.
* **Verificare:** highlightul urmărește `SourceNodeId` și rămâne sincronizat când UI-ul este ocupat; pauza nu resetează contextul.

### S08.4 — Play from neume
* Implementează pornirea din clusterul selectat după compilarea contextului anterior.
* **Verificare:** pitch-ul și isonul la start coincid cu redarea de la început până la acel punct; un ison început cu multe neume înainte pornește imediat în starea corectă. Testează și clusterul care generează mai multe evenimente.

### S08.5 — Dispozitive și editare în timpul audiției
* Tratează lipsa/dispariția dispozitivului și oprește redarea la editare semantică (`EC15`).
* **Verificare:** modificarea unui document nu amestecă evenimente din două `DocumentRevision`; închiderea ferestrei eliberează dispozitivul; comportament verificat pe ambele platforme.

---

## Stage 09 — Interpretare muzicală extinsă

**Dependențe:** `Stage 08` și exemple muzicale aprobate. Stage-ul poate fi împărțit pe familii de semne, fiecare cu fixture-uri proprii.

### S09.1 — Specificația muzicală
* Creează `docs/music-semantics.md`: scări, intervale, registre, mărturii, ftorale, ritm și reguli contextuale, inclusiv dacă și când isonul activ își modifică acordajul la o schimbare de scară. Identifică ce este convenție aleasă și ce are variante interpretative.
* **Verificare:** fiecare regulă are exemplu și evenimente așteptate validate de autor; modelul de implementare nu alege singur o teorie muzicală.

### S09.2 — Profiluri de scară și stare
* Adaugă reprezentarea scării și conversia `treaptă/registru → Hz`; păstrează profilul simplificat ca opțiune de test.
* **Verificare:** intervalele calculate corespund profilului, inclusiv traversarea registrelor; schimbarea profilului nu modifică notația salvată.

### S09.3 — Mărturii și ftorale
* Implementează rolurile definite în `S09.1`: context, modificare sau verificare, fără regula greșită „orice mărturie resetează pitch-ul”.
* **Verificare:** diagnostic când o mărturie contrazice starea; `PlayFrom` după ftorală coincide cu redarea de la început.

### S09.4 — Ritm și grupuri compuse
* Extinde interpretarea semnelor temporale și a clusterelor care afectează vecinii sau produc mai multe note.
* **Verificare:** totalul duratelor și sursele evenimentelor sunt corecte pe fixture-uri; nu apar durate negative sau rotunjiri cumulative în samples.

### S09.5 — Acoperire muzicală și seek
* Completează catalogul extins, adaugă checkpointuri numai dacă profilarea justifică și compară rezultatul cu compilarea completă.
* **Verificare:** un raport enumeră semnele suportate la editare versus audiție; cazurile neacoperite rămân vizibile. Nu se blochează salvarea unui document doar fiindcă audiția unui semn lipsește.
* **Poarta M3:** audiție melodie + ison cu `PlayFrom` și interpretare extinsă validată pe fixture-uri.
