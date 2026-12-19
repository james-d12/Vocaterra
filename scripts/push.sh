#!/usr/bin/env bash
# Verify the current feature branch with CI's formatter before pushing it to origin.
set -euo pipefail
cd "$(dirname "$0")/.."

if [[ $# != 1 || $1 == main || $1 != "$(git branch --show-current)" || -z $1 ]]; then
  echo "Usage: scripts/push.sh <current-feature-branch> (never main)" >&2
  exit 2
fi
branch=$1
commit=$(git rev-parse HEAD)

# dotnet format reads the working tree. An uncommitted fix could hide a CI failure.
check_inputs() {
  local changes
  changes=$(git status --porcelain --untracked-files=all -- '*.cs' '*.csproj' '*.sln' '*.props' '*.targets' '.editorconfig' 'global.json')
  if [[ -n $changes ]]; then
    echo "Formatting inputs differ from the commit being pushed:" >&2
    echo "$changes" >&2
    exit 1
  fi
}

check_inputs
scripts/limited.sh dotnet restore Vocaterra.sln -m:4
scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes --no-restore
check_inputs
if [[ $(git rev-parse HEAD) != "$commit" || $(git branch --show-current) != "$branch" ]]; then
  echo "The checkout changed during verification. Run the check again." >&2
  exit 1
fi

git push --set-upstream origin "refs/heads/$branch:refs/heads/$branch"
