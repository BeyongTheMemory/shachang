# 无限沙场 · Q 版像素图集与帧表

**[SC82 叛军图录](../Morale/UnitBoard.png)**　[Rebels.png](../../../Assets/Resources/Jieting/Pixel/Rebels.png) 按行排列鼓手、锐卒、力士、盾卫，各四帧。鼓手和锐卒的第二帧为奔跑，力士和盾卫的第二帧分别为举锤和立盾。最后一列为倒地。[战场动作](../Morale/FieldBoard.png) · [生成记录](../Morale/Generation.md)

[风格基准](ArtDirection.md) · [实机画面](Gallery.html) · [Unity 素材目录](../../../Assets/Resources/Jieting/Pixel/) · [生成记录](Chibi/Generation.md)

## 战场和动作

按原图左上角起算，先行后列。角色以 [PixelFrames.cs](../../../Assets/Scripts/PixelFrames.cs) 中的实际边界为准，每帧记录左、上、右、下、支撑点横坐标、地面行与目标高度。廉颇、盾兵、主将接敌和座椅沿用 [TroopMesh.cs](../../../Assets/Scripts/TroopMesh.cs) 的守寨帧。换图时同步检查 [Troops.shader](../../../Assets/Resources/Jieting/Troops.shader) 的纹理顺序。

| 图集 | 排布 | 每行内容 |
| --- | --- | --- |
| [Aftermath](../../../Assets/Resources/Jieting/Pixel/Aftermath.png) | 2 列 × 2 行，单格 64 × 64 | 第一行是刻「楚」的破损虎符、谪仙酒壶，第二行是龙胆亮银枪、不倒的军旗。用 [图集脚本](../../../Tools/export_aftermath.cjs) 生成 |
| [YilingEscort](../../../Assets/Resources/Jieting/Pixel/YilingEscort.png) | 8 列 × 9 行 | 护驾突围 72 帧，每帧 256 × 156。图集上限 2048 |
| [YilingZhao](../../../Assets/Resources/Jieting/Pixel/YilingZhao.png)、[YilingLiu](../../../Assets/Resources/Jieting/Pixel/YilingLiu.png) | 单图 | 赵云、刘备在主将两侧，马蹄对齐，身高按主将的 80% |
| [YilingStory](../../../Assets/Resources/Jieting/Pixel/YilingStory.png)、[YilingCamp](../../../Assets/Resources/Jieting/Pixel/YilingCamp.png) | 四格、单图 | 火场、江边、退兵、归营与战场背景 |
| [RiverDawn](../../../Assets/Resources/Jieting/Pixel/RiverDawn.png) | 2 × 2 | 江边坐石、上马、渡口战场、登船 |
| [XiangYuRear](../../../Assets/Resources/Jieting/Pixel/XiangYuRear.png) | 单图 | 项羽背向并骑，白披风与乌骓，马蹄与玩家对齐 |
| [LiBaiRear](../../../Assets/Resources/Jieting/Pixel/LiBaiRear.png) | 双帧 | 左侧待机、右侧出剑，脚底分别取 (449,832) 与 (1158,844)，按主将身高的 80% 缩放 |
| [MoonRiver](../../../Assets/Resources/Jieting/Pixel/MoonRiver.png) | 单图 | 永王舟师夜战背景。三艘小船按护送进度独立离场 |
| [YongwangStory](../../../Assets/Resources/Jieting/Pixel/YongwangStory.png) | 2 × 2 | 秦州、江口、送别、重聚。江口分镜兼作渡船牌图 |
| [WujiangRanks](../../../Assets/Resources/Jieting/Pixel/WujiangRanks.png) | 4 × 4 | 哨骑、弩骑、卫骑、汉将。每行依次待机、前进、出手、倒地 |
| [Yian](../../../Assets/Resources/Jieting/Pixel/Yian.png) | 4 × 4 | 李牧持剑、桓齮出击、赵国边骑、黑鸦哨与舍身救主及黑骑和李牧败退 |
| [YianStory](../../../Assets/Resources/Jieting/Pixel/YianStory.png) | 单图 | 分兵议事使用上部双将肖像，战役图鉴显示全图。[生成记录](Chibi/Yian/Generation.md) |
| Chibi | 4 × 4 | 骑将、盾兵、发令和空椅、挥斧与败退 |
| QMotion | 4 × 3 | 背向疾驰、转向正面、正面疾驰与格挡受击 |
| [Squad](../../../Assets/Resources/Jieting/Pixel/Squad.png) | 4 × 4 | 我方普通骑兵、虎豹骑各八帧，含待机、疾驰、刺击、受击和归队。[动作图与实机截图](Chibi/Squad/Generation.md) |
| [Shield](../../../Assets/Resources/Jieting/Pixel/Shield.png) | 3 × 4 | 上两行是红缨主将，下两行是双手持大盾的召唤兵。各自按待机、两帧行进、出击、格挡、正面头像排列。原图见 [ArtSource/Shield](../../../ArtSource/Shield)。 |
| QArmy | 4 × 4 | 中军、长枪兵、赵军先锋、虎豹骑 |
| QGenerals | 4 × 4 | 赵括、张郃、徐晃、金兀术 |
| QCommand | 4 × 4 | 吕蒙、溃兵、斥候、两格路障和两格关羽 |
| QOutlaws | 4 × 4 | 山贼、头领、飞贼、流寇 |
| QWild | 4 × 4 | 小狼、狼王、凶虎、巨熊 |
| BattleFx | 按特效取帧 | [接敌与防御特效](UnityMotion.md)，保留 [PixelFX 许可](PixelFX-License.txt) |

