---
description: Re-run review and security audit for a story branch and compute the quality score.
argument-hint: <STORY-ID>
---
For story $ARGUMENTS:
1. Run `./scripts/gate.sh`. If red, stop and show the summary — reviews are only run on a green gate.
2. Find the next iteration number n: count `docs/agent-log/runs/$ARGUMENTS/review-*.json` + 1.
3. Invoke `reviewer` and `security-auditor` in parallel, passing only the story id.
   Save their JSON verbatim to `docs/agent-log/runs/$ARGUMENTS/review-<n>.json` and `security-<n>.json`.
4. Run `python3 scripts/score.py $ARGUMENTS <n>` and show the PO the result table and decision.
