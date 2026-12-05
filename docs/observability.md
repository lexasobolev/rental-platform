# Observability of the agents

Three sources, joined by the story id (taken from the branch name `feat/<ID>-...` and commit trailers):

| Source | What | Where |
| --- | --- | --- |
| Hooks (`scripts/hooks/log_event.py`) | every tool call, subagent invocations, tokens per subagent and per session, loop alerts | `.agent-log/events/YYYY-MM.jsonl` (local, git-ignored) |
| Guard (`scripts/hooks/guard.py`) | blocked actions with reasons | same files, `event: guard_block` |
| Ledger (scripts) | story started, iterations + failed gate step, scores, PO decisions, token roll-up at `/accept` | `docs/agent-log/stories.jsonl` (committed) |

Report: `python3 scripts/metrics_report.py --out docs/agent-log/report.md` (or `/metrics`).
CI runs it weekly from the committed ledger (`.github/workflows/agent-metrics.yml`).

**Token accounting.** Main session = latest Stop snapshot per session (non-subagent messages).
Subagents: exact when Claude Code passes `agent_transcript_path` to SubagentStop; otherwise the hook records
cumulative sidechain usage and the report attributes the difference between consecutive records
(marked `exact: false`). Cost is calculated only if you fill `scripts/pricing.json`.

**Loop alert.** The same Bash command run 4 times in one session → the hook returns a warning to the agent
and logs `loop_alert`.

## Optional: OpenTelemetry → Grafana

Claude Code can export its own metrics/events via OpenTelemetry. Copy
`.claude/settings.local.example.json` to `.claude/settings.local.json`, point
`OTEL_EXPORTER_OTLP_ENDPOINT` at a collector (e.g. Grafana Alloy → Grafana Cloud free tier), and check the
"Monitoring" page of the Claude Code docs for the current list of variables and metric names.
Suggested dashboard: tokens/cost per story and agent, iterations, first-pass acceptance, top gate failures,
guard blocks; alerts on story token budget exceeded and on loop alerts.
