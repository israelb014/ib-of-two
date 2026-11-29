#!/bin/bash
# End-to-end updater test on Linux: installs the current build as an "old" copy, publishes the same build (plus a marker
# file) as the "updater-test" PRE-release (never "latest", so real installs ignore it), runs the old copy with
# -updatetest -autoupdate, and checks that the files were replaced and the game restarted. Cleans up the test release.
set -u
cd "$(dirname "$0")/.."
ROOT=$(pwd); W=$ROOT/_wip/updtest; PKG=$W/pkg; INST=$W/install
mkdir -p "$PKG" "$INST"
rsync -a --delete --exclude '*BackUpThisFolder*' --exclude '*BurstDebugInformation*' --exclude verification Builds/Linux/ "$PKG/IBofTwo/"
date +%s > "$PKG/IBofTwo/UPDATE_MARKER.txt"
tar -czf "$W/ib-of-two-linux.tar.gz" -C "$PKG" IBofTwo
rsync -a --delete --exclude UPDATE_MARKER.txt "$PKG/IBofTwo/" "$INST/IBofTwo/"
gh release delete updater-test --yes --cleanup-tag >/dev/null 2>&1
gh release create updater-test "$W/ib-of-two-linux.tar.gz" --prerelease --title "updater test (temporary)" --notes "- **בדיקה** של מנגנון העדכון
- שורה שנייה עם *הדגשה*" >/dev/null || { echo "release create failed"; exit 1; }
LOGDIR="$HOME/.config/unity3d/israelb014/IB of Two"; mkdir -p "$LOGDIR"; rm -f "$LOGDIR/update.log" "$LOGDIR/update_error.txt"
OLDPL="$LOGDIR/Player.log"; cp -f "$OLDPL" "$W/player_before.log" 2>/dev/null
DISPLAY=${DISPLAY:-:0} "$INST/IBofTwo/IBofTwo.x86_64" -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -updatetest -fakeversion 1.0.0 -testversion 1.2.0 -autoupdate -logFile "$W/old.log" >/dev/null 2>&1 &
OLD=$!
for i in $(seq 1 900); do kill -0 $OLD 2>/dev/null || break; sleep 1; done
echo "old game exited after ${i}s"; grep -E "UPDATE" "$W/old.log" | head
for i in $(seq 1 120); do pgrep -f "$INST/IBofTwo/IBofTwo.x86_64" >/dev/null && break; sleep 1; done
sleep 20
echo "--- update.log"; cat "$LOGDIR/update.log" 2>/dev/null | tail -5
echo "--- marker"; ls -la "$INST/IBofTwo/UPDATE_MARKER.txt" 2>&1
echo "--- relaunched"; pgrep -af "$INST/IBofTwo/IBofTwo.x86_64" | head -2
grep -E "UPDATE" "$LOGDIR/Player.log" 2>/dev/null | head -5
for p in $(pgrep -f "$INST/IBofTwo/IBofTwo.x86_64"); do kill $p; done
gh release delete updater-test --yes --cleanup-tag && echo "test release deleted"
