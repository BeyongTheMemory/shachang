# 无限沙场 · 像素美术

[美术风格指南](ArtDirection.md) · [实机图集](Gallery.html) · [廉颇与主将动作](UnityMotion.md) · [概念图](../../../Docs/Design/Pixel/LianPo.png)

运行时美术放在 [Pixel](../../../Assets/Resources/Jieting/Pixel/) 下。旧图及其 Unity 元数据在 [原版档案](../../../ArtSource/Legacy/Jieting/)，不随游戏打包。

## 图集与坐标

- World 按左上、右上、左下、右下依次是旷野、赵营、松林、山道。廉颇守寨独立采样。上段远景按阵型的最后一排落脚点留出空地，中段吸收不同屏幕高度的变化。Campaign 用作行军底图，路线和节点由当前地图数据绘制。
- CardsA 和 CardsB 每张 4 列 3 行。按 Card 枚举顺序从左上到右下排列，前 22 格为卡面，末两格为主将和范雎。费用、卡名、状态和说明使用游戏数据和原有中文字体。
- Items 依次为 9 种锦囊、6 种宝物和粮草。Marks 依次为 7 种房间、军功、士气、阵势、抽牌堆、弃牌堆、护盾、攻击、坚壁清野和胜利图标。
- [Dialogs](../../../Assets/Resources/Jieting/Pixel/Dialogs.png) 为内置 ImageGen 生成的 16 枚透明底像素图标，按行依次为牌库、加入、跳过、回放，返回、复制、再战、载入，军旗、断剑、胜利盔、地图，勾章、罗盘、战马、兵书。卷轴和战马越过等分格线，取图时使用 [JietingDialogs.cs](../../../Assets/Scripts/JietingDialogs.cs) 中按原图左上角标定的矩形。导入上限 512，和 Marks 一样使用点采样。
- 六张新角色图集共有 82 个姿势。裁切范围、支撑点和显示高度见 [PixelFrames.cs](../../../Assets/Scripts/PixelFrames.cs)。数据使用 1254 × 1254 原图的左上角坐标。换图时按实际脚底、蹄子或物体底边标定落地行，检查武器和倒地姿势是否跨格。投影和角色使用同一锚点。
- 角色贴图和 [Troops.shader](../../../Assets/Resources/Jieting/Troops.shader) 中的取样顺序由 [TroopMesh.Sheet](../../../Assets/Scripts/TroopMesh.cs) 决定。战斗和界面的像素纹理使用点采样，不生成多级渐远纹理。

### 街亭与岳飞北伐

- Chapters 横幅图集分为两列三行，依次为夜营、山路、范雎献计、中军议事、街亭设防和金牌催归。以 3∶2 取图，短屏按中心裁去少量上下边缘。
- Chronicle 按从左到右、从上到下的顺序放置怒发冲冠、羽扇、中军沙盘、金牌。剧情牌和宝物复用既有详情页，单独取图。
- Fronts 依次为街亭山顶、街亭城中、金军营地和北伐平原。
- TigerRiders 上两排为张郃两翼的虎豹骑，末排为金兀术。每翼三骑错位列阵，中间一骑的脚底为血条和命中位置的基准。新角色沿用战场接敌和归队逻辑。

## 图像来源

以下为内置 ImageGen 的生成记录。战斗特效来自 [PixelFX](UnityMotion.md)，[许可文本](../../../Docs/Design/Pixel/PixelFX-License.txt) 随项目保留。

### [World.png](Pixel/World.png)

参考图为 LianPoFort.png，使用不透明背景。

Square 2x2 grid of FOUR completely distinct SQUARE 1:1 empty battlefield background tiles for same game, full bleed with NO GUTTERS, borders, labels or lines. Exactly four equal quadrants. Use reference image as overall 16-bit pixel art style, lighting, sense of scale and layout guide only. Like the reference EACH tile has the top 28% dedicated to a richly designed distant environment, lower 72% mostly open, flat MATTE QUIET earth to put units on, natural subtle color clusters, leaving clear paths. Details along outermost edges only. Hand crafted crisp medium large pixel clusters and stair-step edges, strong art direction, graphic color blocking. No units, no people or animals, no text or UI.
Upper left tile: Jieting mountain battlefield in morning light, serene layers of blue mountains and soft cream rolling clouds, a distant ancient Chinese watch tower, red streamers on either edge and a wide open sandy ochre field.
Upper right: Zhao Kuo's army camp at dawn, big OPEN timber gate showing a path to a rosy valley between twin red banners, cream tent roofs line edges, warm red earth and faint cart tracks, muted gold dust.
Lower left: Forest glade, layered deep jade blue Chinese pines, blue mountains, low silver light streaming in, grassy green-grey bare clearing with tiny tufts only on edges. Twilight atmospheric, good readable mid value open ground.
Lower right: bandit pass between layered burnt sienna rock cliffs, ancient windswept pines, dry yellow grasses beside broken wood wagon on extreme edge, desaturated violet clay ground and hazy afternoon light.

### [Campaign.png](Pixel/Campaign.png)

内置 ImageGen 以[原山水图](../../../ArtSource/Legacy/Jieting/CampaignLandscape.png)为构图参考，重绘山脊、河谷与关隘。远山和长城占据画面上方，左侧红桥与右侧烽火台围出中央草地。[行军图](../../../Assets/Scripts/JietingMap.cs)在山脚下绘制路线和节点，拖动时路线、节点、外框与通关标记保持原尺寸，一起滑入云后。

