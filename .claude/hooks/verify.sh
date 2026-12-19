#!/usr/bin/env bash
# Stop hook: Claude cannot finish while the build, the tests or the architecture check fail.
# Skips quickly when nothing under src/ changed since the last green run.
set -u
. "$(dirname "$0")/lib.sh"

INPUT="$(cat)"
ACTIVE="$(printf '%s' "$INPUT" | json_get stop_hook_active)"
ROOT="$(uas_root)"
cd "$ROOT" || exit 0
STATE_DIR="$ROOT/.claude/.state"; mkdir -p "$STATE_DIR"
LOG="$STATE_DIR/verify.log"

# Fingerprint of the code: last commit + uncommitted changes under src/.
if git rev-parse --git-dir >/dev/null 2>&1; then
  FP="$( { git rev-parse HEAD 2>/dev/null; git status --porcelain -- src; git diff -- src; } | cksum )"
else
  FP="$(find src -type f \( -name '*.cs' -o -name '*.csproj' -o -name '*.cshtml' -o -name '*.props' \) \
        -not -path '*/bin/*' -not -path '*/obj/*' -exec cksum {} + 2>/dev/null | cksum)"
fi
[ -f "$STATE_DIR/last-green" ] && [ "$(cat "$STATE_DIR/last-green")" = "$FP" ] && exit 0

if ! command -v dotnet >/dev/null 2>&1; then
  [ "$ACTIVE" = "true" ] && exit 0
  echo "The dotnet CLI is not available, so the build could not be verified. Tell the user to install the .NET 10 SDK." >&2
  exit 2
fi

report_fail() {  # report_fail <step> ; prints the tail of the log to stderr and blocks
  echo "Verification failed at: $1. Fix it before finishing. Last output:" >&2
  tail -n 60 "$LOG" >&2
  exit 2
}

# 1. Architecture.
bash "$ROOT/.claude/hooks/check-architecture.sh" > "$LOG" 2>&1 || report_fail "architecture check (bash .claude/hooks/check-architecture.sh)"

# 2. Build.
dotnet build src/UA.slnx -nologo -v q > "$LOG" 2>&1 || report_fail "dotnet build src/UA.slnx"

# 3. Tests (only once the projects are real test projects; Phase 0 item B-02).
is_test_project() { grep -q 'Microsoft.NET.Test.Sdk\|xunit' "$1" 2>/dev/null; }

FACADE_TESTS="src/Tests/UA.Facade.Tests/UA.Facade.Tests.csproj"
if is_test_project "$FACADE_TESTS"; then
  dotnet test "$FACADE_TESTS" --no-build -nologo -v q > "$LOG" 2>&1 || report_fail "dotnet test src/Tests/UA.Facade.Tests"
fi

DA_TESTS="src/Tests/UA.DataAccess.Tests/UA.DataAccess.Tests.csproj"
if is_test_project "$DA_TESTS"; then
  if docker info >/dev/null 2>&1; then
    dotnet test "$DA_TESTS" --no-build -nologo -v q > "$LOG" 2>&1 || report_fail "dotnet test src/Tests/UA.DataAccess.Tests"
  else
    if [ "$ACTIVE" != "true" ]; then
      echo "Docker is not running, so the database tests (src/Tests/UA.DataAccess.Tests) were not run. Tell the user to start Docker, and say in your summary that database tests are unverified." >&2
      exit 2
    fi
    exit 0   # do not record green: the database tests are still unverified
  fi
fi

printf '%s' "$FP" > "$STATE_DIR/last-green"
exit 0
