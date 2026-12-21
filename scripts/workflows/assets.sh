#!/usr/bin/env bash
set -euo pipefail

WORKFLOW_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
SCRIPTS_DIR="$(cd "$WORKFLOW_DIR/.." && pwd)"
# shellcheck source=../lib/logging.sh
source "$SCRIPTS_DIR/lib/logging.sh"

case "${1:-all}" in
  font | rain | all) ;;
  *) echo "Usage: ./scripts/run.sh assets [font|rain]" >&2; exit 2 ;;
esac
for kind in font rain; do
  if [ "${1:-all}" = all ] || [ "$1" = "$kind" ]; then
    run_task "Build $kind AssetBundles" "$SCRIPTS_DIR/tasks/assets/build-font-bundles.sh" "$kind"
  fi
done