QFields 为 3 × 3，第一行是旷野、赵营、松林，第二行是山道、街亭山顶、街亭城池，第三行是金营、北伐平原、襄樊江岸。廉颇守寨独立使用 ChibiFort。战场分段拉伸见 [DrawTerrain](../../../Assets/Scripts/Jieting.cs)。

## [战役专属遭遇](../ChapterEncounters/README.md)

[夷陵图集](../../../Assets/Resources/Jieting/Pixel/YilingRanks.png) 使用 8 行 × 4 列，依次为追兵、火卒、盾兵、弓手、矛手、督军、校尉、陆逊。每格 64 × 64，脚底基准在第 61 像素。[导出脚本](../../../Tools/export_yiling.cjs) 和 [帧表](../../../Assets/Scripts/ChapterFrames.cs) 应保持一致。

最初九关共 28 种阵容，使用 12 张透明图集。每张图集四行，每行一个角色，四列分别是待机、行进、出击、战败。雁门骑兵和燕军铁骑第四列为背向驰离，归队和败退均使用该帧。由内置 ImageGen 参照 QArmy 绘制，原图为 1254 × 1254，Unity 按 512 像素上限导入。

| 图集 | 第一行 | 第二行 | 第三行 | 第四行 |
| --- | --- | --- | --- | --- |
| [ZhaoRanks](../../../Assets/Resources/Jieting/Pixel/ZhaoRanks.png) | 赵军斥候 | 盾阵 | 赵军弓手 | 守将 |
| [YanmenRanks](../../../Assets/Resources/Jieting/Pixel/YanmenRanks.png) | 赵军伏兵 | 赵军前卫 | 雁门骑兵 | 骑将 |
| [SteppeRanks](../../../Assets/Resources/Jieting/Pixel/SteppeRanks.png) | 匈奴游骑 | 匈奴弓骑 | 亲卫 | 万骑长 |
| [CaoRanks](../../../Assets/Resources/Jieting/Pixel/CaoRanks.png) | 曹军先锋 | 盾兵 | 曹军步卒 | 曹军校尉 |
| [WuRanks](../../../Assets/Resources/Jieting/Pixel/WuRanks.png) | 东吴水军 | 白衣兵 | 吴军水兵 | 吴军校尉 |
| [WeiRanks](../../../Assets/Resources/Jieting/Pixel/WeiRanks.png) | 魏军斥候 | 断粮队 | 魏军盾兵 | 魏军骑督 |
| [YanRanks](../../../Assets/Resources/Jieting/Pixel/YanRanks.png) | 叛军诱兵 | 山间伏兵 | 燕军铁骑 | 燕军骑将 |
| [JinRanks](../../../Assets/Resources/Jieting/Pixel/JinRanks.png) | 女真弓手 | 铁浮屠 | 拐子马 | 金军统领 |
| [OiratRanks](../../../Assets/Resources/Jieting/Pixel/OiratRanks.png) | 瓦剌劫掠队 | 瓦剌前军 | 围猎骑兵 | 瓦剌头领 |
| [BitiRanks](../../../Assets/Resources/Jieting/Pixel/BitiRanks.png) | 足轻枪兵 | 铁炮足轻 | 护卫武士 | 武士大将 |
| [CavalryRanks](../../../Assets/Resources/Jieting/Pixel/CavalryRanks.png) | 赵军先锋 | 赵军边骑 | 虎豹骑 | 金军游骑 |
| [GuardRanks](../../../Assets/Resources/Jieting/Pixel/GuardRanks.png) | 瓦剌游骑 | 燕军诱兵 | 左右铁炮 | 万骑长麾下游骑 |

