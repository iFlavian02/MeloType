# Modelul documentului — ByzWrite

## 1. Structură semantică (tipuri imutabile)

Toate tipurile de mai jos sunt implementate ca tipuri imutabile (`sealed record` + `ImmutableArray`/`ImmutableList`) în `ByzWrite.Core`.

| Tip | Câmpuri / semnificație |
| --- | --- |
| `BookDocument` | `SchemaVersion`, `DocumentId`, `Metadata`, `PageSettings`, `Styles`, `MusicSections`, `Blocks`, `Assets` |
| `FlowParagraph` | `Id`, `ParagraphStyleId`, `HeadingLevel` opțional, `KeepWithNext`, lista `Inlines` |
| `TextRun` | `Id`, `Text`, `TextStyleId`; text Unicode, fără împărțirea caracterelor compuse |
| `NeumeCluster` | `Id`, `MusicSectionId`, `BaseSignId`, `Components[]`, `Lyrics?`, `IsonChange?`, `MusicFontProfileId`, `VisualOverrides` |
| `SignComponent` | `Id` propriu, `SignId`, `SemanticRole`, `AnchorRole`; ftorală, semn temporal sau alt semn asociat |
| `MartyriaNode` | `Id`, `MusicSectionId`, datele mărturiei, rolul muzical explicit, stil |
| `MusicContextNode` | `Id`, `MusicSectionId`, stare inițială / schimbare explicită de context; fără glyph obligatoriu |
| `InlineImage` | `Id`, `AssetId`, dimensiuni și aliniere; participă la rând, fără wrapping în jurul imaginii |
| `SoftLineBreak` | Întrerupere de rând în același paragraf, fără reset muzical |
| `DecorationBlock` | Imagine pe rând propriu, dimensiuni, aliniere |
| `PageBreakBlock` | Începe o pagină nouă; nu resetează muzica |
| `ChapterBreakBlock` | Începe capitol; politica de pagină este separată de politica muzicală |
| `TocBlock` | Cuprins generat din titluri; nu se editează manual intrările derivate |

`NeumeCluster` este unitatea de selecție pentru Lyrics: un grup muzical cu semn de bază și componente asociate. Nu presupune „un glyph = o notă audio”. Un grup poate produce mai multe evenimente muzicale; un semn temporal poate modifica și vecinii.

Ftoralele și mărturiile nu se reduc la culoare/font. Registrele și contractele disting semnul vizibil de efectul muzical. Regulile exacte se validează pe exemple de către autor înainte de implementarea redării avansate (`S09.1`).

## 2. Paragraf mixt și secțiune muzicală

* Un `FlowParagraph` poate avea ordinea `NeumeCluster, NeumeCluster, TextRun, NeumeCluster`. Schimbarea modului nu creează automat alt paragraf. `Enter` creează paragraf, `Shift+Enter` introduce `SoftLineBreak`. Ambele păstrează secțiunea muzicală curentă.
* `MusicSection` este contextul logic al unei cântări: înălțime inițială, profil de scară, tempo și politica de ison. Nodurile muzicale îl referențiază prin ID, inclusiv peste pagini și paragrafe. Textul și imaginile dintre ele nu întrerup automat cântarea.
* Comanda `StartNewChant` creează explicit alt context și închide secțiunea precedentă. În ordinea nodurilor muzicale nu se permite `A → B → A` pentru ID-urile de secțiune.
* Alinierea este proprietate de paragraf. Fontul, mărimea și culoarea sunt proprietăți de text run sau stil muzical. Un fragment de text dintr-un rând mixt nu are aliniere de paragraf independentă; pentru aceasta utilizatorul introduce `Enter`.

## 3. Ancore, selecție și editare

* Fiecare bloc, nod și componentă are ID stabil; inserarea vecinilor nu renumerotează ancorele.
* Caretul folosește `BlockId`, `InlineId`, poziție înainte/după sau offset în text și `affinity` pentru margini de rând. ID-urile de referință sunt remapate la paste.
* Offsetul de text pentru interfața editorului este în **grapheme clusters**; adaptorul de text face conversia explicită spre UTF-16 când API-ul platformei o cere.
* `Lyrics` se leagă de `ClusterId`. Lipsa silabei este `null`, nu spațiu inserat. Formatarea textului liber nu modifică `Lyrics`.
* Navigarea `Space` în Lyrics caută următorul `NeumeCluster` din aceeași secțiune, sărind textul, imaginile și mărturiile. Nu sare automat în următoarea cântare. Dacă modul este activat pe text fără cluster selectat, se caută cel mai apropiat cluster următor din secțiunea curentă; dacă nu există, UI cere selectarea unei neume fără a modifica documentul.
* `IsonChange` este `Set(pitchDescriptor)` sau `Stop`; lipsa lui înseamnă continuarea stării, nu oprire.
* Ștergerea unui cluster șterge silaba și schimbarea de ison asociate. Efectul asupra isonului ulterior este recalculat; Undo restaurează tot. Nu mutăm automat schimbarea pe altă neumă.
* O componentă selectată explicit poate fi ștearsă fără ștergerea întregului cluster. Validatorul respinge combinațiile imposibile.
* Poziția de inserare după selecția unui cluster este după cluster. Trecerea la `F11` nu modifică documentul până la primul text introdus.
* Nu implementăm încă melisme desenate automat sau silabificare automată. Mai multe neume pot rămâne fără text prin `Space`; modelul nu inventează caractere de prelungire.

Pentru cazurile limită de interacțiune (`Backspace`/`Delete`, selecție peste blocuri/secțiuni, `Paste`, `Undo` în timpul reflow-ului), vezi `edge-cases.md`.

## 4. Fonturi și poziționare

* Textul obișnuit poate folosi fonturi instalate. Un font muzical apare în listă doar dacă are un `NotationFontProfile`: mapare `SignId → glyph/sequence`, ancore, variante de combinații, metrici, strategie de compunere și versiune. Un font arbitrar nu devine compatibil numai fiindcă poate afișa simboluri.
* **Strategia de compunere a fontului psaltic (validată în `S00.2`):** `NotationFontProfile` declară explicit modul de poziționare al componentelor — (a) **ancore geometrice din JSON** (necesar pentru fonturi PUA/legacy fără tabele GPOS complete), (b) **OpenType GPOS/GSUB pur** prin HarfBuzz, sau (c) **hibrid** (ligaturi/variante din font + offseturi din profil). Motorul `ByzWrite.Layout` consumă profilul, nu presupune o singură metodă hardcodată.
* Simbolurile se stochează prin ID-uri semantice, nu prin codurile private ale fontului. Schimbarea fontului păstrează neumele, `Lyrics`, isonul și semantica audio; recalculează layoutul. Lipsa unui glyph produce diagnostic vizibil, nu înlocuire cu alt semn muzical.
* Pozițiile layoutului folosesc puncte tipografice (`1 pt = 1/72 inch`). Conversia spre coordonate UI și DPI are loc doar la afișare. Ajustările manuale se salvează în `em` față de ancora semnului sau isonului, ca să se scaleze la schimbarea mărimii fontului. Drag-ul este o singură tranzacție Undo, chiar dacă are multe actualizări de preview.
* Offsetul manual mută desenul fără a crea implicit spațiu orizontal. `ExtraSpaceBefore`/`ExtraSpaceAfter` reprezintă separat spațiu cerut explicit în layout. Limitele verticale reale intră în înălțimea rândului pentru a evita tăierea. Suprapunerile rezultate din deplasări intenționate sunt semnalate, nu corectate automat anulând ajustarea utilizatorului.
