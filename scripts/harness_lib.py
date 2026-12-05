"""Shared helpers for the agent harness scripts (stdlib only, Python 3.9+)."""
from __future__ import annotations

import json
import os
import re
import subprocess
from datetime import datetime, timezone
from pathlib import Path

STORY_RE = re.compile(r"\b([A-Z]{1,4}\d+-\d+)\b")


def project_dir(cwd: str | None = None) -> Path:
    env = os.environ.get("CLAUDE_PROJECT_DIR")
    if env:
        return Path(env)
    start = Path(cwd or os.getcwd()).resolve()
    for p in [start, *start.parents]:
        if (p / "CLAUDE.md").exists() and (p / "scripts").is_dir():
            return p
    return start


def now_iso() -> str:
    return datetime.now(timezone.utc).isoformat(timespec="seconds")


def current_branch(cwd: Path) -> str:
    try:
        out = subprocess.run(
            ["git", "rev-parse", "--abbrev-ref", "HEAD"],
            cwd=cwd, capture_output=True, text=True, timeout=5,
        )
        return out.stdout.strip()
    except Exception:
        return ""


def story_from_branch(branch: str) -> str | None:
    m = STORY_RE.search(branch or "")
    return m.group(1) if m else None


def raw_log_dir(root: Path) -> Path:
    """Raw hook events: local, git-ignored, can be large."""
    d = root / ".agent-log" / "events"
    d.mkdir(parents=True, exist_ok=True)
    return d


def ledger_path(root: Path) -> Path:
    """Committed story ledger: one JSON object per line."""
    p = root / "docs" / "agent-log" / "stories.jsonl"
    p.parent.mkdir(parents=True, exist_ok=True)
    return p


def runs_dir(root: Path, story: str) -> Path:
    d = root / "docs" / "agent-log" / "runs" / story
    d.mkdir(parents=True, exist_ok=True)
    return d


def append_jsonl(path: Path, record: dict) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open("a", encoding="utf-8") as f:
        f.write(json.dumps(record, ensure_ascii=False) + "\n")


def read_jsonl(path: Path) -> list[dict]:
    if not path.exists():
        return []
    out = []
    for line in path.read_text(encoding="utf-8").splitlines():
        line = line.strip()
        if not line:
            continue
        try:
            out.append(json.loads(line))
        except json.JSONDecodeError:
            continue
    return out


def load_json_loose(path: Path) -> dict:
    """Load JSON that an agent may have wrapped in ```json fences or prose."""
    text = path.read_text(encoding="utf-8")
    fence = re.search(r"```(?:json)?\s*(\{.*?\})\s*```", text, re.S)
    if fence:
        text = fence.group(1)
    else:
        start, end = text.find("{"), text.rfind("}")
        if start != -1 and end > start:
            text = text[start : end + 1]
    return json.loads(text)


def ledger(root: Path, event: str, story: str, **fields) -> dict:
    rec = {"ts": now_iso(), "event": event, "story": story, **fields}
    append_jsonl(ledger_path(root), rec)
    return rec
