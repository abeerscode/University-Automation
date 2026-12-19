#!/usr/bin/env bash
# PreToolUse hook for Bash.
# Enforces the schema approval gate on migrations and blocks destructive or protected-file commands.
set -u
. "$(dirname "$0")/lib.sh"

INPUT="$(cat)"
CMD="$(printf '%s' "$INPUT" | json_get tool_input.command)"
[ -z "$CMD" ] && exit 0
ROOT="$(uas_root)"
APPROVALS="$ROOT/docs/database/approvals.md"

# 1. Migrations only for approved schema keys: dotnet ef migrations add <KEY>_<Name>
if printf '%s' "$CMD" | grep -Eq 'dotnet[[:space:]]+(ef|dotnet-ef)[[:space:]]+migrations[[:space:]]+add|dotnet-ef[[:space:]]+migrations[[:space:]]+add'; then
  NAME="$(printf '%s' "$CMD" | perl -ne 'print $1 if /migrations\s+add\s+\W?(\w+)/')"
  [ -z "$NAME" ] && block "Could not read the migration name. Use: dotnet ef migrations add <KEY>_<Name> ..."
  KEY="${NAME%%_*}"
  if [ "$KEY" = "$NAME" ]; then
    block "Migration '$NAME' has no schema key. Name it <KEY>_<Name>, e.g. ACA1_CurriculumCore, where <KEY> is Approved in docs/database/approvals.md."
  fi
  if [ ! -f "$APPROVALS" ] || ! grep -Eq "^\|[[:space:]]*${KEY}[[:space:]]*\|[[:space:]]*Approved[[:space:]]*\|" "$APPROVALS"; then
    block "Schema key '$KEY' is not Approved in docs/database/approvals.md. Finish the design with the design-schema skill and ask the user to approve it; continue with other approved work meanwhile."
  fi
fi

# 2. Destructive database and git commands.
printf '%s' "$CMD" | grep -Eq 'dotnet[[:space:]]+(ef|dotnet-ef)[[:space:]]+database[[:space:]]+drop' \
  && block "Dropping the database is not allowed. Ask the user if a reset is really needed."
printf '%s' "$CMD" | grep -Eq 'git[[:space:]]+push([^|;&]*)(--force|[[:space:]]-f([[:space:]]|$)|--force-with-lease)' \
  && block "Force-push is not allowed."
printf '%s' "$CMD" | grep -Eq 'git[[:space:]]+push[^|;&]*([[:space:]:]|HEAD:)(main|master)([[:space:]]|$)' \
  && block "Pushing to main is not allowed. Push the feature branch; the user merges."
printf '%s' "$CMD" | grep -Eq 'git[[:space:]]+(reset[[:space:]]+--hard|clean[[:space:]]+-[a-zA-Z]*f)' \
  && block "This git command discards work. Commit or stash instead, or ask the user."

# 3. No commits directly on main.
if printf '%s' "$CMD" | grep -Eq 'git[[:space:]]+commit'; then
  BRANCH="$(git -C "$ROOT" rev-parse --abbrev-ref HEAD 2>/dev/null || true)"
  case "$BRANCH" in
    main|master) block "You are on '$BRANCH'. Create a feature branch first: git switch -c feature/<ID>-<short-name>" ;;
  esac
fi

# 4. Protected files cannot be changed through the shell either.
if printf '%s' "$CMD" | grep -Eq '(docs/requirements|docs/database/approvals\.md|\.claude/hooks|\.claude/settings\.json)'; then
  if printf '%s' "$CMD" | grep -Eq '(^|[[:space:];&|])(rm|mv|cp|tee|truncate|touch|chmod)[[:space:]]|sed[[:space:]]+-i|perl[[:space:]]+-[a-zA-Z]*i|>[[:space:]]*[^&]'; then
    block "This command would change a protected file (specification, approvals or guardrails). Those belong to the product owner."
  fi
fi

exit 0
