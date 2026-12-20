# 廉颇守寨 · Unity 战斗动作

运行 Mac 试玩版时加 `-pixelFort` 会用 SC21 种子 562 的已验证路线跳到长平关底，控制权交给玩家。普通启动仍从行军图开始。出击要点选敌军，廉颇受中军保护，第一次被击中后才开始挥斧。

战斗由 Battlefield 驱动，角色落脚、枪斧接触、受击和伤害结算共用行动时间。主将有 12 帧背向动作及 8 帧转向和正面跑动。长平廉颇战使用独立地形、盾兵、虎皮座椅和将领图集。其余关卡的角色、战场和界面见[像素美术](FullArt.md)。出击、冲锋和防御各有独立姿势。卡牌区采样独立的像素插画图集，费用、卡名与数值由游戏状态绘制。

## 号令和骑兵

[举斧加防](../../../Docs/Design/Pixel/Preview/FortOrder.gif) · [骑兵入阵](../../../Docs/Design/Pixel/Preview/RideIn.gif) · [三队出击](../../../Docs/Design/Pixel/Preview/Regroup.gif) · [防御抵消](../../../Docs/Design/Pixel/Preview/RiderBlock.png) · [护甲破碎](../../../Docs/Design/Pixel/Preview/ArmorBreak.gif)

- 廉颇坐在虎皮椅上，抬臂举斧、停顿、落斧时全军加防，再收回膝上。四帧用双靴落地点对齐，发令和出击分开取帧。
- 我方新召的骑兵从本列正下方入场，约 0.6 秒归位。每队独立计时，血条在接近阵位时显示。防御期间左右两翼向前排靠拢。
- 回合初骑兵接敌时，逐目标播放火花和受击闪光。伤害和防御损失分开显示。多队攻击同一个敌人时合并数值，手动攻击的追击只追加特效，战斗数值仍由规则层结算一次。
- 防御大于零时，敌我血条覆盖银蓝色甲片，长度只对应剩余生命。防御归零时，甲片从中间向两端裂开，在 0.38 秒内散落，露出下方血条。实际损失的生命先保留 0.19 秒的金色拖尾再收短。伤害完全被抵消时只碎甲。

用 `-jietingPreview -checkDefenseMotion -checkGuard -checkHealth` 检查发令、满编换队、骑兵接敌和防御消耗。

## 验证与导出

