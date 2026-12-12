# Decisions

<a id="adr-001"></a>
## ADR-001 Platform dependencies

**Accepted.** Existing project decision in [ADR 001](../adr/001-platform-dependencies.md). Follow repository package pins and verify deployment evidence when required. Revisit only when compatibility, licensing or release targets change.

<a id="adr-002"></a>
## ADR-002 Oversize line content

**Accepted.** User decision for S06. Keep an indivisible word, syllable or neume cluster intact on its own line and report overflow. Explicitly scaling would preserve the margin at the cost of changing editorial size. Keep natural geometry and stable caret anchors. Pagination continues. Real-book evidence may prompt a later user decision on editorial fitting.

<a id="adr-003"></a>
## ADR-003 Restricted fonts in exported PDF

**Accepted.** User decision. Block export with a diagnostic identifying affected fonts when embedding is disallowed and outline permission is unverified. An explicit profile switch and new preview remains a user action through ordinary editing. Outlines may be used only with verified permission and matching geometry. A failed gate leaves any prior PDF untouched. EZ permission remains open. See [REM.7](../../tasks/REM.7.md).

<a id="adr-004"></a>
## ADR-004 Recognition experiment data

**Accepted.** User decision. Keep private real reference pages and crops local. Online trials may use synthetic or explicitly published transfer-eligible crops only. Public availability alone does not establish transfer rights. Record eligibility, authorization/cost controls and sample provenance. Compare candidates on the common eligible subset and report separate local-only metrics to avoid extrapolating. Revisit if the user changes allowed data or the deployment terms.

<a id="adr-005"></a>
## ADR-005 Extended musical rules

**Pending evidence.** The author approves examples, tuning, interpretive variants and ison behavior in S09.1. Use the simplified profile while extended rules are open. Different supported interpretations can become profiles only with a documented need and verified examples.

<a id="adr-006"></a>
## ADR-006 Recognition provider and rollout

**Pending evidence.** Compare online baseline and local/specialized options on comparable data for correctness, correction time, cost, privacy and packaging. S11.5 records the decision in the provider ADR. S11.6 tests utility and requires an approved scope before production packaging or claiming M4. A restricted pilot or research continuation remains available if utility falls short.

<a id="adr-007"></a>
## ADR-007 Release audience and Mac coverage

**Pending evidence.** Release owner determines public signed distribution versus local thesis demonstration. S14.1–S14.2 verify OS minimums, native assets, SDK-free installs and current signing requirements. Intel Mac remains conditional on a supported target and available hardware. This decision does not block S06.
