# 无限沙场 · 像素美术风格指南

**战国军阵，16 位像素风，写实比例略作夸张。** 从青披风骑将的背后看向敌阵。远处用山色和天光交代时辰，近处用旗帜、甲胄和兵器区分阵营。战场中间留出一条能看清冲锋、交锋和回撤的路。

| 廉颇守寨 | 松林狼群 | 行军图 |
| --- | --- | --- |
| [![暮色下的守军与青披风骑将](../../../Docs/Design/Pixel/Preview/LianPoFort.png)](../../../Docs/Design/Pixel/Preview/LianPoFort.png) | [![林间冷光与狼王轮廓](../../../Docs/Design/Pixel/Preview/WolfForestElite.png)](../../../Docs/Design/Pixel/Preview/WolfForestElite.png) | [![山河围合的行军路线](../../../Docs/Design/Pixel/Preview/Jieting.png)](../../../Docs/Design/Pixel/Preview/Jieting.png) |
| 暖色天际线衬出深色守军 | 林地压低明度，狼背留亮边 | 山水收在两侧，路线占据中央 |

画面以 [Unity 实机图集](Gallery.html) 为准。查图集格位和素材提示词见[资源与帧表](FullArt.md)，查动作时序和 PixelFX 导出见[战斗动作](UnityMotion.md)。

## 像素与光色

- **先画大轮廓。** 用连续的色块和有意安排的阶梯边缘塑形。每种材质先用 3～4 档明暗概括，最后在枪尖、甲片转折和马鬃上补少量高光。人物外缘选择性加深，内部细节用色差分开。
- **冷暖分层。** 靛蓝远山、冷松影和深色铁甲托住杏黄天光、赭土地面与朱红旗帜。日照方向保持一致，背光一侧留窄亮边。营火只照亮附近，避免整屏泛光。
- **控制细节密度。** 脸、武器和动作接触点最清楚，远山和地表用大块明暗。避开满地碎石、均匀噪点、平滑喷枪渐变和把写实插画缩小后再加马赛克的做法。

## 场景与角色

战斗采用竖屏、略俯视的四分之三视角。主将在下方近景，敌方主将居后，中军靠前，两翼分列。队伍内部紧凑，队伍之间留出能分辨目标的间距。头顶名牌要避开脸和武器的关键轮廓。

| 场景 | 关键形状与用色 | 保持清楚的区域 |
| --- | --- | --- |
| [旷野](../../../Docs/Design/Pixel/Preview/BattleKits.png) | 晴空、蓝灰山城、红旗和黄土 | 阵列之间的开阔地 |
| [廉颇守寨](../../../Docs/Design/Pixel/Preview/LianPoFort.png) | 暮色、封门横木、拒马与两侧火盆 | 虎皮座椅、斧刃和盾墙 |
| [赵括出阵](../../../Docs/Design/Pixel/Preview/ZhaoKuoSortie.png) | 敞开营门、霞光与向前延伸的车辙 | 门前后排的马蹄和影子 |
| [松林](../../../Docs/Design/Pixel/Preview/FierceTiger.png) | 冷青树影、薄雾和斜射光 | 野兽的背线、爪子和扑击路径 |
| [山道](../../../Docs/Design/Pixel/Preview/BanditPassAttack.png) | 暖色峡壁、残车与稀疏枯草 | 山贼双刀和侧向突进路线 |

**我方**靠青绿披风、浅色战马和斜举长枪识别。精骑用赭金披风区分。**敌军**用赤缨、深铁甲和厚重盾面压住阵脚。保留成年人的身形与骑乘重心，适当放大兵器、披风和头盔的特征。缩到手机尺寸后，遮住名字仍应能凭剪影分清盾兵、枪兵和骑将。

首领要有独立的轮廓和动作。例如廉颇以白须、虎皮椅和大斧表现固守，狼王用更高的肩背、浓密颈毛与仰头长嚎区别于小狼。

## 动作、落脚与特效

1. **先让角色完成动作。** 待机时错开呼吸和披风摆动。进攻依次表现蓄力、迈步、发力、接触、收势和归阵。步幅跟随移动距离，受击方在接触时出现后仰或格挡。关闭特效后也应看得出谁打中了谁。对照[骑兵冲锋](UnityCharge.gif)和[山贼双刀](../../../Docs/Design/Pixel/Preview/BanditAction.gif)。
2. **逐帧对齐支撑点。** 用负重的脚底、马蹄或爪底确定落地行。披风、枪尖和透明留白不参与判断。脚下短阴影和斜向投影从同一落点出发。扑跃时影子留在地面，落地时重新贴合。对照[狼群扑咬](../../../Docs/Design/Pixel/Preview/WolfCall.gif)。
3. **让地形配合阵型。** 营门、山坡和林线的底边要在最后一排脚底上方。长屏多出的高度主要留给中段空地。若脚底和影子贴合却看着悬空，先检查远景高度。对照赵营的[常规屏](../../../Docs/Design/Pixel/Preview/ZhaoKuoSortie.png)和[长屏](../../../Docs/Design/Pixel/Preview/ZhaoTall.png)。
4. **特效跟随武器。** 枪刺沿枪尖方向，斧光沿挥砍弧线，命中火花落在接触点。亮色集中在出招瞬间，与受击、扣血同步。火盆、余烬等环境动效退到两侧，避免遮住动作和数值。对照[廉颇挥斧与回阵](UnityFort.gif)。

