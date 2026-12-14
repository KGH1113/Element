#!/usr/bin/env bash
set -euo pipefail

TASK_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=../../lib/context.sh
source "$TASK_DIR/../../lib/context.sh"
# shellcheck source=../../lib/guards.sh
source "$TASK_DIR/../../lib/guards.sh"
# shellcheck source=../../lib/mod-layout.sh
source "$TASK_DIR/../../lib/mod-layout.sh"

assert_non_root_path "$ELEMENT_INSTALL_PATH"
mkdir -p "$ELEMENT_INSTALL_PATH"
runtime="$(mod_runtime_dir "$ELEMENT_INSTALL_PATH")"

if [ "${1:-}" = "--runtime-only" ]; then
  require_dir "$runtime"
  copy_runtime_payload "$runtime"
  printf 'Updated runtime at %s (restart the game to load it)\n' "$runtime"
  exit 0
fi

# A local build never replaces itself with a release. Set
# ELEMENT_INSTALL_UPDATABLE=1 to try the updater on this install.
development=development
if [ "${ELEMENT_INSTALL_UPDATABLE:-0}" = "1" ]; then
  development=""
fi
remove_legacy_payload "$ELEMENT_INSTALL_PATH"
remove_other_versions "$ELEMENT_INSTALL_PATH"
stage_mod "$ELEMENT_INSTALL_PATH" local "" "$development"
copy_debug_symbols "$runtime"

printf 'Installed %s to %s\n' "$(mod_version)" "$ELEMENT_INSTALL_PATH"
