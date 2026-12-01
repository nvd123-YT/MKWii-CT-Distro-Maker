#!/bin/bash
set -Eeuo pipefail

APP_BUNDLE="\${1:?Usage: bundle-homebrew-deps.sh /path/to/App.app}"
BREW_PREFIX="\${BREW_PREFIX:-$(brew --prefix)}"
TOOLS_DIR="\${APP_BUNDLE}/Contents/Resources/Tools"
FRAMEWORKS_DIR="\${APP_BUNDLE}/Contents/Frameworks"

mkdir -p "\${FRAMEWORKS_DIR}"

copy_dependency() {
    local source="$1"
    local owner="$2"
    local owner_kind="$3"
    local base
    base="$(basename "$source")"

    [[ -f "$source" ]] || return 0
    [[ "$source" == "\${BREW_PREFIX}"/* || "$source" == /opt/homebrew/* || "$source" == /usr/local/* ]] || return 0

    local destination="\${FRAMEWORKS_DIR}/\${base}"
    if [[ ! -f "$destination" ]]; then
        cp -L "$source" "$destination"
        chmod 755 "$destination"
        install_name_tool -id "@rpath/\${base}" "$destination"
    fi

    if [[ "$owner_kind" == "tool" ]]; then
        install_name_tool -change "$source" "@loader_path/../../Frameworks/\${base}" "$owner" 2>/dev/null || true
    else
        install_name_tool -change "$source" "@loader_path/\${base}" "$owner" 2>/dev/null || true
    fi

    if [[ ! -f "\${FRAMEWORKS_DIR}/.\${base}.scanned" ]]; then
        touch "\${FRAMEWORKS_DIR}/.\${base}.scanned"
        scan_dependencies "$destination" "framework"
    fi
}

scan_dependencies() {
    local binary="$1"
    local kind="$2"

    while IFS= read -r dependency; do
        [[ -n "$dependency" ]] || continue
        case "$dependency" in
            /System/Library/*|/usr/lib/*|@rpath/*|@loader_path/*|@executable_path/*)
                continue
                ;;
        esac

        if [[ "$dependency" == "\${BREW_PREFIX}"/* || "$dependency" == /opt/homebrew/* || "$dependency" == /usr/local/* ]]; then
            copy_dependency "$dependency" "$binary" "$kind"
        fi
    done < <(otool -L "$binary" | tail -n +2 | sed -E 's/^[[:space:]]+([^[:space:]]+).*/\1/')
}

for tool in wszst wimgt wbmgt; do
    scan_dependencies "\${TOOLS_DIR}/\${tool}" "tool"
done

rm -f "\${FRAMEWORKS_DIR}"/.*.scanned
echo "Bundled Homebrew dylib dependencies:"
find "\${FRAMEWORKS_DIR}" -maxdepth 1 -type f -name '*.dylib' -print