在项目根目录运行 `node Tools/export_battle_fx.mjs` 可用同级目录的 [PixelFX](https://github.com/patch-gg/pixelfx/tree/5294518ce7c72e48b6100a744596e0acf57f2826) 重新导出火盆、斩击、枪刺和命中火花。运行时读取透明 PNG 图集，不需要 Node。详见 [授权说明](../../../Docs/Design/Pixel/PixelFX-License.txt)。

构建后使用 `-jietingPreview -checkPixelMotion` 录制 24 帧每秒的连续实机画面。为在一轮里同时检查盾击和挥斧，录制选用 SC8 种子 409 的旧回放。程序记录出招前一帧和接触帧的体力变化，并验证主将 20 种姿势与全军回阵。随后在 SC21 中验证后撤与冲锋。画面存入日志中 Preview saved in 指向的目录。

## 内置 ImageGen 素材提示词

参考图为 [第二版概念图](../../../Docs/Design/Pixel/LianPo.png)。图集与地形在 `Assets/Resources/Jieting/Pixel/`。

### Hero.png

Image 1 is our own game's style reference. Create a production-ready  true transparent PNG pixel art animation sprite sheet. Isolated sprites ONLY on transparent background. Strict grid of 4 equal columns and 3 equal rows = exactly 12 cells. Canvas 4:3 landscape. Each cell contains ONE distinct fully visible complete action pose, centered with at least 6% empty space at all four edges, no cutoffs; keep each character, weapon and clothing fully inside that cell. CONSISTENT SIZE and identity, crisp hand drawn 16-bit arcade pixel art, visible square pixel clusters, selective dark outline, chunky readable silhouettes. No floor, no cast shadows, no FX or dust, no labeling, no frames, no text or UI or grid lines. Subject for all 12 frames: the PLAYER seen FROM BEHIND riding his ivory white horse, dark lamellar armor, teal flowing cloak trimmed in gold, topknot, long silver tipped spear in right hand. Match image 1. Entire rider and entire horse including hooves and tail in EVERY cell. Movement direction straight UP the screen away from viewer, back of horse nearest us, NOT side scrolling. 
ROW 1 left to right: four consecutive idle frames all directly from behind, horse standing, rider upright, spear pointing diagonally upper right in all four. Only vary tail, cape ripple and breathing motion, gently swishing from left to right.
ROW 2: four consecutive frames of a full galloping stride seen FROM BEHIND running away from us. Rider leaning forward, cape flying. Legs extended, bunched under, raised, hind legs pushing off. 
ROW 3: four obviously DIFFERENT special poses, (1) twisting right spear raised high overhead to wind up (2) striking forward low with lance lunging upward to right of screen almost aligned with horse's head (3) rearing horse and rider throwing arms up, struck, (4) holding large round bronze shield in defensive stance, spear tucked in.

### Axe.png

Image 1 is our own game's style reference. Create a production-ready  true transparent PNG pixel art animation sprite sheet. Isolated sprites ONLY on transparent background. Strict grid of 4 equal columns and 3 equal rows = exactly 12 cells. Canvas 4:3 landscape. Each cell contains ONE distinct fully visible complete action pose, centered with at least 6% empty space at all four edges, no cutoffs; keep each character, weapon and clothing fully inside that cell. CONSISTENT SIZE and identity, crisp hand drawn 16-bit arcade pixel art, visible square pixel clusters, selective dark outline, chunky readable silhouettes. No floor, no cast shadows, no FX or dust, no labeling, no frames, no text or UI or grid lines. Reproduce the reference game's elderly muscular white haired general Lian Po with white topknot long white beard red cape heavy dark Chinese lamellar armor gold trims huge silver crescent battle axe. Wide powerful proportions. NO horse. 
ROW 1: (1) General seated on tiger pelt throne, holding axe horizontally across lap (2) seated leaning forward, beginning to stand, axe slanted (3) the EMPTY tiger skin throne with NO general or axe (4) STANDING general on foot facing viewer, axe ready, no chair.
ROW 2: four distinct poses of him RUNNING ON FOOT towards viewer carrying axe, alternating left leg forward, crouch, right leg forward, stride, cape streaming behind. No chair on this row.
ROW 3: (1) planting feet raising axe overhead, (2) bringing axe crashing down low into ground in front of him, crouching, (3) recoiling backwards from hit chest thrown back, (4) back view running away from viewer back towards throne, red cape flying. No chairs here.

### Guard.png

Image 1 is our own game's style reference. Create a production-ready  true transparent PNG pixel art animation sprite sheet. Isolated sprites ONLY on transparent background. Strict grid of 4 equal columns and 3 equal rows = exactly 12 cells. Canvas 4:3 landscape. Each cell contains ONE distinct fully visible complete action pose, centered with at least 6% empty space at all four edges, no cutoffs; keep each character, weapon and clothing fully inside that cell. CONSISTENT SIZE and identity, crisp hand drawn 16-bit arcade pixel art, visible square pixel clusters, selective dark outline, chunky readable silhouettes. No floor, no cast shadows, no FX or dust, no labeling, no frames, no text or UI or grid lines. One individual front-facing tiger face shield infantryman from image 1 per cell. Same soldier throughout, red plume helmet, heavy dark armor with red shoulder plates, huge dark bronze shield with a gold tiger face relief motif, Chinese historical. 
Row 1: 4 breathing idle animation frames, standing facing viewer, tiger shield in front, plume swaying, shield lifts slightly then drops. 
Row 2: 4 consecutive running frames TOWARD viewer with shield raised, alternate stepping left and right legs, plume flying, knees lifting. 
Row 3: (1) crouch and brace behind shield (2) lunging forward bashing enemy with shield extended (3) struck on chest, thrown back, shield knocked to side (4) lying defeated on ground, fallen shield.

### LianPoFort.png

Image 1 is our own game's style reference. Create a production-ready square background tile. Draw a beautiful empty pristine 2D pixel art tactical RPG battlefield square 1:1, matching ONLY the environment in the top portion of the reference. REPAINT from scratch as an empty stage, no people, no figures, no props in center. Keep its style, dramatic gold sunset and blue-purple mountains, a pair of red torn Chinese banners, watchtowers and palisade. Sky and mountains at top 16%, wall and gate at 16 to 32%, remaining lower 68% is wide unobstructed bare earth, spare pixel clusters of warm earthy lavender terracotta sand, containing only a few patches of tiny grass right on left and right edge, wood stakes and scattered arrows at very bottom corners. No characters, no animals, no names, no labels, no UI, no text, NO throne, no fires or braziers, no cast shadows of any objects standing in the arena. Clear broad flat areas of color, no noise. Fill canvas with square scene.

### Turn.png

Create a fourth matching pixel art sprite atlas for our existing mobile game: image 1 is our PLAYER mounted rider designs and image 2 the old general. Transparent PNG on a strict 4-column, 3-row grid (4:3 overall landscape, 12 evenly spaced square cells). Exactly one centered character sprite with full 6% clear edge space on all sides inside each cell. No shadows, ground, text, borders, labels, or grid lines. Pixel scale, shapes and character identity precisely consistent with references. Three rows, different actions. 
TOP ROW four consecutive strides of our PLAYER galloping back home TOWARDS CAMERA, frontal view, on his ivory-white horse, young handsome Chinese general with black hair topknot teal headband, teal green cape, dark and gold armour, holding long spear in one hand, full rider and all horse legs and hooves visible. Horse face looks straight at us. Alternate front hoof contact and airborne phases, cape billows.
MIDDLE ROW four distinct poses of SAME mounted hero turning the horse, whole rider and horse in each cell: 1 rear 3/4 view aiming up-right, 2 SIDE profile facing right, 3 front 3/4 view facing lower right, 4 FRONT foreshortened galloping chest prominent. 
BOTTOM ROW ONLY the elderly white-haired general from image 2, on FOOT, with red embroidered cape, heavy armor and axe in hand: cells 1,2,3 are successive RUN AWAY frames strictly BACK VIEW running away from viewer, lifting alternating legs, cloak streaming to LEFT and axe near RIGHT hand. Cell 4 the same white-bearded elderly general facing us, KNEELING in defeat, head bowed, axe resting on the ground, no chair.

### OrderAxe.png

参考图为 [Axe.png](Pixel/Axe.png)。

Create a brand new game sprite sheet of exactly FOUR action frames, square 2x2 atlas, perfectly transparent background. Reference the supplied artwork's FIRST sprite (upper-left seated white-bearded general holding his crescent battle axe horizontally across his knees on an orange and black tiger-skin throne). Render that identical ORIGINAL character seated throughout the same order-to-defend animation. Carefully replicate same richly shaded angular 16-bit pixel clusters, warm bronze lamellar and dark violet armor, red cape on viewer's left, high white topknot, long white pointed beard, fierce expression. Each quadrant must contain a single COMPLETE character AND the same tiger pelt throne. Absolutely consistent scale, front-facing slightly looking toward the viewer's right, seated with both boots firmly planted widely on ground, feet separated. Always show both hands firmly holding one bronze pole weapon with a single large silver crescent axe blade on the viewer's RIGHT. The axe-head does not flip. NEVER standing. The chair, boot positions and legs should be PIXEL IDENTICAL within the 4 quadrants. Only change pose of arms, shoulders and axe. 
Top left cell frame 1: at rest holding axe horizontal across knees, hands low just above thighs.
Top right cell frame 2: both hands and forearms LIFT the weapon to middle chest height, axe head noticeably pointing upward diagonally toward upper right.
Bottom left cell frame 3: at full lift, arms raised overhead, holding the axe HIGH ABOVE HIS OWN HEAD in BOTH raised hands, horizontal across the sky above the topknot, open mouth shouting an order. STILL SEATED on tiger chair.
Bottom right cell frame 4: bringing axe down with force, axe shaft at belly level in both hands, leans just slightly forward.
Each sprite centered in its EXACT quadrant, aligned feet close to bottom of each cell, FULL BODY and full throne and axe, no pixels cut off, modest transparent padding on all four sides of each cell incl above raised axe. 2 columns and 2 rows only. Consistent dimensions and room for the axe. No numbers, typography, directional arrows, shadows, fx, dividers, or other objects.
