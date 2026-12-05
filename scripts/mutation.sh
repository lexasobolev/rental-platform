#!/usr/bin/env bash
# Optional, slow: Stryker.NET mutation testing for one module's tests.
# Usage: ./scripts/mutation.sh tests/Unit/Listings.Tests/Listings.Tests.csproj
# Stores the score in .agent-log/last-gate.json → blended into the 'tests' criterion by score.py.
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; cd "$ROOT"; mkdir -p .agent-log
PROJ="${1:?test project path}"
dotnet tool restore >/dev/null
OUT=$(cd "$(dirname "$PROJ")" && dotnet stryker --since:main --reporter cleartext 2>&1 | tee "$ROOT/.agent-log/stryker.log")
SCORE=$(echo "$OUT" | grep -oE "final mutation score is [0-9.]+" | grep -oE "[0-9.]+$" | tail -1)
[ -n "$SCORE" ] || { echo "Could not read mutation score (see .agent-log/stryker.log)"; exit 1; }
python3 - "$SCORE" <<'PY'
import json, sys, pathlib
p = pathlib.Path(".agent-log/last-gate.json")
d = json.loads(p.read_text()) if p.exists() else {}
d["mutation_score"] = float(sys.argv[1]); p.write_text(json.dumps(d))
PY
echo "Mutation score: $SCORE%"
