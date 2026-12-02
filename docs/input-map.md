# ByzWrite — Harta de input, moduri și taste (`S00.5`)

> **Status:** Validat în probă pe Windows (`spikes/input-probe/`); verificarea pe hardware macOS rămâne pending acces Mac (identic cu `S00.2` și `S00.4`).
> **Cerințe acoperite:** `R01–R05`, `R08`, `S00.5`, `EC01`, `EC02`, `EC10–EC13`.

---

## 1. Moduri de editare și comutare (`R02`, `R03`, `S00.5`)

Editorul funcționează în 4 moduri explicite. Comutarea se face fie prin scurtături de tastatură, fie prin butoanele din toolbar; ambele căi invocă exact aceeași comandă `SwitchMode(targetMode)`.

| Mod (`EditorMode`) | Comandă UI (EN) | Tastă implicită | Status tastă | Remapabil | Buton Toolbar | Comportament focus și stare |
| --- | --- | --- | --- | --- | --- | --- |
| `Neume` | `Neume` | `F9` | Propunere | Da | `Neume (F9)` | Activează introducerea semnelor psaltice prin `PhysicalKey`; returnează focusul pe suprafața de editare. |
| `Ison` | `Ison` | `F10` | Propunere | Da | `Ison (F10)` | Activează atribuirea/oprirea vocii unice de ison (`R08`) pe clusterul activ; nu inserează neume noi. |
| `FreeText` | `Free Text` | `F11` | **Confirmat** | Da | `Free Text (F11)` | Deschide introducerea de text liber inline la poziția curentă (`R03`). Fără text tastat, revenirea la `F9` este no-op (`EC13`). |
| `Lyrics` | `Lyrics` | `F12` | Propunere | Da | `Lyrics (F12)` | Activează câmpul de silabă sub `NeumeCluster`-ul selectat (`R05`); `Space` confirmă și avansează (`EC10–EC12`). |

### Reguli de paritate Toolbar ↔ Tastatură și `EC13`
1. **Returnarea focusului:** Orice click pe un buton de mod din toolbar trebuie să execute `SwitchMode` și să apeleze imediat `EditorSurface.Focus()` (butoanele pot avea și `Focusable="False"`), astfel încât tastarea ulterioară să ajungă neîntrerupt în editor.
2. **No-op `F11 → F9` (`EC13`):** Activarea modului `Free Text` (`F11`) pe un `NeumeCluster`, urmată imediat de comutarea înapoi în `Neume` (`F9`) fără a introduce niciun caracter, **nu** modifică `DocumentSnapshot`, **nu** creează un `TextRun` gol și **nu** adaugă o intrare în istoricul Undo. `TextRun`-ul se materializează abia la primul caracter valid primit prin `TextInput`.

### Schema de scurtături remapabile (`ShortcutMap`)
Scurtăturile sunt definite declarativ (nu hardcodate în ViewModel/UI) printr-un `ShortcutMap` configurabil de utilizator:

```json
{
  "schemaVersion": "1.0.0",
  "preset": "StandardFunctionKeys",
  "bindings": [
    { "commandId": "mode.neume",     "primary": { "key": "F9",  "modifiers": [] }, "secondary": { "key": "D1", "modifiers": ["Primary"] } },
    { "commandId": "mode.ison",      "primary": { "key": "F10", "modifiers": [] }, "secondary": { "key": "D2", "modifiers": ["Primary"] } },
    { "commandId": "mode.freeText",  "primary": { "key": "F11", "modifiers": [] }, "secondary": { "key": "D3", "modifiers": ["Primary"] } },
    { "commandId": "mode.lyrics",    "primary": { "key": "F12", "modifiers": [] }, "secondary": { "key": "D4", "modifiers": ["Primary"] } }
  ]
}
```
*(Unde `"Primary"` se rezolvă la `Control` pe Windows și `Meta` / `Cmd` pe macOS.)*

---

## 2. Arhitectura de input în Avalonia (`S3`, `S04.1`, `S04.5`)

Controlul custom al editorului (`EditorSurface`) separă strict comenzile de introducerea de text:

1. **`KeyDown` → exclusiv comenzi, navigare și moduri muzicale:**
   - Comutare mod (`F9–F12` sau binding-ul configurat).
   - Navigare (`Left`, `Right`, `Home`, `End`, `Escape`).
   - Editare structurală (`Enter` paragraf nou, `Shift+Enter` linie nouă, `Backspace`, `Delete`).
   - `Space` în `Lyrics Mode` (confirmare + avans) și `Ison Mode` (navigare).
   - Comenzi de semne în `Neume` și `Ison` Mode prin `PhysicalKey`.
   - **Interzis:** nu se reconstruiesc caractere Unicode din `KeyEventArgs.Key`.

