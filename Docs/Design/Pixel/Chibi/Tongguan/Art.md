# 潼关之战实机图与图集

从[中使催兵](TongguanOrder.png)开始，选[留关坚守](TongguanHold.png)可见三处壕沟与敌军攻击旁的挡伤提示。撑过六轮进入[长安无恙](TongguanHeld.png)。选[领兵出关](TongguanSortie.png)可见额外的起手牌。连续架桥后抽到[鸣金归关](TongguanRecall.png)，打出后进入[全师而还](TongguanResult.png)。

## 图集

用 ImageGen 生成[透明图集](../../../../../Assets/Resources/Jieting/Pixel/Tongguan.png)与[关隘背景](../../../../../Assets/Resources/Jieting/Pixel/TongguanField.png)。保持现有白马骑将、部队、手牌框与战斗字体。关楼与黄河置于远景，近景给战斗单位留出空地。壕沟作为可移除的图标单独绘制。

透明图集为 1254 × 1254。下表使用左上角为原点的像素坐标，右、下边界不包含在裁切区内。

| 图像 | 左、上 | 右、下 | 蹄部锚点 |
| --- | --- | --- | --- |
| 崔乾祐待机 | 34, 4 | 398, 432 | 210, 418 |
| 举刀 | 414, 0 | 813, 433 | 614, 425 |
| 挥刀 | 836, 22 | 1254, 422 | 1043, 404 |
| 架桥 | 0, 487 | 425, 810 | |
| 鸣金归关 | 440, 437 | 810, 812 | |
| 哥舒军刀 | 900, 440 | 1240, 820 | |
| 哥舒翰 | 423, 818 | 831, 1248 | |
| 中使 | 887, 833 | 1237, 1249 | |

替换图集时同步校对 `PixelFrames.MountedEnemy` 与 `JietingTongguan.cs` 中的 `PassCuts`。三种费用的架桥共用桥板，粮草由手牌框绘制。实机复现使用 `-jietingPreview -checkTongguan` 和[固定回放](../../../Tongguan.md#固定试玩)。

## 关外三险

[木桩壕沟](../../../../../Assets/Resources/Jieting/Pixel/TongguanTrench.png)单独导入，最长边为 256 像素，使用点采样。三处守关阵地、敌方攻击预告和「长安无恙」成就共用 `TrenchIcon`。原图集左下角的圆坑已停用。

使用内置 ImageGen，以旧版守关截图为风格参考，提示词如下。

```text
Use case: stylized-concept. Output one standalone transparent PNG game sprite. The supplied screenshot is ONLY a visual style and color reference for a Chinese Tang-dynasty pixel tactics game. Redesign a single battlefield defensive trench sprite from scratch. Match the chunky hand-placed pixels, dark ink contours, vivid warm sunlight, bold shapes of the reference's chibi soldier sprites. DO NOT copy or include the screenshot, UI, human figures, horse, or old round pit.
The subject is one short straight section of a sunken military ditch defended by a handsome row of five large sharpened timbers lashed together as a single wooden barricade. In the center one stout horizontal honey brown log braces the front of the stakes. Two thick golden rope bindings near the ends, and a small tied bright turquoise cloth knot with short fluttering ends just right of center, the same teal as the hero's cape, as the friendly army's emblem. The five large pale sunlit chisel-point stakes vary slightly in height, outer ones angle outward, distinct dark outlines. Their bases disappear into a narrow horizontal slit of deep purple shadow in the ground, edged with just a few chunky ochre clods of sandy earth. NO oval, no circular boundary, no ring, no bottomless crater, no grass. Readable iconic broad wedge silhouette like a line of teeth. Front elevation with a little top visible, looking slightly down, horizontal to the screen, no isometric rotation. Overall sprite width about 2.65 times its height, symmetrical weight. Artwork fills width with small safe transparent margin and is entirely uncropped.
This needs the clean graphic look of a polished 16-bit console pixel art sprite viewed at just 96x36 native pixels, enlarged nearest-neighbor. Simple solid color clusters, crisp visible stair steps, 2px eggplant-black outline, restrained 12-color palette, high contrast. No thin linework, realistic wood grain, noise, gradients, highlights beyond a few clean pixels, painting, text, floating elements, scenery, border or drop shadow. Just ONE complete barricaded trench on true transparency. Landscape canvas.
```
