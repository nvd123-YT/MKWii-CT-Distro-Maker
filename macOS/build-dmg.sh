#!/bin/bash
set -Eeuo pipefail

ROOT_DIR="$(cd -- "$(dirname -- "$0")/.." && pwd -P)"
DIST_DIR="${DIST_DIR:-${ROOT_DIR}/dist/macos}"
BUILD_DIR="${BUILD_DIR:-${ROOT_DIR}/.build/macos}"
WINE_APP_PATH="${WINE_APP_PATH:-}"
DOTNET_RUNTIME_EXE="${DOTNET_RUNTIME_EXE:-}"
PULSAR_EXE="${ROOT_DIR}/PulsarPackCreator/Executable/Pulsar Pack Creator.exe"
VERSION_FILE="${ROOT_DIR}/PulsarPackCreator/Executable/PulsarPackCreatorVERSION.txt"

if [[ -z "${WINE_APP_PATH}" || ! -d "${WINE_APP_PATH}" ]]; then
    echo "WINE_APP_PATH must point to the extracted Wine Staging.app bundle." >&2
    exit 1
fi
if [[ -z "${DOTNET_RUNTIME_EXE}" || ! -f "${DOTNET_RUNTIME_EXE}" ]]; then
    echo "DOTNET_RUNTIME_EXE must point to windowsdesktop-runtime-7.0.20-win-x64.exe." >&2
    exit 1
fi
if [[ ! -f "${PULSAR_EXE}" ]]; then
    echo "Missing Pulsar executable: ${PULSAR_EXE}" >&2
    exit 1
fi
if [[ ! -f "${VERSION_FILE}" ]]; then
    echo "Missing Pulsar version file: ${VERSION_FILE}" >&2
    exit 1
fi

VERSION="$(sed -n 's/^.*Updated to //p' "${VERSION_FILE}" | head -n 1 | tr -d '\r')"
if [[ -z "${VERSION}" ]]; then
    echo "Could not read Pulsar version from ${VERSION_FILE}" >&2
    exit 1
fi

APP_NAME="Pulsar Pack Creator.app"
APP_BUNDLE="${BUILD_DIR}/${APP_NAME}"
CONTENTS="${APP_BUNDLE}/Contents"
DMG_STAGE="${BUILD_DIR}/dmg-root"
DMG_PATH="${DIST_DIR}/Pulsar-Pack-Creator-macOS-${VERSION}.dmg"

rm -rf "${BUILD_DIR}"
mkdir -p "${CONTENTS}/MacOS" "${CONTENTS}/Resources/Payload" "${CONTENTS}/Resources/Runtime" "${CONTENTS}/Frameworks" "${DIST_DIR}"

# Keep the upstream Wine bundle intact, including its private frameworks and tools.
ditto "${WINE_APP_PATH}" "${CONTENTS}/Frameworks/Wine Staging.app"
ditto "${PULSAR_EXE}" "${CONTENTS}/Resources/Payload/Pulsar Pack Creator.exe"
ditto "${DOTNET_RUNTIME_EXE}" "${CONTENTS}/Resources/Runtime/windowsdesktop-runtime-7.0.20-win-x64.exe"
install -m 755 "${ROOT_DIR}/macOS/launch-pulsar.sh" "${CONTENTS}/MacOS/launch-pulsar.sh"
xcrun swiftc -parse-as-library -O -framework AppKit -o "${CONTENTS}/MacOS/PulsarLauncher" "${ROOT_DIR}/macOS/PulsarLauncher.swift"

cat > "${CONTENTS}/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleDevelopmentRegion</key>
    <string>en</string>
    <key>CFBundleExecutable</key>
    <string>PulsarLauncher</string>
    <key>CFBundleIdentifier</key>
    <string>com.nvd123.mkwii.pulsar-pack-creator</string>
    <key>CFBundleName</key>
    <string>Pulsar Pack Creator</string>
    <key>CFBundleDisplayName</key>
    <string>Pulsar Pack Creator</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>CFBundleShortVersionString</key>
    <string>${VERSION}</string>
    <key>CFBundleVersion</key>
    <string>${VERSION}</string>
    <key>LSMinimumSystemVersion</key>
    <string>13.0</string>
    <key>LSApplicationCategoryType</key>
    <string>public.app-category.utilities</string>
    <key>NSHighResolutionCapable</key>
    <true/>
</dict>
</plist>
PLIST

plutil -lint "${CONTENTS}/Info.plist"
chmod +x "${CONTENTS}/MacOS/PulsarLauncher"
xattr -cr "${APP_BUNDLE}" 2>/dev/null || true

rm -rf "${DMG_STAGE}"
mkdir -p "${DMG_STAGE}"
ditto "${APP_BUNDLE}" "${DMG_STAGE}/${APP_NAME}"
ln -s /Applications "${DMG_STAGE}/Applications"
cat > "${DMG_STAGE}/Read Me First.txt" <<README
Pulsar Pack Creator for macOS
Version: ${VERSION}

Drag Pulsar Pack Creator.app into Applications, then open it.

Apple Silicon Macs need Rosetta 2 for the bundled Intel Wine runtime.
Pulsar's files and builds are stored in:
  ~/Documents/Pulsar Pack Creator

First-launch setup installs the bundled .NET 7 Windows Desktop Runtime
into a private Wine prefix. No Homebrew installation is required.

See the README in the GitHub repository for compatibility notes.
README

rm -f "${DMG_PATH}"
hdiutil create -volname "Pulsar Pack Creator" -srcfolder "${DMG_STAGE}" -ov -format UDZO "${DMG_PATH}"
hdiutil verify "${DMG_PATH}"
echo "Created: ${DMG_PATH}"
