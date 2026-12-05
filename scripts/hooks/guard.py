#!/usr/bin/env python3
"""PreToolUse hook: blocks dangerous commands and edits to the quality gates.

Exit code 2 = block the tool call; stderr is shown to the agent as the reason.
Set HARNESS_ADMIN=1 in the environment of YOUR OWN Claude Code session to edit protected
harness files (agents cannot set this variable for the hook process).
"""
from __future__ import annotations

import json
import os
import re
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from harness_lib import (append_jsonl, current_branch, now_iso, project_dir,  # noqa: E402
                         raw_log_dir, story_from_branch)

# Files that define how quality is measured. Agents must not weaken them.
PROTECTED = [
    ".github/",
    ".claude/",
    "scripts/",
    "docs/quality-rubric.md",
    "docs/quality-rubric.json",
    "docs/agent-log/stories.jsonl",
    "Directory.Build.props",
    ".editorconfig",
    "tests/Architecture/",
]

DANGEROUS_BASH = [
    (r"\bgit\s+push\b.*\b(main|master)\b", "Pushing to main is not allowed. Push your feat/ branch; the PO merges."),
    (r"\bgit\s+push\b.*(--force|-f\b)", "Force push is not allowed."),
    (r"--no-verify\b", "Skipping git hooks (--no-verify) is not allowed."),
    (r"\bgh\s+pr\s+merge\b", "Only the PO merges pull requests."),
    (r"\brm\s+-[a-zA-Z]*r[a-zA-Z]*f|\brm\s+-[a-zA-Z]*f[a-zA-Z]*r", "rm -rf is not allowed. Delete specific files with git rm."),
    (r"\bgit\s+reset\s+--hard\b", "git reset --hard is not allowed (it can destroy work). Ask the PO."),
    (r"(^|[;&|]\s*)dotnet\s+test\b", "Use ./scripts/test.sh instead of raw `dotnet test` (keeps output short, saves tokens)."),
    (r"(^|[;&|]\s*)dotnet\s+build\b", "Use ./scripts/build.sh instead of raw `dotnet build`."),
    (r"\b(curl|wget)\b", "Network downloads are not allowed from agent sessions."),
    (r"(TreatWarningsAsErrors|NoWarn).*=", "Changing warning settings is not allowed."),
]

SECRET_PATTERNS = [
    (r"AKIA[0-9A-Z]{16}", "AWS access key"),
    (r"-----BEGIN (RSA |EC |OPENSSH )?PRIVATE KEY-----", "private key"),
    (r"(?i)(password|pwd)\s*=\s*[^;\s\"']{6,}", "password in a connection string"),
    (r"sk-[A-Za-z0-9_\-]{20,}", "API secret key"),
    (r"ghp_[A-Za-z0-9]{30,}", "GitHub token"),
]

WRITE_HINTS = (">", "tee ", "sed -i", "mv ", "cp ", "rm ", "truncate", "chmod")


def rel(path: str, root: Path) -> str:
    try:
        return str(Path(path).resolve().relative_to(root.resolve())).replace("\\", "/")
    except Exception:
        return path.replace("\\", "/")


def is_protected(relpath: str) -> bool:
    return any(relpath == p.rstrip("/") or relpath.startswith(p) for p in PROTECTED)


def check(data: dict, root: Path) -> str | None:
    tool = data.get("tool_name", "")
    tin = data.get("tool_input") or {}
    admin = os.environ.get("HARNESS_ADMIN") == "1"

    if tool == "Bash":
        cmd = tin.get("command", "")
        for pattern, reason in DANGEROUS_BASH:
            if re.search(pattern, cmd):
                return reason
        if not admin and any(h in cmd for h in WRITE_HINTS):
            for p in PROTECTED:
                if p.rstrip("/") in cmd and not cmd.strip().startswith(("./scripts/", "python3 scripts/")):
                    return f"Command seems to modify protected harness path '{p}'. Only the PO changes quality gates."
        return None

    if tool in ("Edit", "Write", "MultiEdit"):
        path = rel(tin.get("file_path", ""), root)
        if not admin and is_protected(path):
            return (f"'{path}' is a protected harness file (quality gates, rubric, agent config). "
                    "Agents must not change how their work is measured. Report the needed change to the PO.")
        content = tin.get("content") or tin.get("new_string") or ""
        if isinstance(tin.get("edits"), list):
            content += "\n".join(e.get("new_string", "") for e in tin["edits"])
        for pattern, what in SECRET_PATTERNS:
            if re.search(pattern, content):
                return f"Possible {what} in '{path}'. Secrets must come from configuration/user-secrets, never from code."
    return None


def main() -> int:
    try:
        data = json.load(sys.stdin)
    except Exception:
        return 0  # never break the session because of a malformed payload
    root = project_dir(data.get("cwd"))
    reason = check(data, root)
    if reason is None:
        return 0
    branch = current_branch(root)
    append_jsonl(raw_log_dir(root) / f"{now_iso()[:7]}.jsonl", {
        "ts": now_iso(), "event": "guard_block", "session": data.get("session_id"),
        "story": story_from_branch(branch), "branch": branch,
        "tool": data.get("tool_name"), "reason": reason,
    })
    print(f"BLOCKED by harness guard: {reason}", file=sys.stderr)
    return 2


if __name__ == "__main__":
    sys.exit(main())
