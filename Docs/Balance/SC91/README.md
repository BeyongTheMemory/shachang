# SC91 剑士「以战养剑」

[出牌规则与试用回放](../../SwordSchools.md) · [分组数据](results.csv)

三组分别用种子 0–2999 跑稳守、抢攻两种固定策略，每组 6,000 局。全部回读战报，无超时。旧版不提供新牌，跳过组沿用 SC91 的新牌池，将该牌的选牌分设为 0。常规组将它设为 9 分，优先于普通攻击牌，战后和军需官不主动拿第二张。初始牌组不变。

| 组别 | 通过首关 | 稳守通关 | 抢攻通关 | 整局通关 |
|---|---:|---:|---:|---:|
| SC90 | 3,027 | 1,192 | 1,021 | 2,213 / 6,000（36.88%） |
| SC91 跳过新牌 | 2,991 | 1,161 | 1,047 | 2,208 / 6,000（36.80%） |
| SC91 常规选牌 | 2,969 | 1,150 | 1,024 | 2,174 / 6,000（36.23%） |

整局通关率相对旧版下降 0.65 个百分点，近似 95% 配对区间为 −2.01 至 +0.71。相对同池跳过组下降 0.57 个百分点，区间为 −1.21 至 +0.07。按种子先平均两种打法的通关差，再用种子间标准差估算区间。两项区间均跨过 0，目前没有充分证据表明通关率稳定上升或下降。

另用稳守策略进入小战、精英、守关各 100 场，固定入场状态和牌序，将一张基础攻击或防御替换为「以战养剑」。300 场中有 183 场打出过该牌，6 场转为达标，6 场不再达标，净变化为 0。达标含成功撤离，敌方逃脱不算达标。自动出牌策略不会刻意为「一剑封喉」留剑意，仍需真人试打判断连击转蓄剑的体验。

## 复跑

从项目根目录运行。第一步按[平衡模型](../Model.md)执行四职业预检和小样本回归。

```bash
set -e
MONO=/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/Resources/Scripting/MonoBleedingEdge/bin
OUT=Logs/SwordSC91Rerun
python3 Tools/balance.py --seeds 60 --quota 2 --out "$OUT/Smoke"
simulate_swordsman() { "$MONO/mono" "$OUT/Smoke/Balance.exe" "$@"; }
simulate_swordsman run Infantry "$OUT/SC90" 3000 0 --sc90
simulate_swordsman run Infantry "$OUT/Skip" 3000 0 --skip-training
simulate_swordsman run Infantry "$OUT/SC91" 3000 100
simulate_swordsman pairs Infantry "$OUT/SC91"
```
