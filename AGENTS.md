# ByzWrite repository instructions

@C:\Users\ilief\.codex\RTK.md

- For planned work, route through [PLAN.md](PLAN.md) and load only the active stage, task and references. Historical task notes live in `docs/tasks/`.
- Preserve unrelated edits. Use the current branch. Keep diffs scoped to one verified task per commit. Commit, push, switch branches and merge only when requested.
- Keep the `ByzWrite` root namespace, dependency limits, immutable snapshots and diagnostic-based failure conventions. Reuse existing contracts, adapters and test fixtures.
- Preserve existing assertions and test coverage. Production code must contain real behavior, with fakes kept in test projects. Record architectural or public contract changes in `docs/adr/`.
- From the repository root, restore with `dotnet restore ByzWrite.sln`. Build with `dotnet build ByzWrite.sln -c Release --no-restore`. Run all suites with `dotnet test ByzWrite.sln -c Release --no-build`. Focus with the test project path and `--filter FullyQualifiedName~ClassName`. Use the same build configuration for both commands.
- The build enforces `.editorconfig` rules and treats diagnostics configured as warnings as errors. Use the stage gate for platform and manual checks. Report exact failures and evidence still pending.
- Maintain operation IDs and sanitized diagnostics. Keep keys, private score data and raw document text out of logs.