#### [山脚云带 RouteClouds.png](../../../Assets/Resources/Jieting/Pixel/RouteClouds.png)

内置 ImageGen 生成透明前景。云带固定在远山前，图片从上往下约 56% 处横贯画面的不透明区域遮住路线裁切边缘。[拖动预览](../../../Docs/Design/Pixel/Preview/CloudScroll.gif)

Use case: stylized-concept. A single isolated ultra-wide horizontal sprite of a long low flowing bank of sunlit mist for the foreground of a 16-bit Chinese historical pixel-art game map. Transparent PNG with genuine alpha. Landscape wide canvas. Only the clouds. One continuous narrow ribbon of interlocking flattened billowing clouds running across the entire canvas, entering from beyond the left edge and continuing off the right edge. Cloud bank about 9 times wider than tall, centered vertically in the image with ample transparent space above and below. A continuous fully opaque core along the horizontal centerline from left edge to right edge, no gaps, vital for masking. Irregular silhouettes both above and below, thicker on left and right edges and lower profile near center, elegant wind-swept horizontal streamers and a few small detached horizontal wisps. Ancient Chinese mountain sea of clouds at golden hour. Authentic chunky pixel art like a beautifully hand-pixelled SNES RPG landscape. Stepped stair-step edges, clean blocks of flat color with a restrained palette. Warm ivory light on rounded tops, soft pale butter cream, apricot gold mids, muted dusty mauve and slate blue shadows on lower edges. No outlines. No hills, no landscape, no sky, no text, no symbols, no decoration, no frame, no background, no blur or bloom.

#### 山河像素图

Redraw this original background as a breathtaking, intricately art-directed 16-bit PIXEL ART landscape for a serious Chinese Warring States tactical RPG. Portrait 2:3, edge to edge, background only. Keep the gorgeous, immersive mountain valley and the geographical layout of the reference, the dramatic sense of scale, asymmetrical scenery, broad central playable valley and the sinuous waterway. Change its drawing language entirely to genuine hand-placed pixel art. Zoom in mentally: visible uniform chunky square pixels on about a 320x480 grid, crisp stairstepped contours, deliberate large connected angular shadow shapes, gorgeous designed clusters of highlights, 4-5 hard color steps per material. No anti-aliasing, no digital painting, no smooth gradients, no noise. Rich mature console art, absolutely NO simplistic geometric little symbols or repeated tile stamps.
Create a deeply layered blue-green Chinese mountain panorama from a high bird’s-eye perspective, low golden light from upper left. Top edge is a narrow band of overlapping jagged indigo peaks, persimmon-lit ridges, a distant winding battlement with tiny red pennants disappearing into curling ivory ribbons of cloud. Keep this band shallow, fading into light golden foothills by 10 percent down from top. Along LEFT edge, a gorgeous luminous jade river tumbles down rocky ledges in a little whitewater cascade, winds around detailed sandstone cliffs and red maple trees, passing beneath a single dark red traditional arched timber bridge. Along RIGHT edge, ancient amber stone Great Wall climbs the undulating ridges linking two unmistakable watchtowers with blue-black upturned tiled roofs and streaming vermilion military banners. Dark blue angular mountain crags in the lower corners, curling cloud bands crossing the slopes, clusters of jewel-like autumn maple foliage and bonsai pines, hints of golden rim lighting. The edge scenery should feel like a continuous living landscape, with uneven depths and silhouettes like the reference. Keep towers and bridge within outer 15% of width. Lush edges taper to foothills.
In the middle 64% of width a warm ochre and pale wheat-gold valley floor with beautifully designed low contrast pixel clusters suggesting sweeping wind-blown yellow grass, scattered dry tufts, sinuous patches of lighter sun and gently darker golden cloud shadows, subtle variation without visual clutter. NOT a flat yellow blank. Keep this open field clear for our gameplay, extending up to the foothills and down to the bottom center. No paths or roads through center. No characters, markers, icons, text, routes, UI or border.

#### [平原版存档](../../../ArtSource/Legacy/Jieting/CampaignPlain.png)

以下是平原版的两次生成记录。

##### 初稿

