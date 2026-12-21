#!/usr/bin/env bash
# The bridge from 1.x (docs/features/auto-update.md, "1.x에서 올 때").
#
# The updaters of 1.0.0 through 1.6.0 read Element.update.json from the latest
# release and refuse a version folder without the AdofaiIpc bundle, which 2.0
# no longer has. 2.0.1 is their bridge: only its packages carry that bundle,
# and every later release publishes 2.0.1's Element.update.json again. So a
# 1.x install lands on 2.0.1, whose updater reads Element.latest.json and moves
# on to the real latest release.

if [ "${ELEMENT_UPDATE_BRIDGE_LOADED:-0}" = "1" ]; then
  return 0
fi
ELEMENT_UPDATE_BRIDGE_LOADED=1

# shellcheck source=context.sh
source "${BASH_SOURCE[0]%/*}/context.sh"
# shellcheck source=guards.sh
source "${BASH_SOURCE[0]%/*}/guards.sh"

ELEMENT_BRIDGE_VERSION="2.0.1"
# The bundle as 1.6.0 shipped it, checked file by file.
ELEMENT_BRIDGE_IPC_RELEASE="v1.6.0"
ELEMENT_BRIDGE_IPC_FILES=(
  "99954d4ba17ccd41aad371bb5357de331831cf8499d550d9ec6bd2b124cefcfc AdofaiIpc.Contracts.dll"
  "bc50e4ebfc4522fe07cff185ea60c19e0927ab725383098d7cb1dafb1fa954cf AdofaiIpc.Loader.dll"
  "40c78b7c6a09d681536f315e38965442b020c8ed7b442726e77b0f36bcc4b866 ipc/AdofaiIpc.Runtime.dll"
  "fbf4b4cc4b0cdaba7b96340019861dda374a92de9c058fa839674a6b28e54f13 ipc/manifest.json"
  "257454d675b9c85eb92e8d1fc3fbc92839455ba2fb4b737f86c39a1763640f7f Notices/AdofaiIpc-LICENSE"
)
ELEMENT_BRIDGE_CACHE="$ELEMENT_PROJECT_ROOT/build/bridge-ipc"

# is_bridge_version <version>
is_bridge_version() {
  [ "$1" = "$ELEMENT_BRIDGE_VERSION" ]
}

# bridge_ipc_paths: the bundle's paths inside a version folder, one a line.
bridge_ipc_paths() {
  local entry
  for entry in "${ELEMENT_BRIDGE_IPC_FILES[@]}"; do
    printf '%s\n' "${entry#* }"
  done
}

# add_bridge_ipc <version folder>: copies 1.6.0's AdofaiIpc bundle into it.
add_bridge_ipc() {
  local runtime="$1" entry hash path source
  local from="Element/Runtime/versions/${ELEMENT_BRIDGE_IPC_RELEASE#v}"
  require_command gh
  require_command unzip
  if [ ! -f "$ELEMENT_BRIDGE_CACHE/$from/AdofaiIpc.Contracts.dll" ]; then
    mkdir -p "$ELEMENT_BRIDGE_CACHE"
    gh release download "$ELEMENT_BRIDGE_IPC_RELEASE" -R KGH1113/Element -p Element-windows.zip \
      -D "$ELEMENT_BRIDGE_CACHE" --clobber \
      || fail "Could not download $ELEMENT_BRIDGE_IPC_RELEASE's package for the 1.x bridge."
    unzip -qo "$ELEMENT_BRIDGE_CACHE/Element-windows.zip" "$from/*" -d "$ELEMENT_BRIDGE_CACHE"
  fi
  for entry in "${ELEMENT_BRIDGE_IPC_FILES[@]}"; do
    hash="${entry%% *}"
    path="${entry#* }"
    source="$ELEMENT_BRIDGE_CACHE/$from/$path"
    require_file "$source"
    [ "$(shasum -a 256 "$source" | cut -d' ' -f1)" = "$hash" ] \
      || fail "$path from $ELEMENT_BRIDGE_IPC_RELEASE does not match the bridge's checksum. Delete $ELEMENT_BRIDGE_CACHE and retry."
    mkdir -p "$(dirname "$runtime/$path")"
    cp "$source" "$runtime/$path"
  done
}
