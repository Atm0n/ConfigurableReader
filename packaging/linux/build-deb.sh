#!/usr/bin/env bash
# Builds a .deb package for Debian/Ubuntu from a self-contained linux-x64 publish folder.
#
#   dotnet publish src/ConfigurableReader/ConfigurableReader.csproj -c Release -r linux-x64 --self-contained true -o publish
#   packaging/linux/build-deb.sh publish 1.2.0 dist
#
# Installs to /opt/configurablereader with a `configurablereader` command, an app-menu entry,
# an icon and the gamepad udev rule. `sudo apt purge configurablereader` removes all of it;
# per-user data (~/.config/ConfigurableReader) is never touched by the package manager.
set -euo pipefail

PUBLISH_DIR=$(realpath "$1")
VERSION=${2#v}            # accept tags like v1.2.0
OUT_DIR=$(mkdir -p "${3:-.}" && realpath "${3:-.}")
HERE=$(dirname "$(realpath "$0")")
REPO=$(realpath "$HERE/../..")

PKG=configurablereader
ARCH=amd64
STAGE=$(mktemp -d)
ROOT="$STAGE/${PKG}_${VERSION}_${ARCH}"
trap 'rm -rf "$STAGE"' EXIT

install -d "$ROOT/DEBIAN" "$ROOT/opt/$PKG" "$ROOT/usr/bin" \
           "$ROOT/usr/share/applications" "$ROOT/usr/share/icons/hicolor/256x256/apps" \
           "$ROOT/usr/lib/udev/rules.d" "$ROOT/usr/share/doc/$PKG"

cp -a "$PUBLISH_DIR/." "$ROOT/opt/$PKG/"
chmod 755 "$ROOT/opt/$PKG/ConfigurableReader"
ln -s "/opt/$PKG/ConfigurableReader" "$ROOT/usr/bin/$PKG"

install -m 644 "$HERE/configurablereader.desktop" "$ROOT/usr/share/applications/$PKG.desktop"
install -m 644 "$HERE/configurablereader.png" "$ROOT/usr/share/icons/hicolor/256x256/apps/$PKG.png"
install -m 644 "$HERE/99-configurable-reader.rules" "$ROOT/usr/lib/udev/rules.d/99-configurable-reader.rules"
install -m 644 "$REPO/LICENSE" "$ROOT/usr/share/doc/$PKG/copyright"

INSTALLED_KB=$(du -sk "$ROOT" --exclude=DEBIAN | cut -f1)

cat > "$ROOT/DEBIAN/control" <<EOF
Package: $PKG
Version: $VERSION
Section: text
Priority: optional
Architecture: $ARCH
Installed-Size: $INSTALLED_KB
Maintainer: ConfigurableReader <https://github.com/Atm0n/ConfigurableReader/issues>
Homepage: https://github.com/Atm0n/ConfigurableReader
Depends: libc6, libgcc-s1, libstdc++6, zlib1g, libssl3t64 | libssl3, libfontconfig1, libx11-6, libice6, libsm6, libudev1,
 libicu78 | libicu76 | libicu74 | libicu72 | libicu70 | libicu67
Description: Hands-free, configurable reader for books and articles
 Reads EPUB, PDF, Word, Markdown, plain text and web articles with continuous
 scrolling, a focus ruler, bold "speed reading" word starts and RSVP
 word-by-word display. Works with keyboard or gamepad.
EOF

# Pick up the gamepad permissions rule immediately; harmless where udev isn't running (containers).
cat > "$ROOT/DEBIAN/postinst" <<'EOF'
#!/bin/sh
set -e
if command -v udevadm >/dev/null 2>&1; then
    udevadm control --reload-rules 2>/dev/null || true
    udevadm trigger --subsystem-match=hidraw 2>/dev/null || true
fi
exit 0
EOF
chmod 755 "$ROOT/DEBIAN/postinst"

DEB="$OUT_DIR/${PKG}_${VERSION}_${ARCH}.deb"
dpkg-deb --build --root-owner-group -Zxz "$ROOT" "$DEB"
echo "Built $DEB"