Create a standalone, full bleed 2:3 PORTRAIT game BACKGROUND tile for a Chinese Warring States overworld, seen from directly overhead in the convention of a retro 16-bit console JRPG world map. Authentic LOW RESOLUTION pixel art, a single 240 x 360 sprite enlarged with nearest neighbor. Distinct big square pixels with artfully placed chunky clusters and crisp one pixel dark cool keylines. Think graphically designed miniature map sprites, clean stair steps, flat fill with only THREE shades per material, very limited shared palette.
Composition is critical. A vast EMPTY continuous warm pale buff golden yellow grassland (#EAC583) extends from the absolute top edge to the absolute bottom edge. The entire middle 78% of the width is clear flat negative space for gameplay, nearly solid color, very few scattered small subtle low contrast tufts in pale ochre and short horizontal pixel clusters. No objects in this space. No horizon. The terrain hugs the extreme left and right edges ONLY, in two very narrow irregular strips each just 10-12% of canvas width.
LEFT EDGE: a thin winding jade-blue river with a few stepped pale water glints and a tiny red wooden arch bridge halfway down, miniature indigo and muted teal triangular mountain sprites, little groves of dark jade pines, a few golden autumn trees. RIGHT EDGE: a crenellated ochre Great Wall winding vertically on a few tiny clusters of mountain sprites, interrupted by two small iconic Chinese beacon towers with indigo upturned roofs and small cinnabar pennants. Small clusters of peaks in the four corners. Some scenery can be cropped by edges. Charming, carefully hand-placed, visually quiet, with an almost tile-like quality. Consistent visible square pixel grid throughout, absolutely NO painting, noise, dithering, grain, realistic landscape, gradients, mist, lighting effects, paper texture or antialiasing. No roads, path, dotted line, icons, text, people, characters, UI, decorative frame or border.

##### 细化

Revise this 2:3 portrait game background into a polished 16-bit tactical RPG overworld terrain. Keep the same warm buff yellow plain, turquoise river along LEFT EDGE with one tiny arched red bridge, little clusters of slate-blue mountains, golden autumn trees and dark teal pines, and the Great Wall with two Chinese watchtowers on the RIGHT EDGE. Preserve the deliberate crisp pixel graphics and dark outlines. IMPORTANT changes:
1. Miniaturize ALL scenery sprites to about 60% of their current size, with finer 16-bit pixel detail on a 360x540 grid. Push everything tightly to the far edges. Each side strip of scenery should be just 9 percent of canvas width. Edge scenery is allowed to crop off-screen. The entire central 82% must be the wide open field, from top to bottom.
2. Connect the interrupted Great Wall properly in the right margin, all the way from the top edge through both watchtowers to the bottom. Curve it gently, form handsome crenellations. The towers have elegant upturned dark tiled roofs and a tiny red pennant flying left. Add subtle ochre banks at river and mountain bases to ground them. Make the peaks organic and varied in height with slate indigo shadows, cool jade facets and warm apricot highlights. More natural irregular clusters of pixel foliage and small pines at the very edges.
3. Add a little visual interest to the empty pale sandy grassland with sparse short horizontal staggered low contrast pale gold patches and tiny grass tufts. Keep it almost plain and very quiet, NO texture noise. No gradients. Crisp clean pixel clusters. Flat color shading. No perspective, no horizon or sky. No decoration across top or bottom. No road, lines, icons, UI, characters, text or frame.

### [Items.png](../../../Assets/Resources/Jieting/Pixel/Items.png)

参考图为 LianPo.png，使用透明背景。

Draw an inventory sprite atlas for this game, no screenshot, EXACT 4 columns by 4 rows, SIXTEEN separate inventory icons on transparent, perfect square sheet, equally sized square cells. Style like the reference portrait and card illustrations, expertly designed chunky 16-bit pixel icons, legible at 40px with stair-stepped silhouettes, dark wine ink outline and warm sunset highlights. Center one LARGE object at center of each cell, comfortable 10 percent empty transparent padding each side. No backgrounds, no borders/labels, no text, no shadows. Follow left to right.
ROW 1: (1) full open tied cream sack of rice with wheat ears, (2) jade medicine bottle with vermilion stopper and white medical cross, (3) smoking black ball billowing a curling blue-grey cloud, (4) reddish brick beside a jade ring.
ROW 2: (1) lucky red and gold embroidered brocade drawstring pouch spilling flowers, (2) broken dark cooking cauldron cracked in two with flames, (3) small wooden boat with a sword, (4) blue shield in front of crossed spears.
ROW 3: (1) two opposing red and turquoise directional arrows diverging, (2) square golden military seal topped with carved tiger, (3) strong curved Chinese composite bow with one arrow, (4) ornate chestnut horse saddle.
ROW 4: (1) two wheeled wooden ox cart laden with bundled goods, (2) bamboo slip scroll with red cords, (3) five bright multicolour command pennants in one cluster, (4) single ripe golden wheat ear. No letters or words, no extraneous items.

第二次以首张物品图集为参考，清理白底和网格。

Remove the entire white paper background and all gray grid lines from this 4x4 pixel sprite sheet. Replace that white background with TRUE CLEAN TRANSPARENT ALPHA. Keep the exact 16 icons aligned to the centers of all 16 equal cells including the bottom row, no drop shadows. Retain the white cross and bright colored highlights inside items. Each isolated object must be completely surrounded by transparent empty pixels. Keep the same square aspect, style and same objects, in identical order. Output transparent PNG.

### [Marks.png](../../../Assets/Resources/Jieting/Pixel/Marks.png)

参考图为 LianPo.png，使用透明背景。

Square game icon sprite atlas for this game in the pixel art style of the reference, NOT a screenshot. Exactly 4 EQUAL columns, 4 EQUAL rows. SIXTEEN separate, playful but historical 16-bit hand crafted icons, flat chunky pixel clusters, black-blue hard outlines, beautiful color contrast readable at 28px. Each symbol centered and fills 80% of its cell with clear gutters, on fully TRANSPARENT background. No frames, shadows, captions, numbers or text. Contents in order left to right:
ROW 1: 1 purple question mark, 2 small Chinese training barracks with turquoise roof, 3 crossed silver Chinese swords with red tassels, 4 threatening dark iron soldier helmet with long red plume.
ROW 2: 1 supply shop canvas awning with goods, 2 Chinese fortress gate with two red banners, 3 two ivory field tents with a campfire, 4 gold round ancient cash coin with square hole.
ROW 3: 1 red Chinese war drum with wooden sticks, 2 three upright steel spears in formation, 3 dark teal stack of cards with a large ivory UP arrow, 4 burgundy stack of cards with a large ivory DOWN arrow.
ROW 4: 1 gold metal shield, 2 single diagonal vermilion sword, 3 blazing orange fire, 4 ornate golden victory laurel wreath. Do not add any text.

### [CardsA.png](Pixel/CardsA.png)

参考图为 LianPo.png，使用不透明背景。

Draw a 4:3 landscape card illustration atlas ONLY. Match the reference style of the five bottom card illustrations. EXACTLY 4 columns by 3 rows of SQUARE miniature paintings. 12 separate completely filled equal squares. Joined edge-to-edge, no gaps, borders or lines between pictures. Absolutely NO UI, no text, letters, numbers, titles or cost badges. Crisp 16-bit pixel art with strong silhouettes and large square pixel clusters. High contrast, graphic colors, readable on tiny cards. Warring States era ancient China. Main subjects within central safe 75%. Hero with black topknot, dark lamellar, teal-green scarf, white horse, silver spear. Left to right, 4 per row.
Row 1: 1. young hero closeup brandishing spear against vermilion streaks. 2. dark steel shield with golden lion face on cobalt blue. 3. three horsemen with red banners galloping in ochre dust. 4. hero retreating alone through jade mountain pass seen from behind.
Row 2: 1. dynamic white horse charging right with rider, fiery orange sunset. 2. long emerald pennant streaming in curling gusts over grassy hillside. 3. lone horse galloping across golden plain with plume of dust. 4. rider twisting backwards to strike with long spear against maroon sky.
Row 3: 1. imposing black horse in tiger armor and golden armored knight. 2. two elite riders bearing crossed lances, dark indigo backdrop. 3. squad of charging lancers beneath vermilion banners. 4. lone scout looking over valley shading eyes at dawn.

### [CardsB.png](Pixel/CardsB.png)

参考图为 LianPo.png，使用不透明背景。

Draw a 4:3 landscape card illustration atlas ONLY. Match the reference style of the five bottom card illustrations. EXACTLY 4 columns by 3 rows of SQUARE miniature paintings. 12 separate completely filled equal squares. Joined edge-to-edge, no gaps, borders or lines between pictures. Absolutely NO UI, no text, letters, numbers, titles or cost badges. Crisp 16-bit pixel art with strong silhouettes and large square pixel clusters. High contrast, graphic colors, readable on tiny cards. Warring States era ancient China. Main subjects within central safe 75%. Hero with black topknot, dark lamellar, teal-green scarf, white horse, silver spear. Left to right, 4 per row.
Row 1: 1. red war drum with two mallets against gold sky. 2. military drummer with teal sash striking drum, crimson sky. 3. rival red banners collapsing in dust beneath distant drum in grey-purple haze. 4. cheering teal soldiers raising fists beside a great drum, radiant orange sunburst.
Row 2: 1. mysterious hooded strategist face hidden in blue shadow. 2. golden forked lightning over violet mountains. 3. supply cart carrying full rice sacks and straw in golden field. 4. two glowing parchment strategy scrolls emerging from teal mist.
Row 3: 1. huge orange flames engulf grain stacks at night. 2. wounded armored soldier pressing hand over bandaged arm, muted crimson sky. 3. heroic portrait looking right of handsome young black haired general with topknot and teal scarf on dark navy. 4. elderly Chinese strategist in dark official cap whispering behind white feather fan, moody amber light.

### [Army.png](Pixel/Army.png)

参考图为 Guard.png，使用透明背景。

Production game animation sprite sheet in same hand-drawn 16-bit pixel art style as reference, finely defined visible square pixels, dark ink outlines, bright golden rim lighting, chunky high contrast shapes readable small. Square canvas, strict evenly spaced 4 columns × 4 rows = exactly 16 isolated full-body sprites. Each cell has ONE centered sprite surrounded by clear 10% empty transparent margins on all sides. Every weapon, tail and foot fully in its own square. No labels, no cell lines, no text, no special effects, no ground shadows. Genuine transparent PNG. Reference soldier is STYLE ONLY. Show these NEW characters in 3/4 frontal view facing the viewer unless specified, consistent colors and size. Read left to right. Row 1: four poses of a regular infantryman in charcoal lamellar, small red plume, short sword, dark red and steel rectangular shield: (1) guarding, (2) left stride, (3) right stride, (4) forceful sword thrust.
Row 2: SAME character (1) recoil thrown backwards, (2) running away BACK VIEW, (3) kneeling wounded, (4) lying defeated.
Row 3: instead now FOUR different poses of same tall infantry spearman with navy armor and crimson scarf, NO shield: (1) standing with upright spear (2) running towards us, (3) thrusting spear (4) fallen on ground.
Row 4: four poses of fearsome MOUNTED Chinese enemy general in gold-trimmed black armor red cape plumed helmet riding black warhorse: (1) stationary facing viewer (2) galloping to us (3) attacking with long halberd (4) toppled on ground beside horse.

### [Beasts.png](Pixel/Beasts.png)

参考图为 Guard.png，使用透明背景。

Production game animation sprite sheet in same hand-drawn 16-bit pixel art style as reference, finely defined visible square pixels, dark ink outlines, bright golden rim lighting, chunky high contrast shapes readable small. Square canvas, strict evenly spaced 4 columns × 4 rows = exactly 16 isolated full-body sprites. Each cell has ONE centered sprite surrounded by clear 10% empty transparent margins on all sides. Every weapon, tail and foot fully in its own square. No labels, no cell lines, no text, no special effects, no ground shadows. Genuine transparent PNG. Reference soldier is STYLE ONLY. Show these NEW characters in 3/4 frontal view facing the viewer unless specified, consistent colors and size. Read left to right. No human characters. TOP TWO ROWS same majestic orange and black striped, white-cheeked Chinese tiger, powerful animal in realistic feline proportions facing foreground, NO armor or accessories.
Row 1: Tiger (1) snarling on all fours standing, (2) sprint pose extended foreleg, (3) sprint pose legs gathered, (4) crouching low.
Row 2: same tiger (1) pouncing toward camera claws extended (2) roaring and biting (3) recoiling from hit (4) lying on side eyes closed defeated.
BOTTOM TWO ROWS massive brown grizzly bear broad face, powerful shoulders and thick chocolate fur.
Row 3: Bear (1) standing all fours (2) sprint pose one leg extended (3) sprint alternate legs gathered (4) standing up on hind legs.
Row 4: bear (1) swiping paw high (2) slamming paw down (3) struck, rearing back (4) lying down defeated.

### [Brigands.png](Pixel/Brigands.png)

参考图为 Guard.png，使用透明背景。

Production game animation sprite sheet in same hand-drawn 16-bit pixel art style as reference, finely defined visible square pixels, dark ink outlines, bright golden rim lighting, chunky high contrast shapes readable small. Square canvas, strict evenly spaced 4 columns × 4 rows = exactly 16 isolated full-body sprites. Each cell has ONE centered sprite surrounded by clear 10% empty transparent margins on all sides. Every weapon, tail and foot fully in its own square. No labels, no cell lines, no text, no special effects, no ground shadows. Genuine transparent PNG. Reference soldier is STYLE ONLY. Show these NEW characters in 3/4 frontal view facing the viewer unless specified, consistent colors and size. Read left to right. Warring States Chinese mountain bandits. First two rows SAME lean bandit fighter wearing russet headband, dark sleeveless leather armour, dual curved iron sabres.
Row1: (1) guard ready (2) stride rushing at camera (3) alternate stride (4) right blade slash.
Row2: (1) left blade slash (2) kneeling defeated. Now cell 3-4 imposing muscular bearded bandit KING with golden fur mantle and massive axe (3) standing idle (4) raising fist yelling.
Row3: (1) bandit KING attacking with axe. Cells 2-4 new character, thin nimble midnight blue hooded masked THIEF, yellow scarf and knife (2) standing ready (3) dashing forward (4) lunging and snatching with reaching hand.
Row4: Same thief (1) running away BACK VIEW with bag (2) kneeling defeated. Last 2 cells: (3) a low barricade made of pointed wooden spikes tied with rope (4) a broken heap of wooden spikes and rope.

### [Raiders.png](Pixel/Raiders.png)

参考图为 Guard.png，使用透明背景。

Production game animation sprite sheet in same hand-drawn 16-bit pixel art style as reference, finely defined visible square pixels, dark ink outlines, bright golden rim lighting, chunky high contrast shapes readable small. Square canvas, strict evenly spaced 4 columns × 4 rows = exactly 16 isolated full-body sprites. Each cell has ONE centered sprite surrounded by clear 10% empty transparent margins on all sides. Every weapon, tail and foot fully in its own square. No labels, no cell lines, no text, no special effects, no ground shadows. Genuine transparent PNG. Reference soldier is STYLE ONLY. Show these NEW characters in 3/4 frontal view facing the viewer unless specified, consistent colors and size. Read left to right. Ancient Chinese Warring States soldiers. First TWO rows same foot marauder wearing vermilion cloth mask with black and purple tunic and leather vest, carrying a long curved dao sword. No shields, no mounts.
Row1: (1) ready (2) leading left-leg sprint (3) right-leg sprint (4) attack wind-up blade high.
Row2: (1) leaping slash (2) beckoning up with arm calling reinforcements (3) staggering backwards (4) fallen on ground.
Last TWO rows SAME Chinese deserter foot soldier haggard with scruffy thin beard, wearing distressed brown lamellar armour, yellow headband and tattered ochre scarf, short iron sword.
Row3: (1) idle bent forward (2) whispering with hand beside mouth (3) shouting out loud with hands cupped (4) left leg sprint.
Row4: (1) right leg sprint (2) lunging short blade stab (3) struck, reeling backwards (4) collapsed defeated lying on ground.

### [Wolves.png](Pixel/Wolves.png)

参考图为 Guard.png，使用透明背景。

Production game animation sprite sheet in same hand-drawn 16-bit pixel art style as reference, finely defined visible square pixels, dark ink outlines, bright golden rim lighting, chunky high contrast shapes readable small. Square canvas, strict evenly spaced 3 columns × 3 rows = exactly 9 isolated full-body sprites. Each cell has ONE centered sprite surrounded by clear 10% empty transparent margins on all sides. Every weapon, tail and foot fully in its own square. No labels, no cell lines, no text, no special effects, no ground shadows. Genuine transparent PNG. Reference soldier is STYLE ONLY. Show these NEW characters in 3/4 frontal view facing the viewer unless specified, consistent colors and size. Read left to right. Animals ONLY. NO weapons, people or armor. Ancient Chinese mountain grey wolf with charcoal and steel-blue fur, pale muzzle, amber eyes and angular ears, realistic anatomy.
Row 1: Three poses of the same grey wolf 1 stalking still 2 sprint left leg forward 3 sprint right leg forward.
Row 2: same wolf 1 leaping to bite toward us with fangs 2 recoiling from blow 3 lying defeated on ground.
Row 3: THREE poses of a MUCH larger wolf king with graphite-black shaggy mane, pale silver scar, glowing yellow eyes. 1 standing staring toward us 2 howling head raised 3 pouncing forward, jaws open.

### [ZhaoTroops.png](Pixel/ZhaoTroops.png)

参考图为 Guard.png，使用透明背景。

Production game animation sprite sheet in same hand-drawn 16-bit pixel art style as reference, finely defined visible square pixels, dark ink outlines, bright golden rim lighting, chunky high contrast shapes readable small. Square canvas, strict evenly spaced 3 columns × 3 rows = exactly 9 isolated full-body sprites. Each cell has ONE centered sprite surrounded by clear 10% empty transparent margins on all sides. Every weapon, tail and foot fully in its own square. No labels, no cell lines, no text, no special effects, no ground shadows. Genuine transparent PNG. Reference soldier is STYLE ONLY. Show these NEW characters in 3/4 frontal view facing the viewer unless specified, consistent colors and size. Read left to right. Ancient Chinese Zhao army, vivid vermilion red plumes and red lamellar.
Row 1: Three poses of same light infantry scout in red headscarf and dark brown leather with short dao: (1) facing us ready sword in hand (2) crouching behind a small round shield (3) back view running away from viewer.
Rows 2 and 3 ALL on horseback. Heavily armored red cavalry with long red plume, long steel spear angled, on sturdy CHESTNUT BROWN horse with brass face armor. Whole horse and rider per cell.
Row 2: (1) front facing horse standing (2) galloping toward camera forelegs extended (3) galloping toward camera hooves gathered.
Row 3: (1) back view gallop away from us leading left leg (2) back view gallop away leading right leg (3) front view thrusting lance in full charge.

### [Chronicle.png](Pixel/Chronicle.png)

参考图为 CardsB.png，使用不透明背景。

Create a NEW square image, pixel art illustration atlas of exactly FOUR equally sized square scenes in a 2 by 2 grid (half width & half height). Use this reference's crisp chunky 16-bit game pixel art style, strong angular outlines and bold shaped highlights, atmospheric Chinese historical drama. Edge to edge, no gutters, no frames, ABSOLUTELY NO TEXT, no symbols, no lettering in any scene. TOP LEFT: card art, intense closeup of an original black haired young ancient Song general, hair rising with fury, red silk headband and bronze helmet, dark lamellar armor and teal scarf, shouting with clenched fist, dramatic blazing vermilion flames against black with gold sparks. TOP RIGHT: inventory icon art of one elegant broad white feather fan with jade green handle and red tassel diagonally from lower left to upper right, gold glints on deep midnight blue solid backdrop, full object visible, big. BOTTOM LEFT: an exquisite ancient Song dynasty imperial decree rolled golden silk scroll and gold messenger tally held aloft, urgent red banners over misty teal mountains. BOTTOM RIGHT: interior of an ancient Chinese strategy tent, overhead view of carved mountains and wall on a wooden sand table with turquoise flags on the hilltop and red flags around walled ancient Chinese gate city far below, lamplit. No readable letters anywhere.

### [Fronts.png](Pixel/Fronts.png)

参考图为 World.png，使用不透明背景。

New pixel art background atlas, exactly 2x2 grid, four equally-sized full-bleed SQUARE tactical arenas. Match reference palette, chunky pixel edges, lighting. Each shows an EMPTY battlefield looking from slightly above. Floor must occupy 72 percent, top 28 percent for scenery. Foreground lower corners only may show tiny details, no distractions or floor props in the wide central playing area. Top left: on summit of drought-stricken high flat mesa in northern China, scattered sun-bleached grass, pale ochre dusty cracked rock floor, distant layered mountains jut out of white rolling clouds far below an amber sun. Top right: INSIDE ancient Chinese city, massive grey brick ramparts, closed red gate and blue tiled roofs at back above quiet expansive gray blue flat stone paving courtyard, sunset. Bottom left: northern open plain in Song dynasty frosty winter, distant snow mountains and enemy army camp with black and gold swallowtail flags, warm light on pale flat snowy ground. Bottom right: northern expedition during sunrise, golden plain and distant winding river, red flags flutter atop cliffs, muted flat meadow in foreground. No people, no lettering or symbols, no panel borders, no grid lines.

### [TigerRiders.png](Pixel/TigerRiders.png)

参考图为 Army.png，使用透明背景。

NEW square transparent pixel sprite atlas for a historical tactics game. Match reference sprite style and scale, stylized chunky 16-bit pixels, bold outlines, but strict grid 3 columns by 3 rows, NINE isolated full-body mounted horse sprites total, all in square cells with comfortable transparent space on every side. No letters, no grid marks, shadows, ground, UI, labels or effects. ALL knights on black heavy armored warhorses, include all hooves. FIRST ROW: three poses of THE SAME tiger cavalry soldier riding a black horse with striking golden tiger head face barding and tiger stripe trappings. Soldier holds upright spear, gold and dark brown striped tiger pelt cloak. (1) standing toward viewer, (2) galloping toward viewer, (3) stabbing forward with lowered spear. SECOND ROW: same golden tiger cavalry, (1) back view riding away, (2) recoiling wounded, (3) defeated soldier and horse lying on ground. THIRD ROW: three poses of same formidable enemy cavalry leader on black horse, black and gold armor, black fur cape, gold helmet and bright long red plume, (1) standing facing viewer, (2) galloping toward viewer, (3) swinging a large curved saber toward viewer. Center all characters, 10% transparent margins inside each cell.

### [Chapters.png](Pixel/Chapters.png)

Produce a single SQUARE pixel art background atlas for a historical Chinese tactical RPG. Precisely TWO COLUMNS and THREE ROWS, SIX separate illustrations, all equal wide 3:2 horizontal scenic panels, each exactly half the image width and one third of the image height. One vertical seam at center, two horizontal seams at thirds. FULL BLEED, no dividers, no outlines around cells, no gutters, no border, no margins. NO typography, NO calligraphy, NO writing on flags, absolutely no words, UI or captions. Each illustration is an authentic handcrafted retro 16-bit pixel-art cinematic still, crisp visible medium sized pixel clusters, economical shading, dramatic rims of amber, ochre, vermilion, jade and deep midnight navy. No smooth painting or photorealism. Beautiful crafted ancient Chinese architecture and compelling adult figures. Main subjects center framed in each of six tiles.
Top left: nighttime army barracks, several tired ancient Chinese soldiers in teal lamellar armor gathered by a bright orange cooking fire and steaming cauldron, rows of military tents and a watchtower, stars.
Top right: mysterious misty path through dark jade pine trees, stone stairs, solitary glowing red paper lantern dangling from a crooked branch, a tiny distant shrine on a mountain, no people.
Middle left: tense military interior of a Chinese warring states command tent. Cunning court advisor with a thin beard, tall black court cap and deep red robes on left showing blank bamboo slips to a Qin general in dark armor on right, bronze lamps.
Middle right: Three Kingdoms council. Wise middle-aged Chinese strategist Zhuge Liang with a long slim black beard, tall pale gray scholar headscarf and white robes holds his white feather fan raised in front of a wooden war map sand table, addressing Shu army officers in teal at dusk in a field tent.
Bottom left: strategic panorama from up high, showdown of mountain or fortress, a towering craggy mountain with small camp and flags ON THE LEFT, a narrow bright river flowing below, fortified walled ancient Chinese town with gate and banners on the right, sunset fiery sky.
Bottom right: Song dynasty armored rider messenger rushing in from left, holding up a luminous golden flat rectangular imperial token with red tassel to a stern armored Chinese general in silver helmet and red cape facing left from the right. Cold snowy plains, army banners and pale sky behind. Six separate equally sized scenes please.

### 力竭与破绽

[Debuffs.png](Pixel/Debuffs.png) 使用内置 ImageGen 生成。图集为一行两列，左侧是力竭，右侧是破绽。游戏在各格内缩 1% 取图。

> Create ONE 2:1 landscape sprite atlas for a historical Chinese pixel tactics card game. Precisely TWO equal square full-bleed illustrations side by side in one row, touching at x=50%. NO margin, NO frame, NO gap, NO UI, NO lettering. Each scene must read at tiny card size with a single bold silhouette centered in its own square. Authentic chunky 16-bit pixel art like a 96x96 sprite per square, visible square pixel stairs, hard clustered shadows, limited palette, dark ink navy outlines, precise amber rim lighting. Keep upper left of each square simple background for future cost badge. LEFT TILE: Fatigue. Single weary ancient Chinese infantryman in dark teal lamellar armor and bronze helmet with drooping crimson plume sunk onto one knee, head bowed heavily forward, leaning his weight on an upright spear with both hands, against layered cool jade misty mountains and a pale yellow sunset sky. RIGHT TILE: Vulnerability. Extreme closeup of a single large round ancient Chinese dark iron shield with golden bronze rim and domed bronze boss BREAKING OPEN with a dramatic bright yellow jagged diagonal fissure, flying angular chips and golden sparks against fierce vermilion orange sky. No person on right. Both squares edge to edge. No text anywhere.

## 襄樊之战与水淹七军

以下贴图使用内置 ImageGen 生成。吕蒙使用现有骑将动作。「水淹七军」卡面保留原插画，打出时在战场单独绘制关羽虚影。

### [关羽虚影](Pixel/GuanYuSpirit.png)

[实机演示](../../../Docs/Design/Pixel/Preview/FloodSpirit.gif)中的关羽使用独立透明贴图，和廉颇共用青金着色、光晕、粒子、消散与竖排题签。敌阵、洪水、关羽、我军从后向前依次绘制。第 0.83 秒命中，伤害和消失只结算一次。用 `-jietingPreview -checkFlood -checkStronghold` 可检查两个技能。

Create one isolated transparent game sprite. Adapt the user-supplied screenshot #1: take just the green-headscarf black-bearded general Guan Yu from its middle banner and extend him into a dramatic standing three-quarter-length warrior sprite, in the same bold low resolution pixel art style and commanding pose as the giant general behind the shields in reference #2. Only ONE figure. Square transparent canvas. No background of any sort. No UI, no type, no frame, no soldiers, no shields, no text, no scenery, no effects or glow or shadow. The man himself should be fully opaque as the game shader will handle ghost transparency. Adult heroic build, broad shoulders, strong recognizable angular ruddy face, stern narrow eyes and raised brows, handsome very long flowing black beard, iconic tied emerald green Chinese headcloth with tails flowing out to viewer left, bronze gold shoulder armor over emerald robes and dark lamellar armor, windblown green cape curling left. Facing the viewer turned slightly to the right. He grips a single long guandao in both hands across the body, from lower left to upper right, distinct huge silver crescent blade with gold dragon socket held up on viewer's right, clear separation between face and blade. Wide stable stance, upper thighs to head plus entire weapon and cape fully in frame, bold silhouette, fill the canvas with just 4% transparent margin. Hand placed chunky pixels at virtual 140 by 140 resolution, SNES 16-bit pixel sprite, strong visible stepped contours, hard shaded color clusters, selective outlines and bright highlights, few shades, no smooth gradients, no printed words.

### [关羽卡面](Pixel/GuanYu.png)

Pixel-art card illustration for an original historical Chinese strategy game. Single square edge-to-edge image, no frame, no writing, no letters. Striking bust portrait of classical Chinese general Guan Yu, facing three quarters to the right, fierce narrowed eyes, deep reddish bronze face, iconic long flowing black beard and moustache, emerald green cloth headwrap, green robes over bronze gold scale armor, one broad crescent guandao blade with a golden dragon socket gleaming at right. His face is large, centered at 48 percent across and 39 percent down. Surround his shoulders with a curling wall of vivid turquoise river floodwater and bright white foam crashing across the bottom third, stormy indigo mountains and distant submerged ancient Chinese army flags under a sliver of amber sky. Readable striking silhouette even at 100px. Authentic 16-bit hand-placed chunky pixel clusters at a virtual 160x160, selective dark outlines, limited shading, square stepped edges, strong contrast. No gradients, no typography, no interface, no border, no collage.

### [襄樊江岸](Pixel/Xiangfan.png)

Create one full-bleed square 1:1 16-bit pixel art battle background for a historical Chinese mobile tactics game. An EMPTY broad earthen riverbank at Xiangfan, late Han dynasty, in the stillness after a rainstorm. High slightly oblique camera from behind the player's side looking out toward a distant Chinese walled city with a large gate tower across the river. CRITICAL composition for gameplay: very shallow landscape horizon. Upper 22 percent contains all sky, a thin amber sunset through dark storm cloud, indigo mountain silhouettes, dark blue fortress walls and tiled roofs, and a couple of tiny red pennants. A horizontal band of teal river with small empty ancient wooden warboats at the far edges occupies y=22 to 35 percent from top. Bottom 65 percent is one flat, very wide EMPTY open, calm, brown ochre clay and damp packed sand arena, with faint horizontal stepped patterns from reflected sunlight and small shallow blue puddles off to the edges ONLY, an earthen bank broadening towards camera. Middle of image and foreground free of distractions, nothing in the way of troop sprites. A few reeds on the extreme edges and driftwood at the very bottom corners. Hand drawn 16 bit console videogame pixel art, visible square chunky pixel clusters and stepped edges, 240 pixel virtual canvas, limited palette, restrained detail, bright cinematic contrast in sky, soft ground contrast. No characters, no soldiers, no overlays, no text, no UI, no borders, no lettering or symbols, no grid.

### [襄樊军情](Pixel/XiangfanEvents.png)

内置 ImageGen 生成。图集从上至下依次对应荆州守军、临阵换将、上庸求援，按一列三行取图。

Make a single portrait 1:2 game art atlas. Exactly THREE equally tall panoramic full-bleed horizontal illustrations stacked vertically, edge-to-edge like three different widescreen cinematic film stills. Each panel spans full width and exactly ONE THIRD of the total height. Hard cuts at one third and two thirds, no white gaps, absolutely NO borders, NO text, NO glyphs, NO watermark, NO panels within panels. Hand-crafted detailed vintage 16-bit pixel art for a historical Chinese strategy game set in late Eastern Han, adult realistic proportions, bold stepped pixel clusters, rich navy shadows, bronze armor highlights, bold backlighting, teal, indigo and amber. Each landscape strip tells a different story.
TOP THIRD: at sunset above a broad river, a Chinese garrison lookout in iron lamellar armor standing by a red pennant at the right foreground, seen from behind looking from atop grey stone Jingzhou battlements, far across the orange glinting water a few Chinese wooden transport boats with furled sails, distant blue mountain silhouettes.
MIDDLE THIRD: torchlit interior of a red military command tent at night. Two different stern middle-aged Chinese garrison commanders in bronze and iron armor, one has a beard and a dark helmet and one has a moustache and a topknot, stand shoulder to shoulder facing the viewer behind a table carrying a scroll and bronze seal, red flags behind, waist-up scene, faces clear and centred.
BOTTOM THIRD: a lone mounted Chinese courier in green cloak with a message case gallops on a chestnut horse towards distant fortified gate high up in a steep lush green mountain pass, 3/4 rear view, dramatic sunbeams through blue morning mist. Keep focal points away from the dividing edges. No writing on anything. Three horizontal strips of equal height.
