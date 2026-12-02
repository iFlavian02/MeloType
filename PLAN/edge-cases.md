# Matrice de cazuri limită — `EditorSession`

Acest fișier definește comportamentul determinist pentru interacțiunile ambigue din editor (`Stage 02` și `Stage 04`). Agentul de cod nu inventează comportamente alternative; fiecare rând trebuie acoperit de teste unitare în `ByzWrite.UnitTests`.

| # | Scenariu | Comportament obligatoriu |
| --- | --- | --- |
| EC01 | `Backspace` imediat după un `NeumeCluster` (în `Free Text` sau `Neume Mode`) | Șterge întregul `NeumeCluster` (cu silaba și `IsonChange` asociate) într-o singură tranzacție; nu lasă componente orfane. |
| EC02 | `Backspace` în mijlocul unui `TextRun` cu caractere compuse (ex. greacă politonică / diacritice combinate) | Șterge un singur **grapheme cluster** complet, nu un singur `char` UTF-16. |
| EC03 | `Backspace` la începutul unui `FlowParagraph` precedat de alt `FlowParagraph` | Unește paragrafele (`MergeParagraph`), păstrând stilul paragrafului superior și toate `MusicSectionId`-urile valide (dacă unirea ar produce `A → B → A`, tranzacția este respinsă cu diagnostic). |
| EC04 | `Backspace` la începutul unui `FlowParagraph` precedat de `PageBreakBlock` sau `DecorationBlock` | Șterge blocul precedent (`PageBreakBlock` / `DecorationBlock`) fără a șterge conținutul paragrafului curent. |
| EC05 | `Delete` la finalul unui `TextRun` urmat imediat de un `NeumeCluster` | Șterge întregul `NeumeCluster` următor (la fel ca `EC01`). |
| EC06 | Selecție extinsă care traversează un `PageBreakBlock` sau `DecorationBlock` + `Delete` | Șterge toate nodurile incluse în interval (inclusiv blocul intermediar) și unește fragmentele de paragraf rămase la capete într-o singură tranzacție atomică. |
| EC07 | Selecție care traversează granița dintre două `MusicSection` (A și B) + `Delete` | Șterge nodurile selectate; nodurile rămase își păstrează secțiunea proprie (A rămâne A, B rămâne B). Dacă o secțiune devine goală, este eliminată curat din `MusicSections`. |
| EC08 | `Paste` de `NeumeCluster` în mijlocul unui `TextRun` | Sparge `TextRun` în două (`stânga`, `dreapta`), inserează clusterele între ele cu ID-uri noi și le atribuie `MusicSectionId`-ul contextului curent (fără a crea `A → B → A`). |
| EC09 | `Paste` de fragment care conține `MusicSection` proprie într-o cântare existentă | Remapează nodurile copiate la `MusicSectionId`-ul destinației; nu resetează implicit cântarea curentă (pentru cântare nouă se folosește explicit `StartNewChant`). |
| EC10 | `Space` în `Lyrics Mode` pe câmp gol | Nu scrie `" "` în model; păstrează `Lyrics = null` (sau valoarea nemodificată dacă era deja gol), nu creează intrare Undo și mută focusul pe următorul `NeumeCluster` din aceeași secțiune. |
| EC11 | `Space` în `Lyrics Mode` în timpul unei compoziții IME active | Este consumat de IME, nu confirmă silaba și nu avansează caretul. |
| EC12 | `Space` în `Lyrics Mode` pe ultimul `NeumeCluster` al secțiunii | Confirmă silaba curentă (dacă e modificată), rămâne pe ultimul cluster și afișează indicator de final de secțiune; nu creează neumă nouă și nu sare în cântarea următoare. |
| EC13 | Activare `F11` (`Free Text`) pe un `NeumeCluster`, urmată de `F9` fără a tasta nimic | Nu modifică documentul, nu creează `TextRun` gol și nu adaugă intrare în Undo. |
| EC14 | `Undo` sau `Redo` apăsat în timp ce un job async de `LayoutEngine` rulează | Anulează token-ul jobului de layout vechi, aplică imediat tranzacția pe `DocumentSnapshot`, incrementează `DocumentRevision` și pornește un nou job de layout; rezultatul vechi (dacă ajunge târziu) este ignorat pe baza `DocumentRevision`. |
| EC15 | Editare semantică în timpul redării audio (`Stage 08+`) | Oprește imediat redarea audio înainte sau odată cu aplicarea tranzacției; nu amestecă evenimente din două `DocumentRevision`. |
| EC16 | Drag manual pe o componentă / ison cu 100 de mișcări de mouse + `Escape` înainte de release | Preview-ul revine la poziția inițială și nu se creează nicio intrare Undo. La release normal, toate cele 100 de actualizări se comprimă într-o singură tranzacție Undo. |
