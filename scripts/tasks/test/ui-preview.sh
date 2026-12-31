#!/usr/bin/env bash
set -euo pipefail
TASK_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "$TASK_DIR/../../lib/context.sh"
fixture="$ELEMENT_UNITY_PROJECT/Assets/GeneratedSettingsPreview"
if [[ -e "$fixture" ]]; then
  printf 'A UI preview fixture already exists: %s\n' "$fixture" >&2
  exit 1
fi
# TextMesh Pro writes the glyphs it drew into its fallback font asset; the
# committed one comes back afterwards. Switching AA during rain checks also
# makes Unity reserialize the quality settings. Unity's C# project files are not
# committed, so it may rewrite them freely.
fallback="$ELEMENT_UNITY_PROJECT/Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset"
quality="$ELEMENT_UNITY_PROJECT/ProjectSettings/QualitySettings.asset"
backup="$(mktemp -d "${TMPDIR:-/tmp}/element-ui-preview.XXXXXX")"
cp -p "$fallback" "$backup/font"
cp -p "$quality" "$backup/quality"
cleanup() {
  rm -rf "$fixture" "$fixture.meta"
  cp -p "$backup/font" "$fallback"
  cp -p "$backup/quality" "$quality"
  rm -f "$backup/font" "$backup/quality"
  rmdir "$backup"
}
trap cleanup EXIT
mkdir -p "$fixture/Editor" "$ELEMENT_PROJECT_ROOT/build/ui-preview"
node "$TASK_DIR/../../ui-preview/prepare.mjs" "$ELEMENT_PROJECT_ROOT" "$fixture"
preview=(-quit -executeMethod Element.Editor.SettingsPreview.RenderAll)
# Entering Play Mode reloads the domain. The play check closes Unity after
# the reload, once the game's actual TMP caret has been tested.
if [[ "${UI_PREVIEW_ONLY:-}" == keyviewer-play ]]; then
  preview=(-executeMethod Element.Editor.SettingsPreview.StartPlayCheck)
fi
"$UNITY_EXE" -batchmode -projectPath "$ELEMENT_UNITY_PROJECT" "${preview[@]}" \
  -logFile "$ELEMENT_PROJECT_ROOT/build/ui-preview/editor.log"
printf 'UI checks and screenshots: %s/build/ui-preview\n' "$ELEMENT_PROJECT_ROOT"
