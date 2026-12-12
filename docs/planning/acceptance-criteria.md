# Acceptance and requirement coverage

[Original acceptance criteria](../../PLAN/acceptance-criteria.md) retain the full product limits, calendar, source notes and deferred features. [Original edge cases](../../PLAN/edge-cases.md) retain the exact requirements. This matrix routes every original ID to verification.

## Milestones

| ID | Pass conditions and release evidence | Stage gate |
| --- | --- | --- |
| M0 | Mixed shaped preview and PDF parity, input, PDF raster and dual audio probe plus measured first recognition. Windows probe evidence exists. Mac and recognition remain open. | [S00](../../plans/S00.md), [REM.2](../../tasks/REM.2.md), [REM.6](../../tasks/REM.6.md) |
| M1 | Four-mode page with Undo and save/load, headless CI and real Mac interaction. Windows was recorded. The current recovery regression remains open. | [S05](../../plans/S05.md), [REM.3](../../tasks/REM.3.md), [REM.6](../../tasks/REM.6.md) |
| M2 | 20–30 page authored book and representative 200+ page book, reopen, TOC, matching PDF and Mac UI/PDF evidence. | [S07](../../plans/S07.md), [S06.5](../../tasks/S06.5.md), [S07.5](../../tasks/S07.5.md) |
| M3 | Melody and ison, PlayFrom and author-approved extended music. Headless Windows/Mac plus real device evidence from S08. | [S09](../../plans/S09.md), [S08.5](../../tasks/S08.5.md), [S09.5](../../tasks/S09.5.md) |
| M4 | Review and editable insertion with chosen recognition approach, deterministic CI and supported real provider. | [S12](../../plans/S12.md), [S11.6](../../tasks/S11.6.md), [S12.6](../../tasks/S12.6.md) |
| M5 | 200+ page dual-platform thesis release with frozen AI evaluation, signed or documented local demo, and clean installs. | [S14](../../plans/S14.md), [S13.1](../../tasks/S13.1.md), [S14.3](../../tasks/S14.3.md), [S14.5](../../tasks/S14.5.md) |

## Requirements

