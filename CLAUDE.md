# Rental Platform — project context for agents

Long-term rental marketplace for Koh Phangan / Koh Samui (expats, 1+ month stays).
Built by AI agents under a human Product Owner (PO). Read `docs/process.md` once per session.

## Architecture
- Modular monolith, ASP.NET Core (.NET 10 LTS), Clean Architecture + CQRS.
- Modules live in `src/Modules/<Name>/` as projects `<Name>.Contracts`, `<Name>.Domain`, `<Name>.Application`,
  `<Name>.Infrastructure`. Each module has its own `CLAUDE.md` — read it before touching the module.
- Shared building blocks (Result type etc.): `src/SharedKernel`. Keep it tiny.
- Modules talk to each other ONLY through `<Name>.Contracts` (public interfaces / integration events).
- A new module must be registered in `tests/Architecture/.../ModuleBoundaryTests.Modules` — that file is
  protected, so the plan must ask the PO to do it.
  Never reference another module's Domain, Application or Infrastructure. Enforced by `tests/Architecture`.
- PostgreSQL (EF Core, Npgsql). MVP: search on Postgres, photos on local disk (see ADR-002, ADR-005). Web: Next.js in `src/Web`.
- Architectural decisions are in `docs/adr/`. Do not contradict an accepted ADR; propose a new one instead.

## Commands (always use these wrappers — they keep output short)
- Build: `./scripts/build.sh`
- Tests: `./scripts/test.sh` (all) · `./scripts/test.sh Listings` (filter by name)
- Full local gate (same as CI): `./scripts/gate.sh`
- Mutation testing (slow, optional): `./scripts/mutation.sh tests/Unit/<Name>.Tests/<Name>.Tests.csproj`
- Migration: `dotnet ef migrations add <Name> --project src/Modules/<M>/<M>.Infrastructure --startup-project src/Api`
- Never run raw `dotnet test` without the wrapper: its output wastes context.

## Rules
- One story = one branch `feat/<STORY-ID>-<slug>` (e.g. `feat/E3-1-create-listing`). Start with `./scripts/start-story.sh E3-1 create-listing`.
- Every commit message ends with trailers:
  ```
  Story: E3-1
  Agent: feature-dev
  ```
- Never push to `main`, never merge PRs, never touch production config or secrets. Only the PO merges.
- Max PR size: 400 changed lines (excluding generated migrations). Bigger → stop and ask the PO to split the story.
- Tests describe behaviour from the story's acceptance criteria, not implementation details.
- No new NuGet/npm package without stating why in the PR description.
- Warnings are errors. Do not suppress analyzers (`#pragma warning disable`, `[SuppressMessage]`) without a comment explaining why.
- Database changes: EF Core migration + it must apply on an empty DB and roll back.

## Do not read (large, useless for reasoning)
`**/bin/**`, `**/obj/**`, `**/node_modules/**`, `**/*ModelSnapshot.cs`, `**/Migrations/*.Designer.cs`, lock files.

## Where things are
- Stories with acceptance criteria: `docs/backlog/<STORY-ID>.md`
- Quality rubric used by the reviewer: `docs/quality-rubric.md`
- Agent activity log (written by hooks, do not edit by hand): `docs/agent-log/`
