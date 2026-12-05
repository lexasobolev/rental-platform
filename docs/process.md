# Development process: a human PO and a team of AI agents

## Roles

| Agent | Responsible for | Writes to | Model |
| --- | --- | --- | --- |
| orchestrator (main session, `/story`) | runs the pipeline, never writes code | ledger via scripts | strongest |
| `architect` | plan + ADRs | `docs/plans/`, `docs/adr/` | opus |
| `test-engineer` | acceptance/integration tests from criteria, before code | `tests/` | sonnet |
| `feature-dev` | vertical-slice implementation (module + UI) | `src/` | sonnet |
| `reviewer` | rubric score, read-only, fresh context | — | opus |
| `security-auditor` | security score, read-only | — | opus |
| `docs-writer` | changelog, API list, ADR status | `docs/`, `CHANGELOG.md` | haiku |
| **PO (human)** | criteria, plan approval, acceptance, merge | everything | — |

Separation that matters: the agent that writes code does not write the acceptance tests and does not grade itself.
Backend and frontend are one agent on purpose (stories are vertical slices). Split `feature-dev` only if metrics
show convention mix-ups between stacks or stories grow large.

## Flow of one story

1. PO writes `docs/backlog/<ID>.md` from `_template.md`.
2. `/story <ID> <slug>` → architect plan. **Checkpoint 1: PO approves the plan.**
3. test-engineer commits failing acceptance tests.
4. feature-dev implements → `./scripts/gate.sh` (max 3 iterations, each recorded).
5. reviewer + security-auditor in parallel → `scripts/score.py`:
   ≥ 85 and no blockers → PO; 70–84 or blockers → back to step 4; < 70 or 3rd iteration → escalate.
6. PR opened. **Checkpoint 2: PO checks staging and merges.** `/accept <ID> accept [po-score]`.
7. docs-writer updates docs. Weekly: `/metrics`.

## What protects the process

- `.claude/settings.json` — permissions (no prod, no push to main, no reading build output or secrets).
- `scripts/hooks/guard.py` — blocks dangerous commands, secrets in code, and any edit of the harness
  (rubric, CI, scripts, agent definitions, architecture tests). Agents cannot change how they are measured.
- `CODEOWNERS` + branch protection — harness changes need the PO's review on GitHub too.
- CI quality gate — see `docs/quality-rubric.md`, level 1.

## Improving the process

Every agent mistake becomes either a rule in `CLAUDE.md` / a module `CLAUDE.md`, or an automated check.
Change the harness only with data from `/metrics`, and note the change in `docs/agent-log/changes.md`
(date, change, the metric you expect to move) so the effect can be checked later.
