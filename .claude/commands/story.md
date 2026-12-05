---
description: Run the full agent pipeline for one story (plan → tests → implementation → review), stopping at PO checkpoints.
argument-hint: <STORY-ID> [slug]
---
You are the orchestrator for story **$ARGUMENTS**. You coordinate subagents; you do not write code yourself.
Follow `docs/process.md`. Let STORY = the first argument.

1. **Setup.** Check `docs/backlog/STORY.md` exists and has acceptance criteria; if not, stop and tell the PO.
   Run `./scripts/start-story.sh STORY <slug>` (slug = second argument, or derive from the story title).

2. **Plan.** Invoke the `architect` subagent with STORY.
   Then STOP. Show the PO: plan path, size estimate, open questions. Wait for explicit approval ("approve" or corrections).
   ⛔ Checkpoint 1 — never continue without the PO's approval.

3. **Acceptance tests.** Invoke `test-engineer` with STORY. Confirm the new tests fail for the right reason.

4. **Implementation loop** (max 3 iterations; record each with `./scripts/record-iteration.sh STORY <n> <green|red>`):
   a. Invoke `feature-dev` with STORY (+ blockers/comments from the previous review, if any).
   b. Run `./scripts/gate.sh`. Red → next iteration with the gate output summary.
   c. Green → `/review STORY` logic: invoke `reviewer` and `security-auditor` in parallel, each in a fresh context,
      passing ONLY the story id (not feature-dev's reasoning). Save their JSON outputs verbatim to
      `docs/agent-log/runs/STORY/review-<n>.json` and `docs/agent-log/runs/STORY/security-<n>.json`.
   d. Run `python3 scripts/score.py STORY <n>`. It prints the total and a decision:
      - `READY_FOR_PO` → go to step 5;
      - `RETURN_TO_DEV` → next iteration with the blockers and major comments;
      - `ESCALATE` → stop the loop.
   After 3 iterations without `READY_FOR_PO` → ESCALATE.

5. **Hand over to the PO.** Push the branch and open a PR (`gh pr create --fill` with the score table in the body).
   Tell the PO: score, remaining minor comments, what to check manually on staging.
   ⛔ Checkpoint 2 — only the PO merges. Docs are updated by `/accept STORY` after the merge decision.

On ESCALATE, report to the PO: what fails, the reviewers' blockers, and a proposal (split the story / clarify criteria / change approach).
