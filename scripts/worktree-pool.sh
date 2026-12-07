#!/usr/bin/env bash
# Reusable pool of persistent git worktrees so milestones keep warm Release bin/ and obj/ caches
# instead of paying 45-60 s cold builds and 3.5 GB disk churn per milestone.
#
# Usage:
#   scripts/worktree-pool.sh acquire <branch> [base] [--no-fetch]
#   scripts/worktree-pool.sh release <slot-name|path> [--force]
#   scripts/worktree-pool.sh status
#
# Slots live under .claude/worktrees/slot-1 .. slot-N (VOCATERRA_WORKTREE_SLOTS, default 4).
# acquire prints the acquired worktree's absolute path on stdout (messages go to stderr).
set -euo pipefail

ROOT="$(git rev-parse --show-toplevel)"
# Resolve the main repository root even when invoked from inside a worktree.
COMMON_GIT_DIR="$(git rev-parse --git-common-dir)"
if [ "$COMMON_GIT_DIR" != ".git" ]; then
  ROOT="$(cd "$(dirname "$COMMON_GIT_DIR")" && pwd)"
fi
POOL_DIR="$ROOT/.claude/worktrees"
SLOTS="${VOCATERRA_WORKTREE_SLOTS:-4}"

usage() {
  cat >&2 <<'EOF'
usage:
  scripts/worktree-pool.sh acquire <branch> [base] [--no-fetch]
  scripts/worktree-pool.sh release <slot-name|path> [--force]
  scripts/worktree-pool.sh status
EOF
  exit 2
}

[ "$#" -ge 1 ] || usage
cmd="$1"; shift

marker_file() { echo "$1/.worktree-pool-owner"; }

cmd_status() {
  mkdir -p "$POOL_DIR"
  printf '%-8s %-8s %-32s %s\n' "SLOT" "STATE" "BRANCH" "PATH"
  for i in $(seq 1 "$SLOTS"); do
    local dir="$POOL_DIR/slot-$i"
    if [ ! -d "$dir" ]; then
      printf '%-8s %-8s %-32s %s\n' "slot-$i" "uninit" "-" "$dir"
      continue
    fi
    local branch state
    branch="$(git -C "$dir" branch --show-current 2>/dev/null || echo "(detached)")"
    [ -n "$branch" ] || branch="(detached)"
    if [ -f "$(marker_file "$dir")" ]; then
      state="busy"
    else
      state="free"
    fi
    printf '%-8s %-8s %-32s %s\n' "slot-$i" "$state" "$branch" "$dir"
  done
}

cmd_acquire() {
  local branch="" base="HEAD" do_fetch=1
  while [ "$#" -gt 0 ]; do
    case "$1" in
      --no-fetch) do_fetch=0 ;;
      -h|--help) usage ;;
      *)
        if [ -z "$branch" ]; then branch="$1"
        elif [ "$base" = "HEAD" ]; then base="$1"
        else echo "worktree-pool.sh: unexpected argument '$1'" >&2; usage
        fi
        ;;
    esac
    shift
  done
  [ -n "$branch" ] || { echo "worktree-pool.sh: acquire needs <branch>" >&2; usage; }

  mkdir -p "$POOL_DIR"
  if [ "$do_fetch" -eq 1 ]; then
    git -C "$ROOT" fetch origin --quiet 2>/dev/null || true
  fi

  local chosen=""
  for i in $(seq 1 "$SLOTS"); do
    local dir="$POOL_DIR/slot-$i"
    if [ -d "$dir" ] && [ ! -f "$(marker_file "$dir")" ]; then
      chosen="$dir"
      break
    fi
  done

  if [ -z "$chosen" ]; then
    for i in $(seq 1 "$SLOTS"); do
      local dir="$POOL_DIR/slot-$i"
      if [ ! -d "$dir" ]; then
        chosen="$dir"
        echo "worktree-pool.sh: initializing $chosen" >&2
        git -C "$ROOT" worktree add --detach "$chosen" "$base" >/dev/null
        break
      fi
    done
  fi

  if [ -z "$chosen" ]; then
    echo "worktree-pool.sh: all $SLOTS pool slots are busy (release one or raise VOCATERRA_WORKTREE_SLOTS)" >&2
    exit 1
  fi

  # Reset tracked files and untracked source files while preserving warm bin/ and obj/ caches.
  git -C "$chosen" reset --hard --quiet
  git -C "$chosen" checkout -B "$branch" "$base" --quiet
  git -C "$chosen" clean -fd --quiet -e 'bin/' -e 'obj/' -e '.claude/' -e '.worktree-pool-owner'
  printf 'branch=%s\nbase=%s\nacquired=%s\n' "$branch" "$base" "$(date -u +%Y-%m-%dT%H:%M:%SZ)" > "$(marker_file "$chosen")"
  echo "$chosen"
}

cmd_release() {
  local target="" force=0
  while [ "$#" -gt 0 ]; do
    case "$1" in
      --force) force=1 ;;
      -h|--help) usage ;;
      *) target="$1" ;;
    esac
    shift
  done
  [ -n "$target" ] || { echo "worktree-pool.sh: release needs <slot-name|path>" >&2; usage; }

  local dir="$target"
  if [ ! -d "$dir" ] && [ -d "$POOL_DIR/$target" ]; then
    dir="$POOL_DIR/$target"
  fi
  [ -d "$dir" ] || { echo "worktree-pool.sh: slot not found: $target" >&2; exit 1; }

  if [ "$force" -eq 0 ] && [ -n "$(git -C "$dir" status --porcelain --untracked-files=no)" ]; then
    echo "worktree-pool.sh: $dir has uncommitted tracked changes (commit or pass --force)" >&2
    exit 1
  fi

  if [ "$force" -eq 1 ]; then
    git -C "$dir" reset --hard --quiet
  fi
  # Detach so the milestone branch can be deleted cleanly without blocking on worktree checkout.
  git -C "$dir" checkout --detach HEAD --quiet
  git -C "$dir" clean -fd --quiet -e 'bin/' -e 'obj/' -e '.claude/' -e '.worktree-pool-owner'
  rm -f "$(marker_file "$dir")"
  echo "worktree-pool.sh: released $dir (bin/ and obj/ kept warm)" >&2
}

case "$cmd" in
  status) cmd_status ;;
  acquire) cmd_acquire "$@" ;;
  release) cmd_release "$@" ;;
  -h|--help) usage ;;
  *) echo "worktree-pool.sh: unknown command '$cmd'" >&2; usage ;;
esac
