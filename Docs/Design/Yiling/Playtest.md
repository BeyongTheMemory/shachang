# 夷陵之战 · SC75 实机回放

首组画面来自微信开发者工具模拟器，分辨率 540 × 1166。其余画面来自 Unity Mac 试玩包，分辨率 540 × 960。打开[回放记录](../../../Tests/Yiling.txt)，复制每行第二列到游戏中即可复查。可用[试玩脚本](../../../Tools/试玩夷陵之战.command)直接从六队齐聚的马鞍山开战。

## 微信小游戏

| 两侧护驾 | 第 3 轮击破中军 | 乘舟撤离 |
| --- | --- | --- |
| [![两侧护驾](Gameplay/WXBoss.png)](Gameplay/WXBoss.png) | [![护驾过场](Gameplay/WXEscort.png)](Gameplay/WXEscort.png) | [![乘舟撤离](Gameplay/WXBoat.png)](Gameplay/WXBoat.png) |

以上三张分别取自种子 162、70、201 的本地回放。模拟器与标准包使用相同的 WASM 与资源，验收副本附加了回放启动参数。

## 分路与支援

种子 192 的第 14 步走左侧救傅肜，走中间进入军需官。选军需官后直接离店，余下路线只剩五队。回放 `ShopExit` 在第 4 轮乘舟撤离，`ShopVictory` 则在第 5 轮击退陆逊。两份战报都是 5/6，傅肜断后未归。种子 162 的 `Count6` 展示六处全救的起手。

| 傅肜与军需官 | 空手离店后抵达马鞍山 | 六旗齐聚 |
| --- | --- | --- |
| [![傅肜与军需官](Gameplay/ShopFork.png)](Gameplay/ShopFork.png) | [![空手离店后抵达马鞍山](Gameplay/ShopBoss.png)](Gameplay/ShopBoss.png) | [![六旗齐聚](Gameplay/Count6.png)](Gameplay/Count6.png) |

| 军需官路线 · 第 4 轮乘舟撤离 | 同一场开局 · 第 5 轮击退陆逊 |
| --- | --- |
| [![收拢残军](Gameplay/ShopExit.png)](Gameplay/ShopExit.png) | [![反击马鞍山](Gameplay/ShopVictory.png)](Gameplay/ShopVictory.png) |

## 击破中军后继续出牌

种子 70 第 3 轮出击击破封路盾兵，护驾过场结束后继续用出击攻击陆逊。第 4 轮起手先抽山路撤离，陆逊仍会火攻 30。车阵与水路分别取自种子 192 和 201。

| 击破中军前 | 赵云护驾 | 同轮继续攻击 |
| --- | --- | --- |
| [![击破中军前](Gameplay/Before.png)](Gameplay/Before.png) | [![赵云护驾](Gameplay/Escort.png)](Gameplay/Escort.png) | [![同轮继续攻击](Gameplay/Opened.png)](Gameplay/Opened.png) |

| 下轮先抽山路撤离 | 车阵支援 | 乘舟撤离 |
| --- | --- | --- |
| [![下轮先抽山路撤离](Gameplay/Land.png)](Gameplay/Land.png) | [![车阵支援](Gameplay/Cart.png)](Gameplay/Cart.png) | [![乘舟撤离](Gameplay/Boat.png)](Gameplay/Boat.png) |

## 战报

| 夜走白帝 | 收拢残军 | 六旗俱归 |
| --- | --- | --- |
| [![夜走白帝](Gameplay/夜走白帝.png)](Gameplay/夜走白帝.png) | [![收拢残军](Gameplay/收拢残军.png)](Gameplay/收拢残军.png) | [![六旗俱归](Gameplay/六旗俱归.png)](Gameplay/六旗俱归.png) |

| 反击马鞍山 | 六旗破吴 | 火断归途 |
| --- | --- | --- |
| [![反击马鞍山](Gameplay/反击马鞍山.png)](Gameplay/反击马鞍山.png) | [![六旗破吴](Gameplay/六旗破吴.png)](Gameplay/六旗破吴.png) | [![火断归途](Gameplay/火断归途.png)](Gameplay/火断归途.png) |
