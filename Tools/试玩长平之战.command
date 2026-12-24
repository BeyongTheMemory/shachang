#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
app="Builds/ChangpingPreview/Jieting.app/Contents"
if [[ ! -d "$app" ]]; then app="Builds/Jieting.app/Contents"; fi
binary=$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "$app/Info.plist")
echo "1  白起夜访 · 从秦军前营出发"
echo "2  范雎献计 · 持有孙子兵法，直接进入三策军议"
read -r -p "选择试玩起点，回车从前营出发  " choice
code=""
if [[ "$choice" == "2" ]]; then code=$(awk '$1=="cut" {print $2; exit}' Tests/RelicsSC94.txt); fi
exec "$app/MacOS/$binary" -history changping "$code" -screen-fullscreen 0 -screen-width 540 -screen-height 960 -logFile "$PWD/Logs/ChangpingTrial.log"
