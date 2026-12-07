#!/usr/bin/env bash
# Orchestrator merge gate for the whole repository (the language core, the engine Vocaterra.Nlp and its Vocaterra.Nlp.* projects, and the game).
# Usage: scripts/merge-gate.sh [--scope auto|full|nlp|game|world|docs] [--full|--pr] "<label>:<branch>" ["<label>:<branch>" ...]
#
# Merges each branch into the target branch $GATE_TARGET, a feature branch, never main (owner, 2026-10-23: nothing is merged into or pushed
# to main; the owner merges feature branches by pull request), with --no-ff (aborting that merge on conflict), then runs the gate on
# Vocaterra.sln in Release with warnings as errors.
#
# Scopes (GATE_SCOPE or --scope, default: auto):
#   auto   Inspects git diff between pre-merge HEAD and post-merge HEAD:
#            - docs-only (*.md, .claude/): builds Nlp.Tests and runs MarkdownLinkTests only.
#            - nlp/content-only (src/Vocaterra.Nlp*, tools/Vocaterra.Nlp*, tests/Vocaterra.Nlp*, tests/golden/, content/):
#              runs Nlp.Tests, Nlp.Es.Tests, Nlp.Golden.Tests, Host.Tests, core-fuzz (fast, non-O15), and Game.Core Language/Npc/Dialogue/Content/Save tests.
#            - game/world-only (no Nlp* and no content/): runs Game.Core.Tests, Game.Tests, WorldPreview.Tests (skips Nlp tests).
#            - mixed or solution/build/script changes: runs full.
#   full   Runs all test assemblies (excluding Timing, Fuzz, Benchmark) + the serial Timing step.
#   --pr   Same as full, plus the core fuzz suite, unconditional restore, and unconditional licence scans (use once before opening/merging a PR).
#
# Performance optimizations (dev-velocity):
#   - One limited.sh slot for the entire gate (B29a).
#   - Skips `dotnet restore` when obj/project.assets.json exists and no *.csproj / Directory.*.props / *.sln changed (override: GATE_RESTORE=1).
#   - Runs validate, lint --strict --level a2 --fail-on-level, cefr-check a2, cefr-check a1, and offline grammar replay in ONE ContentBuilder
#     `gate-check` process using the already-built Release binary (one 4.5 MB lexicon parse instead of five Debug `dotnet run` calls).
#   - Runs `license-scan.sh` only when *.csproj, Directory.Packages.props, or scripts/license-* changed (override: GATE_FULL_LICENSE=1 or --pr).
#   - Excludes Category=Benchmark (OpenFallbackMeasurementTests) from routine gates (run on demand with `scripts/test.sh benchmark`).
set -uo pipefail
if [ -d "$HOME/.dotnet" ]; then export DOTNET_ROOT="$HOME/.dotnet"; export PATH="$HOME/.dotnet:$PATH"; fi
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1
CONFIG="${VOCATERRA_CONFIG:-Release}"
L="$(cd "$(dirname "$0")" && pwd)/limited.sh"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT" || exit 1
# The content paths (CL01): the bundle folder and the layout beside it.
source "$ROOT/scripts/lib/content-paths.sh"

SCOPE="${GATE_SCOPE:-auto}"
PR_MODE="${GATE_PR_MODE:-0}"
ARGS=()
while [ "$#" -gt 0 ]; do
  case "$1" in
    --scope) SCOPE="${2:?--scope needs a value}"; shift ;;
    --scope=*) SCOPE="${1#--scope=}" ;;
    --full) SCOPE="full" ;;
    --pr) SCOPE="full"; PR_MODE=1 ;;
    -h|--help)
      echo "usage: GATE_TARGET=<branch> scripts/merge-gate.sh [--scope auto|full|nlp|game|world|docs] [--full|--pr] \"<label>:<branch>\" [...]" >&2
      exit 0
      ;;
    *) ARGS+=("$1") ;;
  esac
  shift
done

