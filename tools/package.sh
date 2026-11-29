#!/bin/bash
# Usage: tools/package.sh ; zips the three builds into Builds/release with the names the download page and the updater expect.
cd "$(dirname "$0")/.."
set -e
mkdir -p Builds/release
rm -f Builds/release/*
rm -rf Builds/linux/hamaabada/*_BurstDebugInformation_DoNotShip Builds/windows/hamaabada/*_BurstDebugInformation_DoNotShip Builds/windows/hamaabada/*_BackUpThisFolder_ButDontShipItWithYourGame
(cd Builds/linux && tar -czf ../release/hamaabada-linux.tar.gz hamaabada)
(cd Builds/windows && python3 -c "
import zipfile,os
z=zipfile.ZipFile('../release/hamaabada-windows.zip','w',zipfile.ZIP_DEFLATED)
for r,d,f in os.walk('hamaabada'):
    for n in f: z.write(os.path.join(r,n))
z.close()")
cp Builds/android/hamaabada-android.apk Builds/release/
ls -la Builds/release
