#!/usr/bin/env bash
set -euo pipefail

WORKFLOW_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
SCRIPTS_DIR="$(cd "$WORKFLOW_DIR/.." && pwd)"
# shellcheck source=../lib/logging.sh
source "$SCRIPTS_DIR/lib/logging.sh"

run_task "Check the rules of the locale files" node --test --test-reporter=dot "$SCRIPTS_DIR/tasks/generate/strings.test.mjs"
run_task "Check the texts and how the code uses them" node "$SCRIPTS_DIR/tasks/validate/strings.mjs" "$SCRIPTS_DIR/.."
