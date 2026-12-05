# Quality rubric

Machine-readable weights and thresholds: `quality-rubric.json` (used by `scripts/score.py`).
Protected file — only the PO changes it.

## Level 1 — hard gate (CI, any failure blocks the PR)

Format check · build with warnings as errors (.NET analyzers, `latest-recommended`) · all tests green
(unit, integration, architecture) · ≥ 80 % coverage of changed lines (diff-cover) · no vulnerable packages ·
no secrets (gitleaks) · migrations apply to an empty DB and roll back · PR ≤ 400 changed lines ·
every commit has `Story:` and `Agent:` trailers.

## Level 2 — score 0–100

Each criterion is scored 0–10, multiplied by its weight / 10. Anchors:

| Criterion (weight) | 10 | 7 | 4 | 0 |
| --- | --- | --- | --- | --- |
| **acceptance** (30) | every criterion met and proven by a test | all met, one weakly tested | one criterion partially met | a criterion not met |
| **correctness** (20) | edge cases, errors, concurrency handled | minor edge case missing | realistic input breaks it | wrong result or data loss |
| **architecture** (15) | fits plan, layers, module boundaries, ADRs | small leak (logic in endpoint) | wrong layer for core logic | boundary broken (also a CI failure) |
| **tests** (15) | behaviour-focused, meaningful names, edge cases; blended 50/50 with mutation score when available | happy path + main failures | tests mirror implementation | tests do not test the criteria |
| **readability** (10) | obvious to a new reader, small methods | a few unclear names | hard to follow | unreviewable |
| **security** (10) | authz on every endpoint, ownership checked, input validated | low finding | medium finding | high/critical finding (also a blocker) |

**Blockers** (any one returns the PR regardless of score): unmet acceptance criterion, data loss risk,
broken module boundary, a test that does not test its criterion, high/critical security finding.

**Decision:** ≥ 85 and no blockers → PO review · 70–84 or blockers → back to feature-dev ·
< 70, or 3rd iteration without passing → escalate to the PO (split or clarify the story).

## Level 3 — process metrics (weekly, `/metrics`)

First-pass acceptance · iterations per story · tokens and cost per story and per agent · top gate failures ·
recurring blocker themes · loop alerts · guard blocks · reviewer calibration.

**Calibration:** for at least 1 in 5 stories the PO scores the PR independently with this rubric
(`/accept <ID> accept <score>`). A mean gap above 15 points means the rubric or the reviewer prompt needs work.
