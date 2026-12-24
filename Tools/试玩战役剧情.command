#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
app="Builds/ChapterStories/Jieting.app/Contents"
if [[ ! -d "$app" ]]; then app="Builds/Jieting.app/Contents"; fi
binary=$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "$app/Info.plist")
chapters=(Changping Yian Mobei Xiangfan Jieting NorthernExpedition Tongguan Tumu Bitiguan Wujiang Yiling Yongwang)
titles=("长平之战 · 白起夜访" "宜安之战 · 故人对饮" "漠北之战 · 长安赌约" "襄樊之战 · 荆州托印" "街亭 · 中军议事" "岳飞北伐 · 故乡何在" "潼关之战 · 关上长安" "土木堡之变 · 老将授旗" "碧蹄馆之战 · 替我记着" "十面埋伏 · 垓下突围" "夷陵之战 · 火起猇亭" "永王东征 · 秦州入梦")
for i in "${!titles[@]}"; do printf '%2d  %s\n' "$((i+1))" "${titles[i]}"; done
echo "试玩从行军图开始，点亮起的卷轴进入房间。"
read -r -p "选择战役 1–12，回车进入宜安  " choice
choice=${choice:-2}
case "$choice" in [1-9]|10|11|12) ;; *) echo "请输入 1 到 12 的编号"; exit 1;; esac
code=$(awk -v name="start_${chapters[choice-1]}" '$1==name {print $2; exit}' Tests/ChapterStories.txt)
test -n "$code"
mkdir -p Logs
exec "$app/MacOS/$binary" -history chapter "$code" -screen-fullscreen 0 -screen-width 540 -screen-height 960 -logFile "$PWD/Logs/ChapterTrial.log"