2. **`TextInput` → exclusiv introducere de text (`Free Text` și `Lyrics`):**
   - Primește caractere deja compuse de sistemul de operare/IME: diacritice românești (`ă, â, î, ș, ț / Ă, Â, Î, Ș, Ț`), greacă politonică (`U+1F00..U+1FFF`, ex. `Κύριε`, `ἐλέησον`, `ψυχῶν`, `ἡμῶν`), dead keys (`΄ + α → ά`) și secvențe IME.
   - În `Neume` și `Ison` Mode, evenimentele `TextInput` nu inserează text brut în document.

3. **`TextInputMethodClient` (`Avalonia.Input.TextInput`) → suport IME și dead keys:**
   - Controlul custom răspunde la `InputElement.TextInputMethodClientRequestedEvent` cu o implementare proprie a `TextInputMethodClient`:
     - `SupportsPreedit = true` și `SupportsSurroundingText = true`.
     - `SetPreeditText(string? preeditText, int? cursorOffset)` actualizează bufferul de compoziție afișat subliniat la poziția caretului.
     - `CursorRectangle`, `SurroundingText` și `Selection` informează OS-ul/IME-ul unde să poziționeze fereastra de candidați sau selectorul de accente.

4. **Protecție Preedit IME (`EC11`):**
   - Cât timp `IsComposing == true` (`!string.IsNullOrEmpty(PreeditText)`), `KeyDown` **nu** confirmă silaba și **nu** avansează caretul pe `Space` în `Lyrics Mode`, și **nu** șterge textul deja comis pe `Backspace`; evenimentul este lăsat IME-ului până la finalizarea compoziției (`SetPreeditText(null)` + `TextInput`).

5. **Ștergere pe Grapheme Cluster (`EC02`):**
   - `Backspace` și `Delete` nu șterg câte un `char` UTF-16. Folosesc `StringInfo.ParseCombiningCharacters(text)` (limite de grapheme cluster) astfel încât caracterele descompuse (ex. `α + U+0313 + U+0301` = 3 code unit-uri UTF-16, 1 grapheme) sau diacriticele combinatorii (`s + U+0326`) să fie șterse atomic într-o singură apăsare, fără a lăsa accente orfane.

6. **Siguranță `AltGr` pe Windows:**
   - Pe Windows, tasta `AltGr` este raportată de Avalonia cu `KeyModifiers.Control | KeyModifiers.Alt`.
   - Dispatcher-ul de comenzi ignoră combinațiile `Control | Alt` dacă nu există un binding explicit pentru ele, permițând sistemului să livreze caracterul rezultat în `TextInput` fără a declanșa din greșeală scurtături `Ctrl+...`.

7. **Independență de layout în `Neume` / `Ison` Mode (`PhysicalKey`):**
   - Când utilizatorul scrie versuri în română sau greacă politonică și revine cu `F9` în `Neume Mode`, tastatura OS rămâne adesea pe layout-ul de text (ex. `EL` sau `RO`).
   - Comenzile de introducere a neumelor/isonului citesc `KeyEventArgs.PhysicalKey` (poziția fizică a tastei, cu fallback la `Key` dacă `PhysicalKey == PhysicalKey.None`), astfel încât tastele psaltice să funcționeze identic indiferent de layout-ul activ.

---

## 3. Diferențe de platformă: Windows vs. macOS (`R01`, `S00.5`)

| Aspect | Windows | macOS |
| --- | --- | --- |
| **F-keys (`F9–F12`)** | Livrate direct aplicației fără interceptare OS implicită. | Implicit, rândul superior trimite taste media/hardware, iar **Mission Control / Exposé** interceptează frecvent `F9` (Mission Control), `F10` (App Windows), `F11` (Show Desktop) și `F12`. |
| **Soluție OS macOS (`Fn`)** | Nu este necesară. | 1. Se folosește **`Fn + F9 / F10 / F11 / F12`**.<br>2. Sau se activează *System Settings → Keyboard → Keyboard Shortcuts → Function Keys → „Use F1, F2, etc. keys as standard function keys”* și se dezactivează/rebinduiește shortcut-ul Mission Control de pe `F11` („Show Desktop”).<br>3. Alternativ: presetul **`Mac-Safe`** adaugă `Cmd+1..4` ca binding secundar, iar butoanele **Toolbar** rămân mereu disponibile. |
| **Modificator principal** | `Ctrl` (`KeyModifiers.Control`) | `Cmd` (`KeyModifiers.Meta`) |
| **Dead keys / Accente** | Layout `RO (Standard/Programmers)`, `Greek Polytonic` (`AltGr` = `Ctrl+Alt`). | `Option+e`, `Option+~`, `Greek Polytonic` dead keys, press-and-hold accent popover → toate trec prin `TextInputMethodClient` + `TextInput`. |
| **Status verificare `S00.5`** | **Verificat** local (build + `--headless` + probă interactivă Avalonia 12.1.4). | **Pending hardware Mac** (reguli și preset `Mac-Safe` implementate și testate logic; verificare pe dispozitiv fizic macOS planificată în `M1`/`M5`). |

