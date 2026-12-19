#!/usr/bin/env bash
# Shared helpers for the UAS Claude Code hooks. Uses perl (JSON::PP is a core module),
# which ships with macOS, Linux and Git for Windows, so jq is not required.

# Project root: Claude Code sets CLAUDE_PROJECT_DIR for hooks; fall back to the repo root.
uas_root() {
  if [ -n "${CLAUDE_PROJECT_DIR:-}" ]; then
    printf '%s' "$CLAUDE_PROJECT_DIR"
  else
    git rev-parse --show-toplevel 2>/dev/null || pwd
  fi
}

# json_get '<dotted.path>' < json   → prints the value (empty if missing)
json_get() {
  perl -MJSON::PP -e '
    local $/; my $raw = <STDIN>;
    my $d = eval { JSON::PP->new->utf8->allow_nonref->decode($raw) };
    exit 0 unless ref $d;
    my $v = $d;
    for my $k (split /\./, $ARGV[0]) {
      if (ref $v eq "HASH" && exists $v->{$k}) { $v = $v->{$k} } else { exit 0 }
    }
    if (ref $v) { print JSON::PP->new->canonical->encode($v) }
    elsif (JSON::PP::is_bool($v)) { print($v ? "true" : "false") }
    else { print $v }
  ' "$1"
}

# Path of a file relative to the project root, with forward slashes.
rel_path() {
  local p="${1//\\//}" root
  root="$(uas_root)"; root="${root//\\//}"
  case "$p" in
    "$root"/*) p="${p#"$root"/}" ;;
  esac
  p="${p#./}"
  printf '%s' "$p"
}

block() {
  # Exit code 2 blocks the action; stderr goes back to Claude as the reason.
  echo "BLOCKED by UAS guardrail: $*" >&2
  exit 2
}
