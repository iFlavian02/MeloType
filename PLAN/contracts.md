# Contracte și politici de execuție — ByzWrite

## 1. Contracte între module

Acestea sunt contracte conceptuale obligatorii; în `S02.3` se transformă în tipuri C# și JSON Schema concrete, fără a schimba sensul lor.

| Contract | Intrare | Ieșire / garanție |
| --- | --- | --- |
| `DocumentReducer.Apply` | `Snapshot`, `EditTransaction` | `Result<(Snapshot, ChangeSet, UndoData), Diagnostic>`; totul sau nimic |
| `DocumentValidator.Validate` | `Snapshot` + `NotationCatalog` | `ImmutableArray<Diagnostic>` cu `severity`, `code` și `SourceId` |
| `IProjectStore.LoadAsync` / `SaveAsync` | Cale + snapshot, `CancellationToken` | `Result<BookDocument, Diagnostic>` / rezultat de salvare; fără UI |
| `ITextShaper.Shape` | Text, stil, font rezolvat, limbă | Glyph ID-uri HarfBuzz, avansuri, offseturi, bounding boxes și mapare `grapheme → glyph` |
| `INotationMetrics.Measure` | Cluster + profil font + mărime | Cutii, glyph ID-uri și ancore pentru fiecare componentă |
| `ILayoutEngine.LayoutAsync` | `Snapshot`, `PageSettings`, metrici, `ChangeSet` opțional | `LayoutSnapshot` cu `revision`, pagini, display lists (glyph IDs + poziții) și index hit-test |
| `IPdfExporter.ExportAsync` | `LayoutSnapshot` + resurse rezolvate | PDF vectorial cu aceleași glyph-uri, dimensiuni și poziții ca editorul |
| `IScoreInterpreter.Compile` | `Snapshot`, secțiune, reguli muzicale | `PerformanceTimeline` + diagnostice |
| `IAudioOutput` | Stream PCM, configurație dispozitiv | `Start`/`Stop`, poziție în samples și erori dispozitiv |
| `IPdfRasterizer` | PDF local, `pageIndex`, DPI, `rotation` | Imagine pagină + transformări de coordonate |
| `ITranscriptionProvider` | `TranscriptionRequest` + `CancellationToken` | `Result<TranscriptionProposal, Diagnostic>`; nu modifică documentul |
| `TranscriptionImporter` | Propunere validată + `InsertionBookmark` | `EditTransaction` cu ID-uri noi + raport de elemente nesigure |

## 2. Tipuri comune

* `ChangeSet`: ID-uri afectate, interval de reflow, flag-uri `semantic`/`layout`/`styles`/`assets`.
* `LayoutSnapshot`: `DocumentRevision`, `FontProfileVersions`, `PageLayouts`, display lists cu glyph ID-uri rezolvate și poziții în `pt`, plus hărți caret/hit-test. Obiectele grafice specifice Avalonia rămân în adaptor.
* `PerformanceEvent`: `SourceNodeId`, `eventIndex`, `voice` (`melody`/`ison`), `start`/`duration` în bătăi raționale, frecvență Hz, intensitate. Conversia în samples este derivată din tempo.
* `TranscriptionRequest`: `RequestId`, `ContractVersion`, imaginea regiunii, `SourcePage`/`Region`, limbi, `NotationCatalogVersion`, opțiuni; nu întregul proiect.
* `TranscriptionProposal`: versiuni, provider/model, linii și clustere ordonate, simboluri + relații, silabe, ison, mărturii, ftorale, bounding boxes în imaginea decupată, diagnostice, `confidence` opțional.
* `InsertionBookmark`: `DocumentId`, revision inițială, `BlockId`, ID vecin stânga/dreapta și `affinity`. Dacă ancora a dispărut, UI cere alegerea poziției; nu folosește coordonate vechi.
* `TranscriptionUnknown`: regiune și motiv pentru semn nesigur; nu este substituit automat cu o neumă cunoscută.

## 3. Politici și algoritmi

### 3.1 Layout

