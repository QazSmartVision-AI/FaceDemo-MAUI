#!/bin/bash
set -euo pipefail
edition=$1
sdk_xcframework=$2
output=$3
bridge_source="$(cd "$(dirname "$0")" && pwd)/Bridge.swift"
if [[ "$edition" == pro ]]; then
    sdk_name=QSVFacePro
    set -- -D QSV_PRO
else
    sdk_name=QSVFace
    set --
fi
slice="$sdk_xcframework/ios-arm64"
if [[ ! -f "$slice/$sdk_name.framework/$sdk_name" ]]; then
    echo "Missing iPhone device slice in $sdk_xcframework" >&2
    exit 1
fi
mkdir -p "$output"
sdk_path=$(xcrun --sdk iphoneos --show-sdk-path)
xcrun --sdk iphoneos swiftc -sdk "$sdk_path" -target arm64-apple-ios16.0 \
    -module-cache-path "$output/../swift-module-cache" \
    -O -emit-library -module-name QsvMauiBridge "$@" \
    -F "$slice" -framework "$sdk_name" \
    -Xlinker -install_name -Xlinker @rpath/QsvMauiBridge.framework/QsvMauiBridge \
    "$bridge_source" -o "$output/QsvMauiBridge"
cat > "$output/Info.plist" <<'PLIST'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleExecutable</key><string>QsvMauiBridge</string>
<key>CFBundleIdentifier</key><string>ai.qazsmartvision.maui.bridge</string>
<key>CFBundleName</key><string>QsvMauiBridge</string>
<key>CFBundlePackageType</key><string>FMWK</string>
<key>CFBundleShortVersionString</key><string>1.0</string>
<key>CFBundleVersion</key><string>1</string>
<key>CFBundleSupportedPlatforms</key><array><string>iPhoneOS</string></array>
<key>MinimumOSVersion</key><string>16.0</string>
</dict></plist>
PLIST