| ID | Scenario | Gate | Tasks |
| --- | --- | --- | --- |
| R01 | Windows/macOS, English default and localizable UI | M1 M5 | [S01.2](../../tasks/S01.2.md), [S01.4](../../tasks/S01.4.md), [REM.6](../../tasks/REM.6.md), [S13.4](../../tasks/S13.4.md), [S14.1](../../tasks/S14.1.md), [S14.5](../../tasks/S14.5.md) |
| R02 | F9–F12 and toolbar for all modes | M1 M2 | [S04.1](../../tasks/S04.1.md), [S04.2](../../tasks/S04.2.md), [S04.3](../../tasks/S04.3.md), [S04.4](../../tasks/S04.4.md), [S04.5](../../tasks/S04.5.md), [S06.5](../../tasks/S06.5.md) |
| R03 | Inline F11, later neume on same row, Enter paragraph | M1 M2 | [S04.5](../../tasks/S04.5.md), [S06.1](../../tasks/S06.1.md), [S06.5](../../tasks/S06.5.md) |
| R04 | Styled text, paragraph alignment, headings, decorative images | M1 M2 | [S04.5](../../tasks/S04.5.md), [S05.5](../../tasks/S05.5.md), [REM.8](../../tasks/REM.8.md), [S07.1](../../tasks/S07.1.md), [S07.2](../../tasks/S07.2.md), [S07.5](../../tasks/S07.5.md) |
| R05 | Lyrics anchored to cluster, Space confirm and advance, empty skips | M1 M2 | [S04.3](../../tasks/S04.3.md), [S06.5](../../tasks/S06.5.md) |
| R06 | Centered lyrics and widened spacing | M1 M2 | [S03.3](../../tasks/S03.3.md), [S03.4](../../tasks/S03.4.md), [S06.1](../../tasks/S06.1.md) |
| R07 | Automatic placement and manual sign/ison adjustment through zoom/save/PDF | M1 M2 M5 | [S03.3](../../tasks/S03.3.md), [S04.6](../../tasks/S04.6.md), [S05.1](../../tasks/S05.1.md), [S06.1](../../tasks/S06.1.md), [S06.5](../../tasks/S06.5.md), [S07.4](../../tasks/S07.4.md), [S07.5](../../tasks/S07.5.md) |
| R08 | Single sustained ison, explicit Set/Stop and seek state | M1 M3 | [S04.4](../../tasks/S04.4.md), [S07.1](../../tasks/S07.1.md), [S08.1](../../tasks/S08.1.md), [S08.4](../../tasks/S08.4.md), [S09.3](../../tasks/S09.3.md) |
| R09 | Instrumental melody/ison, play from any supported cluster, extended scales and ftorales | M3 | [S08.1](../../tasks/S08.1.md), [S08.2](../../tasks/S08.2.md), [S08.3](../../tasks/S08.3.md), [S08.4](../../tasks/S08.4.md), [S08.5](../../tasks/S08.5.md), [S09.1](../../tasks/S09.1.md), [S09.2](../../tasks/S09.2.md), [S09.3](../../tasks/S09.3.md), [S09.4](../../tasks/S09.4.md), [S09.5](../../tasks/S09.5.md) |
| R10 | PDF/photo/snip crop, required symbol/relationship/lyric categories | M4 M5 | [S10.1](../../tasks/S10.1.md), [S10.2](../../tasks/S10.2.md), [S10.3](../../tasks/S10.3.md), [S10.4](../../tasks/S10.4.md), [S10.5](../../tasks/S10.5.md), [S11.1](../../tasks/S11.1.md), [S11.2](../../tasks/S11.2.md), [S11.3](../../tasks/S11.3.md), [S11.4](../../tasks/S11.4.md), [S11.5](../../tasks/S11.5.md), [S12.3](../../tasks/S12.3.md), [S12.6](../../tasks/S12.6.md), [S14.3](../../tasks/S14.3.md) |
| R11 | Evidence-based provider. Editable reviewed import, one Undo | M4 | [S11.5](../../tasks/S11.5.md), [S11.6](../../tasks/S11.6.md), [S12.1](../../tasks/S12.1.md), [S12.2](../../tasks/S12.2.md), [S12.3](../../tasks/S12.3.md), [S12.4](../../tasks/S12.4.md), [S12.5](../../tasks/S12.5.md), [S12.6](../../tasks/S12.6.md) |
| R12 | Round-trip psbook, failure-safe save and matching vector PDF | M1 M2 M5 | [S05.1](../../tasks/S05.1.md), [S05.2](../../tasks/S05.2.md), [S05.3](../../tasks/S05.3.md), [S05.4](../../tasks/S05.4.md), [S05.5](../../tasks/S05.5.md), [REM.3](../../tasks/REM.3.md), [REM.4](../../tasks/REM.4.md), [S07.4](../../tasks/S07.4.md), [S07.5](../../tasks/S07.5.md), [S13.3](../../tasks/S13.3.md) |
| R13 | 200+ page books, auto/manual breaks, chapters and keep-with-next | M2 M5 | [S06.1](../../tasks/S06.1.md), [S06.2](../../tasks/S06.2.md), [S06.3](../../tasks/S06.3.md), [S06.4](../../tasks/S06.4.md), [S06.5](../../tasks/S06.5.md), [S06.6](../../tasks/S06.6.md), [S07.1](../../tasks/S07.1.md), [S07.5](../../tasks/S07.5.md), [S13.1](../../tasks/S13.1.md), [S13.2](../../tasks/S13.2.md), [S14.5](../../tasks/S14.5.md) |
| R14 | Optional TOC on create and later, stable renumbering | M2 | [S07.3](../../tasks/S07.3.md), [S07.5](../../tasks/S07.5.md) |
| R15 | Modern signs, compatible music profiles and text fonts | M0 M1 M2 M5 | [S00.2](../../tasks/S00.2.md), [S00.6](../../tasks/S00.6.md), [S03.1](../../tasks/S03.1.md), [S03.2](../../tasks/S03.2.md), [REM.8](../../tasks/REM.8.md), [S05.5](../../tasks/S05.5.md), [REM.7](../../tasks/REM.7.md), [S07.4](../../tasks/S07.4.md), [S13.5](../../tasks/S13.5.md) |

