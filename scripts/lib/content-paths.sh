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
# The merge gate's own pair (repository-relative, so it never follows the variable): CONTENT_LAYOUT_REL, CONTENT_GATE_BUNDLE_ARG (the bundle folder, or
# the content root when content/layout.json exists) and CONTENT_GATE_LAYOUT_ARGS ((--layout content/layout.json) or ()).
#
# The merge gate's own pair (repository-relative, so it never follows the variable): CONTENT_LAYOUT_REL, CONTENT_GATE_BUNDLE_ARG (the bundle folder, or
# the content root when content/layout.json exists) and CONTENT_GATE_LAYOUT_ARGS ((--layout content/layout.json) or ()).
#
# The content the scripts work on honours VOCATERRA_CONTENT_DIR, as the game's search does (CL11, GameContentPaths.Open): it names the content root
# (a folder with layout.json, or one that holds game-v1) or, as before, the bundle folder (a folder with a manifest.json and no layout.json).
#   CONTENT_ROOT_DIR     the content root: the folder with layout.json, else the parent of the bundle folder
#   CONTENT_LAYOUT       <root>/layout.json when it exists, else empty (the bundle is then the one folder CONTENT_BUNDLE_DIR)
#   CONTENT_LAYOUT_ARGS  (--layout <root>/layout.json) when the file exists, else (): pass it to the content tool's validate, hash, pack, lint and
#                        cefr-check, with CONTENT_BUNDLE_DIR (which is the content root under a layout) as their directory
#   CONTENT_BUNDLE_DIR   the argument that names the bundle to the content tool and the host: the bundle folder, or the content root under a layout
#   CONTENT_LOCALE_LAYOUT, CONTENT_LOCALE_LAYOUT_ARGS, CONTENT_LOCALE_ARG   the same for the locale bundle, whose layout file is locale-layout.json;
#                        CONTENT_LOCALE_ARG is its folder, or the content root under a layout
# and the paths beside the bundle, all in the root:
#   CONTENT_LOCALE_DIR, CONTENT_GRAMMAR_DIR, CONTENT_SCHEMA_DIR, CONTENT_PHRASES_PATH, CONTENT_SPEECH_INDEX_PATH,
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
# The merge gate's pair: the bundle folder, or the content root with --layout when content/layout.json exists (repository-relative, never the variable).
CONTENT_LAYOUT_REL="$CONTENT_ROOT_REL/layout.json"
CONTENT_GATE_BUNDLE_ARG="$CONTENT_BUNDLE_REL"
CONTENT_GATE_LAYOUT_ARGS=()
if [ -f "$CONTENT_LAYOUT_REL" ]; then
  CONTENT_GATE_BUNDLE_ARG="$CONTENT_ROOT_REL"
  CONTENT_GATE_LAYOUT_ARGS=(--layout "$CONTENT_LAYOUT_REL")
fi

CONTENT_ROOT_DIR=""
CONTENT_LAYOUT=""
CONTENT_LAYOUT_ARGS=()
if [ -n "${VOCATERRA_CONTENT_DIR:-}" ]; then
  _given="${VOCATERRA_CONTENT_DIR%/}"
  if [ -f "$_given/layout.json" ]; then
    CONTENT_ROOT_DIR="$_given"
  elif [ ! -f "$_given/manifest.json" ] && [ -f "$_given/game-v1/manifest.json" ]; then
    CONTENT_ROOT_DIR="$_given"
    CONTENT_BUNDLE_DIR="$_given/game-v1"
  else
    CONTENT_BUNDLE_DIR="$_given"
    CONTENT_ROOT_DIR="$(dirname "$_given")"
  fi
else
  CONTENT_BUNDLE_DIR="$CONTENT_BUNDLE_REL"
  if [ -f "$CONTENT_ROOT_REL/layout.json" ]; then
    CONTENT_ROOT_DIR="$CONTENT_ROOT_REL"
  else
    CONTENT_ROOT_DIR="$(dirname "$CONTENT_BUNDLE_DIR")"
  fi
fi
if [ -f "$CONTENT_ROOT_DIR/layout.json" ]; then
  CONTENT_LAYOUT="$CONTENT_ROOT_DIR/layout.json"
  CONTENT_LAYOUT_ARGS=(--layout "$CONTENT_LAYOUT")
  CONTENT_BUNDLE_DIR="$CONTENT_ROOT_DIR"
fi
CONTENT_LOCALE_DIR="$CONTENT_ROOT_DIR/locale"
CONTENT_LOCALE_ARG="$CONTENT_LOCALE_DIR"
CONTENT_LOCALE_LAYOUT=""
CONTENT_LOCALE_LAYOUT_ARGS=()
if [ -f "$CONTENT_ROOT_DIR/locale-layout.json" ]; then
  CONTENT_LOCALE_LAYOUT="$CONTENT_ROOT_DIR/locale-layout.json"
  CONTENT_LOCALE_LAYOUT_ARGS=(--layout "$CONTENT_LOCALE_LAYOUT")
  CONTENT_LOCALE_ARG="$CONTENT_ROOT_DIR"
fi
CONTENT_GRAMMAR_DIR="$CONTENT_ROOT_DIR/grammar"
CONTENT_SCHEMA_DIR="$CONTENT_ROOT_DIR/schema"
CONTENT_PHRASES_PATH="$CONTENT_ROOT_DIR/PHRASES.md"
CONTENT_SPEECH_INDEX_PATH="$CONTENT_ROOT_DIR/speech-index.json"
CONTENT_GRAMMAR_STRINGS_PATH="$CONTENT_GRAMMAR_DIR/$CONTENT_BUNDLE_ID-strings.jsonl"
CONTENT_GRAMMAR_CACHE_PATH="$CONTENT_GRAMMAR_DIR/$CONTENT_BUNDLE_ID-cache.json"
CONTENT_GRAMMAR_WAIVERS_PATH="$CONTENT_GRAMMAR_DIR/$CONTENT_BUNDLE_ID-waivers.json"
