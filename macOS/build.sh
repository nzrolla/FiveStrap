#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
out="$PWD/../build"
app="$out/FiveStrap.app"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources" "$out/FiveStrap.iconset"
cp Info.plist "$app/Contents/"
cp main.css home.html home.js music.html music.js core.js ../windows/{Five,Rotor,Sunset,Key}.png "$app/Contents/Resources/"
for n in 16 32 128 256 512; do
  sips -z "$n" "$n" ../windows/Five.png --out "$out/FiveStrap.iconset/icon_${n}x${n}.png" >/dev/null
  sips -z "$((n*2))" "$((n*2))" ../windows/Five.png --out "$out/FiveStrap.iconset/icon_${n}x${n}@2x.png" >/dev/null
done
iconutil -c icns "$out/FiveStrap.iconset" -o "$app/Contents/Resources/FiveStrap.icns"
printf 'static NSString *const releaseKey=@"%s", *const testProof=@"%s";\n' "$(tr -d '\r\n' < ../update-key.txt)" "$(tr -d '\r\n' < ../update-test.txt)" > "$out/UpdateKey.h"
xcrun clang -I"$out" -weak_framework ScreenCaptureKit -framework CoreMedia -framework QuartzCore -framework CoreGraphics -framework Security -DMAC_SDK -arch arm64 -arch x86_64 -mmacosx-version-min=12.0 -fobjc-arc -Os -framework UniformTypeIdentifiers -framework Cocoa -framework WebKit main.m -o "$app/Contents/MacOS/FiveStrap"
codesign --force --sign - "$app"
codesign --verify --strict --verbose "$app"
lipo "$app/Contents/MacOS/FiveStrap" -verify_arch arm64 x86_64
ditto -c -k --sequesterRsrc --keepParent "$app" "$out/FiveStrap-macOS.zip"
