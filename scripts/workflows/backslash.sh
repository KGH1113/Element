#!/usr/bin/env bash
set -euo pipefail

WORKFLOW_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=../lib/context.sh
source "$WORKFLOW_DIR/../lib/context.sh"
# shellcheck source=../lib/logging.sh
source "$WORKFLOW_DIR/../lib/logging.sh"

action="${1:-check}"
if [[ "$#" -gt 1 || ( "$action" != check && "$action" != install ) ]]; then
  echo 'Usage: ./scripts/run.sh backslash [check|install]' >&2
  exit 2
fi
if [[ "$ELEMENT_PLATFORM" != Darwin ]]; then
  echo 'Mac Backslash Fix requires macOS for its input checks.' >&2
  exit 1
fi

mod=MacBackslashFix
project="$ELEMENT_PROJECT_ROOT/$mod"
build="$ELEMENT_PROJECT_ROOT/build"
tests="$project/Tests/bin/Release/netstandard2.1"
run_task "Build $mod and its tests" "$DOTNET_EXE" build "$project/Tests/$mod.Tests.csproj" \
  --configuration Release --nologo \
  -p:AdofaiManaged="$ADOFAI_MANAGED" \
  -p:UnityModManagerDll="$UNITY_MOD_MANAGER_DLL" \
  -p:HarmonyDll="$HARMONY_DLL"

# Use a separate editor project so ADOFAI's Assembly-CSharp can load by its own name.
fixture="$build/$mod.Unity"
mkdir -p "$fixture/Assets/Editor" "$fixture/Packages" "$fixture/ProjectSettings"
install -m 644 "$project/Tests/Editor/BackslashTestRunner.cs" "$fixture/Assets/Editor/"
install -m 644 "$project/Tests/manifest.json" "$fixture/Packages/"
install -m 644 "$ELEMENT_UNITY_PROJECT/ProjectSettings/ProjectVersion.txt" "$fixture/ProjectSettings/"
log="$fixture/editor.log"
if ! run_task "Test $mod with ADOFAI" env BACKSLASH_TESTS="$tests" \
  "$UNITY_EXE" -batchmode -nographics -quit -projectPath "$fixture" \
  -executeMethod BackslashTestRunner.Run -logFile "$log" || ! grep -q '^BACKSLASH_TESTS_OK' "$log"; then
  tail -80 "$log" >&2
  exit 1
fi
grep 'Mac Backslash Fix: .* checks passed' "$log"

mkdir -p "$build/$mod"
install -m 644 "$tests/$mod.dll" "$tests/Info.json" "$build/$mod/"
(
  cd "$build"
  run_task "Package $mod" zip -q -X -FS "$mod-macos.zip" "$mod/Info.json" "$mod/$mod.dll"
  unzip -tq "$mod-macos.zip"
  for payload in "$mod/Info.json" "$mod/$mod.dll"; do
    unzip -p "$mod-macos.zip" "$payload" | cmp - "$payload"
  done
)

if [[ "$action" == install ]]; then
  destination="$ADOFAI_MODS_DIR/$mod"
  mkdir -p "$destination"
  run_task "Install $mod" install -m 644 "$build/$mod/Info.json" "$build/$mod/$mod.dll" "$destination/"
  cmp "$build/$mod/$mod.dll" "$destination/$mod.dll"
  cmp "$build/$mod/Info.json" "$destination/Info.json"
fi
