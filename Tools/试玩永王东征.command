#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
app="Builds/Jieting.app/Contents"
if [[ -d Builds/Yongwang.app ]]; then app="Builds/Yongwang.app/Contents"; fi
binary=$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "$app/Info.plist")
code=$(awk '$1=="SwordCouncil" {print $2; exit}' Tests/Yongwang.txt)
exec "$app/MacOS/$binary" -history yongwang "$code" -screen-fullscreen 0 -screen-width 540 -screen-height 960 -logFile "$PWD/Logs/YongwangTrial.log"
