#!/bin/bash
# Usage: tools/audit_res.sh [outdir] ; runs the quick audit at every supported resolution (PC and phone layouts)
# and prints, per resolution, the test result, the number of layout issues and the luminance summary.
cd "$(dirname "$0")/.."
OUT=${1:-verification/res}
for r in "1280 720" "1920 1080" "2560 1440" "3440 1440" "2400 1080 -phoneui" "2340 1080 -phoneui" "1600 720 -phoneui"; do
  set -- $r
  d="$OUT/$1x$2${3:+_phone}"
  W=$1 H=$2 T=900 tools/test_linux.sh -audit "$d" -quick $3 > /dev/null 2>&1
  echo "== $1x$2 ${3:-pc}: $(grep -E 'ALL PASS|RESULT FAIL' $d/report.txt | tail -1) | lint $(grep -c '^LINT' $d/report.txt) | shots $(ls $d/*.png 2>/dev/null | wc -l) | $(PYTHONPATH=~/work/_tools/py python3 tools/lum.py $d | tail -1)"
  grep '^LINT' "$d/report.txt" | sed 's/^LINT [^:]*: //' | cut -c1-110 | sort | uniq -c | sort -rn | head -8
  grep -E '^FAIL' "$d/report.txt" | cut -c1-160 | head -4
done