[ "${#ARGS[@]}" -ge 1 ] || { echo "usage: scripts/merge-gate.sh [--scope auto|full|nlp|game|world|docs] [--full|--pr] \"<label>:<branch>\" [...]" >&2; exit 2; }
TARGET="${GATE_TARGET:-}"
[ -n "$TARGET" ] || { echo "set GATE_TARGET to the feature branch to merge into (never main)" >&2; exit 2; }
[ "$TARGET" != "main" ] || { echo "refusing to merge into main (owner, 2026-10-23); use a feature branch" >&2; exit 2; }
[ "$(git branch --show-current)" = "$TARGET" ] || { echo "not on $TARGET"; exit 1; }
[ -z "$(git status --short)" ] || { echo "$TARGET is dirty"; git status --short; exit 1; }

# One slot for the whole gate (B29a): re-run under limited.sh once; the inner calls then run directly.
if [ "${VOCATERRA_LIMITED:-}" != 1 ]; then
  exec env GATE_SCOPE="$SCOPE" GATE_PR_MODE="$PR_MODE" "$L" bash "$ROOT/scripts/merge-gate.sh" "${ARGS[@]}"
fi

if [ -z "${VOCATERRA_MODELS_DIR:-}" ]; then
  if [ -d "$HOME/.local/share/vocaterra/models" ]; then
    export VOCATERRA_MODELS_DIR="$HOME/.local/share/vocaterra/models"
  elif [ -d "$ROOT/models/vosk-model-small-es-0.42" ]; then
    export VOCATERRA_MODELS_DIR="$ROOT/models"
  fi
fi
echo "models: ${VOCATERRA_MODELS_DIR:-none}"

mkdir -p .claude/gate-logs
STAMP="$(date +%Y%m%d-%H%M%S)"
BASE_HEAD="$(git rev-parse HEAD)"
failed=()
for spec in "${ARGS[@]}"; do
  label="${spec%%:*}"; branch="${spec#*:}"
  echo "=== merging $label ($branch) ==="
  if git merge --no-ff --no-edit -m "Merge $label ($branch) into $TARGET" "$branch" >/dev/null 2>&1; then
    echo "merged: $(git log --oneline -1)"
  else
    echo "CONFLICT in $label:"; git diff --name-only --diff-filter=U; git merge --abort; failed+=("$label")
  fi
done

# Inspect changed files for smart scoping, conditional restore, and conditional licence scans.
CHANGED_FILES="$(git diff --name-only "$BASE_HEAD"..HEAD 2>/dev/null || true)"
has_match() { [ -n "$CHANGED_FILES" ] && grep -Eq "$1" <<<"$CHANGED_FILES"; }

if [ "$SCOPE" = "auto" ]; then
  if [ -z "$CHANGED_FILES" ]; then
    SCOPE="full"
  elif ! grep -Evq '^(docs/|README\.md$|CLAUDE\.md$|\.claude/|NOTICE$|LICENSE$)' <<<"$CHANGED_FILES"; then
    SCOPE="docs"
  elif has_match '^(Directory\.Build\.props|Directory\.Packages\.props|Vocaterra\.sln|global\.json|scripts/|\.github/|\.editorconfig)'; then
    SCOPE="full"
  elif ! grep -Evq '^(src/Vocaterra\.Nlp|tools/Vocaterra\.Nlp|tests/Vocaterra\.Nlp|tests/golden/|tests/Shared/|content/|docs/|README\.md$|CLAUDE\.md$|\.claude/)' <<<"$CHANGED_FILES"; then
    SCOPE="nlp"
  elif ! has_match '^(src/Vocaterra\.Nlp|tools/Vocaterra\.Nlp|tests/Vocaterra\.Nlp|tests/golden/|content/)'; then
    SCOPE="game"
  else
    SCOPE="full"
  fi
fi
echo "=== gate (scope=$SCOPE, pr=$PR_MODE, config=$CONFIG) ==="

