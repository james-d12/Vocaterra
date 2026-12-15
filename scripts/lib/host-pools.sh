#!/usr/bin/env bash
# The dialogue pools the host says and no agent names (CL09), as the --host-pools list of the content lint (a comma list of exact ids and
# trailing-* prefixes): the lint does not report them as unreachable. Under the naming convention <owner>.<name> they are
#   guide.*            the guide's dotted pools, the ones its code says (point, craft, find, review, ...),
#   diary.*            the diary's replies and asides (DY03): the game says them, no agent names them,
#   <lesson id>.*      every lesson's own pools (the lines its steps say), one prefix per lesson of game/lessons.json,
#   <npc id>.class_offer  the offer of each NPC's class (the host says it when a class is on offer),
#   <npc id>.lesson_*     an NPC's teaching lines no lesson step names (a procedure's, the review's), the host says them.
# A new lesson or NPC needs no edit here.
#
# Usage: scripts/lib/host-pools.sh <bundle folder>
#   The caller names the bundle it lints (CL25): the merge gate, scripts/content.sh and CI pass theirs, so the pools are the ones of the bundle checked.
#   A relative folder is taken from the repository root. A folder with no manifest.json (or that does not exist) is an error: exit 1, message on stderr.
#   With no argument, the bundle is $CONTENT_BUNDLE_DIR (scripts/lib/content-paths.sh: $VOCATERRA_CONTENT_DIR, else content/game-v1).
#   The optional files are game/lessons.json and game/npcs.json: a bundle without one contributes nothing from it. Under a layout (content/layout.json,
#   CL10/CL11) the lessons and NPC folders may sit elsewhere; this script reads them in the bundle folder only and does not follow a layout (CL25: not built).
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
BUNDLE="${1:-}"
if [ -z "$BUNDLE" ]; then
  # shellcheck source=content-paths.sh
  source "$ROOT/scripts/lib/content-paths.sh"
  BUNDLE="${CONTENT_BUNDLE_DIR:-content/game-v1}"
fi
case "$BUNDLE" in /*) ;; *) BUNDLE="$ROOT/$BUNDLE" ;; esac
if [ ! -f "$BUNDLE/manifest.json" ]; then
  echo "scripts/lib/host-pools.sh: '$BUNDLE' is not a bundle folder (no manifest.json, or no such folder)" >&2
  exit 1
fi
python3 - "$BUNDLE" <<'PY'
import json, os, sys
bundle = sys.argv[1]
def ids(path, key):
    # game/lessons.json and game/npcs.json are optional: a missing file is an empty contribution; a file that is there must parse.
    try:
        with open(os.path.join(bundle, path), encoding="utf-8") as handle:
            return json.load(handle)[key]
    except FileNotFoundError:
        return []
patterns = ["guide.*", "diary.*"]
patterns += [lesson + ".*" for lesson in ids("game/lessons.json", "lessons")]
patterns += [npc + ".class_offer" for npc in ids("game/npcs.json", "npcs")]
patterns += [npc + ".lesson_*" for npc in ids("game/npcs.json", "npcs")]
print(",".join(patterns))
PY
