# 廉颇守寨 · Unity 战斗动作

运行 Mac 试玩版时加 `-pixelFort` 会用 SC21 种子 562 的已验证路线跳到长平关底，控制权交给玩家。普通启动仍从行军图开始。出击要点选敌军，廉颇受中军保护，第一次被击中后才开始挥斧。

战斗由 Battlefield 驱动，角色落脚、枪斧接触、受击和伤害结算共用行动时间。主将以 Chibi 的待机、蓄力和接敌为基准，QMotion 补充 4 帧背向跑动、转身、正面跑动、格挡和受击。长平廉颇战使用独立地形、盾兵、虎皮座椅和将领图集。其余关卡的角色、战场和界面见[像素美术](FullArt.md)。出击、冲锋和防御各有独立姿势。卡牌区采样独立的像素插画图集，费用、卡名与数值由游戏状态绘制。

## 号令和骑兵

[守寨实机](Chibi/FortMotion.webp) · [后撤冲锋](Chibi/ChargeMotion.webp) · [三队合击](Chibi/Regroup.webp) · [坚壁清野](Chibi/Stronghold.webp) · [水淹七军](Chibi/FloodSpirit.webp) · [全战役图集](Gallery.html)

- 廉颇坐在虎皮椅上，抬臂举斧、停顿、落斧时全军加防，再收回膝上。三个姿势用双靴落地点对齐，发令和出击分开取帧。
- 我方新召的骑兵从本列正下方入场，约 0.6 秒归位。每队独立计时，血条在接近阵位时显示。防御期间左右两翼向前排靠拢。
- 回合初骑兵接敌时，逐目标播放火花和受击闪光。伤害和防御损失分开显示。多队攻击同一个敌人时合并数值，手动攻击的追击只追加特效，战斗数值仍由规则层结算一次。
- 防御大于零时，敌我血条覆盖银蓝色甲片，长度只对应剩余生命。防御归零时，甲片从中间向两端裂开，在 0.38 秒内散落，露出下方血条。实际损失的生命先保留 0.19 秒的金色拖尾再收短。伤害完全被抵消时只碎甲。

用 `-jietingPreview -checkDefenseMotion -checkGuard -checkHealth` 检查发令、满编换队、骑兵接敌和防御消耗。用 `-jietingPreview -checkSquads` 检查六档战场高度下的骑兵图集、身高、满编边界和血条间距，输出混编画面 `SquadLine.png`。

## 验证与导出

在项目根目录运行 `node Tools/export_battle_fx.mjs` 可用同级目录的 [PixelFX](https://github.com/patch-gg/pixelfx/tree/5294518ce7c72e48b6100a744596e0acf57f2826) 重新导出火盆、斩击、枪刺和命中火花。运行时读取透明 PNG 图集，不需要 Node。详见 [授权说明](PixelFX-License.txt)。

构建后使用 `-jietingPreview -checkPixelMotion` 录制 24 帧每秒的连续实机画面。为在一轮里同时检查盾击和挥斧，录制选用 SC8 种子 409 的旧回放。程序记录出招前一帧和接触帧的体力变化，并验证主将 20 个动作阶段与全军回阵。随后在 SC21 中验证后撤与冲锋。画面存入日志中 Preview saved in 指向的目录。

美术参考见[全局规范](ArtDirection.md)。[旧动作生成记录](../../../ArtSource/Legacy/BeforeChibi/UnityMotion.md)仅作历史存档。
