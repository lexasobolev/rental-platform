#!/usr/bin/env bash
# Compact build: prints only errors/warnings (max 40 lines). Full log: .agent-log/build.log
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; mkdir -p "$ROOT/.agent-log"
LOG="$ROOT/.agent-log/build.log"
dotnet build "$ROOT/RentalPlatform.sln" --nologo -v q -warnaserror >"$LOG" 2>&1
STATUS=$?
if [ $STATUS -eq 0 ]; then echo "BUILD OK"; else
  echo "BUILD FAILED"; grep -E "error|warning" "$LOG" | sed -E 's#'"$ROOT"'/##' | sort -u | head -40
  echo "(full log: .agent-log/build.log)"
fi
exit $STATUS
