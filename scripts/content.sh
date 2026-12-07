#!/usr/bin/env bash
# Runs the language core's content tool (vocaterra-content, the Vocaterra.Nlp.ContentBuilder project under tools/) on a game content
# bundle. `validate` checks every file's hash and the cross-references; `hash` rewrites manifest.json from the files on disk, which is the
# step after any edit to a bundle. `cefr-check`, `lint`, `pack` and `verify-pack` are passed through as well (docs/nlp/tools.md).
#
# `grammar` runs the core's grammar check (docs/nlp/api.md, "Grammar check the strings"): the bundle's Spanish, or with
#   `--strings content/grammar/game-v1-strings.jsonl --strings-only` the game's whole list (written by the host's --grammar-strings).
#   It needs a local LanguageTool server (scripts/languagetool.sh start) unless `--offline` replays the committed cache.
#
# `refresh` is the whole loop after an edit of the game's content (content-plan 3.7, C01), with no step to forget and without the words the
#   sandbox refuses: it rewrites the manifests of content/game-v1 (keeping its bundle id and its supportLanguage) and of the locale bundle
#   content/locale (content-plan C03), lists the files that have no
#   provenance item, validates, runs the gate's lint and CEFR checks (since V08, the A1/A2 rule of village-plan 3.9, D-game-22 (b): the bundle's
#   ceiling is A2, so the lint runs at A2 with --fail-on-level and cefr-check at A2 fails on any lemma it lists, while cefr-check at A1 is a report
#   for the owner and never fails), runs the game's own checks between its files (the host's --validate-content, content-plan C02, which also
#   holds each lesson to its own level, a1 or a2; the ContentBuilder references only the core and cannot), writes the grammar strings again (the
#   host's --grammar-strings) and runs the grammar check offline from the committed cache. A cache miss means new Spanish: the message names the
#   LanguageTool steps. Run it through scripts/limited.sh (it runs several tools one after the other; it never calls limited.sh itself).
#   It is the first step of scripts/content-loop.sh, the whole edit loop in one command (V18).
#
# `author <command> [options]` runs the authoring CLI (CL05, tools/Vocaterra.Authoring.Cli, read-only): `check [--watch]`, `refs <id>`, `graph <npc>`,
#   `talk <npc> [--script <file>]` and `lesson [<id>]`. It is the game's tool, beside the core's ContentBuilder: every other verb still goes to that.
#   `scripts/content.sh author help` prints its usage. `talk` and `check --watch` are interactive: run them in a terminal.
#
# `migrate agents [--check]` (CL07) writes the agent files in the shorthand with the modules of behaviours/; --check writes nothing and fails if a file would change.
#   Rehash afterwards (scripts/rehash-bundle.sh).
# `migrate names [--check]` (CL09, D-game-41) names every dialogue pool, line, gloss, recording, prompt and host event `<owner>.<name>`, merges the identical small talk into
#   the shared `small_talk.*` and renames the recordings with their bytes unchanged; the rules and the few exceptions are `content/notes/game/names.json`. Re-runnable.
#
# Usage: scripts/content.sh validate|hash|cefr-check|lint|pack|verify-pack|grammar|gate-check [bundleDir] [tool options]
#        scripts/content.sh refresh
#        scripts/content.sh author <command> [options]
#   bundleDir defaults to content/game-v1 (relative to the repository root). Options after it are passed on, for example
#   `hash content/game-v1 --bundle-id game-v1` (hash keeps the manifest's bundle id unless one is given) or
#   `cefr-check content/game-v1 --level a2`. `validate`, `hash`, `pack`, `lint` and `cefr-check` also take `--layout <file>` (CL10, ADR 0013): the
#   bundleDir is then the content root of a layout file, e.g. `validate content --layout content/layout.json`; it is passed on like any option.
#
# The tool runs from source (`dotnet run --project tools/Vocaterra.Nlp.ContentBuilder`), so it is always the core at this commit; no
# feed, no install. The sandbox used by delegated agents refuses command lines that contain the words `eval` or `hash`; run such a command
# from a wrapper script outside the repository.
set -euo pipefail
# A user-local SDK (~/.dotnet, as on the development machine) is preferred when present; CI uses the SDK that setup-dotnet installed.
if [ -d "$HOME/.dotnet" ]; then export DOTNET_ROOT="$HOME/.dotnet"; export PATH="$HOME/.dotnet:$PATH"; fi
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"
# The content paths (CL01): the bundle folder and the layout beside it.
source "$ROOT/scripts/lib/content-paths.sh"

