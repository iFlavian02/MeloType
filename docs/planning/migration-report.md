# ByzWrite planning migration report

## Outcome

The source baseline is `b50674a`. S00–S05 remain the implemented baseline, with original evidence gaps explicitly recorded. S06–S14 remain pending. The first implementation prompt is **Implement S06.1 following PLAN.md.**

The root index routes by task ID to 15 stages and remediation. GEMINI.md now uses the same routing. The migration preserves all 79 original IDs, adds S06.6 for async publication, and gives eight evidence or repair gaps independent task IDs. Original Romanian planning files remain the detailed record. The English execution package references their precise requirements, non-goals, edge cases and evidence. [Coverage matrix](acceptance-criteria.md)

## Code and evidence discrepancies

| Finding | Evidence and consequence | Owner |
| --- | --- | --- |
| The reported S00 baseline includes incomplete evidence | Source corpus is a scaffold. Status records S00.1 in progress and S00.3 blocked. The Windows mixed-row/PDF, input and audio probe evidence is retained. The whole M0 cannot be claimed from that evidence. | [REM.1](../../tasks/REM.1.md), [REM.2](../../tasks/REM.2.md), [REM.6](../../tasks/REM.6.md) |
| The original architecture describes interfaces that are only partly wired | MainViewModel.RefreshLineLayout calls SingleLineLayoutEngine synchronously for the active paragraph. ILayoutEngine and LayoutSnapshot exist. EditorSession provides job cancellation and revision checks, but no production async page publication caller was found. | [S06.1](../../tasks/S06.1.md), [S06.2](../../tasks/S06.2.md), [S06.6](../../tasks/S06.6.md) |
| Font enumeration lacks a desktop entry point | IFontResolver.GetAvailableMusicFontProfiles exists and filters by compatibility. No corresponding profile picker or text-face selector appeared in the inspected editor UI. | [REM.8](../../tasks/REM.8.md) |
| Book types exist ahead of their behavior | PageSettings already serializes odd/even margins and page furniture. ChapterBreakBlock, TocBlock and StartNewChantOperation exist. ParagraphStyle has alignment, but the inspected row engine and editor style path do not use it. Reuse these types and add missing behavior in S07. | [S07.1](../../tasks/S07.1.md), [S07.2](../../tasks/S07.2.md), [S07.3](../../tasks/S07.3.md) |
| PDF and backend probe success are narrower than production functionality | MainViewModel.ExportPdf reports resource preflight only. DI registers PDF/audio/recognition runtime discovery services. The target exporter, rasterizer, audio stream and recognition provider workflows remain pending. Probe PDF success also does not grant EZ embedding or redistribution rights. | [S07.4](../../tasks/S07.4.md), [S08.2](../../tasks/S08.2.md), [S10.1](../../tasks/S10.1.md), [S12.5](../../tasks/S12.5.md), [REM.7](../../tasks/REM.7.md) |
| Desktop boundary rules are under-enforced | NetArchTest checks Views and ViewModels for Infrastructure references. The allowed composition namespace also contains SkiaLinePreviewPainter, which invokes the Infrastructure renderer. Inspected Controls have Skia use but no direct Infrastructure imports. Document the existing composition adapter allowance and test the broader rule. | [REM.5](../../tasks/REM.5.md) |
| Recovery regression is reproducible | LocalRecoveryStoreTests expects NewerThanOriginal and gets SupersededByNewerManualSave. The test sets the recovery clock to a fixed December 2026 timestamp relative to a project store using live UTC. Qualifying order is time-dependent. Investigate fixture ordering before changing production semantics. | [REM.3](../../tasks/REM.3.md) |
| Recovery generation replacement spans two file commits | LocalRecoveryStore replaces recovery package, then metadata. A fault injection test between these operations is needed to determine pairing behavior after interruption. Keep existing manual-save protection. | [REM.4](../../tasks/REM.4.md) |
| Headless and real-platform verification differ | CI config includes Windows and Mac, but historical notes leave remote Mac CI and real Mac UI/device checks open. No Mac access was used during this migration. | [REM.6](../../tasks/REM.6.md), [S07.5](../../tasks/S07.5.md), [S08.5](../../tasks/S08.5.md), [S13.4](../../tasks/S13.4.md) |

## Priorities

- **P0.** Recover a trustworthy green integration baseline with [REM.3](../../tasks/REM.3.md). S06.1 can proceed with focused layout checks.
- **P1.** Resolve recovery interruption evidence, author fixtures and early AI probe, Mac proof, font selection and font rights when the corresponding inputs become available. [Remediation stage](../../plans/REM.md)
- **P2.** Strengthen the existing architecture guard with [REM.5](../../tasks/REM.5.md).

## Decisions and sequencing

The user chose intact oversized items with a diagnostic, blocking PDF export when affected fonts lack embedding or verified outline permission, and keeping private recognition references local with online trials limited to eligible synthetic or explicitly published crops. The ADRs record the tradeoffs and pass conditions. Architectural choices still dependent on data or access include author-approved extended music, provider adoption and signing audience. [Decisions](decisions.md)

Viewport drawing and incremental computation branch from full pagination. S06.6 installs guarded publication before S06.5 switches the live editor. Basic playback and import can proceed independently of full book export or advanced tuning once their stated prerequisites exist. The complete AI journey depends on book export and playback. The release gate requires both music and recognition evidence.

## Verification

- Windows .NET SDK 10.0.400 Release build passed with zero warnings and errors.
- Release tests produced 198 passing Unit, 45 passing and one failing Integration, and 23 passing Desktop tests. Focused retry reproduced the same recovery freshness assertion.
- Plan validation covers path/anchor resolution, task and stage uniqueness, prerequisite acyclicity, coverage of original IDs, requirements, cases and milestones, and fresh-session walks from S06.1 and S06.6. No native Mac interaction, recognition run, or package release was performed for this planning migration.
