# Status implementare — ByzWrite

Legenda status: `not started` | `in progress` | `blocked` | `done`

„Done” cere îndeplinirea tuturor criteriilor de acceptare ale stepului și rularea verificărilor, nu doar cod care compilează.

| ID | Titlu | Status | Commit / Ref | Verificări rulate | Limitări / Note |
| --- | --- | --- | --- | --- | --- |
| S00.1 | Corpus și inventar | in progress | — | `spikes/font-inspect/inspect_ez_fonts.py` | EZ glyph dump (`spikes/font-inspect/ez-glyph-dump.json`) + `docs/fixtures.md` scaffold; așteaptă fixtures reale și `INSTRUCTIONS.doc`/`martyrias.doc` |
| S00.2 | Probă de fonturi și text | done | — | `dotnet build spikes\font-probe\FontProbe.csproj --no-restore`; `dotnet run --project spikes\font-probe\FontProbe.csproj --no-build -- --headless --out spikes\font-probe\out`; `dotnet build ByzWrite.csproj --no-restore` | Strategia `GeometricAnchors` validată (15 combinații EZ, RO+EL politonic, rând mixt, `notdefCount=0`, `zeroAdvanceBackstrikeDriftPt=0`, `mixedLineCollisionCount=0`, PDF vectorial din același `ProbeDisplayList`). Testat pe Windows; captura macOS lipsește (neaccesibil local). |
| S00.3 | Probă AI timpurie | blocked | — | — | Pus pe pauză la cererea utilizatorului în așteptarea fixtures reale (`S00.1`) și a cheii/providerului AI. |
| S00.4 | Alegerea dependențelor | done | — | `dotnet build spikes\platform-probe\PlatformProbe.csproj --no-restore`; `dotnet run --project spikes\platform-probe\PlatformProbe.csproj --no-build -- --out spikes\platform-probe\out`; `dotnet build ByzWrite.csproj --no-restore` | `docs/adr/001-platform-dependencies.md` înghețat: `HarfBuzzSharp 8.3.1.3`, `SkiaSharp 3.119.4`, `PDFtoImage 5.2.1`, `SoundFlow 1.4.2`. Verificat pe Windows (rasterizare PDF + redare audio dual-tone reală); verificarea macOS rămâne pending hardware Mac. |
| S00.5 | Input și taste | done | — | `dotnet build spikes\input-probe\InputProbe.csproj --no-restore`; `dotnet run --project spikes\input-probe\InputProbe.csproj --no-build -- --headless --out spikes\input-probe\out`; `dotnet build ByzWrite.csproj --no-restore` | `docs/input-map.md` + `spikes/input-probe/` (`Avalonia 12.1.4`, `TextInputMethodClient`, `10/10` scenarii trecute în `input-probe-report.json`). Verificat pe Windows; testarea pe hardware macOS (`Fn+F9..F12` / Mission Control) rămâne pending acces Mac. |
| S00.6 | Înghețarea primului catalog | done | — | `dotnet build spikes\catalog-probe\CatalogProbe.csproj --no-restore`; `dotnet run --project spikes\catalog-probe\CatalogProbe.csproj --no-build -- --out spikes\catalog-probe\out`; `dotnet build ByzWrite.csproj --no-restore` | Poartă Stage 00 (`M0` trecut pe Windows): `docs/contracts/notation-catalog.schema.json`, `Assets/notation/catalog-v1.json` (49 `MinimalVertical` + 64 `ExtendedPlanned`, 10 `openIssues` `ISS-CAT-001..010`), `Assets/notation/profiles/ez-psaltica-v1.json` (acoperire 100%, SHA-256 verificate), `docs/notation-catalog.md`, `catalog-minimal-specimen.pdf` (`notdef=0`, `vectorPdf=true`). Excepții non-blocante tracked: `S00.1` fixtures reale, `S00.3` AI în pauză, licență EZ, verificare hardware Mac. |
| S01.1 | Soluție, reguli de build și NetArchTest | done | — | `dotnet restore ByzWrite.sln`; `dotnet build ByzWrite.sln --no-restore -p:UseSharedCompilation=false -m:1` (`0 warnings, 0 errors`); `UnitTests` (`16/16`), `IntegrationTests` (`1/1`), `DesktopTests` (`1/1`); `dotnet build spikes\catalog-probe\CatalogProbe.csproj --no-restore` | Soluție `ByzWrite.sln` (6 proiecte `src/ByzWrite.*` + 3 proiecte `tests/` pe `xunit.v3 3.2.2`), `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, `Result<T, Diagnostic>` imutabil în `Core`, `NetArchTest.Rules` + probă negativă verificată (`System.Net.Http` respins în `Core`). |
| S01.2 | Fereastra aplicației | done | — | `dotnet build ByzWrite.sln --no-restore -p:UseSharedCompilation=false -m:1` (`0 warnings, 0 errors`); `UnitTests` (`24/24`), `IntegrationTests` (`1/1`), `DesktopTests` (`3/3` headless) | Meniuri `File`/`Edit`/`View`/`Playback`/`Tools`, toolbar moduri `Neume`/`Ison`/`Free Text`/`Lyrics` (`F9–F12`, `Focusable="False"`), `EmptyDocumentSurface`, `SidePanel` pliabil, `StatusBar`, resurse `Strings.resx`/`UiStrings` EN implicit. |
| S01.3 | Composition root și servicii | done | — | `dotnet restore ByzWrite.sln`; `dotnet build ByzWrite.sln --no-restore -p:UseSharedCompilation=false -m:1` (`0 warnings, 0 errors`); `UnitTests` (`31/31`), `IntegrationTests` (`3/3`), `DesktopTests` (`5/5`) | `CompositionRoot` cu constructor injection pur; `IOperationLogger` + `LogSanitizer` (cu `OperationId` și redactare chei API); servicii reale în `Infrastructure/{Storage,Fonts,Pdf,Audio,Recognition}`; aceeași `MainWindow` pornește atât cu stuburi din `tests/` cât și cu backendurile reale. |
| S01.4 | CI Windows/macOS (build + teste headless) | done | — | `dotnet build ByzWrite.sln --configuration Release --no-restore` (`0 warnings, 0 errors`); `UnitTests` (`31/31`), `IntegrationTests` (`3/3`), `DesktopTests` (`5/5`, `--logger trx`); `dotnet publish` `win-x64` (`ByzWrite.Desktop.exe` generat) | `.github/workflows/ci.yml` (`windows-latest`/`win-x64` + `macos-latest`/`osx-arm64`). Execuția jobului `macos-latest` pe GitHub Actions este pending push; testarea UI interactivă reală pe hardware Mac este poartă la `M1`, `M2` și `M5`. |
| S02.1 | Tipurile de document (imutabile) | done | — | `dotnet build ByzWrite.sln -c Release --no-restore -p:UseSharedCompilation=false -m:1` (`0 warnings, 0 errors`); `UnitTests` (`36/36`), `IntegrationTests` (`3/3`), `DesktopTests` (`5/5`) | `ByzWrite.Core/Documents/*` (`sealed record`/`readonly record struct` cu `ImmutableArray<T>`, egalitate structurală, `GraphemeHelper`, `CaretPosition`/`DocumentSelection`); `MixedDocumentFixture` cu două secțiuni și `neume → text → neume`. |
| S02.2 | Catalog și validatori | done | — | `dotnet build ByzWrite.sln -c Release --no-restore -p:UseSharedCompilation=false -m:1` (`0 warnings, 0 errors`); `UnitTests` (`46/46`), `IntegrationTests` (`3/3`), `DesktopTests` (`5/5`) | `NotationCatalogLoader` (`113` semne, `10` issue-uri din `catalog-v1.json`), `DiagnosticCodes`, `DocumentValidator` pur (ID-uri, referințe, contiguitate `A → B → A`, reguli compatibilitate catalog). |
| S02.3 | Contracte C#/JSON | done | — | `dotnet build ByzWrite.sln -c Release --no-restore -p:UseSharedCompilation=false -m:1` (`0 warnings, 0 errors`); `UnitTests` (`58/58`), `IntegrationTests` (`3/3`), `DesktopTests` (`5/5`) | Scheme JSON separate (`book-document.schema.json`, `transcription-request.schema.json`, `transcription-proposal.schema.json`), DTO-uri și codecuri `Core/Contracts/*`, interfețe `Layout/Contracts/*`, `Playback/Contracts/*`, `Application/Contracts/*`, fixture-uri valide/invalide + `ArchitectureTests` pentru `LayoutSnapshot`/`PerformanceTimeline`. |
| S02.4 | Tranzacții de editare | done | — | `dotnet build ByzWrite.sln -c Release --no-restore -p:UseSharedCompilation=false -m:1` (`0 warnings, 0 errors`); `UnitTests` (`70/70`), `IntegrationTests` (`3/3`), `DesktopTests` (`5/5`) | `DocumentReducer.Apply` atomic cu `ChangeSet`, `DocumentRevision` incrementată, `UndoData`, `SelectionRemap` (caret/selecție/bookmark), `TranscriptionImporter.BuildImportTransaction` și acoperire completă `EC01–EC09`. |
| S02.5 | Istoric Undo/Redo | done | — | `dotnet build ByzWrite.sln -c Release --no-restore -p:UseSharedCompilation=false -m:1` (`0 warnings, 0 errors`); `UnitTests` (`75/75`), `IntegrationTests` (`3/3`), `DesktopTests` (`5/5`) | `UndoRedoHistory` tranzacțional cu coalescere text tastat și limite configurabile de intrări/memorie; `EditorSession` cu acțiuni non-editare (`EC10`, `EC12`, `EC13`), invalidare Redo și anulare layout async (`EC14`). |
| S02.6 | Clipboard intern | done | — | `dotnet build ByzWrite.sln -c Release --no-restore -p:UseSharedCompilation=false -m:1` (`0 warnings, 0 errors`); `UnitTests` (`79/79`), `IntegrationTests` (`3/3`), `DesktopTests` (`5/5`) | `ClipboardFragment`, `ClipboardCodec`, `ClipboardPlanner` (extract grapheme-exact, remapare ID-uri fără coliziuni la lipire dublă, import stiluri/resurse, context `EC08–EC09`, fallback plain text), `IInternalClipboard`/`InMemoryClipboard`, `EditorSession.Copy`/`Cut`/`Paste`. |
| S03.1 | Resolver de fonturi | done | — | `dotnet build ByzWrite.sln --no-restore -p:UseSharedCompilation=false -m:1` (`0 warnings, 0 errors`); `UnitTests` (`85/85`), `IntegrationTests` (`10/10`), `DesktopTests` (`5/5`) | `NotationFontProfile` imutabil + `NotationFontProfileLoader` (`Core/Fonts`); `IFontResolver` (`Layout/Contracts`); `DefaultFontResolver`, `FontBinaryInspector`, `LoadedFontHandle`, `ILoadedFontProvider` (`Infrastructure/Fonts`); verificare SHA-256 pentru cele 6 sub-fonturi EZ, picker strict, fallback explicit pentru profil/text lipsă. |
| S03.2 | Text shaping (HarfBuzz) | done | — | `dotnet build ByzWrite.sln --no-restore -p:UseSharedCompilation=false -m:1` (`0 warnings, 0 errors`); `UnitTests` (`87/87`), `IntegrationTests` (`17/17`), `DesktopTests` (`5/5`) | `ShapedTextMetrics` (`Layout/Text`) + `HarfBuzzTextShaper : ITextShaper` cu `ClusterLevel.MonotoneGraphemes`, mapare `glyph ↔ grapheme`, cache LRU limitat (`TextShaperOptions`/`ShapingCacheStatistics`) și partajare exactă a `LoadedFontHandle`/`SKTypeface` cu desenarea; verificat pe română, greacă politonică (precompusă și descompusă) și `EC02`. |
| S03.3 | Compoziție de cluster + golden tests | done | — | `dotnet build ByzWrite.sln --no-restore -p:UseSharedCompilation=false -m:1` (`0 warnings, 0 errors`); `UnitTests` (`91/91`), `IntegrationTests` (`25/25`), `DesktopTests` (`5/5`) | `ClusterComposer : INotationMetrics` + `ComposedCluster`/`ComposedClusterPart`/`ComposedLyrics` (`Layout/Composition`); `HarfBuzzNotationGlyphMetricsProvider` (`Infrastructure/Fonts`); variante contextuale, ancore, silabă centrată și ison cu gărzi anti-coliziune; 8 golden JSON geometrice în `Fixtures/Golden/S03.3/`. |
| S03.4 | Rând mixt și spațiere + golden tests | done | — | `dotnet build ByzWrite.sln --no-restore -p:UseSharedCompilation=false -m:1` (`0 warnings, 0 errors`); `UnitTests` (`93/93`), `IntegrationTests` (`28/28`), `DesktopTests` (`5/5`) | `SingleLineLayoutEngine` + `SingleLineLayoutResult`/`LineFragment`/`ComponentHitBox` (`Layout/Lines`); spațiere cu extinderi vecini (`LeftOverhangPt`/`RightOverhangPt`), text liber după ultimul cluster, `HitTestIndex` atomic pe cluster; 3 golden JSON pe rând mixt în `Fixtures/Golden/S03.4/`. |
| S03.5 | Preview, hit-test și randare headless PNG | done | — | `dotnet build ByzWrite.sln --no-restore -p:UseSharedCompilation=false -m:1` (`0 warnings, 0 errors`); `UnitTests` (`100/100`), `IntegrationTests` (`32/32`), `DesktopTests` (`6/6`) | `ViewportCoordinateTransform` + `LineHitTester` (`Layout/HitTesting`); `SkiaDisplayListRenderer` (`Infrastructure/Rendering`); `LinePreviewControl` + `SkiaLinePreviewPainter` (`Desktop`); invarianță click verificată la 75%/100%/150% zoom și 96/144/192 DPI; randare headless PNG și imagini de referință în `Fixtures/Golden/S03.5/*.png`. |
| S04.1 | Controller de input și caret | done | — | `dotnet build ByzWrite.sln --no-restore -p:UseSharedCompilation=false -m:1` (`0 warnings, 0 errors`); `UnitTests` (`108/108`), `IntegrationTests` (`32/32`), `DesktopTests` (`8/8`) | `CaretNavigator` (`Core`), `LineHitTester.ResolveCaretRectPt` (`Layout`), `EditorSession` + `EditorInputController` + `EditorShortcutMap` (`Application`), `AvaloniaInputMapper` + `EditorTextInputMethodClient` + `EditorSurfaceControl` (`Desktop`); separare `TextInput`/`KeyDown`, protecție `AltGr` și `EC01–EC05`, `EC11`, `EC13`. |
| S04.2 | Neume Mode | done | — | `dotnet build ByzWrite.sln --no-restore -p:UseSharedCompilation=false -m:1` (`0 warnings, 0 errors`); `UnitTests` (`112/112`), `IntegrationTests` (`32/32`), `DesktopTests` (`9/9`) | `NeumeKeyMap` + `NeumePaletteModel` din `catalog-v1.json`, `INotationCatalogProvider`/`FileNotationCatalogProvider`, comenzi Core pe `EditorSession` (`InsertNeumeCluster`, `InsertMartyria`, `Add/Apply/Replace/RemoveComponent`), dispatch `PhysicalKey` în `EditorInputController`, workspace `File → New` (`Ctrl+N`) + `EditorSurfaceControl` + paleta `Neume` în `MainWindow`. |
| S04.3 | Lyrics Mode | done | — | `dotnet build ByzWrite.sln --no-restore -p:UseSharedCompilation=false -m:1` (`0 warnings, 0 errors`); `UnitTests` (`120/120`), `IntegrationTests` (`32/32`), `DesktopTests` (`11/11`) | `LyricsEditState` + `LyricsCommitAndAdvanceResult`, comenzi Core `SetLyricsOperation` aplicate înainte de avans `Space` în aceeași `MusicSection` (`EC10–EC12`, `EC14`), grapheme-safe RO/EL politonic + IME, `LyricsAnchorResolver` (`pt`) + `LyricsOverlayRenderer` + câmp ancorat scalat cu zoom în `EditorSurfaceControl` și inspector `Lyrics` în `MainWindow`. |
| S04.4 | Ison Mode | done | — | `dotnet build ByzWrite.sln --no-restore -p:UseSharedCompilation=false -m:1` (`0 warnings, 0 errors`); `UnitTests` (`125/125`), `IntegrationTests` (`32/32`), `DesktopTests` (`12/12`) | `IsonPaletteModel` (`IsonLocalMarkerState` `None`/`Set`/`Stop`, `ActiveIsonStatus` local + efectiv, `IsonKeyMap` `1–7`/`0`), comenzi Core `SetIsonOperation` (fără a doua voce și fără auto-copiere), navigare pe clustere în aceeași `MusicSection`, `IsonPalettePanel` cu badge-uri distincte `None`/`Set`/`Stop` în `MainWindow` și indicator vizual în `EditorSurfaceControl`. |
| S04.5 | Free Text Mode | done | — | `dotnet build ByzWrite.sln --no-restore -p:UseSharedCompilation=false -m:1` (`0 warnings, 0 errors`); `UnitTests` (`133/133`), `IntegrationTests` (`32/32`), `DesktopTests` (`14/14`) | `FreeTextStyleModel` + `FreeTextEditPlanner` (`F11` inline, preseturi stiluri + `Bold`/`Italic`/`Underline`/culoare prin `DocumentStyles` și `DocumentReducer.Apply`, `Enter` split paragraf, `Shift+Enter` `SoftLineBreak` multi-row în `SingleLineLayoutEngine`/`LineHitTester`), selecție grapheme-safe cu highlight, IME/dead-keys prin `TextInput` + `EditorTextInputMethodClient`, flux mixt `neume → F11 → text → F9 → neume` pe același rând și `EC01–EC05`, `EC13`. |
| S04.6 | Selecție, clipboard și ajustări | not started | — | — | Poartă Stage 04 |
| S05.1 | Serializare versionată | not started | — | — | — |
| S05.2 | Save/Open/Save As | not started | — | — | — |
| S05.3 | Migrații și validarea arhivei | not started | — | — | — |
| S05.4 | Autosave și recovery | not started | — | — | — |
| S05.5 | Resurse și fonturi lipsă | not started | — | — | Poartă M1 |
| S06.1 | Ruperea rândurilor | not started | — | — | — |
| S06.2 | Paginare A4 | not started | — | — | — |
| S06.3 | Pagini virtualizate | not started | — | — | — |
| S06.4 | Reflow incremental și anulare | not started | — | — | — |
| S06.5 | Navigare peste rânduri și pagini | not started | — | — | — |
| S07.1 | Stiluri și capitole | not started | — | — | — |
| S07.2 | Decorații și pagină | not started | — | — | — |
| S07.3 | Cuprins opțional | not started | — | — | — |
| S07.4 | Export vectorial PDF (glyph-uri unificate) | not started | — | — | — |
| S07.5 | Verificare de carte | not started | — | — | Poartă M2 |
| S08.1 | Interpretare minimă | not started | — | — | — |
| S08.2 | Sinteză PCM și două voci | not started | — | — | — |
| S08.3 | Transport și highlight | not started | — | — | — |
| S08.4 | Play from neume | not started | — | — | — |
| S08.5 | Dispozitive și editare în timpul audiției | not started | — | — | — |
| S09.1 | Specificația muzicală | not started | — | — | — |
| S09.2 | Profiluri de scară și stare | not started | — | — | — |
| S09.3 | Mărturii și ftorale | not started | — | — | — |
| S09.4 | Ritm și grupuri compuse | not started | — | — | — |
| S09.5 | Acoperire muzicală și seek | not started | — | — | Poartă M3 |
| S10.1 | Vizualizator PDF | not started | — | — | — |
| S10.2 | Fotografii și snip-uri | not started | — | — | — |
| S10.3 | Coordonatele selecției | not started | — | — | — |
| S10.4 | Pregătirea imaginii | not started | — | — | — |
| S10.5 | Cererea și bookmarkul | not started | — | — | — |
| S11.1 | Dataset și protocol | not started | — | — | — |
| S11.2 | Ground truth structurat | not started | — | — | — |
| S11.3 | Baseline multimodal | not started | — | — | — |
| S11.4 | Experiment specializat, condițional | not started | — | — | — |
| S11.5 | Metrici și alegere | not started | — | — | — |
| S11.6 | Poarta de utilitate | not started | — | — | — |
| S12.1 | Joburi de transcriere | not started | — | — | — |
| S12.2 | Validare în straturi | not started | — | — | — |
| S12.3 | Preview comparabil | not started | — | — | — |
| S12.4 | Inserare atomică | not started | — | — | — |
| S12.5 | Distribuirea providerului | not started | — | — | — |
| S12.6 | Flux complet | not started | — | — | Poartă M4 |
| S13.1 | Benchmark reprezentativ | not started | — | — | — |
| S13.2 | Optimizări măsurate | not started | — | — | — |
| S13.3 | Recuperare și concurență | not started | — | — | — |
| S13.4 | Platforme, tastatură și accesibilitate | not started | — | — | — |
| S13.5 | Pilot cu cărți reale | not started | — | — | — |
| S14.1 | Pachete desktop | not started | — | — | — |
| S14.2 | Semnare și distribuire | not started | — | — | — |
| S14.3 | Testul final înghețat | not started | — | — | — |
| S14.4 | Documentație și demonstrație | not started | — | — | — |
| S14.5 | Release candidate | not started | — | — | Poartă M5 |