usage() {
  echo "usage: scripts/content.sh validate|hash|cefr-check|lint|pack|verify-pack|grammar|gate-check [bundleDir] [options]" >&2
  echo "       scripts/content.sh refresh" >&2
  echo "       scripts/content.sh author <check|refs|graph|talk|lesson|help> [options]" >&2
  echo "       scripts/content.sh migrate agents [--check]" >&2
  echo "       scripts/content.sh migrate defaults [--check]" >&2
  echo "       scripts/content.sh migrate names [--check]" >&2
  exit 2
}
[ "$#" -ge 1 ] || usage
# The authoring CLI (CL05): its own project, run from source like the core's tool; the arguments after `author` are its own.
if [ "$1" = "author" ]; then
  exec dotnet run --project "$ROOT/tools/Vocaterra.Authoring.Cli" -- "${@:2}"
fi
# `migrate <kind>` (CL07, CL08, CL09): the authoring CLI's migration verbs (`--content <folder>` names another bundle).
if [ "$1" = "migrate" ]; then
  exec dotnet run --project "$ROOT/tools/Vocaterra.Authoring.Cli" -- "$@"
fi
case "$1" in
  validate|hash|cefr-check|lint|pack|verify-pack|grammar|gate-check|refresh) ;;
  *) echo "scripts/content.sh: unknown command '$1'" >&2; usage ;;
esac
CONFIG="${VOCATERRA_CONFIG:-Release}"
PROJECT="$ROOT/tools/Vocaterra.Nlp.ContentBuilder"
HOST="$ROOT/src/Vocaterra.Host"
BUILDER_DLL="$PROJECT/bin/$CONFIG/net10.0/Vocaterra.Nlp.ContentBuilder.dll"
HOST_DLL="$HOST/bin/$CONFIG/net10.0/Vocaterra.Host.dll"
tool() {
  if [ "${VOCATERRA_CONTENT_BUILD:-0}" != "1" ] && [ -f "$BUILDER_DLL" ]; then
    dotnet "$BUILDER_DLL" "$@"
  else
    dotnet run --project "$PROJECT" -c "$CONFIG" -- "$@"
  fi
}
host() {
  if [ "${VOCATERRA_CONTENT_BUILD:-0}" != "1" ] && [ -f "$HOST_DLL" ]; then
    dotnet "$HOST_DLL" "$@"
  else
    dotnet run --project "$HOST" -c "$CONFIG" -- "$@"
  fi
}
if [ "$1" != "refresh" ]; then
  BUNDLE="${2:-$CONTENT_BUNDLE_DIR}"
  # CL11: a content root with a layout.json is read through it (--layout, ADR 0013) by the commands that take the option, unless the caller gave one.
  LAYOUT_ARGS=()
  case "$1" in
    validate|hash|pack|lint|cefr-check|gate-check|grammar)
      if [ -f "$BUNDLE/layout.json" ] && [[ " ${*:3} " != *" --layout "* ]]; then LAYOUT_ARGS=(--layout "$BUNDLE/layout.json"); fi ;;
  esac
  tool "$1" "$BUNDLE" "${@:3}" "${LAYOUT_ARGS[@]}"
  exit $?
fi

# ---- refresh: every step after an edit, in order; the first failure stops it.
GAME="$CONTENT_BUNDLE_DIR"   # the bundle folder, or the content root under a layout (CL11)
LOCALE="$CONTENT_LOCALE_ARG" # the locale folder, or the content root under a locale layout
LAYOUT=("${CONTENT_LAYOUT_ARGS[@]}")
LOCALE_LAYOUT=("${CONTENT_LOCALE_LAYOUT_ARGS[@]}")
STRINGS="$CONTENT_GRAMMAR_STRINGS_PATH"
step() { printf '\n== refresh: %s\n' "$*"; }

