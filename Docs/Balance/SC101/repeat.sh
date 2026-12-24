#!/bin/bash
# Select recorded rule versions on the shipping engine. Only instrument the test runner.
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd)
root=$(cd "$here/../../.." && pwd)
trial="$here/../SC100Trials"
version=$(awk 'NR==1 {print $2}' "$root/ProjectSettings/ProjectVersion.txt")
m=${MONO:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/Resources/Scripting/MonoBleedingEdge/bin}
work=$(mktemp -d "${TMPDIR:-/tmp}/sc101-balance.XXXXXXXX")
echo "Results in $work"
cd "$work"
cp "$root"/Assets/Scripts/{Battle,Campaign}.cs "$root"/Tests/{Balance,BalanceOpening}.cs .
sed -n '/^--- a\/Balance.cs/,$p' "$trial/trial.diff" | patch -p1
grep -qF 'static string Version=Campaign.Version;' Balance.cs
sed 's/static string Version=Campaign.Version;/static string Version=Environment.GetEnvironmentVariable("RULES");/' Balance.cs > Runs.cs
sed '/static void Main/,$d' Runs.cs > Guide.cs
cat "$trial/GuideMain.txt" >> Guide.cs
for src in Runs Guide; do
    "$m/mono" "$m/../lib/mono/4.5/csc.exe" -nologo -nowarn:0649 -langversion:latest -out:"$src.exe" Battle.cs Campaign.cs BalanceOpening.cs "$src.cs"
done
for v in SC100 SC101 SC102; do
    export RULES="$v"
    if test "${1:-}" = --smoke; then
        "$m/mono" Runs.exe run Cavalry "$v" 4 0
        test "$(wc -l < "$v/Cavalry/runs.tsv")" -eq 9
        grep -q "$v-" "$v/Cavalry/runs.tsv"
        continue
    fi
    "$m/mono" Guide.exe 6818947 > "$v-guide.tsv" &
    pids=($!)
    for role in Cavalry Archer Infantry Shield; do
        "$m/mono" Runs.exe run "$role" "$v" 1000 0 &
        pids+=($!)
    done
    for pid in "${pids[@]}"; do wait "$pid"; done
done
if test "${1:-}" != --smoke; then
    python3 "$trial/summary.py" --release
    for file in "$here"/*.tsv; do diff -u "$file" "summary/$(basename "$file")"; done
fi