# Restore only if needed (missing assets, forced, PR mode, or project/package files changed).
need_restore=0
if [ "$PR_MODE" -eq 1 ] || [ "${GATE_RESTORE:-0}" = "1" ] || [ ! -f "src/Vocaterra.Game/obj/project.assets.json" ] || [ ! -f "tests/Vocaterra.Nlp.Tests/obj/project.assets.json" ] || has_match '(\.csproj$|Directory\.Packages\.props$|Directory\.Build\.props$|Vocaterra\.sln$|global\.json$)'; then
  need_restore=1
fi

BUILDLOG=".claude/gate-logs/build-$STAMP.log"
BUILD_TARGET="Vocaterra.sln"
[ "$SCOPE" = "docs" ] && BUILD_TARGET="tests/Vocaterra.Nlp.Tests/Vocaterra.Nlp.Tests.csproj"
if [ "$need_restore" -eq 1 ]; then
  { "$L" dotnet restore "$BUILD_TARGET" -m:4 && "$L" dotnet build "$BUILD_TARGET" -c "$CONFIG" -warnaserror --no-restore -m:4; } > "$BUILDLOG" 2>&1
else
  "$L" dotnet build "$BUILD_TARGET" -c "$CONFIG" -warnaserror --no-restore -m:4 > "$BUILDLOG" 2>&1
fi
build_rc=$?
grep -E "Warning\(s\)|Error\(s\)" "$BUILDLOG" | sort | uniq -c
grep -E ": error " "$BUILDLOG" | head -10

TRXROOT=".claude/gate-logs/trx-$STAMP"
FLAKYFILE=".claude/gate-logs/flaky-$STAMP.txt"
: > "$FLAKYFILE"
MAX_RERUNS=20
BASE_FILTER="Category!=Timing&Category!=Fuzz&Category!=Benchmark"

run_step() {
  local name="$1" filter="$2"; shift 2
  local log=".claude/gate-logs/$name-$STAMP.log" trx="$TRXROOT/$name" rc=0 target
  local targets=("$@"); [ "${#targets[@]}" -gt 0 ] || targets=(Vocaterra.sln)
  : > "$log"
  for target in "${targets[@]}"; do
    "$L" dotnet test "$target" -c "$CONFIG" --no-build -m:2 --filter "$filter" --logger trx --results-directory "$trx" >> "$log" 2>&1 || rc=1
  done
  local summary
  summary="$(grep -E "^(Passed|Failed)!" "$log" | sed -E 's/,//g')"
  echo "$name: $(echo "$summary" | awk 'NF {f+=$4; p+=$6; s+=$8} END {print "passed="p" failed="f" skipped="s}')"
  [ -n "$summary" ] || rc=1
  local runs results
  runs="$(grep -c "Test run for " "$log")"
  results="$(grep -cE "^(Passed|Failed)!|No test matches" "$log")"
  if [ "$runs" -ne "$results" ]; then
    echo "$name: INCOMPLETE, $runs test runs started but $results results; no result for:"
    grep "Test run for " "$log" | sed -E 's/^Test run for //; s/ \(.*$//' | while read -r asm; do
      grep -qE "^(Passed|Failed)!.* - $(basename "$asm") |No test matches" "$log" || echo "  $asm"
    done
    return 1
  fi
  [ "$rc" -eq 0 ] && return 0
  local fails=() line proj fq alone bad=0
  mapfile -t fails < <(python3 -I scripts/gate-tests.py failed "$trx" 2>/dev/null)
  if [ "${#fails[@]}" -eq 0 ]; then echo "$name: FAILED without a failed test in the TRX files (a crash, a killed host or no result); see $log"; return 1; fi
  if [ "${#fails[@]}" -gt "$MAX_RERUNS" ]; then echo "$name: FAILED, ${#fails[@]} tests failed (more than $MAX_RERUNS, not re-run)"; return 1; fi
  for line in "${fails[@]}"; do
    proj="${line%%$'\t'*}"; fq="${line#*$'\t'}"
    alone="$("$L" dotnet test "tests/$proj/$proj.csproj" -c "$CONFIG" --no-build -m:1 --filter "FullyQualifiedName=$fq" 2>&1)"
    printf '=== re-run alone: %s (%s)\n%s\n' "$fq" "$proj" "$alone" >> "$log"
    if grep -qE "^Passed!.*Passed: +[1-9]" <<<"$alone" && ! grep -qE "^Failed!" <<<"$alone"; then
      echo "FLAKY $fq"; echo "$name FLAKY $fq ($proj)" >> "$FLAKYFILE"
    else
      echo "FAILED $fq"; bad=1
    fi
  done
  return "$bad"
}