[阵容对应表](../../../Assets/Scripts/ChapterRanks.cs)按战斗和站位选取角色，[帧表](../../../Assets/Scripts/ChapterFrames.cs)记录每帧的取图范围、脚底或马蹄落点与高度。前十张图集用 QWild 采样器，后两张用 QOutlaws。每场同一采样器只绑定一张图，离开专属战斗时恢复。这两张原图仍用于野兽和流寇等通用敌人。

## 卡牌与界面

[四种卡框](CardRanks.html)共用原插画。[JietingCardFrames.cs](../../../Assets/Scripts/JietingCardFrames.cs) 按品级缓存四张 80 × 144 的透明像素边框，上下各预留 4 像素给纹饰。手牌、牌堆、详情、选牌和商店共用同一套配色。卡面不写品级，发光金边仅用于额外效果提示。

| 图集 | 排布 | 按行读取 |
| --- | --- | --- |
| ChibiCards | 3 × 2 | 出击至冲锋五张基础牌和主将头像 |
| QCardsA | 4 × 3 | Card.Wind 至 Card.Doubt，含鼓舞各阶段 |
| QCardsB | 4 × 3 | Card.Thunder 至 Card.Flood，最后一格为羽扇 |
| [LeadCharge](../../../Assets/Resources/Jieting/Pixel/LeadCharge.png) | 单图 | 一骑当先，导入上限 256 像素 |
| [LongRaid](../../../Assets/Resources/Jieting/Pixel/LongRaid.png) | 单图 | 长途奔袭，导入上限 256 像素 |
| [CavalrySupport](../../../Assets/Resources/Jieting/Pixel/CavalrySupport.png) | 3 × 1 | 从左到右为游骑掩护、轻骑劫粮、飞骑传书 |
| [ChargeSupport](../../../Assets/Resources/Jieting/Pixel/ChargeSupport.png) | 3 × 1 | 从左到右为回马列阵、趁势夺粮、重整旗鼓 |
| [DistanceTools](../../../Assets/Resources/Jieting/Pixel/DistanceTools.png) | 3 × 1 | 从左到右为勒马拒敌、轻装疾行、快马加鞭 |
| [RiderSupport](../../../Assets/Resources/Jieting/Pixel/RiderSupport.png) | 3 × 1 | 从左到右为铁骑护主、以战养战、招兵买马 |
| [ShieldTactics](../../../Assets/Resources/Jieting/Pixel/ShieldTactics.png) | 3 × 2 | 盾击、盾刺、并肩作战、补充兵员、铜墙铁壁、盾墙推进 |
| [ShieldResolve](../../../Assets/Resources/Jieting/Pixel/ShieldResolve.png) | 5 × 2 | 苦肉计、燃血、以血筑墙、背水一战、浴血奋战、血肉长城、向死而生、绝境反击、不屈、死战不退 |
| [ShieldManeuvers](../../../Assets/Resources/Jieting/Pixel/ShieldManeuvers.png) | 3 × 2 | 见招拆招、震慑、增援、盾墙冲撞、卸甲、破阵 |
| [ShieldCounters](../../../Assets/Resources/Jieting/Pixel/ShieldCounters.png) | 3 × 1 | 格挡反击、借力打力、后发制人 |
| [ShieldArts](../../../Assets/Resources/Jieting/Pixel/ShieldArts.png) | 3 × 2 | 藏锋、掩护突击、重整盾阵、以守为攻、同袍之义、万夫莫开 |
| QGuide | 3 × 2 | 沙场、主将、廉颇、关羽、赵括、诸葛亮 |
| QStories | 3 × 3 | 夜营、山路、献计，议事、设防、金牌，襄樊驻守、将领、援军 |
| QMap、RouteClouds | 独立 | 行军底图与云带，路线、房间、当前位置由游戏绘制 |
| OpeningDusk、OpeningWindow | 独立 | 开场背景与提问框 |
| Items、Marks、Dialogs | 各 4 × 4 | 锦囊与宝物、地图与状态、窗口图标 |
| QLandscapes | 4 条横幅 | 胜利、雨夜、军营、城寨 |

所有卡图由 DrawCardArt 取样。已有 Card 数值用于回放，新增插图时单独映射格位。窗口和按钮共用 [PixelStyle.cs](../../../Assets/Scripts/PixelStyle.cs)。[导入规则](../../../Assets/Editor/TroopSheets.cs) 统一设置点采样和导入上限。

基础三张图见[守寨记录](Chibi/Art.md)，本次新增 13 张图见[内置 ImageGen 提示词](Chibi/Generation.md)。原版素材及元数据放在[历史存档](../../../ArtSource/Legacy/BeforeChibi/)，其中的[生成记录](../../../ArtSource/Legacy/BeforeChibi/FullArt.md)保留了沿用的物品、图标和云带来源。
