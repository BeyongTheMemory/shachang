#!/bin/bash
set -eu
cd "$(dirname "$0")/../.."
game="$PWD/Builds/WeChat/minigame"
tool="/Applications/wechatwebdevtools.app/Contents/MacOS/cli"
if [ ! -f "$game/project.config.json" ]; then
  python3 Tools/WeChat/wechat.py build
fi
python3 Tools/WeChat/wechat.py cdn local
if curl -fs --max-time 2 http://127.0.0.1:8618/StreamingAssets/NotoSansSC-OFL.txt | cmp -s - Builds/WeChat/remote/StreamingAssets/NotoSansSC-OFL.txt; then
  "$tool" open --project "$game"
else
  python3 Tools/WeChat/wechat.py serve &
  server=$!
  trap 'kill "$server" 2>/dev/null || true' EXIT
  sleep 1
  kill -0 "$server"
  "$tool" open --project "$game"
  echo "试玩时请保持本窗口打开。按 Ctrl+C 停止资源服务。"
  wait "$server"
fi
