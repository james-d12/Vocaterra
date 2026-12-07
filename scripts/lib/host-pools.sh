#!/usr/bin/env bash
# The dialogue pools the host says and no agent names (CL09), as the --host-pools list of the content lint (a comma list of exact ids and
# trailing-* prefixes): the lint does not report them as unreachable. Under the naming convention <owner>.<name> they are
#   guide.*            the guide's dotted pools, the ones its code says (point, craft, find, review, ...),
#   <lesson id>.*      every lesson's own pools (the lines its steps say), one prefix per lesson of game/lessons.json,
#   <npc id>.class_offer  the offer of each NPC's class (the host says it when a class is on offer),
#   <npc id>.lesson_*     an NPC's teaching lines no lesson step names (a procedure's, the review's), the host says them.
# A new lesson or NPC needs no edit here. Usage: scripts/lib/host-pools.sh [bundle folder]   (default content/game-v1, or $VOCATERRA_CONTENT_DIR's bundle)
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
BUNDLE="${1:-}"
if [ -z "$BUNDLE" ]; then
  # shellcheck source=content-paths.sh
  source "$ROOT/scripts/lib/content-paths.sh"
  BUNDLE="${CONTENT_BUNDLE_DIR:-content/game-v1}"
  case "$BUNDLE" in /*) ;; *) BUNDLE="$ROOT/$BUNDLE" ;; esac
fi
python3 - "$BUNDLE" <<'PY'
import json, os, sys
bundle = sys.argv[1]
def ids(path, key):
    try:
        with open(os.path.join(bundle, path), encoding="utf-8") as handle:
            return json.load(handle)[key]
    except FileNotFoundError:
        return []
patterns = ["guide.*"]
patterns += [lesson + ".*" for lesson in ids("game/lessons.json", "lessons")]
patterns += [npc + ".class_offer" for npc in ids("game/npcs.json", "npcs")]
patterns += [npc + ".lesson_*" for npc in ids("game/npcs.json", "npcs")]
print(",".join(patterns))
PY
