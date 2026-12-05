---
description: Build the agent process report (tokens, cost, iterations, first-pass acceptance, reviewer calibration).
---
Run `python3 scripts/metrics_report.py --out docs/agent-log/report.md` and show the PO the summary table
and the top 3 recurring CI failure / blocker themes. Suggest at most 2 concrete changes to `CLAUDE.md`
or agent definitions, each tied to a number in the report. Do not apply them without approval.
