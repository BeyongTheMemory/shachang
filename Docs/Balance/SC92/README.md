# SC92 弓手「弦动如风」

[规则与联动](../../Design/Pixel/Chibi/Archer/ArcherArts.md#张弓蓄力) · [分组数据](results.csv) · [SC93 连珠蓄势](../SC93/README.md)

在指定轮回载入 `SC92-653-GAXR0XP01P10P10C1XR1XK0XP00P02P12C2XR1XP02P20E0XP00C2XR2X`。依次使用「弦动如风」「张弓」「攻击」，目标选中军。攻击先扣 1 距离，结算后再补 1，最后距离仍为 3，弓力归零。

## 对照结果

种子 0–2999 各跑稳守和抢攻一次，每组 6,000 局。全部回读验证，无超时。常规策略已有弓力来源且牌库没有「弦动如风」时给 9 分，其他情况给 0 分。跳过组始终给 0 分，战后不主动拿，军需官不购买。随机事件等途径仍可获得。

| 组别 | 通过首关 | 稳守通关 | 抢攻通关 | 整局通关率 |
|---|---:|---:|---:|---:|
| SC91 | 2,700 | 905 | 656 | 1,561 / 6,000（26.02%） |
| SC92 跳过 | 2,641 | 854 | 628 | 1,482 / 6,000（24.70%） |
| SC92 常规 | 2,634 | 851 | 634 | 1,485 / 6,000（24.75%） |

常规组比旧版低 1.27 个百分点，按种子平均两种策略的通关差后，近似 95% 配对区间为 −2.67 至 +0.14。比同池跳过组高 0.05 个百分点，区间为 −0.36 至 +0.46。常规组有 643 局打出，424 局触发过增距，共触发 1,032 次。跳过组仍有 40 局打出，23 局触发过。现有结果不足以认定这张牌稳定提高或降低通关率。

另在稳守策略的小战、精英、守关战各 100 场固定入场状态，将一张基础攻击或防御换成「弦动如风」。共 122 场打出，7 场转为达标，4 场不再达标。达标含成功撤离，敌方逃脱不算。

## 复跑

使用 SC92 时的代码可直接复现原始策略。在 SC93 中用以下指令复核旧牌池，保留同组策略。先按[模型说明](../Model.md)完成预检。

```bash
set -e
MONO=/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/Resources/Scripting/MonoBleedingEdge/bin
OUT=Logs/BowSC92Rerun
python3 Tools/balance.py --seeds 60 --quota 2 --out "$OUT/Smoke"
simulate_archer() { "$MONO/mono" "$OUT/Smoke/Balance.exe" "$@"; }
simulate_archer run Archer "$OUT/SC91" 3000 0 --sc91
simulate_archer run Archer "$OUT/Skip" 3000 0 --sc92 --skip-string-wind
simulate_archer run Archer "$OUT/SC92" 3000 100 --sc92
simulate_archer pairs Archer "$OUT/SC92" --sc92
```
