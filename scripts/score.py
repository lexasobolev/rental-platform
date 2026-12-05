#!/usr/bin/env python3
"""Compute the quality score for one review iteration of a story.

Usage: python3 scripts/score.py <STORY-ID> <iteration>

Reads   docs/agent-log/runs/<STORY>/review-<n>.json    (reviewer)
        docs/agent-log/runs/<STORY>/security-<n>.json  (security-auditor)
        .agent-log/last-gate.json                      (optional: mutation_score from the gate)
Writes  docs/agent-log/runs/<STORY>/score-<n>.json and a ledger event.
Prints  a Markdown table and one of: READY_FOR_PO | RETURN_TO_DEV | ESCALATE
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from harness_lib import ledger, load_json_loose, project_dir, runs_dir  # noqa: E402


def clamp(v) -> float:
    try:
        return max(0.0, min(10.0, float(v)))
    except (TypeError, ValueError):
        return 0.0


def compute(rubric: dict, review: dict, security: dict, gate: dict, iteration: int) -> dict:
    raw = {**(review.get("scores") or {}), **(security.get("scores") or {})}
    criteria = rubric["criteria"]
    th = rubric["thresholds"]
    rows, total, missing = [], 0.0, []

    for name, spec in criteria.items():
        if name not in raw:
            missing.append(name)
        score = clamp(raw.get(name, 0))
        note = spec["scored_by"]
        blend = spec.get("blend_with")
        if blend and gate.get(blend) is not None:
            measured = clamp(float(gate[blend]) / 10.0)  # percent -> 0..10
            score = round((score + measured) / 2, 1)
            note += f" + {blend} {gate[blend]}%"
        points = score / 10.0 * spec["weight"]
        total += points
        rows.append({"criterion": name, "score": score, "weight": spec["weight"], "points": round(points, 1), "source": note})

    blockers = list(review.get("blockers") or []) + list(security.get("blockers") or [])
    total = round(total, 1)

    if missing:
        decision, why = "ESCALATE", f"missing scores: {', '.join(missing)} (review output malformed?)"
    elif total >= th["ready_for_po"] and not blockers:
        decision, why = "READY_FOR_PO", f"score {total} ≥ {th['ready_for_po']} and no blockers"
    elif total < th["return_to_dev"]:
        decision, why = "ESCALATE", f"score {total} < {th['return_to_dev']}: story likely too big or unclear"
    elif iteration >= th["max_iterations"]:
        decision, why = "ESCALATE", f"iteration {iteration} reached the limit of {th['max_iterations']}"
    else:
        reason = f"{len(blockers)} blocker(s)" if blockers else f"score {total} < {th['ready_for_po']}"
        decision, why = "RETURN_TO_DEV", reason

    return {"total": total, "decision": decision, "why": why, "rows": rows,
            "blockers": blockers, "reviewer_confidence": review.get("confidence")}


def to_markdown(story: str, n: int, res: dict) -> str:
    lines = [f"### Quality score — {story}, iteration {n}", "",
             "| Criterion | Score (0–10) | Weight | Points | Source |", "| --- | --- | --- | --- | --- |"]
    for r in res["rows"]:
        lines.append(f"| {r['criterion']} | {r['score']} | {r['weight']} | {r['points']} | {r['source']} |")
    lines += ["", f"**Total: {res['total']} / 100 → {res['decision']}** ({res['why']})"]
    if res["blockers"]:
        lines += ["", "Blockers:"]
        lines += [f"- `{b.get('where', '?')}` — {b.get('issue', '')}" for b in res["blockers"]]
    return "\n".join(lines)


def main() -> int:
    if len(sys.argv) != 3:
        print(__doc__)
        return 1
    story, n = sys.argv[1], int(sys.argv[2])
    root = project_dir()
    rubric = json.loads((root / "docs" / "quality-rubric.json").read_text(encoding="utf-8"))
    rd = runs_dir(root, story)

    def load(name: str) -> dict:
        p = rd / f"{name}-{n}.json"
        if not p.exists():
            print(f"warning: {p} not found", file=sys.stderr)
            return {}
        return load_json_loose(p)

    gate_path = root / ".agent-log" / "last-gate.json"
    gate = json.loads(gate_path.read_text()) if gate_path.exists() else {}

    res = compute(rubric, load("review"), load("security"), gate, n)
    (rd / f"score-{n}.json").write_text(json.dumps(res, indent=2, ensure_ascii=False), encoding="utf-8")
    ledger(root, "scored", story, iteration=n, total=res["total"], decision=res["decision"],
           blockers=len(res["blockers"]),
           scores={r["criterion"]: r["score"] for r in res["rows"]},
           blocker_issues=[b.get("issue", "")[:160] for b in res["blockers"]])
    print(to_markdown(story, n, res))
    print(res["decision"])
    return 0


if __name__ == "__main__":
    sys.exit(main())
