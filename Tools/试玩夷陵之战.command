#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
app="Builds/Jieting.app/Contents"
binary=$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "$app/Info.plist")
code=$(awk '$1=="Convoy" {print $2; exit}' Tests/YilingSC97.txt)
exec "$app/MacOS/$binary" -history yiling "$code" -screen-fullscreen 0 -screen-width 540 -screen-height 960 -logFile "$PWD/Logs/YilingTrial.log"
