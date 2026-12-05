#!/usr/bin/env bash
# Usage: ./scripts/start-story.sh <STORY-ID> <slug>
set -euo pipefail
STORY="${1:?story id, e.g. E3-1}"; SLUG="${2:?slug, e.g. create-listing}"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; cd "$ROOT"
[[ "$STORY" =~ ^[A-Z]{1,4}[0-9]+-[0-9]+$ ]] || { echo "Bad story id: $STORY"; exit 1; }
[ -f "docs/backlog/$STORY.md" ] || { echo "docs/backlog/$STORY.md not found"; exit 1; }
git diff --quiet && git diff --cached --quiet || { echo "Working tree not clean"; exit 1; }
git checkout main -q && git pull -q --ff-only 2>/dev/null || true
git checkout -b "feat/$STORY-$SLUG"
mkdir -p "docs/agent-log/runs/$STORY"
python3 -c "import sys; sys.path.insert(0,'scripts'); from harness_lib import ledger, project_dir; ledger(project_dir(), 'started', '$STORY', branch='feat/$STORY-$SLUG')"
echo "Started $STORY on feat/$STORY-$SLUG"
