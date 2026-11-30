#!/usr/bin/env bash
# Builds ConfigurableReader.app and a drag-to-Applications .dmg from a self-contained macOS publish
# folder. Runs on macOS (needs hdiutil and codesign). With --app-only it stops after assembling
# the .app bundle, which works on any OS (used to test the bundle layout).
#
#   dotnet publish src/ConfigurableReader/ConfigurableReader.csproj -c Release -r osx-arm64 --self-contained true -o publish
#   packaging/macos/build-dmg.sh publish 1.2.0 arm64 dist
#
# The app is ad-hoc signed (no Apple Developer ID), so the first launch needs a Gatekeeper
# confirmation; see the README.
set -euo pipefail

PUBLISH_DIR=$(cd "$1" && pwd)
VERSION=${2#v}
ARCH=$3                                  # arm64 or x64
OUT_DIR=$(mkdir -p "${4:-.}" && cd "${4:-.}" && pwd)
APP_ONLY=${5:-}
HERE=$(cd "$(dirname "$0")" && pwd)

case "$ARCH" in arm64|x64) ;; *) echo "arch must be arm64 or x64" >&2; exit 1 ;; esac
# CFBundleShortVersionString must be numeric (1.2.0); keep any suffix only in the file name.
PLIST_VERSION=$(echo "$VERSION" | sed -E 's/^([0-9]+(\.[0-9]+){0,2}).*/\1/')
[ -n "$PLIST_VERSION" ] || PLIST_VERSION=0.0.0

STAGE=$(mktemp -d)
trap 'rm -rf "$STAGE"' EXIT
APP="$STAGE/dmg/ConfigurableReader.app"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"

cp -R "$PUBLISH_DIR/." "$APP/Contents/MacOS/"
chmod 755 "$APP/Contents/MacOS/ConfigurableReader"
cp "$HERE/ConfigurableReader.icns" "$APP/Contents/Resources/ConfigurableReader.icns"

cat > "$APP/Contents/Info.plist" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleName</key>                 <string>ConfigurableReader</string>
    <key>CFBundleDisplayName</key>          <string>ConfigurableReader</string>
    <key>CFBundleIdentifier</key>           <string>io.github.atm0n.configurablereader</string>
    <key>CFBundleExecutable</key>           <string>ConfigurableReader</string>
    <key>CFBundleIconFile</key>             <string>ConfigurableReader</string>
    <key>CFBundlePackageType</key>          <string>APPL</string>
    <key>CFBundleShortVersionString</key>   <string>$PLIST_VERSION</string>
    <key>CFBundleVersion</key>              <string>$PLIST_VERSION</string>
    <key>LSApplicationCategoryType</key>    <string>public.app-category.books</string>
    <key>LSMinimumSystemVersion</key>       <string>13.0</string>
    <key>NSHighResolutionCapable</key>      <true/>
    <key>NSPrincipalClass</key>             <string>NSApplication</string>
</dict>
</plist>
EOF

if [ "$APP_ONLY" = "--app-only" ]; then
    rm -rf "$OUT_DIR/ConfigurableReader.app"
    cp -R "$APP" "$OUT_DIR/"
    echo "Assembled $OUT_DIR/ConfigurableReader.app"
    exit 0
fi

# Ad-hoc signature: Apple Silicon refuses to run unsigned native code, and a consistent
# signature over the whole bundle avoids the "app is damaged" message.
codesign --force --deep --sign - "$APP"
codesign --verify --deep --strict "$APP"

ln -s /Applications "$STAGE/dmg/Applications"
DMG="$OUT_DIR/ConfigurableReader-$VERSION-macOS-$ARCH.dmg"
rm -f "$DMG"
hdiutil create -volname "ConfigurableReader" -srcfolder "$STAGE/dmg" -fs HFS+ -format UDZO -ov "$DMG"
echo "Built $DMG"
