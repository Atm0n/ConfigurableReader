#!/usr/bin/env bash
# Builds a portable AppImage (one file that runs on most x86-64 Linux distributions) from a
# self-contained linux-x64 publish folder.
#
#   dotnet publish src/ConfigurableReader/ConfigurableReader.csproj -c Release -r linux-x64 --self-contained true -o publish
#   packaging/linux/build-appimage.sh publish 1.2.0 dist
#
# Downloads appimagetool (official AppImage project release) unless APPIMAGETOOL points to one.
# Removing the app is deleting the .AppImage file; data lives in ~/.config/ConfigurableReader.
set -euo pipefail

PUBLISH_DIR=$(realpath "$1")
VERSION=${2#v}
OUT_DIR=$(mkdir -p "${3:-.}" && realpath "${3:-.}")
HERE=$(dirname "$(realpath "$0")")

STAGE=$(mktemp -d)
APPDIR="$STAGE/ConfigurableReader.AppDir"
trap 'rm -rf "$STAGE"' EXIT

install -d "$APPDIR/usr/lib/configurablereader" "$APPDIR/usr/share/applications" \
           "$APPDIR/usr/share/icons/hicolor/256x256/apps"
cp -a "$PUBLISH_DIR/." "$APPDIR/usr/lib/configurablereader/"
chmod 755 "$APPDIR/usr/lib/configurablereader/ConfigurableReader"

cat > "$APPDIR/AppRun" <<'EOF'
#!/bin/sh
HERE="$(dirname "$(readlink -f "$0")")"
exec "$HERE/usr/lib/configurablereader/ConfigurableReader" "$@"
EOF
chmod 755 "$APPDIR/AppRun"

install -m 644 "$HERE/configurablereader.desktop" "$APPDIR/configurablereader.desktop"
install -m 644 "$HERE/configurablereader.desktop" "$APPDIR/usr/share/applications/configurablereader.desktop"
install -m 644 "$HERE/configurablereader.png" "$APPDIR/configurablereader.png"
install -m 644 "$HERE/configurablereader.png" "$APPDIR/usr/share/icons/hicolor/256x256/apps/configurablereader.png"
ln -s configurablereader.png "$APPDIR/.DirIcon"

TOOL=${APPIMAGETOOL:-}
if [ -z "$TOOL" ]; then
    TOOL="$STAGE/appimagetool"
    curl -fsSL -o "$TOOL" \
        "https://github.com/AppImage/appimagetool/releases/download/continuous/appimagetool-x86_64.AppImage"
    chmod 755 "$TOOL"
fi

OUT="$OUT_DIR/ConfigurableReader-$VERSION-x86_64.AppImage"
# Extract-and-run avoids needing FUSE on the build machine (CI runners, containers).
ARCH=x86_64 VERSION="$VERSION" APPIMAGE_EXTRACT_AND_RUN=1 "$TOOL" --no-appstream "$APPDIR" "$OUT"
echo "Built $OUT"
