#!/bin/bash
# Keep all instrumentation and run logs outside the game project.
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd)
root=$(cd "$here/../../.." && pwd)
version=$(awk 'NR==1 {print $2}' "$root/ProjectSettings/ProjectVersion.txt")
m=${MONO:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/Resources/Scripting/MonoBleedingEdge/bin}
work=$(mktemp -d "${TMPDIR:-/tmp}/sc102-orders.XXXXXXXX")
echo "Results in $work"
cd "$work"
cp "$root"/Assets/Scripts/{Battle,Campaign}.cs "$root"/Tests/{Balance,BalanceOpening}.cs .
shasum -a 256 *.cs > inputs.txt
patch -p1 < "$here/orders.diff"
"$m/mono" "$m/../lib/mono/4.5/csc.exe" -nologo -nowarn:0649 -langversion:latest -out:Orders.exe Battle.cs Campaign.cs BalanceOpening.cs Balance.cs
pids=()
for role in Cavalry Archer Infantry Shield; do
    "$m/mono" Orders.exe run "$role" data 1000 0 > "$role.tsv" &
    pids+=($!)
done
for pid in "${pids[@]}"; do wait "$pid"; done
python3 "$here/summary.py"
"$m/mono" Orders.exe check-orders
for output in inputs.txt orders.tsv reserve.tsv replays.txt; do
    diff -u "$here/$output" "$output"
done
