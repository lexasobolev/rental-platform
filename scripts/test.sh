#!/usr/bin/env bash
# Compact test run. Usage: ./scripts/test.sh [name-filter] [--coverage]
# Prints the summary and only failing tests (max 60 lines). Full log: .agent-log/test.log
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; mkdir -p "$ROOT/.agent-log"
LOG="$ROOT/.agent-log/test.log"
ARGS=(--nologo -v q --logger "console;verbosity=minimal")
COVERAGE=0
for a in "$@"; do
  case "$a" in
    --coverage) COVERAGE=1 ;;
    *) ARGS+=(--filter "FullyQualifiedName~$a") ;;
  esac
done
if [ $COVERAGE -eq 1 ]; then
  rm -rf "$ROOT/.agent-log/coverage"
  ARGS+=(--collect:"XPlat Code Coverage" --results-directory "$ROOT/.agent-log/coverage")
fi
dotnet test "$ROOT/RentalPlatform.sln" "${ARGS[@]}" >"$LOG" 2>&1
STATUS=$?
grep -E "^(Passed!|Failed!)|Total tests|error CS" "$LOG" | sed -E 's#'"$ROOT"'/##' | head -10
if [ $STATUS -ne 0 ]; then
  echo "--- failures ---"
  grep -E -A6 "^\s*Failed " "$LOG" | sed -E 's#'"$ROOT"'/##' | head -60
  echo "(full log: .agent-log/test.log)"
fi
exit $STATUS
