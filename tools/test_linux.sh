#!/bin/bash
# Usage: tools/test_linux.sh <flag> [outdir] ; runs the Linux player windowed with a self-test flag (-testflow, -shots, -tiertest).
cd "$(dirname "$0")/.."
OUT=${2:-verification/$(echo $1 | tr -d -)}
mkdir -p "$OUT"; rm -f "$OUT"/*.png "$OUT"/report.txt
~/work/_tools/heavy.sh timeout 600 Builds/linux/hamaabada/Hamaabada.x86_64 -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 $1 ${@:3} -captureDir "$PWD/$OUT" -logFile "$PWD/$OUT/player.log"
echo "exit=$?"; cat "$OUT/report.txt" 2>/dev/null | grep -E "FAIL|PASS|RESULT" | tail -60
