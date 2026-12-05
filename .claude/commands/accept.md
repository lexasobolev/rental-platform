---
description: PO decision on a story PR. Records accept/reject with the PO's own score, then updates docs on accept.
argument-hint: <STORY-ID> <accept|reject> [po-score 0-100] [reason]
---
Arguments: $ARGUMENTS

1. Run `python3 scripts/po-decision.py $ARGUMENTS`. This appends the PO decision to `docs/agent-log/stories.jsonl`
   (and the PO's own score, used to calibrate the reviewer). Show its output.
2. On `accept`: invoke `docs-writer` with the story id, then remind the PO to merge the PR.
3. On `reject`: summarize the reason as a new item in `docs/backlog/<STORY-ID>.md` under `## Rework` and stop.
