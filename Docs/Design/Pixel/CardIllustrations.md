# 卡牌插画对照

以 [基础卡图左上角的「出击」](../../../Assets/Resources/Jieting/Pixel/ChibiCards.png) 为参照。骑将用青披风与白马，剑士用红披风与长剑，弓手用绿盔与弓，盾兵用红缨与圆盾。手牌缩小时仍需认得角色轮廓、动作与方向，左上角费用和右上角消失标记由界面绘制。

[出击与迂回穿插同手](Chibi/Cavalry/CavalryArt.png) · [迂回穿插详情](Chibi/Cavalry/CavalryOutflank.png) · [战后奖励](Chibi/Cavalry/CavalryReward.png) · [商店详情](Chibi/Cavalry/CavalryShopDetail.png) · [剑士](Chibi/Infantry/SwordIntent.png) · [弓手](Chibi/Archer/ArcherOpening.png) · [盾兵](Chibi/Shield/ShieldOpening.png)

## 宝物事件临时牌

[RelicOrders](../../../Assets/Resources/Jieting/Pixel/RelicOrders.png) 单行三格，从左到右为王平送水、两面夹击、换令。与职业卡牌使用相同的点采样和每边 1.4% 留边。用[手牌和长按详情](../RelicsSC94/README.md#临时牌)检查角标遮挡与动作辨识度。宝物图标单独存放在 [Relics](../../../Assets/Resources/Jieting/Pixel/Relics.png)。

## 取图顺序

每页从左到右、从上到下读取 4 列 3 行。原图 1448 × 1086 像素，每格 362 × 362。Unity 使用与基础牌相同的点采样设置，取图时每边留出格宽的 1.4% 避开分隔线。共 96 幅，覆盖 98 个牌号。

骑兵从 `Whip` 起，剑士从 `Swallow` 起。其余牌号由 [FieldCardTile](../../../Assets/Scripts/Jieting.cs) 指定。新增牌时保留回放编号，单独指定插画位置。旧版 `CavalrySchools.png` 只取末两行的宝物图标。

| 图集 | 第一行 | 第二行 | 第三行 |
| --- | --- | --- | --- |
| [CavalryCards1](../../../Assets/Resources/Jieting/Pixel/CavalryCards1.png) | 扬鞭、星夜兼程、养精蓄锐、宝马良驹 | 蓄势待击、千里冲锋、募骑、披甲 | 整军、精兵强将、骁骑突袭、铁骑洪流 |
| [CavalryCards2](../../../Assets/Resources/Jieting/Pixel/CavalryCards2.png) | 勒马、燕回枪、轻骑冲锋、回马再战 | 卷土重来、七进七出、飞石、佯退 | 走马射敌、袭扰、迂回穿插、来去如风 |
| [CavalryCards3](../../../Assets/Resources/Jieting/Pixel/CavalryCards3.png) | 破甲枪、踏阵、乘胜、摧锋陷阵 | 全线冲锋、长驱直入、独闯敌阵、单骑护身 | 遣散部众、单骑当关、人马合一、斩将冲锋 |
| [SwordCards1](../../../Assets/Resources/Jieting/Pixel/SwordCards1.png) | 飞燕、流星赶月、行云流水、其疾如风 | 剑鸣、剑落星沉、养剑、剑隐于鞘 | 凝神、长虹贯日、一剑封喉、一剑开天 |
| [SwordCards2](../../../Assets/Resources/Jieting/Pixel/SwordCards2.png) | 踏雪无痕、燕子回身、移形换影、凌波微步 | 逍遥游、千里不留行、回锋、飞剑 | 剑引、燕去燕归、以气御剑、万剑归宗 |
| [SwordCards3](../../../Assets/Resources/Jieting/Pixel/SwordCards3.png) | 寻隙、穿心、绝影、见血封喉 | 拂衣去、十步杀一人、清风徐来、剑胆 | 收剑入鞘、独酌、青莲剑歌、人剑合一 |
| [FieldCards1](../../../Assets/Resources/Jieting/Pixel/FieldCards1.png) | 攻击、防御、看破一击、激昂 | 其徐如林、其徐如林（零费）、挑灯看剑、连绵不绝 | 剑气纵横、势如破竹、过河拆桥、舍身救主 |
| [FieldCards2](../../../Assets/Resources/Jieting/Pixel/FieldCards2.png) | 弓手攻击、弓手防御、隐蔽、精准 | 箭雨、狙杀、盾兵攻击、盾兵防御 | 盾阵、盾兵召唤、架桥（三个进度）、鸣金归关 |

## 生成记录

使用内置 ImageGen，以同一张 `ChibiCards.png` 为参考图，输出不透明 PNG。以下各页的最终提示词由公共段和对应分段依次拼接。

```text
Generate ONE production game texture atlas as a landscape 4:3 picture with EXACTLY 12 full bleed square pictures arranged 4 equal columns by 3 equal rows, all the way to every edge. The reference is the existing art direction and character sheet, NOT the required grid. Match precisely the TOP LEFT "strike" square of the reference. Very chunky adorable hand-clustered pixel art at about 56 logical pixels per square enlarged with nearest neighbor, stair-step edges, thick dark navy almost black pixel outline, 3-4 bold flat shades per material with little warm highlights. Huge chibi heads, peach round cheeks, thick angular black eyebrows, black rectangular eyes, short limbs, readable heroic expressions. Bold motion, large silhouettes filling each square. Each picture is its own miniature colorful illustration against a vivid simple backdrop, diagonal speed stripes or chunky clouds. No fine dither, no lines of tiny detail. No symbols as main subject. Faces mostly from side or 3/4, keep important focal points away from the top left corner for game cost badge. NO frames, labels, lettering, glyphs, characters of text, card UI, numbers, gaps or margins. Hairline dark grid at exact 25% 50% 75% x and 33.33% 66.67% y, no overlap between cells.
```

### CavalryCards1

```text
Each picture shows the SAME Chinese cavalry hero from top left: dark plum high flowing ponytail bound with a single long curved golden crescent ornament, uncovered determined young face, gold trimmed dark violet armor, flowing bright turquoise-green cape, white horse with brown bridle when mounted, gold spear with silver tip. Keep his identity identical across all pictures. Prefer dynamic close-ups at least half the panel, faces large like the reference. Only auxiliary soldiers in brown or tiger helmets. Top row, left to right: (1) Whip raised in a loop over his shoulder, galloping, amber streaks. (2) Hero leaning low over galloping white horse head, silver crescent and stars, fast deep indigo night. (3) Resting at camp, eyes closed leaning against white steed, spear upright, campfire and violet dusk. (4) Hero lovingly pats golden-bridled white horse cheek, grassy turquoise dawn, radiant golden sun. 
Middle row: (5) Tight profile, eyes narrowed, both hands draw spear back ready to thrust, cool blue tension streaks. (6) Thundering heroic white horse leaping over dust, rider points lance far forward, burning orange sky. (7) Recruitment: hero blows curved gold horn, behind him two small mounted brown cavalry, crimson flag. (8) Hero fits a steel scale breastplate and golden headpiece to his white horse, large blue-silver horse armor in foreground.
Bottom row: (9) Hero tends a small mounted soldier's bandaged arm, other horse and green banners, leafy camp. (10) Training: hero raising gold spear skyward triumphantly in front of two armored tiger cavalry, blue sky. (11) Surprise charge, hero emerging from green bushes alongside one brown cavalry rider, white diagonal streak. (12) Hero leading three powerful tiger-helmeted riders charging straight toward camera out of gold dust, dramatic setting red sun.
```

### CavalryCards2

```text
Each picture shows the SAME Chinese cavalry hero from top left: dark plum high flowing ponytail bound with a single long curved golden crescent ornament, uncovered determined young face, gold trimmed dark violet armor, flowing bright turquoise-green cape, white horse with brown bridle when mounted, gold spear with silver tip. Keep his identity identical across all pictures. Prefer dynamic close-ups at least half the panel, faces large like the reference. Only auxiliary soldiers in brown or tiger helmets. Top row: (1) Hero pulling back taut reins as white horse rears sharply, white foam at hooves, teal backdrop. (2) Hero twists backward on horseback to thrust spear to LEFT, crescent white slash, bright red background, swallow bird. (3) Agile rider low in saddle of white horse charging RIGHT with short horizontal spear, yellow speed lines. (4) Rider making hairpin turn with white horse facing left, swirling pale-blue dust arcs, indigo behind.
Middle row: (5) Hero surges up out of thick brown dust with reinforcements and tattered red flag. (6) Hero fighting through a crowd of enemies, brilliant golden spear arcs crisscross around his determined face. (7) Hero hurling one large flying gray stone at viewer with hand stretched forward; incoming stone streaks and red background. (8) Rider retreating in grassy valley on white horse, sly grin peering over shoulder, enemy behind.
Bottom row: (9) On horseback hero drawing golden bow, single arrow aiming to right against crimson streaks. (10) Harass: racing past red helmet soldier, hero strikes sideways from the flank with long lance, golden spark. (11) Flanking maneuver: dynamic overhead three-quarter view of hero with turquoise cape and white horse banking hard to the right, BIG S curving bright dust trail curling around flank of two red enemy guards in a green mountain pass. Must feature the mounted character and a clearly visible horse turning sharply. (12) Rider flying ahead chased by visible turquoise wind spirals through his cape, racing through windblown green leaves under azure sky.
```

### CavalryCards3

```text
Each picture shows the SAME Chinese cavalry hero from top left: dark plum high flowing ponytail bound with a single long curved golden crescent ornament, uncovered determined young face, gold trimmed dark violet armor, flowing bright turquoise-green cape, white horse with brown bridle when mounted, gold spear with silver tip. Keep his identity identical across all pictures. Prefer dynamic close-ups at least half the panel, faces large like the reference. Only auxiliary soldiers in brown or tiger helmets. Top row: (1) Close-up thrust: hero drives silver tipped golden spear through cracked enemy shield, explosive shards, red streaks. (2) White steed with hero jumps across fallen enemy banners, dust and orange sky. (3) Valiant hero raises crimson victory banner high over his head, blue sky. (4) Close-up of hero breaking through two enemy spears in huge flash of yellow impact, battle dust.
Middle row: (5) Rider sweeps spear broadly in great white curved arc hitting two staggered red helmets, ruby background. (6) Hero and his white horse in a breach between two ranks of enemy shields and flags, riding straight towards viewer, golden light. (7) Lone rider surrounded by enemy speartips, his green cape billows, eyes angry, dramatic purple sky. (8) Hero alone intercepts flying arrows with small golden shield raised in front of him, bright blue streaks.
Bottom row: (9) Hero giving farewell wave from saddle, two smaller cavalry troops riding away on either side at dusk. (10) Hero alone at stone gate, standing in stirrups holding ornate long spear across his shoulders, rising crimson banners. (11) Very tight closeup of the hero with eyes shut pressing his brow against white horse forehead, warm yellow glow and teal sky. (12) Hero lunging past helmeted guards towards a distant red enemy commander with golden crown, spear pointed forward, brilliant red and gold speed lines.
```

### SwordCards1

```text
The hero in these scenes is ONE consistent Chinese swordsman ON FOOT matching existing game: same chibi face, dark brown high flowing ponytail tied with gold crescent, purple-and-gold lamellar armor, a bright RED cape with gold scroll, silver Chinese straight jian sword with gold guard and red tassel. No horses, no spears. Aim for large bold expressive closeups like reference top left. Exact row-major content left to right, with hero in each panel. Row 1: two sweeping sword cuts and a black swallow in spring blue sky | rising combo slash against falling stars and a crescent moon | swirling white clouds and azure stream flow around the dancing swordsman | fast dash pointing sword with green leaves blown by strong wind. Row 2: golden vibration rings ripple from ringing raised blade | raining silver swords and falling stars at night around the hero | seated cross-legged, charging his sword with golden aura at dawn | alert defensive stance holding a sword hidden in a dark red scabbard in a purple dusk. Row 3: close eyes in focus holding sword vertical by nose, cool blue | slashes rainbow arc crossing bright sun | close precise horizontal sword tip about to hit armored opponent, red speed lines, non graphic | hero splits storm clouds with a huge vertical golden sword of light.
```

### SwordCards2

```text
The hero in these scenes is ONE consistent Chinese swordsman ON FOOT matching existing game: same chibi face, dark brown high flowing ponytail tied with gold crescent, purple-and-gold lamellar armor, a bright RED cape with gold scroll, silver Chinese straight jian sword with gold guard and red tassel. No horses, no spears. Aim for large bold expressive closeups like reference top left. Exact row-major content left to right, with hero in each panel. Row 1: nimble leap in falling snow over pine branch | looking back making midair somersault with swallow bird | dash with two pale cyan afterimages | tiptoes on blue water leaving ripples. Row 2: joyous leisurely glide through clouds above green mountains | dodging volley of arrows swiftly on a dusty road | twist to slash backwards with curved yellow sword trail at sunset | throws flying silver sword toward foreground, bright blue diagonal lines. Row 3: gesture to summon sword into empty hand with orange light lasso | returning flying sword and a pair of black swallows circling in peach sky | directs floating sword with two fingers and spiraling teal energy | commands majestic fan of many glowing golden swords pointing outward against dark purple clouds.
```

### SwordCards3

```text
The hero in these scenes is ONE consistent Chinese swordsman ON FOOT matching existing game: same chibi face, dark brown high flowing ponytail tied with gold crescent, purple-and-gold lamellar armor, a bright RED cape with gold scroll, silver Chinese straight jian sword with gold guard and red tassel. No horses, no spears. Aim for large bold expressive closeups like reference top left. Exact row-major content left to right, with hero in each panel. Row 1: peering through the bright narrow gap of two enemy shields | straight sword thrust at armored breastplate with yellow spark | leaps over enemy guards under a violet moon | focused eyes and deadly fast slash with a single crimson light streak across an indigo backdrop, non graphic. Row 2: walking away looking back, sweeping his flowing cape, autumn leaves | dashing past ranks of blue soldiers with long white slash line and orange speed stripes | enjoying gentle breeze swirling fresh green leaves under tree | brave shout holding sword high with golden lion spirit behind. Row 3: returning sword to scabbard, warm red sun | drinking from a tan gourd beneath bright moon | dancing with sword on large luminous blue lotus among green leaves | merging into a huge blazing vertical silver sword silhouette, golden light and radiant blue sky.
```

### FieldCards1

```text
The hero in these scenes is ONE consistent Chinese swordsman ON FOOT matching existing game: same chibi face, dark brown high flowing ponytail tied with gold crescent, purple-and-gold lamellar armor, a bright RED cape with gold scroll, silver Chinese straight jian sword with gold guard and red tassel. No horses, no spears. Aim for large bold expressive closeups like reference top left. First TEN cells are the swordsman. Exact row-major content left to right. Row 1: aggressive slashing attack with two white trails and red diagonal speed stripes | defending, blocking a strike against sword with blue shield aura | observant focused thrust at a tiny golden star on enemy armor | raising clenched fist to cheer troops amongst orange banners. Row 2: calm advancing sword attack in deep green bamboo forest | leaping sword attack amid pale sunlit bamboo grove | carefully examining shining steel blade by warm red lantern at night | repeated strikes forming many curved white sword trails on red background. Row 3: sword unleashes crossed waves of blue energy | sword chops clean through several green bamboo stalks | special scene of a wooden plank bridge breaking apart over blue river while small enemy chibi soldiers flee | special scene of turquoise cape purple armor reference cavalry hero on white horse blocking enemy spear to protect older bearded ally in gold helmet.
```

### FieldCards2

```text
Exact row-major order. First SIX pictures show the same Chinese chibi archer hero with a gold trimmed dark green helmet, green pony plume, green cape, brown and green scale armor, gold recurved bow. Next FOUR pictures show chibi shield captain in dark teal helmet with red top plume, gold and teal armor red cape large round emerald shield with gold rim and studs. Last two are story scenes. Row 1: archer releases a fast arrow at red speed lines | archer ducks blocking with sideways bow at blue aura | archer hiding behind lush green leaves | determined close-up aiming with one eye, glint on arrowhead, gold speed lines. Row 2: archer fires volley of arrows into sky raining on enemy army | archer concealed at dusk sniping with glowing silver arrow | shield hero bashes an enemy with round shield, red speed lines | shield hero braces behind round shield, blue sparks flying. Row 3: shield hero amid a wall of allied blue rectangular iron shields | shield hero calls in reinforcements of foot soldiers with tall iron shields and blue helmets, sunset | story: chibi soldiers in blue armor laying wooden planks to build bridge over bright blue river | story: chibi blue armored soldier hits round bronze hanging gong with mallet calling troops back to castle gate at dusk.
```
