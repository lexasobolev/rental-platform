#!/usr/bin/env python3
"""Observability hook. Writes one JSON line per event to .agent-log/events/YYYY-MM.jsonl.

Modes (first argument):
  tool           PostToolUse   — every tool call; also detects command loops
  subagent_stop  SubagentStop  — token usage of a finished subagent
  stop           Stop          — token usage of the main session so far

The hook never fails the session: any internal error exits 0.
Loop alert: if the same Bash command ran LOOP_LIMIT times in this session, exit 2 so the
agent receives the warning as feedback (the command itself has already run).
"""
from __future__ import annotations

import json
import sys
from collections import Counter
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from harness_lib import (append_jsonl, current_branch, now_iso, project_dir,  # noqa: E402
                         raw_log_dir, read_jsonl, story_from_branch)

LOOP_LIMIT = 4
USAGE_KEYS = ("input_tokens", "output_tokens", "cache_read_input_tokens", "cache_creation_input_tokens")


def summarize_tool(tool: str, tin: dict) -> str:
    if tool == "Bash":
        return (tin.get("command") or "")[:200]
    if tool in ("Read", "Edit", "Write", "MultiEdit"):
        return tin.get("file_path", "")
    if tool in ("Grep", "Glob"):
        return tin.get("pattern", "")
    if tool in ("Task", "Agent"):
        return tin.get("subagent_type") or tin.get("description", "")
    return ""


def tool_ok(resp) -> bool:
    if isinstance(resp, dict):
        if resp.get("is_error") or resp.get("interrupted") or resp.get("error"):
            return False
        code = resp.get("exit_code", resp.get("exitCode"))
        if isinstance(code, int) and code != 0:
            return False
    return True


def transcript_usage(path: str | None, scope: str) -> dict:
    """scope: 'all' | 'main' (exclude sidechain) | 'sidechain' (only subagent messages)."""
    """Sum token usage from a Claude Code transcript (JSONL). Dedupes streamed messages by id."""
    totals = {k: 0 for k in USAGE_KEYS}
    models: Counter = Counter()
    if not path or not Path(path).exists():
        return {"tokens": totals, "models": {}, "assistant_turns": 0}
    by_id: dict[str, dict] = {}
    for rec in read_jsonl(Path(path)):
        if rec.get("type") != "assistant":
            continue
        side = bool(rec.get("isSidechain"))
        if (scope == "main" and side) or (scope == "sidechain" and not side):
            continue
        msg = rec.get("message") or {}
        usage = msg.get("usage")
        if not usage:
            continue
        key = msg.get("id") or rec.get("uuid") or str(len(by_id))
        by_id[key] = {"usage": usage, "model": msg.get("model", "unknown")}
    for item in by_id.values():
        for k in USAGE_KEYS:
            totals[k] += int(item["usage"].get(k) or 0)
        models[item["model"]] += 1
    return {"tokens": totals, "models": dict(models), "assistant_turns": len(by_id)}


def main() -> int:
    mode = sys.argv[1] if len(sys.argv) > 1 else "tool"
    try:
        data = json.load(sys.stdin)
    except Exception:
        return 0
    root = project_dir(data.get("cwd"))
    branch = current_branch(root)
    base = {
        "ts": now_iso(),
        "session": data.get("session_id"),
        "story": story_from_branch(branch),
        "branch": branch,
    }
    log_file = raw_log_dir(root) / f"{base['ts'][:7]}.jsonl"

    if mode == "tool":
        tool = data.get("tool_name", "")
        tin = data.get("tool_input") or {}
        resp = data.get("tool_response")
        rec = {**base, "event": "tool", "tool": tool, "ok": tool_ok(resp), "target": summarize_tool(tool, tin)}
        if tool in ("Task", "Agent"):
            rec["event"] = "agent_invoked"
            rec["agent"] = tin.get("subagent_type", "general")
            if isinstance(resp, dict):
                for k in ("totalTokens", "total_tokens", "totalDurationMs", "duration_ms"):
                    if k in resp:
                        rec[k] = resp[k]
        append_jsonl(log_file, rec)

        if tool == "Bash" and rec["target"]:
            same = sum(
                1 for e in read_jsonl(log_file)
                if e.get("session") == base["session"] and e.get("tool") == "Bash" and e.get("target") == rec["target"]
            )
            if same == LOOP_LIMIT:
                append_jsonl(log_file, {**base, "event": "loop_alert", "target": rec["target"], "count": same})
                print(
                    f"HARNESS WARNING: you have run `{rec['target'][:80]}` {same} times in this session. "
                    "Stop repeating it. Re-read the error, change approach, or report to the PO with your hypothesis.",
                    file=sys.stderr,
                )
                return 2
        return 0

    if mode in ("subagent_stop", "stop"):
        if data.get("stop_hook_active"):
            return 0
        if mode == "subagent_stop":
            agent = data.get("agent_type") or data.get("subagent_type") or data.get("agent_name") or "unknown"
            if data.get("agent_transcript_path"):
                usage = transcript_usage(data["agent_transcript_path"], scope="all")
                exact = True
            else:
                # Older Claude Code versions: only the shared transcript is available.
                usage = transcript_usage(data.get("transcript_path"), scope="sidechain")
                exact = False
            append_jsonl(log_file, {**base, "event": "subagent_end", "agent": agent, "exact": exact, **usage})
        else:
            usage = transcript_usage(data.get("transcript_path"), scope="main")
            # Stop fires after every main-agent turn; the latest record per session is the cumulative total.
            append_jsonl(log_file, {**base, "event": "session_snapshot", "agent": "orchestrator", **usage})
        return 0
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except SystemExit:
        raise
    except Exception:
        sys.exit(0)
