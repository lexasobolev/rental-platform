#!/usr/bin/env python3
"""Agent process report.

Usage: python3 scripts/metrics_report.py [--out docs/agent-log/report.md]

Sources: docs/agent-log/stories.jsonl (committed ledger) and, when present locally,
.agent-log/events/*.jsonl (raw hook events: tokens per agent, loops, guard blocks).
In CI only the ledger exists; token totals then come from the 'usage' records written by /accept.
"""
from __future__ import annotations

import argparse
import json
import sys
from collections import Counter, defaultdict
from pathlib import Path
from statistics import mean

sys.path.insert(0, str(Path(__file__).resolve().parent))
from harness_lib import ledger_path, now_iso, project_dir, read_jsonl  # noqa: E402
from usage import estimate_cost, load_events, total_tokens, usage_by_story_and_agent  # noqa: E402


def pct(a: int, b: int) -> str:
    return f"{round(100 * a / b)}%" if b else "—"


def fmt_int(v) -> str:
    return f"{v:,}" if isinstance(v, int) else "—"


def build(root: Path) -> str:
    led = read_jsonl(ledger_path(root))
    events = load_events(root)
    pricing_path = root / "scripts" / "pricing.json"
    pricing = json.loads(pricing_path.read_text()) if pricing_path.exists() else {}

    stories: dict[str, dict] = defaultdict(lambda: {"iterations": [], "scores": [], "decision": None,
                                                     "po_score": None, "usage": None})
    gate_failures: Counter = Counter()
    blocker_words: Counter = Counter()
    for e in led:
        s = stories[e["story"]]
        ev = e.get("event")
        if ev == "iteration":
            s["iterations"].append(e)
            if e.get("gate") == "red" and e.get("failed_step"):
                gate_failures[e["failed_step"]] += 1
        elif ev == "scored":
            s["scores"].append(e)
            for issue in e.get("blocker_issues") or []:
                blocker_words[" ".join(issue.lower().split()[:5])] += 1
        elif ev == "po_decision":
            s["decision"], s["po_score"] = e["decision"], e.get("po_score")
            s["agent_score_at_decision"] = e.get("agent_score")
        elif ev == "usage":
            s["usage"] = e.get("by_agent")

    live_usage = usage_by_story_and_agent(events) if events else {}

    rows, first_pass, decided, iters_all, tokens_all, gaps = [], 0, 0, [], [], []
    per_agent: dict[str, int] = defaultdict(int)
    for sid in sorted(stories):
        s = stories[sid]
        usage = s["usage"] or live_usage.get(sid) or {}
        tok = sum(total_tokens(t) for t in usage.values()) if usage else None
        for agent, t in usage.items():
            per_agent[agent] += total_tokens(t)
        cost = None
        if usage and pricing:
            costs = []
            for agent, t in usage.items():
                fam = pricing.get("agent_default_model", {}).get(agent, "sonnet")
                costs.append(estimate_cost(t, pricing.get(fam)))
            cost = round(sum(costs), 2) if all(c is not None for c in costs) else None
        n_iter = max([e.get("n", 0) for e in s["iterations"]] + [e.get("iteration", 0) for e in s["scores"]] + [0])
        final = s["scores"][-1] if s["scores"] else None
        if s["decision"]:
            decided += 1
            if s["decision"] == "accept" and n_iter <= 1:
                first_pass += 1
        if n_iter:
            iters_all.append(n_iter)
        if tok:
            tokens_all.append(tok)
        if s["po_score"] is not None and s.get("agent_score_at_decision") is not None:
            gaps.append(abs(s["po_score"] - s["agent_score_at_decision"]))
        rows.append(f"| {sid} | {n_iter or '—'} | {final['total'] if final else '—'} | "
                    f"{final['decision'] if final else '—'} | {s['decision'] or '—'} | "
                    f"{s['po_score'] if s['po_score'] is not None else '—'} | {fmt_int(tok)} | "
                    f"{cost if cost is not None else '—'} |")

    loops = [e for e in events if e.get("event") == "loop_alert"]
    blocks = [e for e in events if e.get("event") == "guard_block"]
    tool_calls = [e for e in events if e.get("event") == "tool"]
    failed_tools = [e for e in tool_calls if not e.get("ok", True)]

    out = [f"# Agent process report", "", f"Generated {now_iso()}.", "", "## Summary", "",
           "| Metric | Value |", "| --- | --- |",
           f"| Stories with a PO decision | {decided} |",
           f"| First-pass acceptance (accepted after 1 iteration) | {pct(first_pass, decided)} |",
           f"| Average iterations per story | {round(mean(iters_all), 1) if iters_all else '—'} |",
           f"| Average tokens per story | {fmt_int(int(mean(tokens_all))) if tokens_all else '—'} |",
           f"| Reviewer calibration: mean abs gap PO vs agent | {round(mean(gaps), 1) if gaps else '—'} |",
           f"| Tool calls / failed | {len(tool_calls)} / {len(failed_tools)} |",
           f"| Loop alerts | {len(loops)} |",
           f"| Guard blocks (agent tried a forbidden action) | {len(blocks)} |",
           "", "## Stories", "",
           "| Story | Iterations | Final score | Agent decision | PO decision | PO score | Tokens | Cost, USD |",
           "| --- | --- | --- | --- | --- | --- | --- | --- |", *rows]

    if per_agent:
        out += ["", "## Tokens by agent", "", "| Agent | Tokens | Share |", "| --- | --- | --- |"]
        tot = sum(per_agent.values()) or 1
        for a, t in sorted(per_agent.items(), key=lambda kv: -kv[1]):
            out.append(f"| {a} | {t:,} | {pct(t, tot)} |")
    if gate_failures:
        out += ["", "## Top gate failures", ""] + [f"- {k}: {v}" for k, v in gate_failures.most_common(5)]
    if blocker_words:
        out += ["", "## Recurring blocker themes (first words)", ""] + [f"- {k}… ({v})" for k, v in blocker_words.most_common(5)]
    if blocks:
        out += ["", "## Guard blocks", ""] + [f"- {e.get('story') or '—'}: {e.get('reason')}" for e in blocks[-10:]]
    if loops:
        out += ["", "## Loop alerts", ""] + [f"- {e.get('story') or '—'}: `{e.get('target', '')[:80]}`" for e in loops[-10:]]
    if gaps and mean(gaps) > 15:
        out += ["", "> Reviewer scores diverge from the PO by more than 15 points on average: revise "
                "`docs/quality-rubric.md` or `.claude/agents/reviewer.md`."]
    return "\n".join(out) + "\n"


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--out")
    a = ap.parse_args()
    report = build(project_dir())
    if a.out:
        Path(a.out).parent.mkdir(parents=True, exist_ok=True)
        Path(a.out).write_text(report, encoding="utf-8")
    print(report)
    return 0


if __name__ == "__main__":
    sys.exit(main())
