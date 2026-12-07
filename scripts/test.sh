#!/usr/bin/env bash
# Runs the test suite, or a tier of it, the way the merge gate does: the build with -m:4 and the tests with -m:2, each through
# scripts/limited.sh (under the memory and CPU caps). docs/process/test-performance-plan.md, T4.
#
#   scripts/test.sh fast                every test not marked slow, timing, fuzz or benchmark: run it after every step of the work
#   scripts/test.sh full                the whole suite except timing, fuzz and benchmark (Release): matches the merge gate's full suite
#   scripts/test.sh timing              only the timing tests (Category=Timing), alone and one at a time
#   scripts/test.sh benchmark           only the long offline measurement benchmarks (Category=Benchmark, e.g. OpenFallbackMeasurementTests)
#   scripts/test.sh fuzz-core           fast NLP fuzz suite (excludes disk-heavy O15 ContentSchemaFuzzTests; ~15-25 s): run on core/content edits
#   scripts/test.sh ci                  every test except offline benchmarks (full + timing + full fuzz suite): what CI's build-and-test runs
#   scripts/test.sh project <name>      one test project without timing, fuzz and benchmark; --filter Category=Fuzz|Timing|Benchmark overrides
#
# The build and tests use Release (VOCATERRA_CONFIG=Debug overrides). Options after the mode go to dotnet test (--no-build, --filter, etc.).
# Model-gated tests run when VOCATERRA_MODELS_DIR is set or ~/.local/share/vocaterra/models exists. TRX files land in
# $ROOT/.claude/test-timings/<mode>-<stamp>/ (absolute path so worktrees never mix TRX files).
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
L="$ROOT/scripts/limited.sh"
cd "$ROOT" || exit 1

usage() {
  echo "usage: scripts/test.sh fast|full|timing|benchmark|fuzz-core|ci|project <name> [dotnet test options]" >&2
  exit 2
}
[ "$#" -ge 1 ] || usage
mode="$1"
shift
case "$mode" in
  fast|full|ci) target="Vocaterra.sln" ;;
  timing|benchmark|fuzz-core) target="" ;;
  project)
    [ "$#" -ge 1 ] || usage
    name="$1"
    shift
    if [ -e "$name" ]; then target="$name"; else target="tests/$name/$name.csproj"; fi
    [ -e "$target" ] || { echo "scripts/test.sh: no test project '$name' (looked for $target)" >&2; exit 2; }
    ;;
  *) echo "scripts/test.sh: unknown mode '$mode'" >&2; usage ;;
esac

if [ -z "${VOCATERRA_MODELS_DIR:-}" ] && [ -d "$HOME/.local/share/vocaterra/models" ]; then
  export VOCATERRA_MODELS_DIR="$HOME/.local/share/vocaterra/models"
fi

build=1
filter=""
args=()
while [ "$#" -gt 0 ]; do
  case "$1" in
    --no-build) build=0 ;;
    --filter) filter="${2:?--filter needs a value}"; shift ;;
    --filter=*) filter="${1#--filter=}" ;;
    *) args+=("$1") ;;
  esac
  shift
done
CONFIG="${VOCATERRA_CONFIG:-Release}"
case "$mode" in
  fast) mode_filter="Speed!=Slow&Category!=Timing&Category!=Fuzz&Category!=Benchmark" ;;
  full) mode_filter="Category!=Timing&Category!=Fuzz&Category!=Benchmark" ;;
  timing) mode_filter="Category=Timing" ;;
  benchmark) mode_filter="Category=Benchmark" ;;
  fuzz-core) mode_filter="FullyQualifiedName!~.ContentSchemaFuzzTests." ;;
  ci) mode_filter="Category!=Benchmark" ;;
  project) mode_filter="Category!=Timing&Category!=Fuzz&Category!=Benchmark" ;;
  *) mode_filter="" ;;
esac
# A --filter on a Category (project mode) replaces the mode's own, so a project's timing, fuzz or benchmark tests can run on purpose.
case "$filter" in *Category=*) mode_filter="" ;; esac
if [ -n "$mode_filter" ]; then
  filter="${filter:+($filter)&}$mode_filter"
fi
[ -n "$filter" ] && args+=(--filter "$filter")

timing_projects=(tests/Vocaterra.Game.Core.Tests/Vocaterra.Game.Core.Tests.csproj tests/Vocaterra.World.Tests/Vocaterra.World.Tests.csproj tests/Vocaterra.Nlp.Tests/Vocaterra.Nlp.Tests.csproj)
case "$mode" in
  timing) targets=("${timing_projects[@]}") ;;
  benchmark) targets=(tests/Vocaterra.Nlp.Tests/Vocaterra.Nlp.Tests.csproj) ;;
  fuzz-core) targets=(tests/Vocaterra.Nlp.Fuzzing.Tests/Vocaterra.Nlp.Fuzzing.Tests.csproj) ;;
  *) targets=("$target") ;;
esac

if [ "$build" -eq 1 ]; then
  for t in "${targets[@]}"; do
    "$L" dotnet build "$t" -c "$CONFIG" -warnaserror -m:4 -v:q -nologo || exit $?
  done
fi

results="$ROOT/.claude/test-timings/$mode-$(date +%Y%m%d-%H%M%S)"
mkdir -p "$results"
echo "test.sh: $mode on ${targets[*]} ($CONFIG)${filter:+ with --filter \"$filter\"}; models: ${VOCATERRA_MODELS_DIR:-none}; TRX files in $results"
rc=0
for t in "${targets[@]}"; do
  "$L" dotnet test "$t" -c "$CONFIG" --no-build -m:2 --logger trx --results-directory "$results" "${args[@]}" || rc=$?
done

if [ "$mode" = fast ]; then
  echo
  python3 -I "$ROOT/scripts/gate-tests.py" fast-check "$results" --limit 15 || true
fi
echo
python3 -I "$ROOT/scripts/test-timings.py" "$results" --top 0
exit "$rc"
