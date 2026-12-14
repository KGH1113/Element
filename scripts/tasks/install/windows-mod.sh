#!/usr/bin/env bash
set -euo pipefail

TASK_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=../../lib/mod-layout.sh
source "$TASK_DIR/../../lib/mod-layout.sh"
require_command zip
output="$ELEMENT_PROJECT_ROOT/build/Element-windows-install.zip"

stage="$(mktemp -d)"
trap 'rm -rf "$stage"' EXIT
mod="$stage/Element"
# A test build: marked as development, so it never replaces itself with a release.
stage_mod "$mod" windows "" development
cp "$ELEMENT_PROJECT_ROOT/scripts/tasks/install/windows-mod.ps1" "$stage/Install.ps1"

mkdir -p "$(dirname "$output")"
rm -f "$output"
(cd "$stage" && zip -qr "$output" Install.ps1 Element)
cat <<DONE
Made $output
On the Windows PC, close ADOFAI, unzip it and run in that folder:
  powershell -ExecutionPolicy Bypass -File .\\Install.ps1
DONE
