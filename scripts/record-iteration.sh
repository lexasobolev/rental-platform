#!/usr/bin/env bash
# Usage: ./scripts/record-iteration.sh <STORY-ID> <n> <green|red>
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; cd "$ROOT"
python3 - "$@" <<'PY'
import json, sys, pathlib
sys.path.insert(0, "scripts")
from harness_lib import ledger, project_dir
story, n, gate = sys.argv[1], int(sys.argv[2]), sys.argv[3]
p = pathlib.Path(".agent-log/last-gate.json")
last = json.loads(p.read_text()) if p.exists() else {}
ledger(project_dir(), "iteration", story, n=n, gate=gate, failed_step=last.get("failed_step"))
print(f"recorded {story} iteration {n}: {gate}" + (f" ({last.get('failed_step')})" if last.get("failed_step") else ""))
PY
