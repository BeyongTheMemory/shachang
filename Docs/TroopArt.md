# 街亭战场角色图集

新版游戏图集见[像素美术与帧表](Design/Pixel/FullArt.md)。以下为原版素材档案。

使用内置 ImageGen 生成透明 PNG。`Commanders.png`、`Vanguard.png` 和 `Flanks.png` 以 `Atlas.png` 为画风和人物参考，`Return.png` 以 `Vanguard.png` 为参考。成品目录为 `ArtSource/Legacy/Jieting/`。以下保留各次生成时使用的提示词。

## [溃兵](../ArtSource/Legacy/Jieting/Routed.png)

用 ImageGen 绘制 1254 × 1254 透明图集。溃兵披残甲、系土黄围巾、持短剑。上排为待机、拢手和喊话，中排为奔跑和突刺，下排为回阵、受击和倒地。流言在喊话时生效，攻击在近身时结算。溃兵、赵军和凶虎按战斗阵容切换同一个纹理采样器。

## [赵军斥候与先锋](../ArtSource/Legacy/Jieting/ZhaoTroops.png)

用 ImageGen 绘制 1254 × 1254 透明图集。上排为轻甲斥候持刀、举盾和撤离，中排为持矛骑兵列阵和两帧纵马前进，下排为两帧背向驰行和挺矛冲锋。每个血条对应三人一队，前一后二。与凶虎共用着色器的最后一个纹理采样器，切换战场时更换图集。

## [凶虎](../ArtSource/Legacy/Jieting/FierceTiger.png)与[受伤牌](../ArtSource/Legacy/Jieting/Wound.png)

用 ImageGen 绘制 1254 × 1254 透明图集。上排为待机与两帧奔跑，中排为压低身体、腾跃和扑咬，下排为返回、受击和倒地。腾跃时地面阴影留在跳跃轨迹下方，落地时结算扑咬伤害。受伤牌采用受伤士兵手按绷带的水墨插画，牌面以朱色叉号表示无法打出。

## [巨熊](../ArtSource/Legacy/Jieting/GiantBear.png)

用 ImageGen 绘制 1254 × 1254 透明图集。第一排为四足站立与两帧奔跑，第二排为起身、举掌和扑击，第三排为跑回、受击和倒地。巨熊在松林空地单独出场，接近目标后以后爪撑地，举掌再扑下。挥掌命中时结算伤害和击晕。

## [流寇](../ArtSource/Legacy/Jieting/Marauders.png)

用 ImageGen 绘制 1254 × 1254 透明图集。流寇戴斗笠、持红缨长矛，第一排是站立和两帧奔跑，第二排是蓄势、前刺和招手召唤，第三排是回阵、受击和战败。召唤者留在原位，举手招呼同伴。援军从空位后方或侧面跑入阵中。

## [飞贼与路障](../ArtSource/Legacy/Jieting/Thief.png)

用 ImageGen 绘制 1254 × 1254 透明图集。第一排为待机和两步前冲，第二排为突袭、藏牌与败退，第三排为背身逃跑、木制拒马及破损的拒马。飞贼出击时从拒马侧面绕过，偷牌后原地护住赃物，逃走时背向玩家跑出战场。

## [双刀山贼和头领](../ArtSource/Legacy/Jieting/Bandits.png)

用 ImageGen 绘制的 1246 × 1262 透明图集。红头巾山贼持双刀，第一排为待机与两帧奔跑，第二排为左右交替斩击和跪地败退。虎皮披肩头领位于第三排，依次为待机、双刀高举鼓舞和冲锋挥刀。模型按脚下支点对齐。头领攻击时镜像交替出刀。两次刀光、受击反馈和伤害结算分别跟随各自的接敌帧。

## [野狼和狼王](../ArtSource/Legacy/Jieting/Wolves.png)

