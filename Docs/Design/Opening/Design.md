# 无限沙场 · 开局引导

[Unity 开场实录](OpeningGameplay.gif) · [Q 版长屏设计图](ChibiOpening.png) · [Q 版短屏设计图](ChibiOpening-Short.png) · [浏览器预览](Preview.html)

青披风小将骑白马远望城楼。场景铺满竖屏，只有问句和「是」「否」在经典 Windows 风格的对话框内。标题栏取自项目角色图集第一行的正面骑将。战役名在对话框下方独立轮播。

> 你，是否也有一场  
> 意难平的战役？

[Unity 开场](../../../Assets/Scripts/JietingOpening.cs)在新玩家首次启动时显示。「是」「否」都会直接开始首局并在本机记录已完成引导。点右上角的 × 可以收起提问，再点画面恢复，收起不算完成。开场不记录答案，不改变随机种子、选关或回放。再次启动或本机已有战绩时进入[主菜单](MainMenu.md)。局内重开和剧情直达预览不重复播放。浏览器预览里的「是」「否」只演示按下效果。

背景使用 [OpeningDusk.png](../../../Assets/Resources/Jieting/Pixel/OpeningDusk.png)。用 605 × 310 视口、1 倍像素密度打开 [Preview.html?skin](Preview.html?skin)，可导出 [OpeningWindow.png](../../../Assets/Resources/Jieting/Pixel/OpeningWindow.png) 的无字底图。问句、标题、选项和战役名均由 Unity 绘制。

## 滚动顺序

按开战时间自上而下排列。首屏第一行是长平之战，中央是巨鹿之战。

1. 战国至西汉　长平之战、宜安之战、巨鹿之战、彭城之战、垓下之战、白登之战、漠北之战。
2. 东汉末至三国　当阳长坂之战、襄樊之战、荆州之战、夷陵之战、街亭之战。
3. 唐至五代　睢阳保卫战、后周攻辽河北之战。
4. 南宋至明　富平之战、和尚原之战、郾城之战、颍昌之战、崖山海战、碧蹄馆之战、萨尔浒之战。

开场 1.5 秒后开始连续上滚，每 1.8 秒移过一行，37.8 秒循环一轮。中央战役名逐渐放大变金，上下边缘淡出。战名只作开场引子，不表示游戏已开放这些关卡。

## 战名取舍

