# 廉颇守寨 · Q 版像素战斗

双击 [Mac 试玩入口](../../../../Tools/试玩Q版战斗.command) 会用 SC13 种子 5728 的既有路线直达第一轮。正常开局仍按战役规则选关。Q 版像素风已覆盖全战役。这里保留最初确认的守寨战和三张基准图，后续素材见[全局图集与帧表](../FullArt.md)和[生成记录](Generation.md)。

## 实机复现

Mac 版执行 `-jietingPreview -checkChangpingTerrain -checkPixelMotion -checkMap -checkDrag`。静帧来自 LianPoFort，挥斧演示来自 SC8 的 FortMotion 连续帧。SC8 首轮会挥斧，试玩入口的廉颇受击前会先为全军加防。

用 `-jietingPreview -checkMap -checkDefenseMotion` 检查[默认屏幕](LianPoOrderCompact.png)和[微信长屏](LianPoOrder.png)下的举斧动作。坐姿和座椅共用缩放比例，按举斧最高点与血条外框之间至少留 8 个设计单位计算。廉颇冲锋时恢复战场比例，归位后恢复坐姿比例。力竭和破绽显示在血条右侧。

## 美术素材

使用内置 ImageGen，以本次确认的 Q 版像素战斗设计图为参考。下列提示词分别生成项目 Assets/Resources/Jieting/Pixel 目录里的三张 PNG。

### Chibi.png

```text
Use case: stylized-concept. Extract and draw a production game SPRITE SHEET from this reference battle. Output one SQUARE transparent PNG. STRICTLY 4 columns by 4 rows EXACTLY SIXTEEN single isolated full body character sprites, all on transparent alpha, equal SQUARE cells, center each sprite in its own cell with transparent margin on ALL sides, ZERO overlap. NO background, NO ground, NO shadows, no effects, NO words no grid lines no UI. Faithfully copy reference's adorable Chinese 16 bit CHIBI big-head short-legged 2-head-tall tiny warriors in chunky pixel art, strong dark stepped 1-pixel outline, flat limited colors clean square pixels as if each single figure drawn on 48x48 grid. Large readable faces. 
ROW 1: same player hero on white horse seen FROM BEHIND as reference, gold crown black high ponytail flying teal cape waving to left, silver spear toward upper right. Left to right: 1 rear view standing just like reference 2 rear view galloping away from camera 3 rear view leaning forward thrusting spear upward 4 FRONT VIEW of same green hero on white horse galloping toward viewer to return home.
ROW 2: four poses of same tiny round one red-plume gold helmet shield soldier from ref, angry brows, huge round gold lion shield, red scarf: 1 stands front facing viewer behind shield 2 running forward facing us striking with short sword 3 back view running away 4 defeated lying down.
ROW 3: three poses and one empty seat. Lian Po, white beard white topknot, red cape, tiger shoulders, huge silver axe, exactly same cute chunky proportions as boss in ref. 1 seated facing viewer in tiger throne holding axe at side as reference 2 seated raising axe high overhead 3 seated leaning forward lowering axe giving command. 4 EMPTY tiger fur throne only, no character.
ROW 4: same red caped white haired Lian Po, now on foot NO chair. 1 standing facing viewer with axe to side 2 attacking raising axe over head 3 slamming axe down in front 4 defeated on one knee. 
Keep clean clear gaps. Four per row.
```

### ChibiFort.png

```text
Use case: background-extraction. Create a SQUARE full-bleed empty game battle arena background tile. Reconstruct JUST THE EMPTY ENVIRONMENT from the upper battle section of this screenshot. Remove every single character, soldier, horse, shadow, all the UI, text, bars, stats, numbers, icons, and cards. Also remove the two fire braziers as I add them separately. NO people anywhere. Match the reference's beautiful nostalgic chunky 16-bit pixel art, hard stair-stepped outlines, hand placed big solid color squares like a 240x216 SNES background blown up with nearest neighbor. Perfectly front-facing symmetrical camera looking slightly down an ancient Chinese wooden military fort courtyard. Top 20% dusty violet and coral-pink banded sunset sky with golden pixel clouds, a single small apricot sun a little to the right, mountains receding into distance. Next 18% two sentry towers left and right, two windblown red flags, pointed log palisade with closed dark wooden double gate at center. The ground starts at 38% from top and the LOWER 62% is entirely EMPTY FLAT dusty terracotta red ochre muted ground with subtle big square pixel patches, occasional flat stone paver edges, few sparse pebbles and tiny tufts of grass near edges only; ONLY very bottom two extreme corners have a few angled wooden spikes pointing up. Smooth low contrast across entire ground to allow gameplay. Same lighting as reference. No horizon glow. NO people, no shadows of people, no UI, no letters, no borders, no fire.
```

### ChibiCards.png

```text
Use case: stylized-concept. Produce only a game art atlas of SIX full bleed square pixel illustrations from the bottom cards and hero portrait of the supplied screenshot. STRICT LANDSCAPE 3:2 ratio, 3 equal columns, 2 equal rows, EXACTLY SIX seamlessly touching SQUARE tiles, no padding, no borders, edge to edge. NOT a game screenshot. Absolutely NO UI elements, no cost badges, no numbers, no text, no labels. Replicate reference bottom card illustrations but completely remove the number coin circles at top left and remove all UI. Each square artwork is hand-pixel-drawn 40x40 16 bit CHIBI retro cartridge game icon enlarged using crisp nearest neighbour. Clear stair step edges and big square flat pixel clusters and dark chunky outlines. The same Chinese ancient main character with black high ponytail, golden crescent headpiece, teal jade cape, dark purple armor with gold trim, cute determined thick eyebrows tiny mouth square eyes, huge head two-head-tall chibi. 
TOP ROW left to right: 1. Attack card: red diagonal speed lines behind green hero close up holding his silver spear forward, facing screen right, mouth open shouting. 2. Defense card: one gold helmet red plume shield soldier with HUGE circular golden lion face shield, vivid royal blue sky background. 3. Cavalry card: three chibi green riders charging towards camera, red banner overhead and golden yellow background, dust. 
BOTTOM ROW left to right: 4. Retreat card: teal cloaked hero seen from BEHIND riding a white horse away from us deep into the cyan and teal mountain valley. 5. Charge card: teal cloaked hero rushing to right on galloping white horse in profile, close up white horse head over vivid orange sunset background. 6. Avatar: closeup head and shoulders portrait of that cute teal commander looking right with ponytail and scarf flowing to left, big head, confident smirk. Flat solid very dark midnight navy background #151e30 same color as screenshot UI. No weapons for portrait.
All six panels fully filled and perfectly square, no gaps. Use screen reference card images only, NO symbols, text or numerals whatsoever.
```
