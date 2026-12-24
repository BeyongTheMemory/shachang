#!/bin/bash
# Rebuild all experimental binaries and TSVs outside the Unity project.
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd)
root=$(cd "$here/../../.." && pwd)
version=$(awk 'NR==1 {print $2}' "$root/ProjectSettings/ProjectVersion.txt")
m=${MONO:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/Resources/Scripting/MonoBleedingEdge/bin}
work=$(mktemp -d "${TMPDIR:-/tmp}/sc100-difficulty.XXXXXXXX")
echo "Results in $work"
cd "$work"
cp "$root"/Assets/Scripts/{Battle,Campaign}.cs "$root"/Tests/{Balance,BalanceOpening}.cs .
shasum -a 256 -c "$here/inputs.sha256"
patch -p1 < "$here/trial.diff"
sed '/static void Main/,$d' Balance.cs > Guide.cs
cat "$here/GuideMain.txt" >> Guide.cs
for src in Guide Balance; do
    "$m/mono" "$m/../lib/mono/4.5/csc.exe" -nologo -nowarn:0649 -langversion:latest -out:"$src.exe" Battle.cs Campaign.cs BalanceOpening.cs "$src.cs"
done
if test "${1:-}" = --smoke; then
    VARIANT=full "$m/mono" Balance.exe run Cavalry smoke 4 0
    test "$(wc -l < smoke/Cavalry/runs.tsv)" -eq 9
    exit 0
fi
for v in base hp poolhp full plus10 plus20 surge; do
    echo "$v"
    pids=()
    for r in Cavalry Archer Infantry Shield; do
        VARIANT=$v "$m/mono" Balance.exe run "$r" "$v" 1000 0 &
        pids+=($!)
    done
    for pid in "${pids[@]}"; do wait "$pid"; done
    case "$v" in
        hp|poolhp) ;;
        *) VARIANT=$v "$m/mono" Guide.exe 6818947 > "$v-guide.tsv" ;;
    esac
done
python3 "$here/summary.py"
for f in summary/*.tsv; do diff -q "$f" "$here/${f#summary/}"; done
