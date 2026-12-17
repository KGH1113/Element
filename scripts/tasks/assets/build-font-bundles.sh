#!/usr/bin/env bash
set -euo pipefail

TASK_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=../../lib/context.sh
source "$TASK_DIR/../../lib/context.sh"
# shellcheck source=../../lib/guards.sh
source "$TASK_DIR/../../lib/guards.sh"

require_file "$UNITY_EXE"
require_dir "$ELEMENT_UNITY_PROJECT"
require_file "$ELEMENT_UNITY_PROJECT/Assets/Editor/FontBundleBuilder.cs"
if [ "${1:-font}" = rain ]; then
  require_file "$ELEMENT_UNITY_PROJECT/Assets/KeyViewerRain.shader"
  method=BuildRain
else
  require_file "$ELEMENT_UNITY_PROJECT/Assets/Font/MAPLESTORY_OTF_BOLD.OTF"
  require_file "$ELEMENT_UNITY_PROJECT/Assets/Editor/FontAssetGenerator.cs"
  method=BuildAll
fi

"$UNITY_EXE" \
  -batchmode \
  -quit \
  -projectPath "$ELEMENT_UNITY_PROJECT" \
  -executeMethod "Element.Editor.FontBundleBuilder.$method" \
  -logFile -
