#!/usr/bin/env bash
# Local quality gate — the same checks as .github/workflows/quality-gate.yml.
# Writes .agent-log/last-gate.json {ok, failed_step, coverage_ok, ...} for record-iteration/score.
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; cd "$ROOT"; mkdir -p .agent-log
FAILED=""
step() { # step <name> <command...>
  local name="$1"; shift
  echo "== $name"
  if ! "$@"; then FAILED="$name"; finish; fi
}
finish() {
  python3 - "$FAILED" <<'PY'
import json, sys, pathlib
failed = sys.argv[1] or None
p = pathlib.Path(".agent-log/last-gate.json")
prev = json.loads(p.read_text()) if p.exists() else {}
mutation = prev.get("mutation_score")  # kept from the last Stryker run, if any
json.dump({"ok": failed is None, "failed_step": failed, "mutation_score": mutation}, p.open("w"))
PY
  if [ -n "$FAILED" ]; then echo "GATE RED: $FAILED"; exit 1; fi
  echo "GATE GREEN"; exit 0
}
step build ./scripts/build.sh
step tests ./scripts/test.sh --coverage
if command -v diff-cover >/dev/null 2>&1; then
  COV=$(find .agent-log/coverage -name 'coverage.cobertura.xml' | head -1)
  step diff-coverage diff-cover "$COV" --compare-branch=main --fail-under=80 --quiet
else
  echo "== diff-coverage skipped (pip install diff-cover)"
fi
step vulnerable-packages bash -c '! dotnet list RentalPlatform.sln package --vulnerable --include-transitive 2>/dev/null | grep -q "has the following vulnerable packages"'
if command -v gitleaks >/dev/null 2>&1; then
  step secrets gitleaks detect --no-banner --redact -v --log-opts="main..HEAD"
else
  echo "== secrets skipped locally (gitleaks not installed; CI runs it)"
fi
step pr-size ./scripts/check-pr-size.sh
finish
