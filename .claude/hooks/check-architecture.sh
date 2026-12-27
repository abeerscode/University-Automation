#!/usr/bin/env bash
# Checks the n-layer rules of docs/architecture.md. Exit 0 = conforms, 1 = violations (listed on stdout).
# Run by hand with: bash .claude/hooks/check-architecture.sh
set -u
. "$(dirname "$0")/lib.sh"
ROOT="$(uas_root)"
SRC="$ROOT/src"
[ -d "$SRC" ] || { echo "No src/ folder found at $ROOT"; exit 0; }

VIOLATIONS=0
fail() { echo "  - $*"; VIOLATIONS=$((VIOLATIONS + 1)); }

echo "Architecture check (docs/architecture.md, section 1)"

# 1. Project references.
allowed_refs() {
  case "$1" in
    UA.Web.UI)           echo "UA.Facade UA.Integration UA.Framework" ;;
    UA.Facade)           echo "UA.DataAccess UA.Entities UA.Framework" ;;
    UA.DataAccess)       echo "UA.Entities UA.Framework" ;;
    UA.Entities)         echo "UA.Framework" ;;
    UA.Integration)      echo "UA.Facade UA.Framework" ;;
    UA.Framework)        echo "" ;;
    UA.Facade.Tests)     echo "UA.Facade UA.Integration UA.DataAccess UA.Entities UA.Framework" ;;
    UA.DataAccess.Tests) echo "UA.DataAccess UA.Entities UA.Framework" ;;
    UA.Web.UI.Tests)     echo "UA.Web.UI UA.Facade UA.Integration UA.Framework" ;;
    *)                   echo "UNKNOWN" ;;
  esac
}

while IFS= read -r proj; do
  name="$(basename "$proj" .csproj)"
  allowed="$(allowed_refs "$name")"
  if [ "$allowed" = "UNKNOWN" ]; then
    fail "$name is not in the architecture table. A new project needs an Accepted ADR and an update to docs/architecture.md and this script (by the product owner)."
    continue
  fi
  for ref in $(perl -ne 'while (/ProjectReference\s+Include="([^"]+)"/g) { my $r=$1; $r =~ s{.*[\\/]}{}; $r =~ s{\.csproj$}{}; print "$r\n" }' "$proj"); do
    case " $allowed " in
      *" $ref "*) : ;;
      *) fail "$name must not reference $ref (allowed: ${allowed:-nothing})" ;;
    esac
  done
done < <(find "$SRC" -name '*.csproj' -not -path '*/bin/*' -not -path '*/obj/*')

# 2. Source rules.
code_grep() {  # code_grep <dir> <regex> <message>
  local dir="$SRC/$1" hits
  [ -d "$dir" ] || return 0
  hits="$(grep -RInE --include='*.cs' --include='*.cshtml' "$2" "$dir" 2>/dev/null \
          | grep -vE '/(bin|obj|Migrations)/' || true)"
  if [ -n "$hits" ]; then
    while IFS= read -r h; do fail "$3: ${h#"$ROOT"/}"; done <<< "$hits"
  fi
}

code_grep "Presentation" '(using[[:space:]]+UA\.(DataAccess|Entities)\b|UniversityAutomationDbContext|IRepository<)' \
  "Web.UI may use Facade interfaces only"
code_grep "Business" '(using[[:space:]]+(Microsoft\.AspNetCore|UA\.Integration)\b|UniversityAutomationDbContext|HttpContext)' \
  "Facade must not use ASP.NET Core, UA.Integration or the DbContext"
code_grep "Library/UA.Entities" 'using[[:space:]]+UA\.(DataAccess|Facade|Integration)\b' \
  "Entities must not depend on other layers"
code_grep "Library/UA.Framework" '(using[[:space:]]+UA\.|using[[:space:]]+Microsoft\.(AspNetCore|EntityFrameworkCore))' \
  "Framework must not depend on other projects or frameworks"
code_grep "Library/UA.Entities" '\b(float|double)\b' \
  "Use decimal for money, marks and GPA"

# 3. Clock: only UA.Framework/Time may read the system clock (ADR-0008).
hits="$(grep -RInE --include='*.cs' 'DateTime(Offset)?\.(Now|UtcNow)\b' "$SRC" 2>/dev/null \
        | grep -vE '/(bin|obj|Migrations|Tests)/|/UA\.Framework/Time/' || true)"
if [ -n "$hits" ]; then
  while IFS= read -r h; do fail "Use IClock instead of the system clock: ${h#"$ROOT"/}"; done <<< "$hits"
fi

if [ "$VIOLATIONS" -gt 0 ]; then
  echo "$VIOLATIONS violation(s). See docs/architecture.md."
  exit 1
fi
echo "  OK"
exit 0