## Edge-case routing

| ID | Verified invariant | Tasks |
| --- | --- | --- |
| EC01 | Cluster Backspace deletes lyrics and ison | [S02.4](../../tasks/S02.4.md), [S04.1](../../tasks/S04.1.md), [S06.5](../../tasks/S06.5.md) |
| EC02 | Grapheme Backspace | [S02.4](../../tasks/S02.4.md), [S03.2](../../tasks/S03.2.md), [S04.1](../../tasks/S04.1.md), [S06.1](../../tasks/S06.1.md) |
| EC03 | Merge paragraphs with upper style and section guard | [S02.4](../../tasks/S02.4.md), [S04.1](../../tasks/S04.1.md), [S06.5](../../tasks/S06.5.md) |
| EC04 | Remove prior page break or decoration | [S02.4](../../tasks/S02.4.md), [S04.1](../../tasks/S04.1.md), [S06.5](../../tasks/S06.5.md) |
| EC05 | Atomic Delete of following cluster | [S02.4](../../tasks/S02.4.md), [S04.1](../../tasks/S04.1.md), [S06.5](../../tasks/S06.5.md) |
| EC06 | Delete selection across intervening block | [S02.4](../../tasks/S02.4.md), [S04.6](../../tasks/S04.6.md), [S06.5](../../tasks/S06.5.md) |
| EC07 | Delete selection across sections and prune empties | [S02.4](../../tasks/S02.4.md), [S04.6](../../tasks/S04.6.md), [S06.5](../../tasks/S06.5.md) |
| EC08 | Paste in TextRun with split, new IDs, destination section | [S02.4](../../tasks/S02.4.md), [S02.6](../../tasks/S02.6.md), [S04.6](../../tasks/S04.6.md), [S06.5](../../tasks/S06.5.md) |
| EC09 | Paste with source section into existing chant | [S02.4](../../tasks/S02.4.md), [S02.6](../../tasks/S02.6.md), [S04.6](../../tasks/S04.6.md), [S06.5](../../tasks/S06.5.md), [S12.4](../../tasks/S12.4.md) |
| EC10 | Empty lyric Space navigates without Undo | [S04.3](../../tasks/S04.3.md), [S06.5](../../tasks/S06.5.md) |
| EC11 | Active IME consumes Space | [S04.1](../../tasks/S04.1.md), [S04.3](../../tasks/S04.3.md), [S06.5](../../tasks/S06.5.md), [S13.4](../../tasks/S13.4.md) |
| EC12 | Last lyric commits and reports boundary | [S04.3](../../tasks/S04.3.md), [S06.5](../../tasks/S06.5.md) |
| EC13 | Empty F11/F9 transition leaves Undo unchanged | [S02.5](../../tasks/S02.5.md), [S04.1](../../tasks/S04.1.md), [S04.5](../../tasks/S04.5.md), [S06.5](../../tasks/S06.5.md) |
| EC14 | Undo/Redo cancels stale layout and publishes current geometry | [S02.5](../../tasks/S02.5.md), [S06.4](../../tasks/S06.4.md), [S06.6](../../tasks/S06.6.md) |
| EC15 | Semantic edit stops audio by revision transition | [S08.5](../../tasks/S08.5.md) |
| EC16 | Drag 100 updates, cancellation or single Undo | [S04.6](../../tasks/S04.6.md), [S06.5](../../tasks/S06.5.md) |

## Performance and launch scope

