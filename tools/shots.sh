#!/bin/bash
# Usage: tools/shots.sh <outdir> [game args] ; Linux player screenshots (-shots), e.g. -menu -mission 0,1 -count 4
cd "$(dirname "$0")/.."
OUT=$(realpath -m "$1"); mkdir -p "$OUT"; rm -f "$OUT"/*.png
DISPLAY=${DISPLAY:-:0} timeout ${SH_TIMEOUT:-1200} ~/work/_tools/heavy.sh Builds/Linux/IBofTwo.x86_64 -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -logFile "$OUT/log.txt" -shots -outdir "$OUT" "${@:2}" >/dev/null 2>&1
echo "exit=$?"; grep -E "Exception|TEST " "$OUT/log.txt" | sort | uniq -c | sort -rn | head -12 | cut -c1-300