test_rc=0
timing_rc=0
fuzz_rc=0
REPORT_SPECS=()

case "$SCOPE" in
  docs)
    run_step test "FullyQualifiedName~MarkdownLinkTests" tests/Vocaterra.Nlp.Tests/Vocaterra.Nlp.Tests.csproj
    test_rc=$?
    REPORT_SPECS=("suite=$TRXROOT/test")
    ;;
  nlp)
    run_step test "$BASE_FILTER" \
      tests/Vocaterra.Nlp.Tests/Vocaterra.Nlp.Tests.csproj \
      tests/Vocaterra.Nlp.Es.Tests/Vocaterra.Nlp.Es.Tests.csproj \
      tests/Vocaterra.Nlp.Golden.Tests/Vocaterra.Nlp.Golden.Tests.csproj \
      tests/Vocaterra.Host.Tests/Vocaterra.Host.Tests.csproj
    test_rc=$?
    # Run the language/dialogue/content slice of Game.Core.Tests (skips 3D world-gen tests).
    run_step game-lang "($BASE_FILTER)&(FullyQualifiedName~.Language.|FullyQualifiedName~.Npc.|FullyQualifiedName~.Dialogue.|FullyQualifiedName~.Content.|FullyQualifiedName~.Save.)" \
      tests/Vocaterra.Game.Core.Tests/Vocaterra.Game.Core.Tests.csproj
    [ "$?" -eq 0 ] || test_rc=1
    # Run fast core fuzzing (excludes disk-heavy O15 ContentSchemaFuzzTests) to catch NLP/content regressions locally before CI.
    run_step fuzz-core "FullyQualifiedName!~.ContentSchemaFuzzTests." tests/Vocaterra.Nlp.Fuzzing.Tests/Vocaterra.Nlp.Fuzzing.Tests.csproj
    fuzz_rc=$?
    REPORT_SPECS=("suite=$TRXROOT/test" "lang=$TRXROOT/game-lang" "fuzz=$TRXROOT/fuzz-core")
    ;;
  game)
    run_step test "$BASE_FILTER" \
      tests/Vocaterra.Game.Core.Tests/Vocaterra.Game.Core.Tests.csproj \
      tests/Vocaterra.World.Tests/Vocaterra.World.Tests.csproj \
      tests/Vocaterra.Game.Tests/Vocaterra.Game.Tests.csproj \
      tests/Vocaterra.WorldPreview.Tests/Vocaterra.WorldPreview.Tests.csproj \
      tests/Vocaterra.Authoring.Tests/Vocaterra.Authoring.Tests.csproj
    test_rc=$?
    run_step timing "Category=Timing" tests/Vocaterra.Game.Core.Tests/Vocaterra.Game.Core.Tests.csproj tests/Vocaterra.World.Tests/Vocaterra.World.Tests.csproj
    timing_rc=$?
    REPORT_SPECS=("suite=$TRXROOT/test" "timing=$TRXROOT/timing")
    ;;
  world)
    run_step test "$BASE_FILTER" \
      tests/Vocaterra.World.Tests/Vocaterra.World.Tests.csproj \
      tests/Vocaterra.Game.Tests/Vocaterra.Game.Tests.csproj \
      tests/Vocaterra.WorldPreview.Tests/Vocaterra.WorldPreview.Tests.csproj
    test_rc=$?
    run_step timing "Category=Timing" tests/Vocaterra.World.Tests/Vocaterra.World.Tests.csproj
    timing_rc=$?
    REPORT_SPECS=("suite=$TRXROOT/test" "timing=$TRXROOT/timing")
    ;;
  full|*)
    run_step test "$BASE_FILTER"
    test_rc=$?
    run_step timing "Category=Timing" tests/Vocaterra.Game.Core.Tests/Vocaterra.Game.Core.Tests.csproj tests/Vocaterra.World.Tests/Vocaterra.World.Tests.csproj tests/Vocaterra.Nlp.Tests/Vocaterra.Nlp.Tests.csproj
    timing_rc=$?
    REPORT_SPECS=("suite=$TRXROOT/test" "timing=$TRXROOT/timing")
    if [ "$PR_MODE" -eq 1 ]; then
      run_step fuzz "Category=Fuzz" tests/Vocaterra.Nlp.Fuzzing.Tests/Vocaterra.Nlp.Fuzzing.Tests.csproj
      fuzz_rc=$?
      REPORT_SPECS+=("fuzz=$TRXROOT/fuzz")
    fi
    ;;
