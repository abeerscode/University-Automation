#!/usr/bin/env bash
# SessionStart hook: plain text on stdout is added to Claude's context.
set -u
. "$(dirname "$0")/lib.sh"
ROOT="$(uas_root)"
cd "$ROOT" || exit 0

echo "UAS session context"

if git rev-parse --git-dir >/dev/null 2>&1; then
  BRANCH="$(git rev-parse --abbrev-ref HEAD 2>/dev/null)"
  CHANGES="$(git status --porcelain | wc -l | tr -d ' ')"
  echo "- Git branch: $BRANCH; uncommitted files: $CHANGES"
  [ "$BRANCH" = "main" ] || [ "$BRANCH" = "master" ] && echo "  (Create a feature branch before changing code.)"
else
  echo "- Not a git repository yet: run 'git init' and commit before starting work."
fi

if (exec 3<>/dev/tcp/127.0.0.1/1433) 2>/dev/null; then
  echo "- SQL Server: reachable on localhost:1433"
else
  echo "- SQL Server: NOT reachable on localhost:1433 (run: docker compose up -d)"
fi
if [ -z "${UNIVERSITYAUTOMATION_DB:-}" ]; then
  echo "- UNIVERSITYAUTOMATION_DB is not set (copy .claude/settings.local.json.example to .claude/settings.local.json)"
fi

if [ -f docs/database/approvals.md ]; then
  APPROVED="$(grep -E '^\|[[:space:]]*[A-Z]{3}[0-9]+[a-z]?[[:space:]]*\|[[:space:]]*Approved' docs/database/approvals.md | awk -F'|' '{gsub(/ /,"",$2); printf "%s ", $2}')"
  CHANGES_REQ="$(grep -E '^\|[[:space:]]*[A-Z]{3}[0-9]+[a-z]?[[:space:]]*\|[[:space:]]*Changes requested' docs/database/approvals.md | awk -F'|' '{gsub(/ /,"",$2); printf "%s ", $2}')"
  echo "- Approved schema keys: ${APPROVED:-none}"
  [ -n "$CHANGES_REQ" ] && echo "- Schema keys with changes requested: $CHANGES_REQ"
fi

if [ -f docs/questions.md ]; then
  OPEN="$(grep -cE '\|[[:space:]]*Open[[:space:]]*\|[[:space:]]*$' docs/questions.md || true)"
  ANSWERED="$(grep -cE '\|[[:space:]]*Answered[[:space:]]*\|[[:space:]]*$' docs/questions.md || true)"
  echo "- Questions: $OPEN open, $ANSWERED answered and waiting to be applied"
fi

if [ -f docs/progress.md ]; then
  echo "- Next unticked items in docs/progress.md:"
  grep -E '^- \[ \]' docs/progress.md | grep -v 'BLOCKED' | head -n 6 | cut -c1-170 | sed 's/^/    /'
  BLOCKED="$(grep -cE '^- \[ \].*BLOCKED' docs/progress.md || true)"
  [ "$BLOCKED" != "0" ] && echo "  ($BLOCKED item(s) BLOCKED; see docs/questions.md)"
fi

echo "- Read docs/architecture.md before your first code change. Follow CLAUDE.md 'How to work'."
exit 0
