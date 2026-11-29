#!/bin/bash
# Usage: tools/itch_push.sh <version> ; pushes the three builds to itch.io (israelb014/hamaabada) with butler.
cd "$(dirname "$0")/.."; B=~/work/_tools/butler/butler; T=israelb014/hamaabada; V=$1
set -e
timeout 1800 $B push Builds/linux/hamaabada $T:linux --userversion "$V"
timeout 1800 $B push Builds/windows/hamaabada $T:windows --userversion "$V"
timeout 1800 $B push Builds/android/hamaabada-android.apk $T:android --userversion "$V"
timeout 120 $B status $T
