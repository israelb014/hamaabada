#!/bin/bash
# Usage: tools/build_android.sh ; signs with the keystore kept outside the repository (~/work/keystores/hamaabada).
cd "$(dirname "$0")/.."
set -a; . ~/work/keystores/hamaabada/hamaabada.env; set +a
tools/run.sh android BuildTools.BuildAndroid -buildTarget Android