## 界面、卡牌与图标

界面用平整的深蓝底、米白文字和细分隔线。主要操作用砖红实色，当前页签用短金线标识。保留清晰的简体中文字体，避免金属浮雕、厚金边、卷轴花框和大面积发光按钮。

下表是当前 Unity 界面的用色，取自 [Jieting.cs](../../../Assets/Scripts/Jieting.cs) 和 [JietingHealth.cs](../../../Assets/Scripts/JietingHealth.cs)。场景可随天气和时辰变化。

| 用途 | 色值 |
| --- | --- |
| 主底、次级面板、分隔线 | `#172032` · `#253249` · `#485775` |
| 正文与卡纸、辅助文字 | `#F1E3C5` · `#ACBBCF` |
| 重点与选中、主要操作 | `#E6BD74` · `#B74431` |
| 增益、减益 | `#73C2AA` · `#FF9577` |
| 我方主血条、敌方血条 | `#4DC59E` · `#D26347` |
| 有防御时的金属血条 | `#F4FDFF` · `#91B6D5` · `#53749B`，保留金色盾牌和防御值 |

- **卡牌**用一个主体和一个明确动作讲清牌意。上半幅为高对比插画，下半幅为浅色说明区，中间用窄色条分隔。关键动作避开左上费用和右上状态。卡名、费用和数值由游戏绘制。同一张牌在[手牌](../../../Docs/Design/Pixel/Preview/LianPoFort.png)、[商店](../../../Docs/Design/Pixel/Preview/RandomShop.png)和[奖励页](../../../Docs/Design/Pixel/Preview/CardRewards.png)共用插画。
- **图标**用深色外轮廓、透明底和单一视觉中心。每种[锦囊](../../../Docs/Design/Pixel/Preview/BattleKits.png)和[宝物](../../../Docs/Design/Pixel/Preview/NewTreasures.png)都有独立形状。缩小后仍应能认出药瓶、兵书、令旗等物件。
- **行军图**把城墙、河流和山脉放在外围。中央压低纹理对比度，留给节点和路线。青框表示可前往，朱红线表示已走路线，勾标记已通过的房间，金框突出图例选中的类型。

### 弹窗

- [战后选牌](../../../Docs/Design/Pixel/Preview/CardRewards.png)用日落横幅显示战果与本场军功。铜钱旁的加号表示本次获得，底部地图旁显示累计值。[精英掉落](../../../Docs/Design/Pixel/Preview/DropsElite.png)另占一排，随物件标明已装备、已入袋或袋满未带走。
- 选中的牌略微抬高，金底勾章标出当前选择。牌下的张数只统计加入前的牌库。点[查看牌库](../../../Docs/Design/Pixel/Preview/RewardDeck.png)或[种子与回放](../../../Docs/Design/Pixel/Preview/DialogReplay.png)后返回，保留选中的牌。
- [战败](../../../Docs/Design/Pixel/Preview/DialogDefeat.png)用断剑与山路，[重开](../../../Docs/Design/Pixel/Preview/DialogRestart.png)用罗盘与夜营。[军略](../../../Docs/Design/Pixel/Preview/DialogHelp.png)按规则配图标，[手牌详情](../../../Docs/Design/Pixel/Preview/DialogHand.png)沿用牌面插画并单列实时费用。

### 行军与房间切换

进入重要节点、普通事件、军需官或营房时，直接切换整页内容，沿用顶部的关卡进度和军功。地图和图例退出画面，同时停止响应点击和拖动。房间内容不使用悬浮金框或暗化地图的遮罩。

- 重要节点用通栏场景交代人物和局势，下方依次展示标题、两行叙述、选项与代价。锁定选项保留位置并写明原因。选择后在原页展示结果和下一步。
- 营房和神秘事件分别用夜营、山路。房间内只写本次实际变化，累计增益在行军图显示，数值为零的项省略。问号触发遭遇战时直接进入战场。
- 军需官以通栏分隔宝物、锦囊、卡牌。查看卡牌时整页切换，底部保留返回货架和兑换操作。浏览时保持同一批商品。