1. Rezolvă stiluri și fonturi, apoi compune glyph-urile prin același motor de shaping (HarfBuzz) folosit și la exportul PDF.
2. Pentru fiecare cluster calculează limitele neumei compuse, `Lyrics` centrate și isonul. Pentru doi vecini, distanța minimă dintre ancore respectă extinderile stânga/dreapta ale ambilor și spațiul minim configurat; nu este suficientă doar lățimea semnului de bază.
3. Construiește oportunități de rupere: între clustere, la limite text permise sau întrerupere explicită. Nu rupe un cluster, o silabă sau un grapheme cluster.
4. Aplică inițial un algoritm greedy determinist de rânduri; adaugă ulterior justificare controlată. Un algoritm global de optimizare se introduce numai dacă rezultatele reale cer asta.
5. Calculează înălțimea fiecărui rând din toate straturile; așază rândurile pe pagini respectând `keep-with-next` și întreruperile.
6. Pentru text/element indivizibil mai lat decât pagina, produce diagnostic și politică explicită de overflow; fără buclă infinită și fără micșorarea ascunsă a textului.
7. Modificarea locală invalidează paragraful și continuă până când limitele de rând/pagină și contextul de intrare se stabilizează. Schimbarea globală de stil permite reflow complet.

UI desenează doar paginile vizibile și o zonă mică în jur. Nu se creează câte un control Avalonia pentru fiecare semn din 200 de pagini. Se păstrează un index compact pentru navigare și se limitează cacheurile de imagini și glyph-uri.

### 3.2 Audiție și pornire din mijloc

* Compilatorul parcurge secțiunea de la început și reconstruiește pitch-ul, ritmul, scara și isonul. După compilare, `PlayFrom(NodeId)` selectează evenimentul sursă corespunzător, decupează evenimentele anterioare și repornește isonul activ la acel moment. Mai multe evenimente ale unui cluster folosesc același `SourceNodeId`.
* Schimbarea de rând/pagină și textul liber nu adaugă automat pauze muzicale. Pauzele există doar dacă sunt reprezentate semantic. La începutul altei cântări se resetează contextul și isonul conform setărilor secțiunii.
* Prima redare folosește un profil simplificat explicit și un set limitat de simboluri validate. Etapa avansată (`Stage 09`) introduce scări și reguli confirmate pe exemple. Semnele neinterpretate produc diagnostic; nu se prezintă audiția ca fiind corectă muzical prin ignorarea lor.
* Poziția de highlight vine din ceasul audio / numărul de samples redate, nu din acumulări de timer UI. O editare semantică în timpul audiției oprește redarea în v1. Scroll-ul și selecția nu o opresc.

### 3.3 AI

* Pipeline: Import → randare/decupare → corecție opțională rotație/perspectivă → provider → validare structură → validare catalog/relații → preview → corectare → inserare printr-o singură comandă.
* Fotografia și PDF-ul clar au evaluări separate. AI-ul trebuie să recunoască și relațiile dintre semne, ordinea de citire și ancorarea silabelor, nu doar clase de simboluri. Contextul de la începutul unui fragment poate lipsi; propunerea marchează acest lucru și editorul cere sau preia explicit contextul destinației.
* Provider online inițial: cheie a utilizatorului, păstrată în credential store-ul sistemului; niciodată în proiect, log sau cod. Nu se distribuie o cheie comună în aplicație. Se trimite doar regiunea selectată.
* Provider local (dacă este ales): proces copil Python cu protocol JSON Lines versionat, `RequestId`, cancel și health handshake; imaginile sunt fișiere temporare sau payload-uri controlate. Nu este necesar un server public.
* Un câmp `confidence` declarat de model nu este probabilitate calibrată. Rezultatele anulate sau ale cererilor vechi nu se inserează.

### 3.4 Persistență

* Extensie provizorie `.psbook`: `manifest.json`, `document.json`, `assets/` și opțional preview. Manifestul conține `SchemaVersion`, `DocumentId` și versiuni de catalog/profil. Fonturile se încorporează numai dacă distribuirea lor este permisă; altfel se salvează identificarea și se raportează lipsa lor la deschidere.
* Save scrie într-un fișier temporar din același director, finalizează și validează arhiva, apoi înlocuiește fișierul final atomic prin mecanismul platformei. Fișierul existent rămâne utilizabil dacă scrierea eșuează.
* Autosave este un fișier separat de recuperare; nu înlocuiește fără intervenție documentul original. Istoricul Undo rămâne în sesiune în v1.
* Încărcarea verifică versiunea, limitele resurselor (protecție zip-slip / zip-bomb), ID-urile și referințele. Documentele dintr-o versiune viitoare necunoscută nu sunt resalvate prin pierderea câmpurilor.