用 ImageGen 绘制的 1254 × 1254 透明图集。上排为小狼站立、两帧奔跑，中排为扑咬、受击和倒地，下排为狼王站立、仰头长嚎和扑咬。每个位置只显示一只狼，右翼镜像朝内。狼王长嚎时留在原处，接敌帧改为小狼入场。扑咬时让出中路，按攻击次序逐只前冲再归位。

## [长平守将 · 廉颇](../ArtSource/Legacy/Jieting/LianPo.png)

以现有的 `Commanders.png` 为参考，使用内置 ImageGen 生成 1254 × 1254 透明图集。三行依次为端坐、前倾与离座，站定、举斧与下劈，落斧、收势与战败扶斧。每帧在 `TroopMesh` 中单独标记脚下的支点，举斧帧向上跨过等分线。战场在攻击开始后 0.83 秒切换到落斧帧，同步结算伤害。斧光和投影由游戏绘制。

Use case: game sprite atlas. Adapt the red-caped bottom-row enemy general from the supplied original game's Commanders.png sheet into an elderly axe-wielding boss, removing his horse and helmet. Deliver ONE square transparent RGBA sprite sheet, STRICTLY 3 columns x 3 rows, exactly NINE individually isolated full-body cutouts on transparent background, no lines. Equal square cells. Each figure entirely within its own cell with clear space on all sides, no overlap. No labels, lettering, glows, floor, shadows, scenery or UI. High contrast and readable as TINY game sprites. Match the reference's finely painted Chinese strategy miniatures, warm highlights, slightly elevated view facing us. Same character, scale and costume throughout: imposing stout elderly Chinese warrior, stern weathered face, BARE HEAD bright silver WHITE hair swept into high thick white topknot, bushy white brows, long snow WHITE beard and moustache. Enormous gilded bronze tiger pauldrons, very heavy layered dark iron lamellar armor, crimson-red cape, black boots. One spectacular very large single-blade silver crescent battle AXE with gold trim and dark shaft. Both hands grip the same axe. No horses. ALWAYS faces towards viewer, very slight turn to viewer's right.
TOP ROW left to right: 1. regal upright SEATED squarely on a low carved campaign chair, feet wide apart on ground, his enormous axe held across his knees blade to right; 2. Still seated, leaning forward bracing boots, lifting axe slightly ready to rise; 3. rising halfway, in deep squat, knees bent as he lifts axe in front of him.
MIDDLE ROW: 4. fully STANDING on feet, braced, axe held diagonally in two hands, no chair; 5. powerful overhead wind-up raising axe very HIGH ABOVE HIS HEAD, both arms lifted, legs braced; 6. mid-swing bringing axe DOWN from high to low in a fierce diagonal arc towards viewer, one foot thrust forward, cape flying.
BOTTOM ROW: 7. deep forward LUNGE slammed axe blade down to ground in front on viewer's right, body hunched, cape billowing; 8. pulling axe up from ground, half bent forward; 9. defeated on one knee, bowed head, slumped shoulders, leaning on his axe. No effects, no blood. Keep the weapon and white hair within the boundaries of each cell. Exactly nine poses of the same white-bearded elder, evenly spaced 3x3.

## [廉颇的高背木椅](../ArtSource/Legacy/Jieting/LianPoChair.png)

参考 `LianPo.png` 左上角坐姿中的矮凳，以 ImageGen 绘制带虎皮和草席的高背军椅。立板上方留出血条空间。前脚与坐姿中的凳腿对齐，坐姿受击时保持原位。椅子固定在后阵，草席上保留椅脚附近的暗部。廉颇起身离席后，人物的投影随离席距离渐显，回座时淡出。

One transparent game prop sprite of an empty ancient Chinese general’s field seat. Match the low, dark walnut stool beneath the seated commander in the upper left of the reference. Give it an upright plank back, a curved top crossbar, two stout posts with aged bronze bindings and a tawny striped tiger pelt draped over the upper left corner. A worn leather cushion, short block legs planted on a small dusty woven straw mat with frayed edges. Frontal view from slightly above, painterly textures, warm daylight from the upper right. Contact shading on the mat under the seat only. No person, weapon, cast shadow, text or environment.

