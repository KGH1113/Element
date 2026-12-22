#!/usr/bin/env bash
# Builds and tests the mod before a push that changes it. The mod compiles
# against the game's assemblies, which cannot be published, so this local hook
# stands in for CI. Skip it once with `git push --no-verify`.
set -euo pipefail

TASK_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT="$(cd "$TASK_DIR/../../.." && pwd)"
ZERO=0000000000000000000000000000000000000000
MOD_PATHS='^(Element/|ElementKit/|Element\.(Tests|Launcher|Updater)/|Element\.Unity/Assets/|native/|scripts/|vendor/elementui/)'

changed_files() {
  local local_sha="$1" remote_sha="$2" base
  if [ "$remote_sha" != "$ZERO" ] && git cat-file -e "$remote_sha" 2>/dev/null; then
    git diff --name-only "$remote_sha" "$local_sha"
    return
  fi
  # A new branch: compare with where it left main, or check everything.
  base="$(git merge-base "$local_sha" origin/main 2>/dev/null || true)"
  if [ -n "$base" ]; then
    git diff --name-only "$base" "$local_sha"
  else
    printf 'Element/\n'
  fi
}

# pushed_commits <local sha> <remote sha>: the commits this push sends.
pushed_commits() {
  local local_sha="$1" remote_sha="$2"
  if [ "$remote_sha" != "$ZERO" ] && git cat-file -e "$remote_sha" 2>/dev/null; then
    git rev-list "$remote_sha..$local_sha"
  else
    git rev-list "$local_sha" --not --remotes=origin
  fi
}

needs_check=false
while read -r _local_ref local_sha _remote_ref remote_sha; do
  [ "$local_sha" = "$ZERO" ] && continue
  # Commits are the author's alone: no AI co-author trailers reach the remote.
  credited="$(pushed_commits "$local_sha" "$remote_sha" | while read -r commit; do
    git log -1 --format='%(trailers:key=Co-authored-by,valueonly)' "$commit" \
      | grep -Eiq 'claude|anthropic' && git log -1 --format='%h %s' "$commit"
  done || true)"
  if [ -n "$credited" ]; then
    printf 'pre-push: these commits credit an AI co-author; reword them first:\n%s\n' "$credited" >&2
    exit 1
  fi
  # No -q: grep would stop at the first match, git would die of the closed pipe,
  # and pipefail would turn a large push into "nothing changed".
  if changed_files "$local_sha" "$remote_sha" | grep -E "$MOD_PATHS" >/dev/null; then
    needs_check=true
  fi
done

if [ "$needs_check" = true ]; then
  printf 'pre-push: the mod changed; running ./scripts/run.sh mod-check\n'
  "$ROOT/scripts/run.sh" mod-check
fi
