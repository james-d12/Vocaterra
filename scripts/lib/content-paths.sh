# The game's content paths, for the scripts (CL01, docs/game/content-layers-plan.md). Sourced, never run:
#   source "$ROOT/scripts/lib/content-paths.sh"      (ROOT is the repository root; the caller has cd'd there)
# It is the shell's counterpart of Vocaterra.Game.Core's GameContentPaths: the layout's names are written here and there, and the move of
# the layout (CL12) changes these lines. Sourcing it writes nothing.
#
# Repository-relative (fixed; the merge gate uses these, so it never follows an environment variable):
#   CONTENT_ROOT_REL, CONTENT_BUNDLE_REL (content/game-v1), CONTENT_BUNDLE_ID (game-v1), CONTENT_LOCALE_REL, CONTENT_GRAMMAR_REL,
#   CONTENT_SCHEMA_REL, CONTENT_PHRASES_REL, CONTENT_SPEECH_INDEX_REL, CONTENT_GRAMMAR_STRINGS_REL, CONTENT_GRAMMAR_CACHE_REL,
#   CONTENT_GRAMMAR_WAIVERS_REL.
#
# The bundle the scripts work on honours VOCATERRA_CONTENT_DIR, as the game's search does: CONTENT_BUNDLE_DIR is that folder when the
# variable is set, else CONTENT_BUNDLE_REL. The paths beside it (CONTENT_ROOT_DIR is its parent) follow it:
#   CONTENT_ROOT_DIR, CONTENT_LOCALE_DIR, CONTENT_GRAMMAR_DIR, CONTENT_SCHEMA_DIR, CONTENT_PHRASES_PATH, CONTENT_SPEECH_INDEX_PATH,
#   CONTENT_GRAMMAR_STRINGS_PATH, CONTENT_GRAMMAR_CACHE_PATH, CONTENT_GRAMMAR_WAIVERS_PATH.
CONTENT_ROOT_REL="content"
CONTENT_BUNDLE_REL="content/game-v1"
CONTENT_BUNDLE_ID="game-v1"
CONTENT_LOCALE_REL="content/locale"
CONTENT_GRAMMAR_REL="content/grammar"
CONTENT_SCHEMA_REL="content/schema"
CONTENT_PHRASES_REL="content/PHRASES.md"
CONTENT_SPEECH_INDEX_REL="content/speech-index.json"
CONTENT_GRAMMAR_STRINGS_REL="$CONTENT_GRAMMAR_REL/$CONTENT_BUNDLE_ID-strings.jsonl"
CONTENT_GRAMMAR_CACHE_REL="$CONTENT_GRAMMAR_REL/$CONTENT_BUNDLE_ID-cache.json"
CONTENT_GRAMMAR_WAIVERS_REL="$CONTENT_GRAMMAR_REL/$CONTENT_BUNDLE_ID-waivers.json"

CONTENT_BUNDLE_DIR="${VOCATERRA_CONTENT_DIR:-$CONTENT_BUNDLE_REL}"
CONTENT_ROOT_DIR="$(dirname "$CONTENT_BUNDLE_DIR")"
CONTENT_LOCALE_DIR="$CONTENT_ROOT_DIR/locale"
CONTENT_GRAMMAR_DIR="$CONTENT_ROOT_DIR/grammar"
CONTENT_SCHEMA_DIR="$CONTENT_ROOT_DIR/schema"
CONTENT_PHRASES_PATH="$CONTENT_ROOT_DIR/PHRASES.md"
CONTENT_SPEECH_INDEX_PATH="$CONTENT_ROOT_DIR/speech-index.json"
CONTENT_GRAMMAR_STRINGS_PATH="$CONTENT_GRAMMAR_DIR/$CONTENT_BUNDLE_ID-strings.jsonl"
CONTENT_GRAMMAR_CACHE_PATH="$CONTENT_GRAMMAR_DIR/$CONTENT_BUNDLE_ID-cache.json"
CONTENT_GRAMMAR_WAIVERS_PATH="$CONTENT_GRAMMAR_DIR/$CONTENT_BUNDLE_ID-waivers.json"
