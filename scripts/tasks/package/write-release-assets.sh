#!/usr/bin/env bash
set -euo pipefail

TASK_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=../../lib/context.sh
source "$TASK_DIR/../../lib/context.sh"
# shellcheck source=../../lib/guards.sh
source "$TASK_DIR/../../lib/guards.sh"
# shellcheck source=../../lib/mod-layout.sh
source "$TASK_DIR/../../lib/mod-layout.sh"
# shellcheck source=../../lib/update-bridge.sh
source "$TASK_DIR/../../lib/update-bridge.sh"

# Element.latest.json: what the in-game updater reads from the latest
# release. Each archive must hold a complete version folder for it.
# Element.update.json: what 1.x updaters read, always the 2.0.1 bridge.
require_command unzip
version="$(mod_version)"
required_bridge=()
if is_bridge_version "$version"; then
  while IFS= read -r path; do
    required_bridge+=("Element/Runtime/versions/$version/$path")
  done < <(bridge_ipc_paths)
fi
runtime="Element/Runtime/versions/$version"
pairs=()
for platform in $ELEMENT_PACKAGE_PLATFORMS; do
  case "$platform" in
    macos) bundles=Mac ;;
    windows) bundles=Windows ;;
    *) fail "Unknown package platform: $platform" ;;
  esac
  archive="$(package_zip "$platform")"
  require_file "$archive"
  listing="$(unzip -Z1 "$archive")"
  for entry in Element/Info.json "Element/Runtime/launchers/$version/Element.Launcher.dll" \
    Element/Runtime/state.json "$runtime/Info.json" "$runtime/Element.dll" \
    "$runtime/Element.Launcher.dll" "$runtime/Element.Updater.dll" "$runtime/ElementKit.dll" \
    "$runtime/ElementUI.Core.dll" "$runtime/ElementUI.UGUI.dll" \
    "$runtime/Assets/Font/$bundles/elementfont" "$runtime/Assets/Rain/$bundles/elementrain" \
    ${required_bridge[@]+"${required_bridge[@]}"}; do
    grep -Fxq "$entry" <<< "$listing" || fail "$archive is missing $entry."
  done
  pairs+=("$platform=$archive")
done

mkdir -p "$(dirname "$ELEMENT_UPDATE_MANIFEST_PATH")"
node "$ELEMENT_MOD_INFO_TOOL" manifest "$ELEMENT_MOD_INFO" "$ELEMENT_UPDATE_MANIFEST_PATH" "${pairs[@]}"
printf 'Update manifest: %s\n' "$ELEMENT_UPDATE_MANIFEST_PATH"

if is_bridge_version "$version"; then
  cp "$ELEMENT_UPDATE_MANIFEST_PATH" "$ELEMENT_LEGACY_MANIFEST_PATH"
else
  # Later releases hand 1.x the bridge's own manifest, unchanged.
  require_command gh
  bridge="$(mktemp -d)"
  trap 'rm -rf "$bridge"' EXIT
  gh release download "v$ELEMENT_BRIDGE_VERSION" -R KGH1113/Element -p Element.update.json -D "$bridge" \
    || fail "Could not download v$ELEMENT_BRIDGE_VERSION's Element.update.json for 1.x installs."
  [ "$(node -e 'console.log(JSON.parse(require("fs").readFileSync(process.argv[1], "utf8")).version)' "$bridge/Element.update.json")" = "$ELEMENT_BRIDGE_VERSION" ] \
    || fail "v$ELEMENT_BRIDGE_VERSION's Element.update.json does not name $ELEMENT_BRIDGE_VERSION."
  cp "$bridge/Element.update.json" "$ELEMENT_LEGACY_MANIFEST_PATH"
fi
printf '1.x manifest: %s (%s)\n' "$ELEMENT_LEGACY_MANIFEST_PATH" "$ELEMENT_BRIDGE_VERSION"
