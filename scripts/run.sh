#!/usr/bin/env bash
set -euo pipefail

# The one entry for builds, checks, installs and releases. Every command takes
# the same path:
#   run.sh                 picks the workflow of the command
#   workflows/<command>.sh the steps of that command, in order
#   tasks/<verb>/<thing>   one job each: build, test, validate, install, package,
#                          release, sync, version, assets (a step may also be one
#                          npm, cargo or dotnet tool command)
#   lib/                   helpers the tasks share
SCRIPTS_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
WORKFLOWS_DIR="$SCRIPTS_DIR/workflows"

usage() {
  cat <<'USAGE'
Usage: ./scripts/run.sh <command>

Commands:
  assets      Build Windows, Linux, and macOS AssetBundles [font|rain]
  backslash [check|install]  Build, test and package the standalone Mac Backslash Fix mod
  build       Build the mod and its native libraries, test, and install it all
  mod-check   Build and test the mod without installing
  structure-check  Check that layers, file roles and folders follow docs/plans/data-flow-plan.md
  texts-check  Check Element/Locales: both languages, the wording rules, no text left in the code
  ui-check    Render and verify the settings UI in the Unity editor without opening the game
  windows-install  Make build/Element-windows-install.zip; run its Install.ps1 on the Windows PC (game closed)
  install     Install the already verified mod payload
  package     Build the macOS and Windows release packages and their update manifest
  version [x.y.z]  Check or set the mod version
  release [--yes]  On main: build the mod, package and publish (docs/process/releasing.md)
  check       Validate all shell scripts
  hooks       Run mod-check before pushes that change the mod (local CI)
  elementui-sync <repository>  Pin ElementUI (the UI library Element's screens use) from a committed checkout
  mod-format [files...]  Format the C# files you changed (or the given ones)
  help        Show this help
USAGE
}

command_name="${1:-help}"
case "$command_name" in
  help | -h | --help)
    usage
    ;;
  assets | backslash | build | mod-check | ui-check | windows-install | \
    install | package | version | release | check | hooks | mod-format | structure-check | texts-check)
    exec "$WORKFLOWS_DIR/$command_name.sh" "${@:2}"
    ;;
  elementui-sync)
    exec node "$SCRIPTS_DIR/tasks/sync/elementui.mjs" "${@:2}"
    ;;
  *)
    printf 'Unknown command: %s\n\n' "$command_name" >&2
    usage >&2
    exit 2
    ;;
esac
