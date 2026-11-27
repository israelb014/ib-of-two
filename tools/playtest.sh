#!/bin/bash
# Usage: tools/playtest.sh <name> [game args...]  e.g. tools/playtest.sh m1 -autotest -mission 0 -timescale 4
cd "$(dirname "$0")/.."
LOG=$(pwd)/verification/logs/$1.log
DISPLAY=${DISPLAY:-:0} timeout ${PT_TIMEOUT:-3000} ~/work/_tools/heavy.sh /home/ib/Unity/Hub/Editor/6000.6.8f1/Editor/Unity -batchmode -projectPath . -executeMethod IBOfTwo.EditorTools.PlayTest.Run -logFile "$LOG" "${@:2}"
echo "exit=$?"; grep -E "error CS|TEST |PERF " "$LOG" | cut -c1-300 | tail -40
