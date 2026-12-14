#!/usr/bin/env bash
set -euo pipefail

WORKFLOW_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
SCRIPTS_DIR="$(cd "$WORKFLOW_DIR/.." && pwd)"
TASKS_DIR="$SCRIPTS_DIR/tasks"
# shellcheck source=../lib/context.sh
source "$SCRIPTS_DIR/lib/context.sh"
# shellcheck source=../lib/logging.sh
source "$SCRIPTS_DIR/lib/logging.sh"

run_task "Check main and the version" "$TASKS_DIR/release/preflight.sh"
run_task "Run C# tests" "$TASKS_DIR/test/csharp.sh"
run_task "Package the mod" "$WORKFLOW_DIR/package.sh"
run_task "Publish the release" "$TASKS_DIR/release/publish.sh" "${1:-}"
