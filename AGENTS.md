# ByzWrite repository instructions

@C:\Users\ilief\.codex\RTK.md

- For planned work, route through [PLAN.md](PLAN.md) and load only the active stage, task and references. Historical task notes live in `docs/tasks/`.
- For expanding Neume Mode menus and combinations before S12, read [neume-menus-expansion.md](docs/tasks/neume-menus-expansion.md).
- Preserve unrelated edits. Use the current branch. Keep diffs scoped to one verified task per commit. Commit, push, switch branches and merge only when requested.
- Keep the `ByzWrite` root namespace, dependency limits, immutable snapshots and diagnostic-based failure conventions. Reuse existing contracts, adapters and test fixtures.
- Preserve existing assertions and test coverage. Production code must contain real behavior, with fakes kept in test projects. Record architectural or public contract changes in `docs/adr/`.
- From the repository root, restore with `dotnet restore ByzWrite.sln`. Build with `dotnet build ByzWrite.sln -c Release --no-restore`. Run all suites with `dotnet test ByzWrite.sln -c Release --no-build`. Focus with the test project path and `--filter FullyQualifiedName~ClassName`. Use the same build configuration for both commands.
- The build enforces `.editorconfig` rules and treats diagnostics configured as warnings as errors. Use the stage gate for platform and manual checks. Report exact failures and evidence still pending.
- Maintain operation IDs and sanitized diagnostics. Keep keys, private score data and raw document text out of logs.
- Do not call online AI APIs, read `.env`, or use `GEMINI_API_KEY` / `OPENAI_API_KEY` during runs. Recognition will use a user-trained local ML model later; keep `ITranscriptionProvider` offline-only and use saved reports or fakes for development.

## Byzantine Music Theory (Domain)
When working on the parser, playback, rendering, or music validation, read only the relevant file from `MUSIC_THEORY/`:
- Index / general rules: `MUSIC_THEORY/00_byzwrite_index.md`
- Semiography & core principles: `MUSIC_THEORY/01_semiografie_si_principii.md`
- Intervals, combination, support, syllabification: `MUSIC_THEORY/02_semne_vocalice.md`
- Durations, subdivisions, rests, tempo/tact: `MUSIC_THEORY/03_semne_timporale_si_ritm.md`
- Ornaments / audio playback: `MUSIC_THEORY/04_ornamente_consonante.md`
- Ftorai, accidentals, martyriai: `MUSIC_THEORY/05_ftorale_si_marturii.md`
- Scales, genera, octave divisions (68/22/72/12): `MUSIC_THEORY/06_sisteme_genuri_scari.md`
- Rules per tone/mode (I–VIII) & cadences: `MUSIC_THEORY/07_glasuri_1_8.md`
- Ison & modulation: `MUSIC_THEORY/08_ison_si_modulatie.md`

