"""Aggregate token usage from raw hook events (.agent-log/events/*.jsonl)."""
from __future__ import annotations

from collections import defaultdict
from pathlib import Path

from harness_lib import read_jsonl

KEYS = ("input_tokens", "output_tokens", "cache_read_input_tokens", "cache_creation_input_tokens")


def load_events(root: Path) -> list[dict]:
    events = []
    for f in sorted((root / ".agent-log" / "events").glob("*.jsonl")):
        events.extend(read_jsonl(f))
    events.sort(key=lambda e: e.get("ts", ""))
    return events


def _sub(a: dict, b: dict) -> dict:
    return {k: max(0, int(a.get(k, 0)) - int(b.get(k, 0))) for k in KEYS}


def _add(a: dict, b: dict) -> dict:
    return {k: int(a.get(k, 0)) + int(b.get(k, 0)) for k in KEYS}


def usage_by_story_and_agent(events: list[dict]) -> dict[str, dict[str, dict]]:
    """{story: {agent: tokens}}. Orchestrator = latest snapshot per session.
    Subagents: exact records summed; inexact (cumulative sidechain) records are differenced per session."""
    out: dict[str, dict[str, dict]] = defaultdict(lambda: defaultdict(lambda: {k: 0 for k in KEYS}))
    last_snapshot: dict[str, dict] = {}
    last_side: dict[str, dict] = {}

    for e in events:
        story = e.get("story") or "no-story"
        sess = e.get("session") or "?"
        if e.get("event") == "session_snapshot":
            last_snapshot[sess] = e
        elif e.get("event") == "subagent_end":
            tokens = e.get("tokens") or {}
            if e.get("exact", True):
                delta = tokens
            else:
                delta = _sub(tokens, last_side.get(sess, {}))
                last_side[sess] = tokens
            agent = e.get("agent", "unknown")
            out[story][agent] = _add(out[story][agent], delta)

    for e in last_snapshot.values():
        story = e.get("story") or "no-story"
        out[story]["orchestrator"] = _add(out[story]["orchestrator"], e.get("tokens") or {})
    return {s: dict(a) for s, a in out.items()}


def total_tokens(t: dict) -> int:
    return sum(int(t.get(k, 0)) for k in KEYS)


def estimate_cost(t: dict, model_prices: dict | None) -> float | None:
    """model_prices: USD per 1M tokens, e.g. {"input": .., "output": .., "cache_read": .., "cache_write": ..}.
    Returns None when prices are not configured."""
    if not model_prices or any(model_prices.get(k) is None for k in ("input", "output")):
        return None
    m = 1_000_000
    return round(
        t.get("input_tokens", 0) / m * model_prices["input"]
        + t.get("output_tokens", 0) / m * model_prices["output"]
        + t.get("cache_read_input_tokens", 0) / m * (model_prices.get("cache_read") or 0)
        + t.get("cache_creation_input_tokens", 0) / m * (model_prices.get("cache_write") or 0),
        4,
    )
