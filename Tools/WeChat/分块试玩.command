#!/bin/bash
set -eu
cd "$(dirname "$0")/../.."
exec python3 -B Tools/WeChat/local_split.py "$@"
