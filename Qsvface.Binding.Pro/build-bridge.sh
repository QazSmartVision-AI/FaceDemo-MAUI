#!/bin/bash
set -euo pipefail
edition=$1
sdk_xcframework=$2
output=$3
# Read before the edition block below resets the positional arguments.
platform=${4:-device}
bridge_source="$(cd "$(dirname "$0")" && pwd)/Bridge.swift"
if [[ "$edition" == pro ]]; then
    sdk_name=QSVFacePro
    set -- -D QSV_PRO
else
    sdk_name=QSVFace
    set --
fi
# "device" (default) builds for iPhone hardware; "simulator" builds for the iOS Simulator on Apple silicon.
if [[ "$platform" == simulator ]]; then
    slice_name=ios-arm64_x86_64-simulator
    sdk_id=iphonesimulator
    target=arm64-apple-ios16.0-simulator
    supported=iPhoneSimulator
else
    slice_name=ios-arm64
    sdk_id=iphoneos
    target=arm64-apple-ios16.0
    supported=iPhoneOS
fi
slice="$sdk_xcframework/$slice_name"
if [[ ! -f "$slice/$sdk_name.framework/$sdk_name" ]]; then
    echo "Missing $slice_name slice in $sdk_xcframework" >&2
    exit 1
fi
mkdir -p "$output"
sdk_path=$(xcrun --sdk "$sdk_id" --show-sdk-path)
xcrun --sdk "$sdk_id" swiftc -sdk "$sdk_path" -target "$target" \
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
sed -i '' "s/<string>iPhoneOS<\/string>/<string>$supported<\/string>/" "$output/Info.plist"
