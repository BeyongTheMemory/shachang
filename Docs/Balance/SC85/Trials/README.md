# 隔离试验复跑

以 [SC86 指纹](../inputs.json) 对应的 Battle.cs、Campaign.cs、Balance.cs、BalanceOpening.cs 为基准。每个补丁都独立从这个版本生成。补丁只用于测算，未实现玩家可见的预告和版本兼容，不能用于发行或覆盖正式战报。样本用 SC86 标识，限在对应隔离目录回放。

下面的命令从项目根目录执行。更换 variant 即可跑其他组。三个更改了后期战斗的方案使用各自能通关的固定校验记录。Prep 沿用项目的 SC86 校验记录。先对比当前游戏卡表，再运行四职业。原始对照使用正式 SC86 明细的种子 0–499。

```bash
set -e
variant=Focused
trial="$PWD/Docs/Balance/SC85/Trials"
work=$(mktemp -d "$PWD/Logs/trial.XXXXXX")
version=$(awk '/^m_EditorVersion:/ {print $2}' ProjectSettings/ProjectVersion.txt)
bin="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/Resources/Scripting/MonoBleedingEdge/bin"
mkdir -p "$work/Assets/Scripts" "$work/Tests"
cp Assets/Scripts/{Campaign,Battle}.cs "$work/Assets/Scripts/"
cp Tests/{Balance,BalanceOpening}.cs Tests/ChapterVictorySC86.txt "$work/Tests/"
if [ -f "$trial/$variant.txt" ]; then
    cp "$trial/$variant.txt" "$work/Tests/ChapterVictorySC86.txt"
fi
cd "$work"
patch -p1 < "$trial/$variant.patch"
"$bin/mono" "$bin/../lib/mono/4.5/mcs.exe" -langversion:latest -out:Balance.exe Assets/Scripts/*.cs Tests/*.cs
"$bin/mono" Balance.exe audit > cards.tsv
cmp cards.tsv "$trial/../../SC84/cards.tsv"
for role in Archer Cavalry Infantry Shield; do
    "$bin/mono" Balance.exe run "$role" . 500 0
done
```

对同一方案内抵达长平、宜安的决策点，用项目 Tests/BalanceBranch.cs 引用该方案的 Balance.exe 编译，分别执行默认分支与 `--yian`，其余参数按顺序传入四个职业目录。各方案间到达的人数可变。Control 为原始 SC86，Reserves 与 Focused 在进入这两个决策点之前的规则相同。
