#!/bin/bash
# Usage: tools/audit_res.sh [outdir] ; runs the quick audit at every supported aspect ratio (PC and phone layouts)
# and prints, per run, the test result, the number of layout issues and the luminance summary.
# The UI is laid out on a canvas of fixed height, so its layout depends only on the aspect ratio. This monitor is 1920x1080 and a
# window cannot be larger than it, so each target resolution is tested in the largest window of the same aspect ratio that fits.
cd "$(dirname "$0")/.."
OUT=${1:-verification/res}
for r in "1280 720 pc 1280x720" "1792 1008 pc 1920x1080_and_2560x1440" "1912 800 pc 3440x1440" "1912 860 -phoneui 2400x1080" "1912 882 -phoneui 2340x1080" "1600 720 -phoneui 1600x720"; do
  set -- $r
  d="$OUT/$4"; if [ "$3" = pc ]; then set -- $1 $2 "" $4; fi
  W=$1 H=$2 T=900 tools/test_linux.sh -audit "$d" -quick $3 > /dev/null 2>&1
  echo "== target $4, window $1x$2 ${3:-pc}: $(grep -E 'ALL PASS|RESULT FAIL' $d/report.txt | tail -1) | lint $(grep -c '^LINT' $d/report.txt) | shots $(ls $d/*.png 2>/dev/null | wc -l) | $(PYTHONPATH=~/work/_tools/py python3 tools/lum.py $d | tail -1)"
  grep '^LINT' "$d/report.txt" | sed 's/^LINT [^:]*: //' | cut -c1-110 | sort | uniq -c | sort -rn | head -8
  grep -E '^FAIL' "$d/report.txt" | cut -c1-160 | head -4
done
