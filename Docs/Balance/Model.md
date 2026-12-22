# 平衡回归模型与复跑

从项目根目录运行。需要 Python 3.9+、项目使用的 Unity 自带 Mono。默认从 ProjectVersion.txt 找安装目录，换机器可把环境变量 MONO 指向 Mono 的 bin 目录。无需打开 Unity，也不会写入玩家存档。

```sh
# 与已保存的 SC76 基线比较，并复测长平和盾兵首战
python3 Tools/balance.py --baseline Docs/Balance/SC76 --followups

# 开发时先跑少量种子，输出到独立目录
python3 Tools/balance.py --seeds 60 --quota 4 --out Logs/BalanceSmoke

# 已有完整明细时，单独重建汇总，或补跑专项
python3 Tools/balance_report.py Logs/BalanceCurrent Docs/Balance/SC76
python3 Tools/balance_curve.py Logs/BalanceCurrent
python3 Tools/balance_followups.py Logs/BalanceCurrent
```

## 数据校验先于模拟

1. 直接将 [Battle.cs](../../Assets/Scripts/Battle.cs) 和 [Campaign.cs](../../Assets/Scripts/Campaign.cs) 分别与 [现有规则测试](../../Tests/BattleChecks.cs)、[策略程序](../../Tests/Balance.cs) 编译。以 Campaign.Version 新开战役，采用菜单当前的四个 StarterSet，无新手固定手牌、无局外解锁。核对版本、职业、生命上限、缩放单位、起始牌多重集、回读后的手牌、卡牌编号和当前版本 CardInfo。若当版没有同名通关样例，用现有通关动作在当前版本逐步重新验证，要求完整通过三关。实际采用的文件见 audit.log。
2. 默认运行夷陵、天阶、起手、敌方行动、牌面及四职业九组规则检查。--full 切到项目全量兼容性长测。编译、回放或断言失败立即停止。inputs.json 保存两份规则源码和两份模拟源码的 SHA-256，期间源码改变则停止汇总。模拟程序和游戏共用同一套代码，这能排除抄数或另写公式造成的偏差。数值设计本身、牌面文字与代码是否完全相符，仍需要独立的规则用例。
3. 每个普通战役结束后，使用游戏的 RunAction.TryRead 回读整个战报，检查逐步动作、牌组、血量、回合、战斗结果和通关数。专项替换不属于客户端合法获得牌的过程，故仅进房前的前缀可直接回放。每组用原牌替换自身一次，要求动作串、结果、血量和轮次完全重现。每次换牌都核对同一敌阵、初始血量、敌人防御和预计伤害、粮草、距离、手牌及抽牌堆的逐位差异。
4. 不同版本请分别指定 --out，使用完成后打印的 summary 目录。失败时目录可能留有上次汇总，不应使用。--baseline 指向另存的汇总目录，要求同种子数量与配额。changes.csv 列出增删和变动项。模型源码变化会警告，策略变动和数值变动应分开比较。

## 两个估计目标

**战役难度**　 对每个职业和策略分别从种子 0 到 N−1 开局，令 Cᵢ 为游戏 ClearedActs，估计到第 j 关的累计通过率为 Σ1[Cᵢ≥j]/N。相邻累计人数相除得到过关条件下的下一关通过率。三关通关按游戏判定，含允许推进的撤退、班师等分支，不纳入不可击败的终局伤害挑战。整局超时留在总分母，单列为未完成。相同种子复用地图，职业、选牌和战斗动作会改变随机流，不能把不同职业后续遇敌当作一一配对。

**单卡强度**　 对每个职业，从稳守策略的真实进房前状态抽取样本。每个种子最多取一战。按 ⌊seed/3⌋ mod 3 分配小战、精英、守关，按 ⌊seed/9⌋ mod 2 决定最早取第一关或第二关。排除第一关前三步、家书锁牌、无基础攻防可换、连战第二场。每类最多取 quota 个不同种子。所有候选在相同的环境中替换一张未标天生的基础攻或防，两者按样本序号交替。保持牌数不变，在洗牌前替换。对照包含原牌组，实验组只有这一处不同，不触发拿牌时附带的赠牌。后续出牌、抽牌和敌方行动按实际引擎自然分化。

- 单战目标为游戏 Phase.Held，含成功撤离。Escaped 表示敌人逃脱，可能仍能推进。Overrun 记录战败。80 次行动回合或一轮连续 64 次打牌未结束标为 Limit。单战通过率差只取双方均已结束的样本。令 dᵢ=1[实验达标]−1[对照达标]，则 Δ百分点=100×Σdᵢ/n，标准误=100×sd(d)/√n。gained 和 lost 是从未达标变为达标、反向变化的次数。另列两边超时数。若某张牌能打破僵局，必须结合超时变化解读。
- 血量收益和提速只对两边都达标的样本求均值，分别为实验剩余生命减对照、对照轮数减实验。正值有利。包括用药、失血和复活效果。记录该牌名曾经打出的场数，原牌组有同名牌时无法区分副本。不能仅挑选打出过的局来算强度。
- 整局比例提供 Wilson 95% 区间。单卡对翻转对进行双侧精确符号检验，并对全部职业×卡牌的主检验做 Holm 校正。把校正后 p<0.05 当作优先复核信号。三个房型分项只探索，不据此宣称显著。固定种子、策略与样本筛选限制了推断范围，区间和检验只用于判断模拟差异的稳定性。
- 天阶牌按已持有一张测试，不做稀有度折扣。候选从满解锁天阶池、普通池和起始牌去重。整局策略跳过可选战后与商店天阶牌，保留事件、自动赠牌和规则强制发放。没有估算掉率。依赖满弦、孤骑、剑意、失血等条件的牌应在专门构筑里补测。

