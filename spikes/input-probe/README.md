# ByzWrite — S00.5 Input, Modes & IME Probe

Prototip experimental Avalonia 12.1.4 pentru validarea separării `TextInput` vs `KeyDown`, `TextInputMethodClient` (IME/dead keys), comutării de mod (`F9–F12` + toolbar), diacriticelor românești și grecești politonice, și cazurilor limită `EC01`, `EC02`, `EC10–EC13`.

## Rulare Headless (verificare automată)

```powershell
dotnet build spikes\input-probe\InputProbe.csproj
dotnet run --project spikes\input-probe\InputProbe.csproj --no-build -- --headless --out spikes\input-probe\out
```

Generează `spikes/input-probe/out/input-probe-report.json` cu rezultatele celor 10 scenarii.

## Rulare Interactivă (Desktop)

```powershell
dotnet run --project spikes\input-probe\InputProbe.csproj
```

### Checklist verificare manuală (Windows / macOS)
1. **Toolbar vs F-keys:** Apasă `F9` / `F10` / `F11` / `F12` și butoanele din toolbar; verifică faptul că tastarea continuă imediat după click pe toolbar.
2. **Diacritice și dead keys:** În `Free Text (F11)` și `Lyrics (F12)`, tastează `ă â î ș ț` (inclusiv `AltGr` pe Windows) și greacă politonică (`ά, ῶ, ἐ, ὐ` prin dead keys). Verifică inspectorul din partea de jos pentru `U+XXXX` și `Preedit`.
3. **macOS `Fn`:** Dacă macOS interceptează `F9–F12` (Mission Control / Show Desktop), testează `Fn+F9..F12` sau comută presetul din toolbar la `Mac-Safe (F9–F12 + Ctrl/Cmd+1..4)`.