## [廉颇出击与回阵](../ArtSource/Legacy/Jieting/LianPoRun.png)

以 `LianPo.png` 为参考，使用内置 ImageGen 生成 1774 × 887 透明图集。上排为持斧冲锋，下排为转身和回阵。盾兵侧移让出通道。廉颇从中军左侧接近前排，斧刃对准出击时锁定的主角或骑兵，收斧后沿原路撤回。

Create a TRANSPARENT companion running sprite sheet for the same game character as the supplied PNG. Exactly EIGHT isolated full-body cutouts, evenly spaced in a strict grid FOUR columns and TWO rows, wide landscape aspect ratio 2:1. All sprites are exactly the same white-haired burly warrior as the reference's middle left standing figure, identical white beard, topknot, iron armor, gold tiger pauldrons, red cape, single-blade silver and gold axe gripped with two hands, same detailed illustrative style, light source and scale. Dynamic quick running poses only, feet alternating. Every whole figure including weapon, helmet, cloak and boots fully inside its own square cell with clear margins, no overlaps. Slightly elevated camera. No floor, shadow, effects, writing, cell lines, backgrounds, scenery or chair.
TOP ROW: a four frame running cycle TOWARD us facing FRONT. Chest leaning forward, carrying the big axe in both hands diagonally across the chest, blade on viewer's right, hair and cape flying behind. 1 left leg extended forward right leg trailing, 2 mid-stride with right knee raised high, 3 right leg extended forward left leg trailing, 4 mid-stride with left knee raised high.
BOTTOM ROW: return run, same armored figure turning and running AWAY towards the BACK of the scene. 1 strict profile side view facing left, mid pivot. 2 rear view back to viewer running away, back of red cape visible, left boot kicked back. 3 rear view midstride, feet passing. 4 rear view running away, right boot kicked back. White hair and full axe clearly visible on all. Large consistent game sprites on completely transparent alpha. Exactly 4 columns by 2 rows.

## [廉颇麾下的盾兵](../ArtSource/Legacy/Jieting/TowerGuard.png)

以 `Vanguard.png` 下排的红衣士兵为参考，使用内置 ImageGen 生成 1536 × 1024 透明图集。上排为持盾列阵和三帧行进，下排为盾击、受击、跪地和倒地。中军与左右两翼共用这套动作，撤回时仍举盾面向玩家。

Use case: transparent sprite atlas for an original Chinese strategy game. Adapt the BOTTOM ROW red soldier of the provided Vanguard.png sheet into a veteran TOWER SHIELD GUARD unit. Create a brand new transparent PNG, strictly 4 COLUMNS x 2 ROWS, exactly 8 separate full-body sprites with real alpha, landscape aspect 3:2. Invisible equal rectangular cells. ONE individual isolated miniature per cell. All eight the same red soldier seen from the FRONT, facing straight at viewer. Generous clear margins, all helmets and boots inside frame. Match source's polished realistic miniature art style. Bronze steel helmet with vivid red plume, red sleeves, layered dark heavy armor, dark boots. NO spear, NO visible weapons other than his shield. Most important: he holds in BOTH HANDS a single ENORMOUS very broad tall rectangular Chinese tower shield IN FRONT covering his whole body from just BELOW CHIN all the way to his SHINS, shield wider than his shoulders. Flat deep black lacquer face, thick bright brass-gold rim, a huge clear raised GOLD TIGER FACE centered on the shield, red corner accents. His stern face, helmet, red plume, some red fabric and his walking boots still clearly visible. Clear readable designs at 40px size.
TOP ROW in order: 1. standing still braced feet apart behind giant shield. 2. stepping forward LEFT boot ahead. 3. marching mid-step right knee raised, feet near each other. 4. marching RIGHT boot far ahead. Keep same enormous shield width and emblem.
BOTTOM ROW: 1. strong shield bash, deep forward lunge with shield tilted out toward viewer like a battering ram, 2. reeling from impact, torso rocking back, shield tilting to the right, 3. falling on one knee, head bowed, giant shield tilted to one side, 4. defeated collapsed on the ground head down, the fallen shield lying almost horizontally over him, whole soldier in cell, no gore.
Evenly spaced full body cutouts, NO shadows, NO floor, no writing or letters, NO numbers, no borders, no grid marks, no other characters. Transparent background. No weapons or spears sticking up. Exactly FOUR sprites across each of TWO rows.