esac

[ "$test_rc" -eq 0 ] && [ "$timing_rc" -eq 0 ] && [ "$fuzz_rc" -eq 0 ] || test_rc=1
TESTLOG=".claude/gate-logs/test-$STAMP.log"
SUMMARY="$(cat "$TESTLOG" ".claude/gate-logs/timing-$STAMP.log" 2>/dev/null | grep -E "^(Passed|Failed)!" | sed -E 's/,//g')"
if [ -s "$FLAKYFILE" ]; then echo "flaky (passed alone; record them as findings):"; sed 's/^/  /' "$FLAKYFILE"; else echo "flaky: none"; fi
if [ "$SCOPE" = "full" ]; then
  python3 -I scripts/gate-tests.py report "${REPORT_SPECS[@]}" --out ".claude/gate-logs/timing-$STAMP.json" --logs .claude/gate-logs || true
else
  python3 -I scripts/gate-tests.py report "${REPORT_SPECS[@]}" || true
fi

FORMATLOG=".claude/gate-logs/format-$STAMP.log"
format_rc=0
if [ "$SCOPE" = "docs" ]; then
  echo "format: skipped (docs-only scope)"
else
  "$L" dotnet format Vocaterra.sln --verify-no-changes --no-restore > "$FORMATLOG" 2>&1
  format_rc=$?
  [ "$format_rc" -eq 0 ] && echo "format: clean" || { echo "format: DIRTY"; head -20 "$FORMATLOG"; }
fi

CONTENTLOG=".claude/gate-logs/content-$STAMP.log"
GRAMMARLOG=".claude/gate-logs/grammar-$STAMP.log"
content_rc=0
grammar_rc=0
if [ "$SCOPE" = "docs" ] || { [ "$SCOPE" = "game" ] && ! has_match '^(content/|src/Vocaterra\.Host/|src/Vocaterra\.Game\.Core/Content/)'; }; then
  echo "content & grammar gate: skipped (scope=$SCOPE, no content/host changes)"
