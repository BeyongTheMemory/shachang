# SC94 宝物实机与回放

从[检查点文件](../../../Tests/RelicsSC94.txt)复制每行空格后以 `SC94-` 开头的完整回放码。在游戏内载入回放后接管，即可从该处继续。还可以用[完整三关回放](../../../Tests/ChapterVictorySC94.txt)检查跨关结算。

## 问号房

| 军中立誓 | 荒院 | 隔世回哨 |
|---|---|---|
| ![立誓](Oath.png) | ![荒院](Well.png) | ![回哨](Raven.png) |
| `Oath` 只展示一件宝物。可收下或放弃。 | `Well` 确认深入才扣血，分两次结算。 | `Raven` 选择留守后，用 `defend` 对照下一战的开场防御。 |

## 临时牌

| 王平送水 · `water` | 两面夹击 · `pincer` | 换令 · `jade` |
|---|---|---|
| ![王平送水详情](water-detail.png) | ![两面夹击详情](pincer-detail.png) | ![换令详情](jade-detail.png) |
| [街亭送水起手](water.png) | [街亭夹击起手](pincer.png) | [北伐换令起手](jade.png) |

## 设防和战果

| 街亭设防 | 王平送水 | 赵军夜退 |
|---|---|---|
| ![王平接应](fan.png) | ![接应手牌](water.png) | ![破营战果](camps.png) |
| `fan` 支持马谡后只能上山，在设防时选择接应。 | `water` 可留到后续回合，也可整场不用。 | `cut` 和 `cutfight` 分别定位到献计和战斗。对照 `camps` 破营结果，检查普通选牌。 |

北伐用 `deadline` 和 `march` 检查限日进兵的成本与轮数，用 `early` 和 `late` 对照限日破敌与逾期班师。两者都不会解锁家祭。`jade` 可试用「换令」将一张牌置底，或直接结束首轮。

## 构筑

| 武穆遗书 | 太公阴符 | 军令状 |
|---|---|---|
| ![追加训练](wumu.png) | ![临时起手](temporary.png) | ![精英五选一](five.png) |
| `wumu` 现有 120 军功。确认再删一张扣 100，结束训练不扣。 | `choose` 指定副本，`temporary` 检查起手牌左侧第一张。战后保留原牌。 | `five` 可选择第五张或跳过。此回放同时持有孙子兵法。 |

## 复查

[规则测试](../../../Tests/RelicChecks.cs)和[战斗回归](../../../Tests/BattleChecks.cs)分别与 `Assets/Scripts/Battle.cs`、`Assets/Scripts/Campaign.cs` 编译。[列传测试](../../../Tests/ChronicleChecks.cs)还要包含 `Chronicle.cs` 和 `ChronicleText.cs`。测试均从项目根目录运行。重拍实机截图可使用下列命令，输出位置见日志的 `Preview saved in` 行。

```bash
"Builds/Jieting.app/Contents/MacOS/无限沙场" -screen-width 405 -screen-height 720 -screen-fullscreen 0 -jietingPreview -checkRelics "$PWD/Tests/RelicsSC94.txt" -logFile "$PWD/Logs/SC94-preview.log"
```