## 新素材验收

- [ ] 在 9∶16 和 9∶19.5 的 Unity 游戏画面中检查，名牌不挡脸，后排站在平地上，卡牌费用和说明可读。
- [ ] 逐帧看待机、冲锋、命中、回撤和倒地，检查脚底漂移、影子脱节、武器截断和相邻帧串图。
- [ ] 在实际展示尺寸检查轮廓、对比度和透明边缘。像素贴图使用点采样，关闭 Mipmap，详见[导入设置](../../../Assets/Editor/TroopSheets.cs)。
- [ ] 将新素材放回对应的战场、商店或奖励页，与本页实机图并排比较，确认主角、目标和可操作项一眼可辨。

---

## 概念稿存档 · 廉颇守寨

用内置 ImageGen 生成。第一版参考 Builds/LianPoFort.png，第二版沿用第一版的构图。LianPo.png 是第二版静态概念图。LianPoFX.html 为独立离线特效预览，点手牌可试播，角色和数值保持示意状态。

特效来自 [PixelFX](https://github.com/patch-gg/pixelfx/tree/5294518ce7c72e48b6100a744596e0acf57f2826)，采用 fire/brazier、melee/sword-slash、melee/thrust、impacts/shield-block、impacts/parry、impacts/hit-spark，授权文本随预览内嵌。

### 第一版提示词

Use case: style-transfer, full mobile game UI mockup. Image 1 is the layout and content reference for a complete art direction redesign. Output ONE edge-to-edge vertical 9:16 screenshot of the same Chinese historical strategy deckbuilder battle, including bottom controls, no phone, no surrounding margin, no annotations. Redraw every single asset by hand in authentic, striking, confident 2D pixel art. Original boutique indie game with a strong Chinese Warring States identity. The screenshot dictates game state, party formation and text, NOT aesthetics. A bold large-pixel tactical RPG, gorgeous intentional pixel clusters, consistent visible square steps, 3-4 flat shades per material, dark selective outline, expressive and very legible at actual phone size. No downsampling effect, no photorealism, no painterly noise, no bevels or gilded ornamental frames, no chibi cuteness.
ART DIRECTION: dusk at the mountain stockade, a moment of stillness before the charge. Restrained striking split palette: muted indigo blue and cool dark pine shadow masses; a narrow blaze of warm apricot sunset backlighting layers of jagged Chinese mountain silhouettes behind a timber fort, slanting terracotta pennants, black watchtowers and massive cross barred gate. Tiny fires and embers on either side of the field. Long simple purple cast shadows over dusty ochre courtyard with sparse grass and a few scattered shafts of arrows near edges only. Use clear expanses of flat unbusy ground around units. A sense of wind: all pennants, the horse's tail and the hero's long vivid jade scarf trailing left. Strong silhouettes and rims of sunset light. Beautiful designed graphic shapes, clean iconic pixels. 
LAYOUT: compact very dark ink header at very top, warm ivory readable Chinese “军略” at left, “长平 · 廉颇 · 第 1 轮” centered, “重开” right. Battlefield fills upper ~60% of screen, camera looking upfield from behind player in slightly elevated 3/4 perspective. The charismatic white-haired, long white bearded, elderly enemy general in dark iron lamellar, red cloak, a giant gleaming crescent axe sits on a broad high tiger pelt chair centered in front of the gate, large, unmistakable. Exactly THREE separate tight groups of red plumed bronze tiger shield infantry facing us, one left and one right flanking boss and one center ahead of boss, with clear space between groups. Hero in foreground center seen FROM BEHIND, striking teal-green flowing cape, long spear angled to right, riding a pale ivory horse facing the enemies, larger and more heroic than reference. Small broken jade pixel ellipse at hooves. Preserve clear lane between rider and enemy. Legible compact nearly-black flat floating nameplates with ivory letters, very thin brick-red health lines, tiny pixel intent icons and second line colored intent. No big red backgrounds. Place above units. Exact labels: boss “廉颇 40/40” with “全军防御 +5”, left “左军 4/4” with “整备”, right “右军 4/4” with “攻击 1”, front center “中军 6/6” with “攻击 1”. Don't cover faces.
Bottom ~40% an elegant, matte midnight ink blue interface with good spacing, fine muted edges, clear crisp modern Simplified Chinese UI type, warm off-white. A compact status strip with a beautifully drawn square pixel portrait of the young black-haired teal armored commander, “中军 20/20”, slim jade life bar and a tiny war drum “士气 +2”. Then equal tabs “行动” “锦囊” “宝物” with a short amber underline highlighting first. Then a straight single row of EXACTLY FIVE equal individual playing cards, subtly clipped corners, each gorgeous miniature high-contrast PIXEL ART scene on upper half, dark teal square cost badge at top left, lower half flat warm light rice paper with very clear large ink titles and short effect text. Left-to-right: 1 “出击” hero slashing with spear, “造成 4 点伤害” ; 1 “防御” large bronze shield, “获得 1 点防御” ; 1 “骑兵队” riders in formation, “召唤 1 血” / “回合初攻击” ; 1 “后撤” retreating lone horseman, “距离 +1” ; 2 “冲锋” galloping white warhorse, “距离 ×3 伤” / “距离清零”. Full bottom toolbar with three tiny pixel grain symbols “粮草 3/3”, draw stack 5 and discard stack 0, on right a simple flat cinnabar button with ivory “结束回合”. Match all text exactly, no other text. Prioritize art-directed authenticity of pixel sprite work and serene cinematic color harmonies throughout the whole mobile UI.

### 第二版提示词

Use case: premium pixel-art mobile game UI refinement. Edit the supplied 9:16 Chinese game concept, same exact game state, single full bleed 9:16 screenshot. Retain the outstanding pixel sprite characters, tiger skin and axe, teal hero viewed from behind, gold rim lighting, overall composition, shield squads, 5 card order and all Simplified Chinese wording and values of this image. Art direct a second iteration with markedly cleaner, lighter HUD design and more atmospheric depth. Goal: a beautifully restrained indie historical pixel tactics RPG. Clean clustered intentional square pixels, confident large shapes, limited flat shades, at actual pixel art scale throughout. NO glossy/beveled MMO style, NO gradient plastic buttons, no painted/blurred surfaces. No added text.
1. Give the battlefield more richness and room to breathe. A thin peach-gold sun half submerged in multiple receding tiers of mauve and cool indigo mountains, long windblown clouds, silhouettes of ancient Chinese watchtowers, tall wind-torn red Zhao banners flowing left. Deep cool violet shadows and warm rim light, directional long shadows, tiny tufts and a few arrows around the sides only; smooth open court in center. Make both infantry wings look like compact two-rank formations with vermilion plumes; seated enemy stays large and iconic. Two small OPEN iron braziers at edges of battlefield at half-height of the battle area, one at far left and one at far right, with tiny low hot coals. Quiet breezy dust, tiny flecks of orange ash in the light. Keep some open space between the middle shields and the spear rider for action. NO green ellipse at horse hooves, NO floating bar over player's head. Let the teal cape and white horse stand out against a darker patch of earth.
2. Actually remove all decorative outlines, frames, corner ornaments, rectangular boxy borders on HUD, enemy labels and buttons. Ink indigo, warm linen, oxidized jade and cinnabar. Slim top bar with unboxed text “军略” left, “长平 · 廉颇 · 第 1 轮” center, “重开” right. Enemy nameplates are compact narrow strips of translucent near-black indigo, rimless, soft stepped pixel ends, ivory letters and thin muted red health rules above tiny intent glyph + short text. No gold trim. Boss “廉颇 40/40” “全军防御 +5”, left “左军 4/4” “整备”, middle “中军 6/6” “攻击 1”, right “右军 4/4” “攻击 1”. Keep text off faces.
3. From 60% down a single unified compact flat dark blue-black HUD. Clean borderless commander portrait at left; “中军 20/20” slim single jade bar and drum “士气 +2”. Elegant horizontal tabs are PLAIN labels evenly aligned on the dark navy, no boxes, active “行动” indicated by a fine gold underline only, “锦囊” “宝物” in ivory. 
4. Beautiful art-directed color-coded cards are essential. Keep all FIVE separate equally sized cards with small even dark gaps. Each illustration gets its own unmistakably DIFFERENT dominant palette and graphic silhouette, matching the pixel sprites: vermilion dynamic spear cut for 出击, deep cobalt blue with large round steel shield for 防御, honey ochre dust and group of riders for 骑兵队, cool jade mountain pass with distant lone rider for 后撤, a dramatic rearing white horse against fiery persimmon sky for 冲锋. Top left a small dark cost badge; colors repeated via a short matching flat colored stripe between art and paper, no ornate edges, clean parchment light cream text areas, large bold black titles and legible Chinese. Keep exact: 1 出击 造成 4 点伤害 ; 1 防御 获得 1 点防御 ; 1 骑兵队 召唤 1 血 回合初攻击 ; 1 后撤 距离 +1 ; 2 冲锋 距离 ×3 伤 距离清零. Bottom toolbar simple grain glyphs “粮草 3/3”, draw 5 discard 0, flat brick-red rectangular “结束回合” with subtle stepped corners. No other copy or margins, fit entire interface.
