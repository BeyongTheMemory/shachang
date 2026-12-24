# 个人战史

从主菜单底部「选项」和「成就」之间的「战史」翻开卷册。行军途中可点左上角的战役名，夷陵则从点名册进入。开场的「翻阅前世」和首次结算的「翻阅战史」会暂停当前画面，合卷后回到原处。

## 游戏内画面

下图由 Unity 读取本地测试战报后截取。目录保留了未达成的结局，方便查看线索和完成度。

| 入口 | 总览 | 战役篇 |
| --- | --- | --- |
| ![主菜单](Menu.png) | ![个人战史](Overview.png) | ![夷陵之战](Yiling.png) |
| 正文 | 后话 | 战报 |
| ![点名](Story.png) | ![白帝城点将](Echo.png) | ![战报](Report.png) |
| 对照前世 | 人物 | 列传 |
| ![两次行军](Compare.png) | ![傅肜](Fu.png) | ![小将列传](Bio.png) |
| 线索 | 初次入史 | 开场回忆 |
| ![线索](Hint.png) | ![入史](First.png) | ![前世](Memory.png) |
| 人物名录 | 后世来信 | 微信布局下的短屏预览 |
| ![人物名录](People.png) | ![后世来信](Letters.png) | ![短屏预览](Short.png) |

## 微信模拟器验收

在 SC93 导出包中从[主菜单](WeChatMenu.png)打开战史。为复测分支，在隔离副本中将存档放入内存，沿用相同的游戏程序和资源。测试从平行世界 201 的夷陵第七轮开始，使用 `Tests/Yiling.txt` 中「六旗破吴」战报去掉最后一次出牌后的进度。

| 击退陆逊 | 对照上次行军 | 改走已收录的撤离结局 |
| --- | --- | --- |
| ![六旗破吴首次入史](WeChatFirst.png) | ![军需官与接应傅肜](WeChatCompare.png) | ![六旗俱归不重复盖章](WeChatRepeat.png) |

## 收录规则

- [战役判定](../../../Assets/Scripts/Campaign.cs)在离开战役前保存实际选择和战果。襄樊击败徐晃后还需完成吕蒙一战。土木堡按天子、三营和张辅的实际情况判定。夷陵在傅肜所在的岔路选择军需官才记录这条信息。
- [篇目和文案](../../../Assets/Scripts/ChronicleText.cs)包含 12 场战役、37 种结局、15 名人物和 14 段后话。各章结局按固定顺序编号，已有编号需保持稳定。战败单独留存。可留意一条线索，达成时自动取消。
- 后话只在实际做出选择后写入，保留抉择和结果。除「家祭无忘告乃翁」标明跨轮回外，均在同一次轮回内追溯前缘。
- [本机存档](../../../Assets/Scripts/Chronicle.cs)与原有战绩同存。每种结局留存首次、最近、最佳和最近一次有后话的记录，相同记录合并。最佳先看剩余生命，再看守关轮次。额外回放码共用 160 KiB，优先保留近期回放，超出后仍可阅读摘要。只在主菜单提供回放，旁观不写入战史。
- 旧档优先重放可核验的本机战报与续玩进度。同一轮回的当前战绩和续玩进度只算一次。仅有成就证据的条目标成「旧成就」，不生成职业、轮次或选择。

## 资源与验证

[图集和生成提示词](Art.md)记录了新增的三张插画图集和一张头像图集。运行 `node Tools/chronicle_atlas.cjs` 从新旧图集重新生成目录缩略图。微信沿用按需下载。翻页和盖印各使用一个短音效。

在项目根目录用 Unity 的 Mono 运行以下检查。测试读取项目已有战报和[土木堡补充战报](../../../Tests/ChronicleTumu.txt)，逐一检验回放终点、四种留存规则、去重、线索及结局覆盖。

```bash
MONO=/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/Resources/Scripting/MonoBleedingEdge/bin
mkdir -p Logs/Chronicle
"$MONO/mono" "$MONO/../lib/mono/4.5/csc.exe" -nologo -out:Logs/Chronicle/Checks.exe Assets/Scripts/{Battle,Campaign,Chronicle,ChronicleText}.cs Tests/ChronicleChecks.cs
"$MONO/mono" Logs/Chronicle/Checks.exe
```