## 策略与盲区

guard 和 rush 共用选路、牌库成长和目标选择，只改变来袭时基础防御牌的优先级。二者都看当前意图和 PreviewAttack，优先斩杀，按固定启发式权重使用支援牌。不会穷举连招、预知下一抽或主动设计无限循环。锦囊只使用部分类型。策略分是决策偏好，不参与游戏结算。新牌若没有特别规则，会走费用、品阶、攻击预览等通用逻辑。played 很低时应先检查策略是否理解其条件。

按种子分组调整问号与精英偏好，优先能回血的营地和有钱可买的商店。战后按固定优先级选牌，19 张起提高门槛。长平、街亭守关、乌江、岳飞分支按种子奇偶选，街亭开局反对马谡，宜安守营，潼关坚守，漠北护送，碧蹄馆炮车，土木堡护驾。固定脚本只能代表一组打法。怪物表按实际到达的战斗统计，受关次、到场血量、路线和幸存者偏差影响。尤其要分开看襄樊两场连战和脚本选择撤离的夷陵。

## 新增内容如何查

- 加牌后同步游戏的 Card、BuildCards、RankOf、职业限制与可获得池，给 BattleChecks 添加独立机制断言。查 cards.tsv 的 roles 与 state，再查 effects.csv 的 valid、played、翻转、超时、血量与轮次。outside 表示有编号但未进入候选集合。SC76 的例外为旧斥候和两张续鼓。临时牌和负面牌随原有机制执行。吞掉一次攻击、结束战斗前发奖励、额外回合等边界尤其需要规则测试。
- 新增怪物后把它接入正式遭遇池。检查 baseline.json 的 unobservedEncounters，再查 monsters.csv 按职业、关次和房型分组的 n、deathPct、escape、limit、hpLoss、p90Loss、rounds。死亡率分母包含全部到场局，损血与轮次排除超时，净损血含战败与治疗。普通敌群按 EnemyKey 和显示名归组，非专属新敌人若与已有组同名应补充分组键。具体阵容与起始面板见 fights.tsv。缺样本应扩大种子范围或补目标分支。
- 默认明细在 Logs/BalanceCurrent/<职业>/。runs.tsv 是完整战报，samples.tsv 是房型、入口列与进房前回放，pairs.tsv 是逐卡结果。--followups 调用 [长平双分支](../../Tests/BalanceBranch.cs) 和 [首战伤害上界](../../Tests/BalanceOpening.cs) 专项。前者从首关长平决策前分别执行两个分支，回读两份完整结果，且原分支必须匹配原战报。后者仅对无额外资源、单溃兵、现行盾兵起手四种牌型成立。若未来修改被动、伤害来源或流言持续时间，应更新该证明。专项明细为 branches.tsv、opening.tsv 和 shield-study/Shield/pairs.tsv。

## 核对历史基线

SC76 测试时规则文件尚未全部提交。为便于核对，[规则差异](SC76/rules.patch) 只记录相对本地提交 ca82a383faeb7ce8a45a6f8d02af316a305f8c8b 的变动。以下命令只向 Logs 下的独立目录输出，不能把旧规则覆盖到当前游戏。生成文件的 SHA-256 应与 [baseline.json](SC76/baseline.json) 一致。

```sh
mkdir -p Logs/SC76Reference
git show ca82a383faeb7ce8a45a6f8d02af316a305f8c8b:Assets/Scripts/Battle.cs > Logs/SC76Reference/Battle.cs
git show ca82a383faeb7ce8a45a6f8d02af316a305f8c8b:Assets/Scripts/Campaign.cs > Logs/SC76Reference/Base.cs
patch -s -o Logs/SC76Reference/Campaign.cs Logs/SC76Reference/Base.cs Docs/Balance/SC76/rules.patch
shasum -a 256 Logs/SC76Reference/Battle.cs Logs/SC76Reference/Campaign.cs
```

日常运行始终读取工作区游戏源码。专项长平配对中，核验的是决策前状态。移除宝物会改变随机序列，抽到梦魇会损失 3 点生命，故单列分叉后起手生命不同的样本数。

## 三关试验目标

`balance.py` 会执行 `balance_curve.py`。其 `TARGETS` 按关次保存项目试验目标，按当前版本自然进入每一关的战役数计算。正式通关以第三关结算为止，史外挑战需另记。固定策略用于版本对比，不能估计真人绝对胜率。

- `summary/targets.csv` 给出四职业与总体的进关数、通过数和区间判定，按未取整比例比较。
- `summary/pressure.csv` 按关次与节点类型统计战败、超时、存活净掉血、首轮结算和同局同关同名同类敌人重复出现的次数。存活包含撤退和逃脱。净掉血含战内治疗。
- `summary/curve.csv` 展开各打法和死亡节点。`chapter_curve.csv` 和 `threats.csv` 可追到具体章节和敌人。示例见 [SC85 与 SC86 对照](SC85/README.md)。