- 「荆州之战」取吕蒙袭取荆州一役，与关羽北攻襄樊分列。参见[《关羽荆州之战新析》](https://fileserver-az.core.ac.uk/download/41451386.pdf)。
- 将柴荣北伐写为[后周攻辽河北之战](https://bkso.baidu.com/item/%E5%90%8E%E5%91%A8%E6%94%BB%E8%BE%BD%E6%B2%B3%E5%8C%97%E4%B9%8B%E6%88%98/6900763)，避免暗示燕云十六州已全部收复。
- 岳飞一线用「郾城之战」「颍昌之战」呈现班师前的两场胜仗。金牌催归和风波亭留给剧情。参见[随州市政府《宋元时期的随州风情》](https://www.suizhou.gov.cn/gkxx/szwh/202001/t20200104_585518.shtml)。
- 「霸王渡河」可能指项羽渡漳水，也可能想问他若肯渡乌江会怎样。前者用[巨鹿之战](https://www.julu.gov.cn/content/50718.html)，后者用[垓下之战](https://www.guzhen.gov.cn/zjgz/gzgk/gjjs/gxyz/)。

## Q 版像素背景

用内置 ImageGen 参考[角色图集](../../../Assets/Resources/Jieting/Pixel/Chibi.png)和[营寨](../../../Assets/Resources/Jieting/Pixel/ChibiFort.png)，生成[竖屏原画](ChibiDusk.png)。以下为生成提示词。

> 请为同一款中国古代策略游戏做一张非常高窄、铺满整屏的竖版像素画，比例9:19.5。单一场景。图一是角色图集，取左上角的第一只Q版白马骑将背影作为唯一主角，造型和比例必须一模一样！图二是游戏的实际场景，完全沿用它的美术风格、粗大的方形像素颗粒、极简色块、可爱的迷你古代建筑、紫色群山和橘粉晚霞。画成真正的低分辨率16位Q版像素RPG开场插画，约210x455逻辑像素，像素方块和阶梯边缘清晰，黑紫色粗轮廓，明亮简洁，每个物体只用几级明暗。绝不要精细写实，绝不要细笔触或平滑矢量。
> 
> 画面上半部是有故事的完整景色。画面左边三分之一处，一个大头小身体的Q版小将骑在超可爱的矮胖白色小马上，站在长草的小山崖上，静静地眺望右侧河对岸的雄关。背对观众略偏向右，必须能看见小白马圆滚滚的屁股和短短的四肢、小马白耳朵、侧面一只大黑眼睛。骑手是图一左上，深棕色大马尾向左飘起，金色弯月形发冠，鲜艳的青绿色小披风有清晰的金色如意云纹向左飘，右手持短银尖枪。角色很重要，连人带马约占画面宽度的46%，角色从头到蹄都要完整可见，头顶位于全图高度约24%，马蹄落在全图高度约46%处。夕阳金色轮廓光。右方远景是几面招展的红旗、亮着温暖灯火的中式小城楼和城墙、亮橙色蜿蜒的河水，背后是层叠的紫色山脉，金黄圆落日在x=69% y=23%，上空是大片从靛紫到橙粉的晚霞和几只像素小雁。开场气氛有一点怅然，主角坚定。上面所有内容包括小马都要在整张竖图的上半部分画完。
> 
> 画面下半部从50%高度开始是山崖下面幽暗静谧的大片深靛蓝和暗紫色的山谷夜雾，底部两角可有几簇松枝剪影，几粒极小的金色萤火虫。中间整片深蓝色低对比度的留白，供后续覆盖文字。上下自然连为一幅画。禁止拼图、禁止图集、不要其他人物，不要字或标志、不要边框、对话框、UI。

## 前版全屏背景存档

[长屏设计图](Fullscreen.png) · [短屏设计图](Fullscreen-Short.png) · [前版动态预览](DuskPreview.html)

使用内置 ImageGen 参考[初稿横幅](Sunset.png)，生成[竖屏原画](Dusk.png)。以下为生成提示词。

> Adapt this original game's horizontal illustration into a full-bleed very tall, narrow vertical 9:19.5 phone wallpaper. This is a single uninterrupted cinematic PIXEL ART scene. Keep the same exact richly saturated 16-bit pixel art with crisp hard-edged pixel clusters, vivid jade flowing cape, gold accents, strong dark silhouettes and dramatic scarlet sunset. IMPORTANT COMPOSITION: Recompose so that the whole narrative composition of the reference is contained in the UPPER 44% of this tall canvas, landscape stretching from side to side with more dramatic dark indigo and red cloud sky above. The general is seen from behind on the left, smaller in frame, with topknot at 15% of total height, gazing toward the fortress. The large blazing round gold sun is at x=65%, y=24% on the right, distant birds, layers of purple mountains and fortress with red flags at y=32%, winding river glinting orange and tiny army in the valley at y=39%. His head and flowing ribbons and bright teal upper cape are entirely above 42%. His lower body in dark lamellar armor descends into shadow in the middle of the canvas, standing on a dramatic rocky ledge at y=58%. BELOW THAT, the bottom 40 percent of the image is a deep midnight indigo quiet cliff face silhouetted in cool shadow, fading into inky dark blue atmospheric mist. Subtle dark layers of silhouetted Chinese distant mountains and pine boughs creeping in from lower corners, just a few scattered tiny orange embers. Very little detail, very dark, particularly in the center of the lower third for adding UI later. Continuous coherent space across the entire painting, one artwork only. No split screen, no frame, no borders, NO UI, no logos, no letters, no text, no weapons in hands.

## 初稿存档

[初稿](Opening.png) · [短屏备选](Opening-Alt.png) · [初稿动画](FirstDraft.html)

使用内置 ImageGen，参考[项目头像](../../../Docs/WeChatFiling/Icon/无限沙场-无武器背影-512.png)，输出 [Sunset.png](Sunset.png)。弹窗外沿用项目的行军图底图。以下为横幅生成提示词。

> Recompose the supplied square game icon into a completely new wide horizontal 16:9 landscape key illustration, the top banner for an ancient Chinese strategy game's opening. Keep exactly the same original protagonist from the back, gold-edged dark navy lamellar armor, topknot with gold clasp, black flowing hair, vivid turquoise jade cape and two jade ribbons waving towards the left, no weapon. Move him to x=28% on the left, his head starts at y=21%, his body seen from behind down to the waist at the bottom edge, looking into the distance to the right. Cinematic scene of a fateful evening before an ancient battle. On the right, a Chinese Han-dynasty mountain fortress with upturned gatehouse and red banners overlooking a winding river reflecting brilliant orange, tiny troops on the banks. Pale golden blazing round sunset at x=65%, y=39%, framed by tiered distant dusky purple mountains. Dark indigo and vermilion streaked clouds, gold rim lighting, a few tiny distant wild geese in the sky. Bittersweet, still, epic, wistful. Exquisite hand-clustered 16-bit pixel art with convincing clearly visible square pixel steps like a 480x270 sprite scene enlarged with nearest neighbor. Strong graphic silhouettes, rich limited palette and crisp shapes. Bottom edge deep dark navy shadows on cloak and rocks to blend into a dark blue interface below. Full bleed art ONLY. No text, no symbols or lettering on banners, no frame, no border, no UI, no logo, no other foreground people.
