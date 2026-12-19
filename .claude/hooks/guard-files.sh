#!/usr/bin/env bash
# PreToolUse hook for Edit|Write|MultiEdit|NotebookEdit.
# Blocks edits to files that only the product owner may change.
set -u
. "$(dirname "$0")/lib.sh"

INPUT="$(cat)"
FILE="$(printf '%s' "$INPUT" | json_get tool_input.file_path)"
[ -z "$FILE" ] && FILE="$(printf '%s' "$INPUT" | json_get tool_input.notebook_path)"
[ -z "$FILE" ] && exit 0
REL="$(rel_path "$FILE")"

case "$REL" in
  docs/requirements/*)
    block "$REL is part of the specification and is read-only. If it is wrong or unclear, add a question to docs/questions.md, mark the item BLOCKED in docs/progress.md, and continue with the next item." ;;
  docs/database/approvals.md)
    block "Only the product owner edits docs/database/approvals.md. Ask the user in chat to approve the schema key." ;;
  .claude/settings.json|.claude/hooks/*)
    block "$REL is a guardrail maintained by the product owner. Propose the change to the user in chat instead." ;;
  .env|*/.env)
    block "$REL holds secrets. Use .env.example for documentation." ;;
  *appsettings.Production*.json)
    block "$REL is production configuration. Production settings come from the environment, not from the repository." ;;
esac

# Committed migrations are immutable (ADR-0002). New, uncommitted migration files may be regenerated.
case "$REL" in
  src/Library/UA.DataAccess/Migrations/*.cs)
    ROOT="$(uas_root)"
    if git -C "$ROOT" ls-files --error-unmatch "$REL" >/dev/null 2>&1; then
      case "$REL" in
        *ModelSnapshot.cs) : ;;  # updated by dotnet ef when a new migration is added
        *) block "$REL is a committed migration and must never be edited. Create a new migration under a newly approved schema key instead." ;;
      esac
    fi ;;
esac

exit 0
