#!/bin/bash
# Usage: tools/unity.sh <logname> <Class.Method> [extra Unity args] ; runs one batch step through the heavy-job lock.
cd "$(dirname "$0")/.."
DISPLAY=${DISPLAY:-:0} ~/work/_tools/heavy.sh /home/ib/Unity/Hub/Editor/6000.6.8f1/Editor/Unity -batchmode -quit -projectPath . -executeMethod IBOfTwo.EditorTools.$2 -logFile Logs/$1.log "${@:3}"
r=$?; echo "$1 exit=$r"; grep -E "error CS|Exception|PROBE|SETUP|BUILD|TEST " Logs/$1.log | sort -u | head -60 | cut -c1-400; exit $r
