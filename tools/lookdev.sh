#!/bin/bash
# Usage: tools/lookdev.sh <outdir> [extra args] ; runs the Linux player's -lookdev studio and saves PNGs (build first).
cd "$(dirname "$0")/.."
OUT=$(realpath -m "$1"); mkdir -p "$OUT"; rm -f "$OUT"/*.png
DISPLAY=${DISPLAY:-:0} timeout ${LD_TIMEOUT:-600} ~/work/_tools/heavy.sh Builds/Linux/IBofTwo.x86_64 -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -logFile "$OUT/log.txt" -lookdev -outdir "$OUT" "${@:2}" >/dev/null 2>&1
echo "exit=$?"; grep -E "Exception|TEST " "$OUT/log.txt" | sort | uniq -c | sort -rn | head -12 | cut -c1-300
