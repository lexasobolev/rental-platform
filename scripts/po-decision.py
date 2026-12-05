#!/usr/bin/env python3
"""Record the Product Owner's decision on a story and roll up its token usage into the ledger.

Usage: python3 scripts/po-decision.py <STORY-ID> accept|reject [po_score 0-100] [reason ...]

The PO score is optional but recommended for 1 in 5 stories: it calibrates the AI reviewer.
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from harness_lib import ledger, ledger_path, project_dir, read_jsonl  # noqa: E402
from usage import load_events, total_tokens, usage_by_story_and_agent  # noqa: E402


def main() -> int:
    args = sys.argv[1:]
    if len(args) < 2 or args[1] not in ("accept", "reject"):
        print(__doc__)
        return 1
    story, decision = args[0], args[1]
    po_score = None
    rest = args[2:]
    if rest:
        try:
            po_score = float(rest[0])
            rest = rest[1:]
        except ValueError:
            pass
    reason = " ".join(rest)
    root = project_dir()

    scored = [e for e in read_jsonl(ledger_path(root)) if e.get("story") == story and e.get("event") == "scored"]
    last = scored[-1] if scored else None

    usage = usage_by_story_and_agent(load_events(root)).get(story, {})
    if usage:
        ledger(root, "usage", story, by_agent=usage, total_tokens=sum(total_tokens(t) for t in usage.values()))

    rec = ledger(root, "po_decision", story, decision=decision, po_score=po_score, reason=reason,
                 agent_score=last["total"] if last else None,
                 iterations=last["iteration"] if last else None)

    print(f"{story}: {decision}" + (f" — {reason}" if reason else ""))
    if usage:
        print(f"tokens: {sum(total_tokens(t) for t in usage.values()):,} across {len(usage)} agent(s)")
    if po_score is not None and last:
        gap = round(po_score - last["total"], 1)
        rubric = json.loads((root / "docs" / "quality-rubric.json").read_text())
        limit = rubric["calibration"]["max_po_agent_gap"]
        flag = "⚠ calibrate reviewer prompt/rubric" if abs(gap) > limit else "ok"
        print(f"calibration: PO {po_score} vs agent {last['total']} (gap {gap:+}) → {flag}")
    return 0 if rec else 1


if __name__ == "__main__":
    sys.exit(main())
