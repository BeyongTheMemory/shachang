# 漠北之战 · 霍去病与左贤王

[骠骑问策](MobeiOrder.png) · [漠北战场](MobeiBattle.png) · [封狼居胥](MobeiSummit.png) · [冠军侯印](MobeiReward.png)

## 像素图集

三份素材使用 ImageGen 生成。透明图集与场景均由 Unity 的 TroopSheets 导入，用点采样保留像素边缘。

- [人物与宝物](../../../../../Assets/Resources/Jieting/Pixel/Mobei.png)为四行四列。第一行是戴狼首皮帽、披蓝氅的左贤王。第二行是黑甲红缨、乘黑马的霍去病。第三行是匈奴骑兵。末行依次为冠军侯印、战旗、号角、左贤王败退。长槊刺出时会超出格子，取景范围单独设置。
- [剧情画面](../../../../../Assets/Resources/Jieting/Pixel/MobeiStory.png)上半幅为霍去病在阵前勒马回望，下半幅为黑马、白马并肩登顶。图鉴展示整幅，问策与登山分别取景。人物对白、军令和结局题字均由游戏绘制。
- [漠北草原](../../../../../Assets/Resources/Jieting/Pixel/MobeiField.png)的北端保留远山、落日与毡帐。中间留空用于骑兵往返，屏幕变高时只拉伸中段草地。

## 实机验证

双击 [试玩漠北之战.command](../../../../../Tools/试玩漠北之战.command) 可从问策开始。使用 `-jietingPreview -checkMobei` 运行 [PreviewCapture](../../../../../Assets/Scripts/PreviewCapture.cs) 中的流程，截图输出到 Unity 临时缓存目录。固定使用 [SC48 回放](../../../../../Assets/Resources/Jieting/StoryMobei.txt)，只输入数字种子会使用最新的战役池。

## 霍去病战场背面动作

[待机](MobeiBattle.png)和归位沿用 `Mobei.png` 的背视图。[冲锋](MobeiCharge.png)和[刺击](MobeiStrike.png)使用 `AlliesRear.png` 下排两帧，参见[友军战场背面动作及生成提示词](../Tumu/Generation.md#友军战场背面动作)。