---

## 4. Semantica tastelor pe fiecare mod (`R02–R05`, `R08`, `EC01–EC13`)

### 4.1 `Neume Mode` (`F9`)
*Notă: Maparea exactă a semnelor psaltice pe taste se îngheață în `S00.6` (după primirea `INSTRUCTIONS.doc` / `martyrias.doc`). Maparea de mai jos este `[PROVISIONAL]` pentru validarea fluxului în `S00.5`.*

* **Taste fizice (`PhysicalKey`):**
  * `Digit0` → `neume.ison`
  * `Digit1` → `neume.oligon`
  * `Digit2` → `neume.petaste`
  * `Digit3` → `neume.apostrophos`
  * `Digit4` → `neume.klasma` (componentă pe clusterul activ)
  * `Digit5` → `neume.gorgon` (componentă pe clusterul activ)
* **`Backspace` (`EC01`):** Șterge întregul `NeumeCluster` precedent (împreună cu silaba și `IsonChange` asociate) într-o singură tranzacție atomică.
* **`Left` / `Right`:** Mută selecția între noduri/clustere.

### 4.2 `Ison Mode` (`F10`)
* **Single-voice (`R08`):** O singură voce de ison activă la un moment dat, menținută până la schimbare sau `Stop`.
* **Taste fizice (`PhysicalKey`, `[PROVISIONAL]`):**
  * `Digit1..Digit7` → `SetIson(Ni, Pa, Vu, Ga, Di, Ke, Zo)` pe clusterul activ.
  * `Digit0` → `SetIson(Stop)` pe clusterul activ.
  * `Space` / `Right` / `Left` → navigare între `NeumeCluster`-e fără a insera neume noi.
  * `Backspace` / `Delete` → șterge `IsonChange`-ul local de pe clusterul curent.

### 4.3 `Free Text Mode` (`F11` — confirmat)
* **`TextInput`:** Inserează text la poziția curentă (inline `TextRun` între/după clustere muzicale pe același rând, `R03`).
* **`Enter`:** Începe un `FlowParagraph` nou (`R03`).
* **`Shift+Enter`:** Inserează linie nouă în același paragraf (soft break).
* **`Backspace`:**
  * În interiorul unui `TextRun`: șterge un **grapheme cluster** complet (`EC02`).
  * Imediat după un `NeumeCluster`: șterge întregul `NeumeCluster` (`EC01`).
* **`F9` fără text tastat:** No-op complet (`EC13`).

### 4.4 `Lyrics Mode` (`F12`)
* **`TextInput`:** Scrie/adaugă caractere în silaba de sub `NeumeCluster`-ul selectat (`R05`).
* **`Space`:**
  * Dacă `IsComposing == true` (`EC11`): ignorat de editor (consumat de IME).
  * Dacă silaba curentă este goală (`EC10`): **nu** scrie `" "` în model (`Lyrics` rămâne `null`), nu creează intrare Undo și avansează la următorul `NeumeCluster`.
  * Dacă este pe ultimul `NeumeCluster` al secțiunii (`EC12`): confirmă silaba (dacă e modificată), rămâne pe ultimul cluster și afișează indicatorul de final de secțiune; nu creează neumă nouă.
  * Altfel: confirmă silaba și avansează la următorul `NeumeCluster`.
* **`Backspace`:** Șterge ultimul **grapheme cluster** al silabei active (`EC02`).

### 4.5 Scurtături globale și navigare
* **Undo / Redo:** `Ctrl+Z` / `Ctrl+Y` (`Ctrl+Shift+Z`) pe Windows; `Cmd+Z` / `Cmd+Shift+Z` pe macOS.
* **Clipboard:** `Ctrl/Cmd+C`, `Ctrl/Cmd+X`, `Ctrl/Cmd+V`.
* **Navigare:** `Left`, `Right`, `Home`, `End`, `Escape` (anulează operația tranzitorie / revine din selecție).
