# Rental Platform — built by a team of AI agents

Long-term rental marketplace for Koh Phangan / Koh Samui, and an experiment in running software development
as a **Product Owner managing AI agents** with measurable quality.

## How it works

```
PO: story + acceptance criteria
  → architect (plan, ADR)          ── PO approves plan
  → test-engineer (failing acceptance tests)
  → feature-dev (implementation) ⟲ local gate, max 3 iterations
  → reviewer + security-auditor (rubric score 0–100, read-only, fresh context)
  → score ≥ 85, no blockers → PR   ── PO checks staging, merges
  → docs-writer
```

- **Agents:** `.claude/agents/` · **pipeline commands:** `/story`, `/review`, `/accept`, `/metrics` in `.claude/commands/`
- **Rules for agents:** `CLAUDE.md` (+ one per module)
- **Quality:** hard CI gate → weighted rubric score → process metrics; see `docs/quality-rubric.md`
- **Guardrails:** permissions in `.claude/settings.json`, `scripts/hooks/guard.py` (agents cannot edit the
  harness that measures them, push to main, or commit secrets), CODEOWNERS
- **Observability:** hooks log every tool call, subagent tokens and loop alerts; ledger of iterations, scores and
  PO decisions; weekly report. See `docs/observability.md`
- **Process & roles:** `docs/process.md`

## Stack
.NET 10 LTS · ASP.NET Core (minimal APIs, Identity, SignalR) · EF Core + PostgreSQL · modular monolith (ADR-001) ·
Next.js 16 + MapLibre · GitHub Actions

Modules: **Identity** (accounts, profiles), **Listings** (listings, photos, search, favorites, fraud rules),
**Messaging** (chat, viewings, notifications), **Moderation** (reports, moderator decisions).
They talk only through `*.Contracts`; NetArchTest enforces it.

## Run locally
Requirements: .NET 10 SDK, Docker, Node 22.

```bash
docker compose up -d                                   # PostgreSQL on :5432
dotnet user-secrets set ConnectionStrings:Default \
  "Host=localhost;Database=rental;Username=postgres;Password=postgres" --project src/Api
dotnet run --project src/Api                          # http://localhost:5000, Development, migrates on start
npm --prefix src/Web ci && npm --prefix src/Web run dev      # http://localhost:3000
```

Without SMTP settings, emails (confirmation links) are written to the API log. Moderators: add their emails to
`Identity:ModeratorEmails` and restart. API reference: `docs/api.md`.

## Development harness
Requirements: Python 3.9+, git, `gh` CLI, Claude Code. Optional: `pip install diff-cover`, gitleaks.

```bash
dotnet tool restore
./scripts/gate.sh                       # must print GATE GREEN
claude                                  # then: /story <ID> <slug>
```

GitHub: protect `main` (require PR, status checks `build-test`, `migrations`, `secrets`, `pr-size`,
`commit-trailers`, code-owner review) and put your username into `.github/CODEOWNERS`.

## Metrics
`python3 scripts/metrics_report.py` — first-pass acceptance, iterations, tokens per story/agent,
gate failures, blocker themes, reviewer calibration against the PO's own scores.
