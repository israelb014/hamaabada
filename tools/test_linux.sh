#!/bin/bash
# Usage: tools/test_linux.sh <flag> [outdir] [more player args] ; runs the Linux player windowed with a self-test flag
# (-audit, -bot N, -flicker N, -perf, -strings, -tiertest). W and H set the window size (default 1920x1080), T the timeout in seconds.
cd "$(dirname "$0")/.."
OUT=${2:-verification/$(echo $1 | tr -d -)}
mkdir -p "$OUT"; rm -f "$OUT"/*.png "$OUT"/report.txt
~/work/_tools/heavy.sh timeout ${T:-900} Builds/linux/hamaabada/Hamaabada.x86_64 -screen-fullscreen 0 -screen-width ${W:-1920} -screen-height ${H:-1080} $1 ${@:3} -captureDir "$PWD/$OUT" -logFile "$PWD/$OUT/player.log" 2>/dev/null | grep -v memorysetup
echo "exit=$?"; cat "$OUT/report.txt" 2>/dev/null | grep -E "FAIL|RESULT|ALL PASS|SUMMARY|STUCK" | tail -60
