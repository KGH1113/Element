#!/usr/bin/env bash
set -euo pipefail

WORKFLOW_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
"$WORKFLOW_DIR/mod-check.sh"
"$WORKFLOW_DIR/install.sh"