## [Commanders.png](../ArtSource/Legacy/Jieting/Commanders.png)

Create a production 2.5D TRANSPARENT PNG animation sprite sheet for the two mounted generals on the playfield of the attached game design. The only things in this new image are 6 individual illustrated miniatures with real alpha. Wide landscape aspect 3:2. STRICT 3 equal columns x 2 equal rows. In each of the six equal square cells center one COMPLETE rider including his entire horse, hooves and cape, with a generous 9% transparent margin on ALL sides, never touching other sprites. All characters in each row identical, the same stance on the same spot at exactly the same scale from frame to frame, only subtle changes for a three-frame idle animation (different phases of wind waving their cape, horse's tail and slight head nod). 
Art direct by the provided reference: match the two little mounted armies' leaders visible on the terrain exactly. High-end pre-rendered realistic Chinese Three Kingdoms historical strategy-game miniatures, rich painterly detailed materials, natural adult man / horse proportions, warm bright sunlight upper right, readable bold silhouettes, silver highlights, intricate golden cloud patterns woven on brightly colored cloaks. Isometric RTS camera looking down at 38 degrees, see tops of horses and shoulders, not profile, not level eye view.
TOP ROW, all three frames: identical heroic young Shu leader ON A WHITE HORSE, FROM BEHIND, horse rump closest to us, rider BACK toward us, looks UP the page angled a little to the right (toward 1 o'clock). Dramatic long silk JADE TEAL CAPE with prominent embroidered golden dragon flows to the left behind him, silver and gold layered armor, black topknot with streaming green silk ribbons, dark saddle. Exactly like the player's white horse in the lower center of reference. No weapon in hand, holds reins.
BOTTOM ROW, three frames: Wei enemy general ON DARK BROWN HORSE WITH WHITE BLAZE ON NOSE. FRONT view from above, facing DOWN the page and slightly to the right towards 5 o'clock, face and horse chest visible, red plumed helmet, dark beard, dark blue-black and gold lamellar armor, large flowing BRIGHT CRIMSON RED cape trailing left of horse. Holds reins. 
ABSOLUTELY NO terrain, NO background pixels, NO light halo, NO ground shadows, NO cast shadow, NO pedestal, NO labels, NO borders, NO GUI, NO text, NO rings. No tile lines. Not cartoon or low-poly. Give each rider enough clearance to be sliced separately by the game engine.

## [Vanguard.png](../ArtSource/Legacy/Jieting/Vanguard.png)

Production TRANSPARENT PNG sprite animation atlas for a 2.5D Three Kingdoms tactical game. Image provided ONLY as visual style and armor reference. Match the SHIELD infantry in the middle playfield, as highly detailed hand-painted realistic 3D RTS miniatures. New image ONLY isolated soldiers, STRICT regular grid of 6 columns by 2 rows = EXACTLY 12 separate standing full-length single sprites in landscape 2:1 composition, 6 poses above, 6 below. Each cell is a tall rectangle. Center a complete single soldier in each cell, all the same size, feet flat on an invisible baseline. Perfectly aligned helmets across each row. Clear generous transparent horizontal and vertical gutters. Real alpha, NO background of any kind, NO shadows, no text, NO lines, no grid marks, no labels, no UI, no scenery. All helmets, feet and carried items fully visible with a safety margin. 
High end 3D illustrated strategy game figures. Natural heroic realistic adult proportions, NOT cartoon. Elevated RTS orthographic camera looking down from 35 degrees above, see tops of their imperial silver helmets. Warm sunlight upper right, readable shapes, bright polished silver highlights on overlaid charcoal steel lamellar armor, gold trim, leather belts, black boots. Each soldier carries a striking large Chinese rectangular raised top shield with beautiful golden border and curled gold dragon motif, and a compact short spear mostly upright beside him, like center rank of reference. No flagpoles or visual effects.
Each row depicts a SINGLE identical design in six different, sequential action poses, left to right: (1) standing straight guard idle with shield, (2) running forward left leg extended, (3) running passing pose both knees bent, (4) running forward right leg extended, alternate stride (5) leaning forward into a low shield bash stance, (6) staggering in a hit reaction reeling backward, recoiling. Maintain strict uniform sizes between all 6 cells with differences in limbs, not zoom. Precisely the following orientations: 
TOP ROW: six teal green Shu shield infantry from the player's army. ALL SIX are shown FROM THE BACK, back of helmets and back of armor visible, facing UP THE PAGE directly away from camera. Rich peacock TEAL tunic, small teal helmet tassel. Large dark jade/gold rectangular shield strapped to the BACK, shield face is visible to viewer. 
BOTTOM ROW: six Wei troops. ALL SIX are shown from the FRONT, facing DOWN THE PAGE straight TOWARD CAMERA. Determined faces visible, scarlet red tunic, red helmet tassel. Large dark charcoal bronze/gold decorated rectangular shield carried in FRONT, shield face visible to viewer. In both rows, strong contrasts with touches of muted gold. Do not show any other characters.

## [Flanks.png](../ArtSource/Legacy/Jieting/Flanks.png)

Production sprite atlas of the FLANK soldiers from the attached historical Chinese Three Kingdoms mobile game art reference. Origin: pre-rendered painterly realism, real adult human proportions, steel metal, red or jade silk with weathered golden edging, leather belts, miniaturized detailed faces and warm upper right sunlight. Elevated orthographic strategy game perspective looking DOWN from 35 degrees. Isolated figures on completely TRANSPARENT RGBA, no backdrop, no ground, NO shadows, no other elements, no titles, labels, no grid lines. SQUARE transparent PNG canvas. STRICTLY 4 columns x 3 rows, identical imaginary cell size = EXACTLY twelve separate single full-length men. One soldier inside EACH slot, centered, entire figure with boots and gear contained with 8% padding on every edge. All same scale. Keep the four poses on the same baseline, no overlap. Very clear transparent gutters between every man. Each row shows four animation poses of the same standing unit in fixed camera direction. Only the uniformed warriors, NO flags, no shields.
Row ONE: four copies of a Shu spearman from the BACK, bright peacock TEAL split knee-length tunic, charcoal scale vest, metal helm, visible legs, dark boots. All look away from viewer UP THE PAGE slightly to RIGHT. Holding spear upright. Poses 1,2,3,4 = relaxed ready, slight shift of stance, lifts spear, braces in place. Make them look exactly like the spearmen at lower LEFT in reference.
Row TWO: four copies of a Shu archer FROM THE BACK looking away from viewer UP THE PAGE and slightly to LEFT, vivid TEAL silk sleeves, charcoal lamellar armor, traditional tied black topknot, diagonal quiver, traditional recurved bow. Ready pose, raise bow, fully drawn pose, release pose. Match lower RIGHT archers in reference. 
Row THREE: four copies of a red Wei spearman from the FRONT facing TOWARD camera downhill, looking DOWN the page slightly to the right, red silk sleeves, bright red tunic skirts, black steel lamellar armor and silver conical helmet with red tassel. Poses 1,2,3,4 = relaxed ready, slight change, lifts spear, braces in place. Dynamic battle-ready stance, holding spear diagonally upright like upper left soldiers in reference.
No scenery no ground no base no black matte. Clean real alpha transparency, contrast and clarity for viewing at very small size.

## [Return.png](../ArtSource/Legacy/Jieting/Return.png)

Use this provided transparent shield infantry sprite sheet as character and armor reference. Generate its companion atlas, same production polished hand-painted real-proportion illustrated historical Chinese strategy game miniatures in warm sunlight from above. TRANSPARENT PNG, only 12 isolated figures. Landscape aspect ratio 2:1 with STRICTLY SIX COLUMNS times TWO ROWS of equal invisible cells. One complete full-body soldier cutout per cell; generous transparent spacing for slicing. Feet aligned in each row. Slight elevated camera looking down from 35 degrees. Opposite view for return run. No shadows, no terrain, no grid marks, no labels, no extra graphics. 
TOP ROW of six separate soldiers: the exact same dark JADE TEAL uniform shield guard from the reference, BUT SHOWN FROM FRONT now, facing the viewer, mature Chinese face, silver helmet with green plume, dark green rectangular shield with gold dragon now held in FRONT, compact spear. Six frames from left to right: 1. turned halfway to his right, strict side view, 2. running TOWARD us, left foot forward, 3. running TOWARD us feet passing, 4. running TOWARD us right foot forward, 5. kneeling low on one knee in defeat 6. fallen lying curled on the ground, no blood.
BOTTOM ROW of six separate soldiers: identical Wei shield soldier in RED tunic with dark bronze shield, red helmet plume, BUT SHOWN FROM THE BACK with black-gold decorated rectangular shield on his back, moving away from viewer toward the top of page. Six frames from left to right: 1. strict side view turning to the left 2. running AWAY from viewer left foot forward, 3. running AWAY from viewer feet passing 4. running AWAY from viewer right foot forward, 5. kneeling low on one knee in defeat, 6. fallen on the ground, no blood. Fully show all gear, heads, boots. Use transparent clean alpha. No more characters. Do not merge any figures.

## 骑兵牌组

两张图集都使用内置 ImageGen 生成，参考原有的 `Atlas.png`。牌面为不透明原画，游戏内另绘消耗和效果。骑兵为透明动作图集。

### [GuardCard.png](../ArtSource/Legacy/Jieting/GuardCard.png)

「防御」使用内置 ImageGen 单独生成的插画，以原图集 `CavalryCards.png` 为画风参考。手牌、拖动预览和牌堆共用这张图，费用和效果由游戏绘制。

Create ONE square full-bleed illustration for the cavalry Defense card in an original historical Three Kingdoms strategy game. Use the supplied grid strictly as an ART STYLE and character reference. Output one single painting filling the entire square, absolutely no grid, no frames, no UI, no writing, no symbols, no border. Match the first and fifth paintings on the top row: finely inked Chinese historical adventure illustration with painterly gouache washes on warm textured paper, rich dark jade and antique gold, ivory, muted blue-grey ink mountains and pale cream sky.
Depict the unmistakable stunt “镫里藏身，侧挂马腹躲避箭雨”. A single brave adult Chinese cavalry officer with black topknot, narrow jade headband, jade cape and dark lamellar armor edged in gold has thrown his entire torso sideways DOWN OFF the saddle, clinging to the visible side of a galloping white warhorse to dodge a volley of arrows. A tight dynamic SIDE VIEW. Horse gallops toward the right, proud alert white head with black and gold bridle large in the upper RIGHT, streaming mane. The saddle seat is EMPTY. His far leg is securely hooked across the saddle, his hand grips the saddle above him, his chest hugs the camera-facing flank, his entire torso nearly horizontal along the ribs BELOW the horse's back. His focused sideways face just below the horse's neck in the lower middle, large enough to read, his emerald cloak trailing to the left. Show the controlled acrobatic dodge very clearly, no standard upright rider. Three prominent long dark arrows with feather fletching streak through the light sky from right to left through the empty space just above the saddle where his body would normally be. All arrows miss, no injury. Crop the horse's running legs at the lower edge, maximize readable rider silhouette and contrast at very small card size. Keep the extreme upper left mostly pale sky for a cost counter that will be added later. Output a single SQUARE image.

### [CavalryCards.png](../ArtSource/Legacy/Jieting/CavalryCards.png)

Paint a production texture atlas for the Chinese strategy card game. Use only the art style of the five cards at the bottom of the attached reference. LANDSCAPE 5:4 sheet, full bleed uninterrupted, exactly FIVE equally wide columns and FOUR equally high rows, 20 equally sized square miniature paintings. Edge to edge, strictly regular grid. NO lettering, NO numbers, NO writing, NO icons, NO card borders, NO margins, no cost tokens, no HUD. The entire output consists of 20 individual SQUARE pictures. Each square is a strong, immediately readable close-up against its own ivory parchment and misty Chinese landscape, with a different central silhouette. Highly polished hand-painted Chinese realistic watercolor in teal and deep amber, crisp black ink detail, dynamic cinematic closeups, Three Kingdoms subjects with original character designs. Keep the main subject centered so the top left corner can later carry a cost indicator.
FIRST ROW, left to right five images: 1. green rider swinging a bright sword; 2. soldiers forming a wall of turquoise and bronze shields; 3. three mounted lancer cavalry on chestnut horses standing together; 4. a retreating rider seen from behind disappearing into a field; 5. green caped officer on rearing horse thrusting a lance with dawn light.
SECOND ROW: 1. Huge billowing teal silk flag in turbulent winds; 2. lone white horse galloping swiftly raising white clouds of dust; 3. rider twists backward on horseback with his spear; 4. closeup elite black cavalryman with gold tiger mask helmet atop an armored dark horse; 5. two heavy riders wielding crossed swords against bright scarlet banners.
THIRD ROW: 1. panoramic frontal mass charge by cavalry through dust; 2. a lone scout looking into the distance; 3. crimson round war drum with two sticks on wooden stand; 4. heroic teal drummer soldier beats red drums at sunrise; 5. two marching soldiers beating drums at sunset.
FOURTH ROW: 1. three golden war drums with flames, 2. mysterious dark hooded strategist in a misty forest; 3. brilliant forks of blue lightning over army; 4. wagon of golden grain bags; 5. magician's white crane and two unfurling blank scrolls rising in magical mist. Count carefully: exactly 5 x 4.

### [Riders.png](../ArtSource/Legacy/Jieting/Riders.png)

Transparent RGBA game sprite sheet, EXACTLY 4 COLUMNS and 2 rows. Landscape aspect 2:1. Only 8 separate miniature horsemen. No touching, generous space inside each square cell around full horse and rider. On transparent background. No lettering, no shadows, no ground or grid. Use provided Chinese Three Kingdoms game combat art style as reference for the miniatures in the battlefield, not the UI. Realistic hand-painted historical dress, warm sunlight from upper right, bright clear highlights, original designs. 35 degree overhead camera looking down. Most important: EVERY horseman seen from the BACK for an isometric RPG. ALL face away from the viewer, heading towards the TOP of image and slightly right. Horse rump closest to viewer. 
Top row: four phases of the same regular Chinese mounted lancer in jade green silk tunic, silver helmet, dark leather armor, short lance, riding a light chestnut horse. Four poses in order: idle standing, gallop stretched, gallop knees tucked, leaning in for lance attack. 
Bottom row: same arrangement of poses for an elite heavy cavalryman, in black and gold heavy armor, golden tiger pauldron, black plume, a short bright gold mantle with tiger stripes, riding an armored black horse in elaborate gold and black barding. Very clear golden silhouette. All four seen FROM BEHIND as above. Keep figures compact within each cell, no long weapons reaching outside, no cropped hooves.

### [ScorchedEarth.png](../ArtSource/Legacy/Jieting/ScorchedEarth.png)

「坚壁清野」状态图标和「清野」卡面共用这幅方形插画。Unity 导入尺寸为 256 × 256。

Square full-bleed historical Chinese strategy game illustration. A giant tied sheaf of golden wheat engulfed in orange fire, black swirling smoke, ancient Chinese fortress ramparts and a wooden watchtower with red banners. Gouache, Chinese ink brush edges, strong silhouettes in vermilion, amber and charcoal, legible at icon size. No lettering, border or people.
