#!/bin/bash
set -Eeuo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "$0")" && pwd -P)"
CONTENTS_DIR="$(cd -- "${SCRIPT_DIR}/.." && pwd -P)"
APP_DIR="$(cd -- "${CONTENTS_DIR}/.." && pwd -P)"
RESOURCES_DIR="${CONTENTS_DIR}/Resources"
WINE_APP="${CONTENTS_DIR}/Frameworks/Wine Staging.app"
WINE_BIN_DIR="${WINE_APP}/Contents/Resources/wine/bin"
WINE_BIN="${WINE_BIN_DIR}/wine"
WINEBOOT_BIN="${WINE_BIN_DIR}/wineboot"
PULSAR_PAYLOAD="${RESOURCES_DIR}/Payload/Pulsar Pack Creator.exe"
DOTNET_INSTALLER="${RESOURCES_DIR}/Runtime/windowsdesktop-runtime-7.0.20-win-x64.exe"

APP_SUPPORT="${HOME}/Library/Application Support/Pulsar Pack Creator"
WINEPREFIX_DIR="${APP_SUPPORT}/WinePrefix"
WORKSPACE="${HOME}/Documents/Pulsar Pack Creator"
LOG_DIR="${HOME}/Library/Logs/Pulsar Pack Creator"
LOG_FILE="${LOG_DIR}/launcher.log"
APP_VERSION="2.0.1"

mkdir -p "${APP_SUPPORT}" "${WORKSPACE}" "${LOG_DIR}"
touch "${LOG_FILE}"
exec >>"${LOG_FILE}" 2>&1

show_error() {
    local message="$1"
    /usr/bin/osascript - "${message}" <<'APPLESCRIPT' >/dev/null 2>&1 || true
on run argv
    display dialog (item 1 of argv) with title "Pulsar Pack Creator" buttons {"OK"} default button "OK" with icon stop
end run
APPLESCRIPT
}

fail() {
    echo "ERROR: $1"
    show_error "$1

Log file:
$LOG_FILE"
    exit 1
}

echo "----------------------------------------"
echo "Pulsar Pack Creator $APP_VERSION"
echo "Started: $(date)"
echo "macOS architecture: $(uname -m)"
echo "App bundle: $APP_DIR"

if [[ ! -f "${PULSAR_PAYLOAD}" ]]; then
    fail "Pulsar's Windows executable is missing from this app bundle."
fi
if [[ ! -x "${WINE_BIN}" || ! -x "${WINEBOOT_BIN}" ]]; then
    fail "The bundled Wine runtime is incomplete. Re-download the Pulsar macOS DMG."
fi
if [[ ! -f "${DOTNET_INSTALLER}" ]]; then
    fail "The bundled Microsoft .NET Desktop Runtime installer is missing."
fi

if [[ "$(uname -m)" == "arm64" ]]; then
    if ! /usr/bin/arch -x86_64 /usr/bin/true >/dev/null 2>&1; then
        fail "Rosetta 2 is required to run this bundled Intel Wine build. Install Rosetta from Apple, then reopen Pulsar."
    fi
fi

export WINEPREFIX="${WINEPREFIX_DIR}"
export WINEARCH=win64
export WINEDEBUG=-all
export WINEDLLOVERRIDES="${WINEDLLOVERRIDES:-}"

run_x64() {
    if [[ "$(uname -m)" == "arm64" ]]; then
        /usr/bin/arch -x86_64 "$@"
    else
        "$@"
    fi
}

echo "Wine: ${WINE_BIN}"
echo "Wine prefix: ${WINEPREFIX}"
echo "Pulsar workspace: ${WORKSPACE}"

# Initialize a private prefix only once. Never modify the Wine app bundle.
if [[ ! -d "${WINEPREFIX}/drive_c" ]]; then
    echo "Initializing a fresh 64-bit Wine prefix..."
    run_x64 "${WINEBOOT_BIN}" -u
fi

# The published EXE is framework-dependent (net7.0-windows), so the matching
# Windows Desktop Runtime must exist inside this prefix.
DOTNET_DESKTOP_RUNTIME="${WINEPREFIX}/drive_c/Program Files/dotnet/shared/Microsoft.WindowsDesktop.App/7.0.20"
if [[ ! -d "${DOTNET_DESKTOP_RUNTIME}" ]]; then
    echo "Installing Microsoft Windows Desktop Runtime 7.0.20 into Wine..."
    set +e
    run_x64 "${WINE_BIN}" "${DOTNET_INSTALLER}" /install /quiet /norestart
    INSTALL_STATUS=$?
    set -e
    if [[ ! -d "${DOTNET_DESKTOP_RUNTIME}" ]]; then
        fail "The .NET 7 Windows Desktop Runtime could not be installed in Wine (installer exit code: ${INSTALL_STATUS}). See the launcher log."
    fi
fi

# The creator writes temp/, input/ and output/ beside its executable.
# Keep that writable workspace in Documents rather than inside the read-only .app.
WORKSPACE_EXE="${WORKSPACE}/Pulsar Pack Creator.exe"
VERSION_MARKER="${WORKSPACE}/.bundled-pulsar-version"
if [[ ! -f "${WORKSPACE_EXE}" ]] || [[ "$(cat "${VERSION_MARKER}" 2>/dev/null || true)" != "${APP_VERSION}" ]]; then
    cp -f "${PULSAR_PAYLOAD}" "${WORKSPACE_EXE}"
    printf '%s\n' "${APP_VERSION}" > "${VERSION_MARKER}"
fi

mkdir -p "${WORKSPACE}/input" "${WORKSPACE}/input/CupIcons" "${WORKSPACE}/output" "${WORKSPACE}/temp"
cd "${WORKSPACE}"

echo "Launching Pulsar at $(date)"
set +e
run_x64 "${WINE_BIN}" "${WORKSPACE_EXE}"
APP_STATUS=$?
set -e
echo "Pulsar exited with status ${APP_STATUS} at $(date)"
exit "${APP_STATUS}"
