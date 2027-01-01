# Decisions

<a id="adr-001"></a>
## ADR-001 Platform dependencies

**Accepted.** Existing project decision in [ADR 001](../adr/001-platform-dependencies.md). Follow repository package pins and verify deployment evidence when required. Revisit only when compatibility, licensing or release targets change.

<a id="adr-002"></a>
## ADR-002 Oversize line content

**Accepted.** User decision for S06. Keep an indivisible word, syllable or neume cluster intact on its own line and report overflow. Explicitly scaling would preserve the margin at the cost of changing editorial size. Keep natural geometry and stable caret anchors. Pagination continues. Real-book evidence may prompt a later user decision on editorial fitting.

<a id="adr-003"></a>
## ADR-003 Restricted fonts in exported PDF

**Accepted.** User decision. Block export with a diagnostic identifying affected fonts when embedding is disallowed and outline permission is unverified. An explicit profile switch and new preview remains a user action through ordinary editing. Outlines may be used only with verified permission and matching geometry. A failed gate leaves any prior PDF untouched. Author confirmed open-licensed rights for `ez-psaltica` (`allowRedistribution`, `allowDocumentEmbedding`, `allowPdfEmbedding`, `allowPdfOutlines` enabled in `ez-psaltica-v1.json`). See [REM.7](../../tasks/REM.7.md).

<a id="adr-004"></a>
## ADR-004 Recognition experiment data

**Accepted.** User decision. Keep private real reference pages and crops local. Online trials may use synthetic or explicitly published transfer-eligible crops only. Public availability alone does not establish transfer rights. Record eligibility, authorization/cost controls and sample provenance. Compare candidates on the common eligible subset and report separate local-only metrics to avoid extrapolating. Revisit if the user changes allowed data or the deployment terms.

<a id="adr-005"></a>
## ADR-005 Extended musical rules

**Partially Accepted (S09.1).** In [music-semantics.md](../music-semantics.md) and [ADR 002](../adr/002-extended-musical-semantics.md), the author approved: 1881 Patriarchal Committee 72-moria scales on a shared `Di/A4` reference plane (preserving `profile.minimal.diatonic.v1` 12-TET), held physical ison Hz across scale changes (`IsonScaleChangeBehavior.HoldPhysicalFrequency`), 12 standard fthoras (same-degree and parallagi), 6 single-cluster accidentals, check-only `Verification`/`Cadence` martyria roles, extended rhythmic/neighbor rules (including `hyporrhoe + gorgon = 1/2, 1/2, 1`, `argon = 1/2, 1/2, 2`, and user-prompted `korona` with minimum `1` beat), and ornamental-only quality signs (`QualityPlaybackPolicy.OrnamentalNoOp`). Pending author evidence: chroai (`fthora.zygos`, `fthora.kliton`, `fthora.spathi`), `time.diargon`, `tempo.agogi`, `neume.oligon_kentemata_hypsili`, and real score fixtures (`S00.1`).

<a id="adr-006"></a>
## ADR-006 Recognition provider and rollout

**Conditional (S11.5 recorded; S11.6 harness verified, `PendingHumanMeasurement`).** Measured comparison in [recognition-provider.md](../adr/recognition-provider.md) and [`s11.5-provider-comparison.md`](../../tools/recognition-lab/reports/s11.5-provider-comparison.md) recommends the offline `.NET 10` specialized local pipeline as the scoped default candidate, with online multimodal API kept optional/opt-in (BYOK, ADR-004 transfer-eligible only, pending truncation fix) and Python neural OMR deferred. The S11.6 paired alternating-order harness ([`UTILITY_PROTOCOL.md`](../../tools/recognition-lab/UTILITY_PROTOCOL.md), [`s11.6-utility-study.md`](../../tools/recognition-lab/reports/s11.6-utility-study.md)) is verified offline (`4/4` `.psbook` round-trip & GT projection exact), with human timing still `PendingHumanMeasurement` (`gatePassed = false`). `S12.5`/`S12.6` and `M4` remain blocked until the author completes timed trials (`>= 30%` median saved time) or explicitly approves a narrowed scope.

<a id="adr-007"></a>
## ADR-007 Release audience and Mac coverage

**Pending evidence.** Release owner determines public signed distribution versus local thesis demonstration. S14.1–S14.2 verify OS minimums, native assets, SDK-free installs and current signing requirements. Intel Mac remains conditional on a supported target and available hardware. This decision does not block S06.
