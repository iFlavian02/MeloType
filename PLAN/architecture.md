# Arhitectură — ByzWrite

## 1. Decizii de arhitectură

Aplicație desktop modulară, într-un singur proces. Python se adaugă doar dacă experimentul AI din Stage 11 justifică un model/pipeline care îl cere. Nu sunt necesare server propriu, bază de date sau infrastructură distribuită pentru editor.

| Decizie | Alegere și motiv |
| --- | --- |
| Runtime | .NET 10 LTS ca bază; patch actualizat la începerea proiectului, fixat în `global.json`. Suportul publicat acoperă vara 2028. |
| UI | Avalonia stabilă, compatibilă cu runtime-ul și dependențele; versiunea exactă se fixează în `S00.4`, după probe. |
| Organizare UI | MVVM pentru ferestre, toolbaruri și panouri. Suprafață de document desenată personalizat, cu controller pentru input. |
| Stare document | Un singur model semantic autoritativ, **strict imutabil**; modificări numai prin tranzacții de editare. |
| Layout | Motor determinist care produce pagini și poziții din model, stiluri și metrici de font. |
| Shaping & PDF | Un singur motor de shaping (HarfBuzz) pentru editor și export PDF: display list-ul conține glyph ID-uri și poziții deja rezolvate; backend-ul PDF desenează exact acele glyph-uri fără re-shaping. |
| Audiție | Compilare separată din model în evenimente temporale, apoi generare audio. |
| AI | Adaptor înlocuibil; rezultatul este o propunere validată înainte de editarea documentului. |
| Stocare | Arhivă ZIP (`.psbook`) cu JSON versionat și resurse locale. Nu se salvează paginile drept sursă autoritativă. |

Avalonia permite controale desenate prin `Render`/`DrawingContext`. Acest suport este o bază grafică: selecția, caretul, paginarea, IME și editarea mixtă trebuie implementate și verificate de proiect.

## 2. Convenții obligatorii de cod (înghețate din Stage 01)

* **Namespace rădăcină:** `ByzWrite` (înghețat înainte de `S01.1`).
* **Imutabilitate din prima zi:** toate tipurile din `DocumentSnapshot`, `LayoutSnapshot` și `PerformanceTimeline` sunt `sealed record` / `readonly record struct` cu colecții `ImmutableArray<T>` sau `ImmutableList<T>`. Acest lucru garantează siguranță la concurență pentru reflow async (`S06.4`), Undo/Redo ieftin (`S02.5`) și partajare structurală fără rescriere ulterioară.
* **Convenție unică de erori:** operațiile de domeniu, validare, I/O și parsare returnează `Result<T, Diagnostic>` (sau `Result<T, ImmutableArray<Diagnostic>>`), nu aruncă excepții pentru fluxuri previzibile și nu folosesc `null` ca semnal de eroare. Excepțiile sunt rezervate defectelor de programare/invarianților încălcați.
* **Verificare automată a granițelor:** `tests/ByzWrite.UnitTests` include teste de arhitectură (ex. `NetArchTest` sau echivalent) care eșuează build-ul dacă `ByzWrite.Core` referențiază Avalonia, tipuri PDF, HTTP, modele AI sau dispozitive audio, sau dacă dependențele dintre proiecte încalcă tabelul de mai jos.

## 3. Proiecte și dependențe

| Proiect / director | Responsabilitate | Referințe permise |
| --- | --- | --- |
| `ByzWrite.Core` | Model imutabil, ID-uri, stiluri, catalog semantic, validatori, `Result<T, Diagnostic>` | Biblioteca standard .NET |
| `ByzWrite.Application` | Comenzi, Undo/Redo, sesiune (`EditorSession`), contracte servicii | `Core` |
| `ByzWrite.Layout` | Metrici abstracte, compunere, rânduri, pagini, hit-test | `Core` |
| `ByzWrite.Playback` | Interpretare, scări, timeline, mixer PCM | `Core` |
| `ByzWrite.Infrastructure` | Format fișier, font shaping, PDF, AI, dispozitiv audio | `Core`, `Application`, `Layout`, `Playback` |
| `ByzWrite.Desktop` | Views, ViewModels, document surface, composition root | `Application`, `Layout`, `Playback`; `Infrastructure` doar la compunere |
| `tests/ByzWrite.UnitTests` | Invariante, arhitectură, comenzi, layout, golden tests geometrice, semantică muzicală | Modulele testate |
| `tests/ByzWrite.IntegrationTests` | Fișiere, PDF, fonturi, randare headless PNG, adaptoare, integrare | Modulele testate |
| `tests/ByzWrite.DesktopTests` | Fluxuri UI și scenarii platformă | `Desktop` |
| `tools/recognition-lab` | Experimente și evaluare AI; Python dacă este necesar | Contract JSON exportat |
| `assets/notation` | Catalog semne, mapări și ancore pe font | Date versionate |
| `docs/adr`, `docs/contracts`, `docs/tasks` | Decizii, contracte, pași de lucru și rapoarte | Documentație |

În `ByzWrite.Infrastructure` se folosesc foldere separate pentru `Storage`, `Fonts`, `Pdf`, `Audio` și `Recognition`. Proiecte suplimentare se extrag numai dacă există un motiv concret de build sau distribuire.

## 4. Cele trei reprezentări

| Reprezentare | Conține | Nu reprezintă |
| --- | --- | --- |
| `DocumentSnapshot` | Neume, semne asociate, silabe, ison, text, stiluri, reguli de pagină | Coordonate absolute ale tuturor semnelor pe pagini |
| `LayoutSnapshot` | Pagini, rânduri, glyph runs (ID-uri + poziții rezolvate), limite, hărți pentru caret | O copie editabilă independentă a documentului |
| `PerformanceTimeline` | Frecvențe, durate, voce, element sursă și context muzical | Datele originale necesare editării |

Fiecare rezultat derivat poartă `DocumentRevision`. UI nu afișează rezultate de background depășite ca și cum ar aparține versiunii curente.
