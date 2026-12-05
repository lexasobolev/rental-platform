#!/usr/bin/env bash
# Fails if the branch changes more than MAX lines vs main (generated migrations excluded).
set -uo pipefail
MAX="${MAX_PR_LINES:-400}"
BASE="$(git rev-parse --verify -q origin/main >/dev/null && echo origin/main || echo main)"
LINES=$(git diff --numstat "$BASE"...HEAD -- . ':(exclude)**/Migrations/**' ':(exclude)docs/agent-log/**' \
  | awk '$1 != "-" {s += $1 + $2} END {print s+0}')
echo "PR size: $LINES changed lines (limit $MAX)"
[ "$LINES" -le "$MAX" ] || { echo "PR too large: split the story."; exit 1; }
