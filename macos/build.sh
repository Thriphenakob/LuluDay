#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
out="$PWD/build/mac"
mkdir -p "$out"
if [[ "${1:-}" != --prepared ]]; then
    node macos/assets.cjs "$out/Resources"
fi
node macos/test.cjs "$out/Resources"
stage="$(mktemp -d "$out/stage.XXXXXX")"
app="$stage/LuluDay.app"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
cp macos/Info.plist "$app/Contents/"
plutil -lint "$app/Contents/Info.plist"
cp "$out/Resources/"{ASSETS.md,LICENSE,frames.sha256,library.json,LuluDay.icns,video.pack} "$app/Contents/Resources/"
cp -R "$out/Resources/thumbs" "$app/Contents/Resources/"
cp macos/engine.js macos/ui/{home.css,home.html,home.js} "$app/Contents/Resources/"
sdk="$(xcrun --sdk macosx --show-sdk-path)"
for arch in arm64 x86_64; do
  xcrun swiftc -swift-version 5 -parse-as-library -O -whole-module-optimization -sdk "$sdk" \
    -target "$arch-apple-macosx12.0" -framework AppKit -framework WebKit \
    -framework JavaScriptCore -framework Compression -framework CryptoKit \
    macos/{Frames,Engine,App}.swift -o "$stage/LuluDay-$arch"
done
exe="$app/Contents/MacOS/LuluDay"
xcrun lipo -create "$stage"/LuluDay-* -output "$exe"
chmod 755 "$exe"
xcrun lipo -verify_arch arm64 x86_64 "$exe"
xcrun lipo -archs "$exe"
codesign --force --sign - --timestamp=none "$app"
codesign --verify --strict --verbose=2 "$app"
"$exe" --test "$stage/test"
ditto -c -k --keepParent --norsrc "$app" "$out/LuluDay-macOS-universal.zip"
shasum -a 256 "$out/LuluDay-macOS-universal.zip"
echo "Build ready in $out"
