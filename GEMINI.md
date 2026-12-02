# GEMINI.md — ByzWrite Project Instructions

## 1. Identity & Stack
- **Project:** `ByzWrite` — cross-platform (Windows/macOS) Byzantine music & document editor (.NET 10 LTS, Avalonia UI, C#).
- **Root Namespace:** `ByzWrite` (frozen; never use placeholder names).
- **Shell:** POSIX (`bash`/`zsh`). Keep commands concise; avoid noisy output.

## 2. Context Routing (Token-Efficient)
**NEVER read the entire `PLAN/` directory.** Load only what the active step requires:
1. Start every task by reading `PLAN/status.md` + the single relevant `PLAN/stages/S*.md` file.
2. Consult `PLAN/README.md` only if unsure which spec file applies.
3. Load spec files strictly on demand:
   - Solution structure / DI / boundaries → `PLAN/architecture.md`
   - Document types / `MusicSection` / fonts → `PLAN/domain-model.md`
   - Interfaces / Layout / Audio / AI / `.psbook` → `PLAN/contracts.md`
   - `EditorSession` / Caret / `Backspace` / `Paste` / `Undo` → `PLAN/edge-cases.md`
   - Requirements (`R01–R15`) / Milestones (`M0–M5`) → `PLAN/acceptance-criteria.md`

## 3. `agy` Orchestrator Routing (`Neon` vs `Hydrogen`)
- **Orchestrator:** Break work into a single step/substep (`Sxx.y` or `Sxx.ya`). Create/read `docs/tasks/<ID>.md` before coding. Pass only exact file paths and relevant contract excerpts to subagents.
- **Route to `Neon` (High-Reasoning):**
  - Writing `docs/tasks/<ID>.md` specs & ADRs (`docs/adr/`).
  - Architecture boundaries, `ByzWrite.Core` invariants, `Layout` algorithms, concurrency/reflow cancellation, `EditorSession` edge cases (`EC01–EC16`).
  - Root-cause debugging of non-trivial failures and final diff/contract review before marking `done`.
- **Route to `Hydrogen` (Fast Execution):**
  - Scoped implementation from an approved `docs/tasks/<ID>.md`.
  - Writing/extending unit tests, golden test fixtures, XAML/ViewModel wiring, resource strings.
  - Running `dotnet build` / `dotnet test`, updating `PLAN/status.md`, and summarizing verification output.

## 4. Hard Architectural Invariants
- **Strict Immutability:** `DocumentSnapshot`, `LayoutSnapshot`, `PerformanceTimeline`, and all `ByzWrite.Core` model types MUST be `sealed record` / `readonly record struct` using `ImmutableArray<T>` or `ImmutableList<T>`. No mutable collections in domain models.
- **Unified Error Handling:** Use `Result<T, Diagnostic>` (or `ImmutableArray<Diagnostic>`) for domain, validation, parsing, and I/O failures. Do not throw exceptions for expected flows or return `null` as an error signal.
- **Layer Boundaries (enforced by `NetArchTest`):**
  - `ByzWrite.Core` → .NET BCL only (zero UI, PDF, HTTP, AI, or audio refs).
  - `ByzWrite.Application`, `ByzWrite.Layout`, `ByzWrite.Playback` → `Core` only.
  - `ByzWrite.Infrastructure` → `Core`, `Application`, `Layout`, `Playback`.
  - `ByzWrite.Desktop` → `Application`, `Layout`, `Playback` (`Infrastructure` only in composition root).
- **Unified Shaping (Editor = PDF):** `ITextShaper` (HarfBuzz) resolves glyph IDs and positions in `pt` (`1 pt = 1/72 in`). `IPdfExporter` draws those exact glyph IDs/positions without re-shaping raw text.
- **Visual/Layout Verification (`Stage 03+`):** Layout changes require deterministic JSON geometric golden tests (bounding boxes + collision checks) and headless PNG diff tests where specified.

## 5. Anti-Drift & Execution Rules
1. **Single-Step Scope:** Implement only the active step/substep. No unrequested refactors in adjacent modules.
2. **Never Weaken Tests:** Do not delete, skip, or relax existing tests/assertions to make a task pass.
3. **No Incomplete Production Code:** Zero `// TODO`, `NotImplementedException`, or stubs in production projects. Fakes/stubs belong strictly in `tests/`.
4. **No Silent Spec Changes:** Never alter file formats (`.psbook`), JSON schemas, or semantic contracts silently. Record architectural changes in `docs/adr/`.
5. **Atomic Commits:** One verified substep = one clean commit.
6. **Definition of Done:** A step is marked `done` in `PLAN/status.md` ONLY after all acceptance criteria pass and `dotnet build` + relevant `dotnet test` succeed.

## 6. Standard Verification Commands
```bash
dotnet restore
dotnet build --no-restore
dotnet test --no-build --filter "FullyQualifiedName~ByzWrite.UnitTests"
dotnet test --no-build --filter "FullyQualifiedName~ByzWrite.IntegrationTests"