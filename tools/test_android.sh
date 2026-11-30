#!/bin/bash
# Usage: tools/test_android.sh "<test flags>" [outdir] ; installs the APK on the emulator (starting it if needed), passes the
# flags through args.txt, launches the game, waits for report.txt and pulls the report, the screenshots and the Unity log.
# Example: tools/test_android.sh "-audit -quick -tier 0" verification/android_low
# Takes the heavy-job lock for the length of the test; the emulator is started without the lock's file descriptor so it can stay
# up between tests. Stop it at the end with: ~/work/_tools/android-emu/platform-tools/adb emu kill
cd "$(dirname "$0")/.."
export ANDROID_SDK_ROOT=~/work/_tools/android-emu ANDROID_AVD_HOME=~/work/_tools/android-emu/avd
ADB=$ANDROID_SDK_ROOT/platform-tools/adb
PKG=com.ibfix.hamaabada; DATA=/sdcard/Android/data/$PKG/files
$ADB start-server > /dev/null 2>&1          # before the lock is taken: the adb daemon outlives this script
exec 9>"$HOME/work/_tools/heavy.lock"; flock 9
OUT=${2:-verification/android}; mkdir -p "$OUT"; rm -f "$OUT"/*.png "$OUT"/report.txt
if ! $ADB devices | grep -q "emulator.*device$"; then
  nohup $ANDROID_SDK_ROOT/emulator/emulator -avd s24 -no-window -no-audio -no-boot-anim -no-snapshot -gpu host > "$OUT/emulator.log" 2>&1 9>&- &
  $ADB wait-for-device; until [ "$($ADB shell getprop sys.boot_completed 2>/dev/null | tr -d '\r')" = 1 ]; do sleep 2; done; sleep 5
fi
if [ "${INSTALL:-1}" = 1 ]; then $ADB install -r ${APK:-Builds/android/hamaabada-android.apk} | tail -1; fi
$ADB shell am force-stop $PKG
$ADB shell "mkdir -p $DATA; rm -rf $DATA/verification; echo '$1' > $DATA/args.txt"
$ADB logcat -c
$ADB shell monkey -p $PKG -c android.intent.category.LAUNCHER 1 > /dev/null 2>&1
for i in $(seq 1 ${T:-240}); do sleep 5; $ADB shell "ls $DATA/verification/report.txt" > /dev/null 2>&1 && break; done
sleep 2
$ADB pull $DATA/verification "$OUT/pulled" > /dev/null 2>&1; mv "$OUT"/pulled/* "$OUT"/ 2>/dev/null; rmdir "$OUT/pulled" 2>/dev/null
$ADB logcat -d -s Unity > "$OUT/logcat.txt" 2>/dev/null
$ADB shell am force-stop $PKG
echo "exit: $(grep -E 'ALL PASS|RESULT FAIL' "$OUT/report.txt" 2>/dev/null | tail -1) | shots $(ls "$OUT"/*.png 2>/dev/null | wc -l)"
grep -E "^version|FAIL|SUMMARY|PERF|BOT played" "$OUT/report.txt" 2>/dev/null | cut -c1-220
