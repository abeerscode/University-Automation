#!/usr/bin/env bash
# Counts the ticked items of docs/progress.md and writes the status bar at its top. Run it after every change of an item.
set -euo pipefail
cd "$(dirname "$0")/.."
file=docs/progress.md
new="$(mktemp)"
trap 'rm -f "$new"' EXIT

awk '
function bar(done, total,    filled, text, i) {
    filled = total ? int(done * 20 / total) : 0
    for (i = 1; i <= 20; i++) text = text (i <= filled ? "█" : "░")
    return text
}
function percent(done, total) { return (total ? int(done * 100 / total) : 0) "%" }

NR == FNR {                                    # first reading: count
    if (/^## /) { part = substr($0, 4); sub(/ \(.*/, "", part); parts[++n] = part }
    if (/^- \[[ x]\]/) {
        total[n]++; all++
        if (/^- \[x\]/) { done[n]++; ready++ }
        else if (/BLOCKED/) { blocked[n]++; waiting++ }
    }
    next
}
/^<!-- status bar: end -->/ { skip = 0 }       # second reading: write
!skip { print }
/^<!-- status bar: start/ {
    skip = 1
    printf "\n**%s %s done** (%d of %d items, %d blocked)\n\n", bar(ready, all), percent(ready, all), ready, all, waiting
    print "| Part | Progress | Done | Blocked |"
    print "|---|---|---|---|"
    for (i = 1; i <= n; i++)
        if (total[i]) printf "| %s | %s %s | %d of %d | %d |\n", parts[i], bar(done[i], total[i]), percent(done[i], total[i]), done[i], total[i], blocked[i]
    print ""
}
' "$file" "$file" > "$new"

grep -q '^<!-- status bar: end -->' "$new" || { echo "The status bar markers are missing in $file." >&2; exit 1; }
cat "$new" > "$file"
grep -m1 ' done\*\*' "$file"