else
  # Single-process Release ContentBuilder gate-check: loads the 4.5 MB lexicon ONCE and runs validate, strict A2 lint, A2 CEFR ceiling,
  # A1 CEFR report, and offline strict grammar replay in one pass (~6-10 s instead of ~85 s across 5 Debug dotnet-run calls).
  GATE_ARGS=("$CONTENT_GATE_BUNDLE_ARG" "${CONTENT_GATE_LAYOUT_ARGS[@]}")
  if [ -f "$CONTENT_PHRASES_REL" ]; then
    GATE_ARGS+=(--level a2 --fail-on-level --strict --host-pools "$(scripts/lib/host-pools.sh)" --cefr-report-level a1)
  fi
  if [ -f "$CONTENT_GRAMMAR_CACHE_REL" ]; then
    GATE_ARGS+=(--strings "$CONTENT_GRAMMAR_STRINGS_REL" --offline)
  fi
  "$L" env VOCATERRA_CONFIG="$CONFIG" bash scripts/content.sh gate-check "${GATE_ARGS[@]}" > "$CONTENTLOG" 2>&1
  content_rc=$?
  grep -E "^(OK:|lint:|cefr |grammar:|gate-check:)" "$CONTENTLOG" | tail -12
  if [ -f "$CONTENT_PHRASES_REL" ]; then
    HOST_DLL="$ROOT/src/Vocaterra.Host/bin/$CONFIG/net10.0/Vocaterra.Host.dll"
    echo "== the game's validator (--validate-content)" >> "$CONTENTLOG"
    if [ -f "$HOST_DLL" ]; then
      "$L" dotnet "$HOST_DLL" --content "$CONTENT_GATE_BUNDLE_ARG" --validate-content >> "$CONTENTLOG" 2>&1
    else
      "$L" dotnet run --project src/Vocaterra.Host -c "$CONFIG" --no-build -- --content "$CONTENT_GATE_BUNDLE_ARG" --validate-content >> "$CONTENTLOG" 2>&1
    fi
    if [ "$?" -eq 0 ]; then
      echo "content gate: --validate-content clean"
    else
      content_rc=1; echo "content gate: FAIL (--validate-content; see $CONTENTLOG)"
    fi
  fi
fi

LICENSELOG=".claude/gate-logs/license-$STAMP.log"
license_rc=0
if [ "$PR_MODE" -eq 1 ] || [ "${GATE_FULL_LICENSE:-0}" = "1" ] || has_match '(Directory\.Packages\.props$|\.csproj$|scripts/license-)'; then
  "$L" bash scripts/license-scan.sh --offline > "$LICENSELOG" 2>&1
  license_rc=$?
  grep -v "^limited.sh:" "$LICENSELOG" | tail -1
  { echo "=== tests/Vocaterra.Game.Core.Tests"; "$L" bash scripts/license-scan.sh --offline --target tests/Vocaterra.Game.Core.Tests/Vocaterra.Game.Core.Tests.csproj; } >> "$LICENSELOG" 2>&1 || license_rc=1
  echo "licence scan (Game.Core.Tests): $(grep -v "^limited.sh:" "$LICENSELOG" | tail -1)"
  for game_target in src/Vocaterra.Game/Vocaterra.Game.csproj src/Vocaterra.Host/Vocaterra.Host.csproj tools/Vocaterra.SpeechRender/Vocaterra.SpeechRender.csproj; do
    { echo "=== $game_target"; "$L" bash scripts/license-scan.sh --offline --target "$game_target"; } >> "$LICENSELOG" 2>&1 || license_rc=1
    echo "licence scan ($game_target): $(grep -v "^limited.sh:" "$LICENSELOG" | tail -1)"
  done
else
  echo "licence scan: skipped (no *.csproj, Directory.Packages.props or license-* changes)"
fi

ok=1
[ "$build_rc" -eq 0 ] || ok=0
{ [ "$test_rc" -eq 0 ] && [ -n "$SUMMARY" ]; } || ok=0
[ "$format_rc" -eq 0 ] || ok=0
[ "$content_rc" -eq 0 ] || ok=0
[ "$license_rc" -eq 0 ] || ok=0
[ "${grammar_rc:-0}" -eq 0 ] || ok=0
echo "logs: $BUILDLOG $TESTLOG $FORMATLOG $CONTENTLOG $LICENSELOG"
[ "${#failed[@]}" -eq 0 ] && echo "merge-failures: none" || { echo "merge-failures: ${failed[*]}"; ok=0; }
if [ "$ok" -eq 1 ]; then echo "result: PASS"; else echo "result: FAIL"; exit 1; fi
