#!/bin/bash
set -Eeuo pipefail
ROOT_DIR="$(cd -- "$(dirname -- "$0")/.." && pwd -P)"
DIST_DIR="$ROOT_DIR/dist/native"
BUILD_DIR="$ROOT_DIR/.build/native"
PUBLISH_DIR="$BUILD_DIR/publish"
if [[ -n "$DIST_DIR_OVERRIDE" ]]; then DIST_DIR="$DIST_DIR_OVERRIDE"; fi
if [[ -n "$BUILD_DIR_OVERRIDE" ]]; then BUILD_DIR="$BUILD_DIR_OVERRIDE"; fi
if [[ -n "$PUBLISH_DIR_OVERRIDE" ]]; then PUBLISH_DIR="$PUBLISH_DIR_OVERRIDE"; fi
SZS_PROJECT_DIR="$SZS_PROJECT_DIR"

if [[ -z "$SZS_PROJECT_DIR" || ! -d "$SZS_PROJECT_DIR" ]]; then
    echo "SZS_PROJECT_DIR must point to the built Wiimm SZS Tools project directory." >&2
    exit 1
fi

for tool in wszst wimgt wbmgt; do
    if [[ ! -x "$SZS_PROJECT_DIR/$tool" ]]; then
        echo "Missing executable Wiimm tool: $SZS_PROJECT_DIR/$tool" >&2
        exit 1
    fi
done

for tool in wszst wimgt wbmgt; do
    echo "Checking $tool"
    file "$SZS_PROJECT_DIR/$tool"
    ARCHS="$(lipo -archs "$SZS_PROJECT_DIR/$tool" 2>/dev/null || true)"
    if [[ "$ARCHS" != *arm64* ]]; then
        echo "$tool is not an ARM64 binary (reported architectures: $ARCHS)." >&2
        exit 1
    fi
done

VERSION="2.0.1-native"
APP_NAME="Pulsar Pack Creator.app"
APP_BUNDLE="$BUILD_DIR/$APP_NAME"
CONTENTS="$APP_BUNDLE/Contents"
DMG_STAGE="$BUILD_DIR/dmg-root"
DMG_PATH="$DIST_DIR/Pulsar-Pack-Creator-macOS-ARM64-$VERSION.dmg"

rm -rf "$BUILD_DIR"
mkdir -p "$PUBLISH_DIR" "$CONTENTS/MacOS" "$CONTENTS/Resources/Tools" \
    "$CONTENTS/Resources/ThirdPartyLicenses" "$DIST_DIR"

dotnet publish "$ROOT_DIR/PulsarNative/PulsarNative.csproj" \
    --configuration Release \
    --runtime osx-arm64 \
    --self-contained true \
    --output "$PUBLISH_DIR" \
    -p:UseAppHost=true \
    -p:PublishSingleFile=false \
    -p:DebugType=None \
    -p:DebugSymbols=false

ditto "$PUBLISH_DIR/." "$CONTENTS/MacOS/"
if [[ -d "$PUBLISH_DIR/Resources" ]]; then
    ditto "$PUBLISH_DIR/Resources/." "$CONTENTS/Resources/"
    rm -rf "$CONTENTS/MacOS/Resources"
fi

for tool in wszst wimgt wbmgt; do
    install -m 755 "$SZS_PROJECT_DIR/$tool" "$CONTENTS/Resources/Tools/$tool"
done

install -m 644 "$SZS_PROJECT_DIR/gpl-2.0.txt" \
    "$CONTENTS/Resources/ThirdPartyLicenses/Wiimms-SZS-Tools-GPL-2.0.txt"

BREW_PREFIX="$(brew --prefix)"
BREW_PREFIX="$BREW_PREFIX" bash "$ROOT_DIR/macOS-native/bundle-homebrew-deps.sh" "$APP_BUNDLE"

cat > "$CONTENTS/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleDevelopmentRegion</key>
    <string>en</string>
    <key>CFBundleExecutable</key>
    <string>PulsarPackCreator</string>
    <key>CFBundleIdentifier</key>
    <string>com.nvd123.mkwii.pulsar-pack-creator.native</string>
    <key>CFBundleName</key>
    <string>Pulsar Pack Creator</string>
    <key>CFBundleDisplayName</key>
    <string>Pulsar Pack Creator</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>CFBundleShortVersionString</key>
    <string>$VERSION</string>
    <key>CFBundleVersion</key>
    <string>$VERSION</string>
    <key>LSMinimumSystemVersion</key>
    <string>13.0</string>
    <key>LSApplicationCategoryType</key>
    <string>public.app-category.games</string>
    <key>NSHighResolutionCapable</key>
    <true/>
    <key>NSPrincipalClass</key>
    <string>NSApplication</string>
</dict>
</plist>
PLIST

plutil -lint "$CONTENTS/Info.plist"
chmod +x "$CONTENTS/MacOS/PulsarPackCreator"
codesign --force --deep --sign - "$APP_BUNDLE"
codesign --verify --deep --strict "$APP_BUNDLE"

rm -rf "$DMG_STAGE"
mkdir -p "$DMG_STAGE"
ditto "$APP_BUNDLE" "$DMG_STAGE/$APP_NAME"
ln -s /Applications "$DMG_STAGE/Applications"

cat > "$DMG_STAGE/Read Me First.txt" <<README
Pulsar Pack Creator — Native macOS ARM64
Version: $VERSION

This is a native Apple Silicon application. It does not use Wine or Rosetta.

Drag Pulsar Pack Creator.app into Applications, then open it.

Your workspace is:
  ~/Documents/Pulsar Pack Creator

The Wiimm SZS tools (wszst, wimgt and wbmgt) are bundled inside the app.

The first public build is ad-hoc signed and not notarized. macOS may require
Control-click > Open the first time. A Developer ID certificate is needed
for standard notarized distribution.
README

rm -f "$DMG_PATH"
hdiutil create -volname "Pulsar Pack Creator" \
    -srcfolder "$DMG_STAGE" -ov -format UDZO "$DMG_PATH"
hdiutil verify "$DMG_PATH"
echo "Native ARM64 DMG created: $DMG_PATH"
