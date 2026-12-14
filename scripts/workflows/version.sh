#!/usr/bin/env bash
set -euo pipefail

WORKFLOW_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
SCRIPTS_DIR="$(cd "$WORKFLOW_DIR/.." && pwd)"

if [ -n "${1:-}" ]; then
  exec node "$SCRIPTS_DIR/tasks/version/version.mjs" set "$1"
fi
exec node "$SCRIPTS_DIR/tasks/version/version.mjs" check
