# 战役开场

| 题字 | 行军路线 | 抵达营地 | 恢复操作 |
| --- | --- | --- | --- |
| ![襄樊之战](IntroTitle.png) | ![地图下移](IntroPan.png) | ![白马骑将入场](IntroCamp.png) | ![选择路线](IntroReady.png) |

[JietingActIntro.cs](../../../Assets/Scripts/JietingActIntro.cs) 按当前战役选题字和纪年。[JietingMap.cs](../../../Assets/Scripts/JietingMap.cs) 负责以真实关卡数据绘制路线。仅在创建战役或关卡序号改变时开始播放。操作回放等候开场，点击跳过只结束演出。

| 时间 | 画面 |
| --- | --- |
| 0–1.5 秒 | 守关城池、题字和年份。长平采用决战年份，岳飞北伐采用金牌催归所对应的一次北伐。 |
| 1.5–3.5 秒 | 题字淡出，沿行军路线移到营地。 |
| 3.5–4 秒 | 白马骑将就位，依次点亮可走路线，恢复操作栏。街亭先进入议事。 |

## 资源

使用内置 imagegen 生成两张透明图。题字自上而下为长平之战、襄樊之战、街亭之战、岳飞北伐。图集高 1254 像素，分行位置见 TitleCuts。纪年使用项目的中文字体。

### [ActTitles.png](../../../Assets/Resources/Jieting/Pixel/ActTitles.png)

```text
Game UI asset sprite sheet, transparent PNG. EXACTLY FOUR separate rows of beautiful, bold, fluent simplified Chinese brush calligraphy in warm luminous pale gold, with dark ochre lower bevel and a thin deep navy shadow. These are four level titles. Transparent empty background, isolated lettering only. The calligraphy should be powerful, slightly slanted, confident, expansive historical epic battle names, expressive dry brush stroke endings with rough edges, easy to read, thick strokes with subtle gold foil shading, consistent size throughout. Lay out on a square canvas in four equal horizontal bands of identical height, large clear TRANSPARENT GAPS between each line. Each line centered, covers 84% canvas width, character height 17% canvas height. Row centers at 12.5%, 37.5%, 62.5%, 87.5%. Keep all glyphs intact and fully within frame. Four characters per line, no space between characters, exactly the following sixteen characters, check them very carefully:
长平之战
襄樊之战
街亭之战
岳飞北伐
No other writing, no seals, no punctuation, no decoration, no dividers, no underline, NO background, no banners, no border, no landscape. Only the four rows of gold brush lettering on transparency.
```

### [ActInk.png](../../../Assets/Resources/Jieting/Pixel/ActInk.png)

```text
A single very broad horizontal dark navy ink paintbrush swash on genuine transparent background, isolated UI backing sprite for a historical Chinese pixel art game title. 3:1 landscape canvas. Absolutely no characters, no text or writing, no emblems. Big opaque solid deep blue-black #10182c central body, 85% width, about 76% canvas height, with streaky dry brush irregular tapered ends reaching almost to both left and right edges, rough chipped upper and lower edges, very subtle indigo shade ink streaks. Bold clean silhouette. Straight horizontal, slightly rising towards the right. No decoration, no light colors, no gold, no border, no drop shadow, no outline. Broad enough to lay a title on later. Must be truly transparent outside this one brush swipe.
```

## 微信模拟器

[襄樊之战开场截图](ActWeChat.png)使用回放起点 `SC40-1074-`。点击跳过后仍为第 0 步，需再次点击才会进入房间。