step "manifest of $GAME"
tool hash "$GAME" "${LAYOUT[@]}"
# The support-language bundle beside it (content-plan C03): its own manifest, outside game-v1's hash, so an L1 edit touches no save or golden.
step "manifest of $LOCALE"
tool hash "$LOCALE" --bundle-id locale "${LOCALE_LAYOUT[@]}"

step "provenance"
python3 -I - "$GAME" "${CONTENT_LAYOUT:-}" <<'EOF'
import json, os, sys
bundle, layout = sys.argv[1], sys.argv[2]
# Without a layout the two files are in the bundle folder; with one, the manifest and provenance.json are where the layout puts them (the layout's
# "manifest", and a file mapping of provenance.json, else the content root's own file), and the paths they list are virtual (CL11).
manifest_path, provenance_path = os.path.join(bundle, "manifest.json"), os.path.join(bundle, "provenance.json")
if layout:
    mapping = json.load(open(layout, encoding="utf-8"))
    manifest_path = os.path.join(bundle, mapping.get("manifest", "manifest.json"))
    provenance_path = os.path.join(bundle, next((m["physical"] for m in mapping.get("mappings", []) if m["virtual"] == "provenance.json"), "provenance.json"))
listed = {f["path"] for f in json.load(open(manifest_path, encoding="utf-8"))["files"]}
covered = {i["path"] for i in json.load(open(provenance_path, encoding="utf-8"))["items"]}
missing = sorted(listed - covered - {"provenance.json"})
stale = sorted(covered - listed)
for path in missing:
    print(f"no provenance item for {path}: add one to {provenance_path}")
for path in stale:
    print(f"a provenance item names {path}, which is not in the bundle")
if missing or stale:
    sys.exit(1)
print(f"every file of {bundle} has its provenance item ({len(covered)} items)")
EOF

step "validate"
tool validate "$GAME" "${LAYOUT[@]}"
step "lint (the gate's arguments: at A2, the bundle's ceiling, with --fail-on-level, so a lemma above A2 anywhere fails)"
tool lint "$GAME" --strict --level a2 --fail-on-level --host-pools "$("$ROOT/scripts/lib/host-pools.sh")" "${LAYOUT[@]}"
# cefr-check only prints (the core's tool exits 0 whatever it lists), so at the ceiling a lemma it lists fails the step here.
step "cefr-check a2 (the ceiling: a lemma it lists fails)"
ceiling="$(tool cefr-check "$GAME" --level a2 "${LAYOUT[@]}")"
printf '%s\n' "$ceiling"
if grep -Eq ', [1-9][0-9]* not in the list$' <<<"$ceiling"; then
  echo "refresh: cefr-check a2 lists a lemma above A2, the bundle's ceiling (village-plan 3.9)" >&2
  exit 1
fi
step "cefr-check a1 (a report for the owner: the lemmas above A1; it never fails, each lesson's own level is the validator's)"
tool cefr-check "$GAME" --level a1 "${LAYOUT[@]}"

step "the game's own checks (the host's --validate-content: every game file, the checks between them, and each lesson's level)"
host --content "$GAME" --validate-content

step "grammar strings"
host --content "$GAME" --grammar-strings "$STRINGS"
step "grammar check (offline, from the committed cache)"
if ! tool grammar "$GAME" --strings "$STRINGS" --strings-only --offline --strict "${LAYOUT[@]}"; then
  cat >&2 <<'EOF'

refresh: the grammar check failed. A cache miss means new Spanish text: start the local server (scripts/languagetool.sh start), run
  scripts/content.sh grammar content/game-v1 --strings content/grammar/game-v1-strings.jsonl --strings-only --prune
read every finding (fix the content or add a waiver with its reason to content/grammar/game-v1-waivers.json), stop the server
(scripts/languagetool.sh stop) and run the refresh again (docs/game/content.md, "Refreshing the cache"). scripts/content-loop.sh --grammar does
all of this in one command (content/README.md, "The edit loop").
EOF
  exit 1
fi
step "done: commit the manifest, the strings and the cache with the edit, then run the whole test suite"