Use Release builds, document the hardware and workload, and compare the same inputs. Initial targets remain hypotheses. Aim for p95 under 50 ms for local input, p95 under 300 ms for visible reflow, and about 3 s to first viewport for 200 pages. Export and recognition must stay cancellable and responsive. S13.1–S13.3 establish measurement and fault evidence.

Thesis release scope is unchanged. Delay additional fonts or cosmetics first if timing slips. Preserve storage integrity and reviewed recognition. Post-release candidates remain MEL import, sung voice, second ison voice, additional font profiles, whole-page/book transcription and graphical melisma/syllabification.

## Legacy task trace

Each legacy task ID retains its full original scope and edge cases through the original section. The migrated executable or historical task is linked separately. Added tasks split publication and evidence work without renumbering legacy tasks.

| Original | Migrated task | Split or follow-up |
| --- | --- | --- |
| [Original S00.1](../../PLAN/stages/S00-feasibility.md#s001--corpus-și-inventar) | [S00.1](../../tasks/S00.1.md) | [REM.1](../../tasks/REM.1.md) |
| [Original S00.2](../../PLAN/stages/S00-feasibility.md#s002--probă-de-fonturi-compunere-psaltică-și-text) | [S00.2](../../tasks/S00.2.md) | [REM.6](../../tasks/REM.6.md), [REM.7](../../tasks/REM.7.md) |
| [Original S00.3](../../PLAN/stages/S00-feasibility.md#s003--probă-ai-timpurie) | [S00.3](../../tasks/S00.3.md) | [REM.2](../../tasks/REM.2.md) |
| [Original S00.4](../../PLAN/stages/S00-feasibility.md#s004--alegerea-dependențelor) | [S00.4](../../tasks/S00.4.md) | [REM.6](../../tasks/REM.6.md), [REM.7](../../tasks/REM.7.md) |
| [Original S00.5](../../PLAN/stages/S00-feasibility.md#s005--input-și-taste) | [S00.5](../../tasks/S00.5.md) | [REM.6](../../tasks/REM.6.md) |
| [Original S00.6](../../PLAN/stages/S00-feasibility.md#s006--înghețarea-primului-catalog) | [S00.6](../../tasks/S00.6.md) | [REM.1](../../tasks/REM.1.md), [REM.7](../../tasks/REM.7.md) |
| [Original S01.1](../../PLAN/stages/S01-02-core.md#s011--soluție-reguli-de-build-și-teste-de-arhitectură) | [S01.1](../../tasks/S01.1.md) | [REM.5](../../tasks/REM.5.md) |
| [Original S01.2](../../PLAN/stages/S01-02-core.md#s012--fereastra-aplicației) | [S01.2](../../tasks/S01.2.md) | — |
| [Original S01.3](../../PLAN/stages/S01-02-core.md#s013--composition-root-și-servicii) | [S01.3](../../tasks/S01.3.md) | [REM.5](../../tasks/REM.5.md), [S07.4](../../tasks/S07.4.md), [S08.2](../../tasks/S08.2.md), [S10.1](../../tasks/S10.1.md), [S12.5](../../tasks/S12.5.md) |
| [Original S01.4](../../PLAN/stages/S01-02-core.md#s014--ci-windows-și-macos-build--teste-headless) | [S01.4](../../tasks/S01.4.md) | [REM.6](../../tasks/REM.6.md) |
| [Original S02.1](../../PLAN/stages/S01-02-core.md#s021--tipurile-de-document-strict-imutabile) | [S02.1](../../tasks/S02.1.md) | — |
| [Original S02.2](../../PLAN/stages/S01-02-core.md#s022--catalog-și-validatori) | [S02.2](../../tasks/S02.2.md) | — |
| [Original S02.3](../../PLAN/stages/S01-02-core.md#s023--contracte-cjson) | [S02.3](../../tasks/S02.3.md) | — |
| [Original S02.4](../../PLAN/stages/S01-02-core.md#s024--tranzacții-de-editare) | [S02.4](../../tasks/S02.4.md) | — |
| [Original S02.5](../../PLAN/stages/S01-02-core.md#s025--istoric-undoredo) | [S02.5](../../tasks/S02.5.md) | [S06.6](../../tasks/S06.6.md) |
| [Original S02.6](../../PLAN/stages/S01-02-core.md#s026--clipboard-intern) | [S02.6](../../tasks/S02.6.md) | — |
| [Original S03.1](../../PLAN/stages/S03-04-editor.md#s031--resolver-de-fonturi) | [S03.1](../../tasks/S03.1.md) | [REM.8](../../tasks/REM.8.md) |
| [Original S03.2](../../PLAN/stages/S03-04-editor.md#s032--text-shaping-harfbuzz) | [S03.2](../../tasks/S03.2.md) | — |
| [Original S03.3](../../PLAN/stages/S03-04-editor.md#s033--compoziție-de-cluster--golden-tests-geometrice) | [S03.3](../../tasks/S03.3.md) | — |
| [Original S03.4](../../PLAN/stages/S03-04-editor.md#s034--rând-mixt-și-spațiere--golden-tests) | [S03.4](../../tasks/S03.4.md) | [S06.1](../../tasks/S06.1.md) |
| [Original S03.5](../../PLAN/stages/S03-04-editor.md#s035--preview-hit-test-și-randare-headless-png) | [S03.5](../../tasks/S03.5.md) | [S06.3](../../tasks/S06.3.md), [S07.4](../../tasks/S07.4.md) |
| [Original S04.1](../../PLAN/stages/S03-04-editor.md#s041--controller-de-input-și-caret) | [S04.1](../../tasks/S04.1.md) | — |
| [Original S04.2](../../PLAN/stages/S03-04-editor.md#s042--neume-mode) | [S04.2](../../tasks/S04.2.md) | — |
| [Original S04.3](../../PLAN/stages/S03-04-editor.md#s043--lyrics-mode) | [S04.3](../../tasks/S04.3.md) | [S06.5](../../tasks/S06.5.md) |
| [Original S04.4](../../PLAN/stages/S03-04-editor.md#s044--ison-mode) | [S04.4](../../tasks/S04.4.md) | — |
| [Original S04.5](../../PLAN/stages/S03-04-editor.md#s045--free-text-mode) | [S04.5](../../tasks/S04.5.md) | [S06.5](../../tasks/S06.5.md), [S07.1](../../tasks/S07.1.md) |
| [Original S04.6](../../PLAN/stages/S03-04-editor.md#s046--selecție-clipboard-și-ajustări) | [S04.6](../../tasks/S04.6.md) | [S06.5](../../tasks/S06.5.md) |
| [Original S05.1](../../PLAN/stages/S05-07-book-pdf.md#s051--serializare-versionată) | [S05.1](../../tasks/S05.1.md) | — |
| [Original S05.2](../../PLAN/stages/S05-07-book-pdf.md#s052--saveopensave-as) | [S05.2](../../tasks/S05.2.md) | — |
| [Original S05.3](../../PLAN/stages/S05-07-book-pdf.md#s053--migrații-și-validarea-arhivei) | [S05.3](../../tasks/S05.3.md) | — |
| [Original S05.4](../../PLAN/stages/S05-07-book-pdf.md#s054--autosave-și-recovery) | [S05.4](../../tasks/S05.4.md) | [REM.3](../../tasks/REM.3.md), [REM.4](../../tasks/REM.4.md), [REM.6](../../tasks/REM.6.md) |
| [Original S05.5](../../PLAN/stages/S05-07-book-pdf.md#s055--resurse-și-fonturi-lipsă) | [S05.5](../../tasks/S05.5.md) | [REM.6](../../tasks/REM.6.md), [S07.4](../../tasks/S07.4.md) |
| [Original S06.1](../../PLAN/stages/S05-07-book-pdf.md#s061--ruperea-rândurilor) | [S06.1](../../tasks/S06.1.md) | — |
| [Original S06.2](../../PLAN/stages/S05-07-book-pdf.md#s062--paginare-a4) | [S06.2](../../tasks/S06.2.md) | — |
| [Original S06.3](../../PLAN/stages/S05-07-book-pdf.md#s063--pagini-virtualizate) | [S06.3](../../tasks/S06.3.md) | — |
| [Original S06.4](../../PLAN/stages/S05-07-book-pdf.md#s064--reflow-incremental-și-anulare) | [S06.4](../../tasks/S06.4.md) | [S06.6](../../tasks/S06.6.md) |
| [Original S06.5](../../PLAN/stages/S05-07-book-pdf.md#s065--navigare-peste-rânduri-și-pagini) | [S06.5](../../tasks/S06.5.md) | — |
| [Original S07.1](../../PLAN/stages/S05-07-book-pdf.md#s071--stiluri-și-capitole) | [S07.1](../../tasks/S07.1.md) | — |
| [Original S07.2](../../PLAN/stages/S05-07-book-pdf.md#s072--decorații-și-pagină) | [S07.2](../../tasks/S07.2.md) | — |
| [Original S07.3](../../PLAN/stages/S05-07-book-pdf.md#s073--cuprins-opțional) | [S07.3](../../tasks/S07.3.md) | — |
| [Original S07.4](../../PLAN/stages/S05-07-book-pdf.md#s074--export-vectorial-pdf-glyph-uri-unificate) | [S07.4](../../tasks/S07.4.md) | — |
| [Original S07.5](../../PLAN/stages/S05-07-book-pdf.md#s075--verificare-de-carte) | [S07.5](../../tasks/S07.5.md) | — |
| [Original S08.1](../../PLAN/stages/S08-09-playback.md#s081--interpretare-minimă) | [S08.1](../../tasks/S08.1.md) | — |
| [Original S08.2](../../PLAN/stages/S08-09-playback.md#s082--sinteză-pcm-și-două-voci) | [S08.2](../../tasks/S08.2.md) | — |
| [Original S08.3](../../PLAN/stages/S08-09-playback.md#s083--transport-și-highlight) | [S08.3](../../tasks/S08.3.md) | — |
| [Original S08.4](../../PLAN/stages/S08-09-playback.md#s084--play-from-neume) | [S08.4](../../tasks/S08.4.md) | — |
| [Original S08.5](../../PLAN/stages/S08-09-playback.md#s085--dispozitive-și-editare-în-timpul-audiției) | [S08.5](../../tasks/S08.5.md) | — |
| [Original S09.1](../../PLAN/stages/S08-09-playback.md#s091--specificația-muzicală) | [S09.1](../../tasks/S09.1.md) | — |
| [Original S09.2](../../PLAN/stages/S08-09-playback.md#s092--profiluri-de-scară-și-stare) | [S09.2](../../tasks/S09.2.md) | — |
| [Original S09.3](../../PLAN/stages/S08-09-playback.md#s093--mărturii-și-ftorale) | [S09.3](../../tasks/S09.3.md) | — |
| [Original S09.4](../../PLAN/stages/S08-09-playback.md#s094--ritm-și-grupuri-compuse) | [S09.4](../../tasks/S09.4.md) | — |
| [Original S09.5](../../PLAN/stages/S08-09-playback.md#s095--acoperire-muzicală-și-seek) | [S09.5](../../tasks/S09.5.md) | — |
| [Original S10.1](../../PLAN/stages/S10-12-ai.md#s101--vizualizator-pdf) | [S10.1](../../tasks/S10.1.md) | — |
| [Original S10.2](../../PLAN/stages/S10-12-ai.md#s102--fotografii-și-snip-uri) | [S10.2](../../tasks/S10.2.md) | — |
| [Original S10.3](../../PLAN/stages/S10-12-ai.md#s103--coordonatele-selecției) | [S10.3](../../tasks/S10.3.md) | — |
| [Original S10.4](../../PLAN/stages/S10-12-ai.md#s104--pregătirea-imaginii) | [S10.4](../../tasks/S10.4.md) | — |
| [Original S10.5](../../PLAN/stages/S10-12-ai.md#s105--cererea-și-bookmarkul) | [S10.5](../../tasks/S10.5.md) | — |
| [Original S11.1](../../PLAN/stages/S10-12-ai.md#s111--dataset-și-protocol) | [S11.1](../../tasks/S11.1.md) | — |
| [Original S11.2](../../PLAN/stages/S10-12-ai.md#s112--ground-truth-structurat) | [S11.2](../../tasks/S11.2.md) | — |
| [Original S11.3](../../PLAN/stages/S10-12-ai.md#s113--baseline-multimodal) | [S11.3](../../tasks/S11.3.md) | — |
| [Original S11.4](../../PLAN/stages/S10-12-ai.md#s114--experiment-specializat-condițional) | [S11.4](../../tasks/S11.4.md) | — |
| [Original S11.5](../../PLAN/stages/S10-12-ai.md#s115--metrici-și-alegere) | [S11.5](../../tasks/S11.5.md) | — |
| [Original S11.6](../../PLAN/stages/S10-12-ai.md#s116--poarta-de-utilitate) | [S11.6](../../tasks/S11.6.md) | — |
| [Original S12.1](../../PLAN/stages/S10-12-ai.md#s121--joburi-de-transcriere) | [S12.1](../../tasks/S12.1.md) | — |
| [Original S12.2](../../PLAN/stages/S10-12-ai.md#s122--validare-în-straturi) | [S12.2](../../tasks/S12.2.md) | — |
| [Original S12.3](../../PLAN/stages/S10-12-ai.md#s123--preview-comparabil) | [S12.3](../../tasks/S12.3.md) | — |
| [Original S12.4](../../PLAN/stages/S10-12-ai.md#s124--inserare-atomică) | [S12.4](../../tasks/S12.4.md) | — |
| [Original S12.5](../../PLAN/stages/S10-12-ai.md#s125--distribuirea-providerului) | [S12.5](../../tasks/S12.5.md) | — |
| [Original S12.6](../../PLAN/stages/S10-12-ai.md#s126--flux-complet) | [S12.6](../../tasks/S12.6.md) | — |
| [Original S13.1](../../PLAN/stages/S13-14-release.md#s131--benchmark-reprezentativ) | [S13.1](../../tasks/S13.1.md) | — |
| [Original S13.2](../../PLAN/stages/S13-14-release.md#s132--optimizări-măsurate) | [S13.2](../../tasks/S13.2.md) | — |
| [Original S13.3](../../PLAN/stages/S13-14-release.md#s133--recuperare-și-concurență) | [S13.3](../../tasks/S13.3.md) | — |
| [Original S13.4](../../PLAN/stages/S13-14-release.md#s134--platforme-tastatură-și-accesibilitate) | [S13.4](../../tasks/S13.4.md) | — |
| [Original S13.5](../../PLAN/stages/S13-14-release.md#s135--pilot-cu-cărți-reale) | [S13.5](../../tasks/S13.5.md) | — |
| [Original S14.1](../../PLAN/stages/S13-14-release.md#s141--pachete-desktop) | [S14.1](../../tasks/S14.1.md) | — |
| [Original S14.2](../../PLAN/stages/S13-14-release.md#s142--semnare-și-distribuire) | [S14.2](../../tasks/S14.2.md) | — |
| [Original S14.3](../../PLAN/stages/S13-14-release.md#s143--testul-final-înghețat) | [S14.3](../../tasks/S14.3.md) | — |
| [Original S14.4](../../PLAN/stages/S13-14-release.md#s144--documentație-și-demonstrație) | [S14.4](../../tasks/S14.4.md) | — |
| [Original S14.5](../../PLAN/stages/S13-14-release.md#s145--release-candidate) | [S14.5](../../tasks/S14.5.md) | — |
