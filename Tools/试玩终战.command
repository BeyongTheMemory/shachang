#!/bin/bash
set -eu
cd "$(dirname "$0")/../Builds"
app="Jieting.app/Contents"
binary=$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "$app/Info.plist")
exec "$app/MacOS/$binary" -finalBoss -screen-fullscreen 0 -screen-width 540 -screen-height 960 -logFile "$PWD/../Logs/FinalBossTrial.log"
