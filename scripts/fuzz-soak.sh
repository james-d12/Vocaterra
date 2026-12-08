#!/usr/bin/env bash
# Long soak of the NLP fuzz suite (tests/Vocaterra.Nlp.Fuzzing.Tests): runs the suite again and again, each pass with fresh CsCheck seeds,
# until a time budget is spent or a pass fails. The nightly and on-demand `fuzz-soak` workflow (.github/workflows/fuzz-soak.yml) runs it;
# it runs the same way locally, where every build and pass goes through scripts/limited.sh.
#
#   scripts/fuzz-soak.sh                         120 minutes at the soak depth
#   scripts/fuzz-soak.sh --minutes 30 --depth deep
#   scripts/fuzz-soak.sh --filter 'FullyQualifiedName~PipelineFuzzTests'   soak one oracle
#   scripts/fuzz-soak.sh --seed 6VTk-wxfywU1     replay a failure: one pass with CsCheck_Seed set
#
# Options:
#   --minutes N      time budget (default 120, at most 330). A new pass starts only if the last pass's duration still fits in what is left.
#   --depth D        iteration counts per oracle group (tests/Vocaterra.Nlp.Fuzzing.Tests/README.md):
#                      default  the suite's own (3 000 / 2 000 / 1 000 / 300 / 500)
#                      soak     50 000 / 50 000 / 10 000 / 3 000 / 5 000 (the default here)
#                      deep     200 000 / 200 000 / 40 000 / 12 000 / 20 000
#                    A VOCATERRA_FUZZ_ITERATIONS* variable already set in the environment wins over the depth.
#   --filter F       dotnet test --filter, ANDed with nothing else (the suite is all Category=Fuzz).
#   --seed S         CsCheck_Seed for a replay; runs one pass. The facts that pass their own fixed seed are unaffected.
#   --max-passes N   stop after N passes (default: no limit).
#   --keep-going     do not stop at the first failing pass.
#   --results DIR    where the logs and TRX files go (default .claude/test-timings/fuzz-soak-<stamp>).
#   --no-build       skip the build.
#
# Exit code: 0 if every pass passed, 1 if a pass failed, 2 on a usage error, the build's code if it failed.
# On GitHub Actions ($GITHUB_STEP_SUMMARY set) a table of the passes and every "Set seed" line is written to the job summary.
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT" || exit 1
PROJECT=tests/Vocaterra.Nlp.Fuzzing.Tests/Vocaterra.Nlp.Fuzzing.Tests.csproj
CONFIG="${VOCATERRA_CONFIG:-Release}"

usage() {
  sed -n '2,26p' "$0" | sed 's/^# \{0,1\}//' >&2
  exit "${1:-2}"
}

minutes=120
depth=soak
filter=""
seed=""
max_passes=0
keep_going=0
results=""
build=1
while [ "$#" -gt 0 ]; do
  case "$1" in
    --minutes) minutes="${2:?--minutes needs a value}"; shift ;;
    --depth) depth="${2:?--depth needs a value}"; shift ;;
    --filter) filter="${2:?--filter needs a value}"; shift ;;
    --seed) seed="${2:?--seed needs a value}"; shift ;;
    --max-passes) max_passes="${2:?--max-passes needs a value}"; shift ;;
    --keep-going) keep_going=1 ;;
    --results) results="${2:?--results needs a value}"; shift ;;
    --no-build) build=0 ;;
    -h|--help) usage 0 ;;
    *) echo "fuzz-soak.sh: unknown option '$1'" >&2; usage ;;
  esac
  shift
done

case "$minutes" in ''|*[!0-9]*) echo "fuzz-soak.sh: --minutes must be a whole number" >&2; exit 2 ;; esac
case "$max_passes" in ''|*[!0-9]*) echo "fuzz-soak.sh: --max-passes must be a whole number" >&2; exit 2 ;; esac
[ "$minutes" -ge 1 ] || { echo "fuzz-soak.sh: --minutes must be at least 1" >&2; exit 2; }
# GitHub-hosted jobs stop at 360 minutes; the workflow's timeout leaves room for the checkout, build and upload.
[ "$minutes" -le 330 ] || { echo "fuzz-soak.sh: --minutes is capped at 330" >&2; exit 2; }

case "$depth" in
  default) counts=() ;;
  soak) counts=(50000 50000 10000 3000 5000) ;;
  deep) counts=(200000 200000 40000 12000 20000) ;;
  *) echo "fuzz-soak.sh: --depth must be default, soak or deep" >&2; exit 2 ;;
esac
if [ "${#counts[@]}" -gt 0 ]; then
  export VOCATERRA_FUZZ_ITERATIONS="${VOCATERRA_FUZZ_ITERATIONS:-${counts[0]}}"
  export VOCATERRA_FUZZ_ITERATIONS_GRAMMAR="${VOCATERRA_FUZZ_ITERATIONS_GRAMMAR:-${counts[1]}}"
  export VOCATERRA_FUZZ_ITERATIONS_SIGNAL="${VOCATERRA_FUZZ_ITERATIONS_SIGNAL:-${counts[2]}}"
  export VOCATERRA_FUZZ_ITERATIONS_PIPELINE="${VOCATERRA_FUZZ_ITERATIONS_PIPELINE:-${counts[3]}}"
  export VOCATERRA_FUZZ_ITERATIONS_CONTENT="${VOCATERRA_FUZZ_ITERATIONS_CONTENT:-${counts[4]}}"
fi
if [ -n "$seed" ]; then
  export CsCheck_Seed="$seed"
  max_passes=1
fi

# On GitHub Actions the runner is the whole machine; locally every heavy command shares the machine's slots and caps.
if [ "${GITHUB_ACTIONS:-}" = true ]; then
  run=()
  build_args=()
else
  run=("$ROOT/scripts/limited.sh")
  build_args=(-m:4)
fi

results="${results:-$ROOT/.claude/test-timings/fuzz-soak-$(date +%Y%m%d-%H%M%S)}"
mkdir -p "$results"
results="$(cd "$results" && pwd)"

if [ "$build" -eq 1 ]; then
  "${run[@]}" dotnet build "$PROJECT" -c "$CONFIG" -warnaserror -nologo -v:q "${build_args[@]}" || exit $?
fi

describe_depth() {
  echo "general ${VOCATERRA_FUZZ_ITERATIONS:-3000}, grammar ${VOCATERRA_FUZZ_ITERATIONS_GRAMMAR:-2000}," \
    "signal ${VOCATERRA_FUZZ_ITERATIONS_SIGNAL:-1000}, pipeline ${VOCATERRA_FUZZ_ITERATIONS_PIPELINE:-300}," \
    "content ${VOCATERRA_FUZZ_ITERATIONS_CONTENT:-500}"
}
echo "fuzz-soak: ${minutes} min budget, depth $depth ($(describe_depth))${filter:+, filter \"$filter\"}${seed:+, replaying seed $seed}; logs in $results"

budget=$((minutes * 60))
start=$(date +%s)
pass=0
failed=0
last=0
rows=()
seeds=()
while :; do
  now=$(date +%s)
  elapsed=$((now - start))
  if [ "$pass" -gt 0 ] && [ $((elapsed + last)) -gt "$budget" ]; then
    echo "fuzz-soak: stopping: ${elapsed} s spent, the last pass took ${last} s, the budget is ${budget} s"
    break
  fi
  if [ "$max_passes" -gt 0 ] && [ "$pass" -ge "$max_passes" ]; then
    break
  fi
  pass=$((pass + 1))
  log="$results/pass-$pass.log"
  echo "fuzz-soak: pass $pass at +${elapsed} s"
  args=(test "$PROJECT" -c "$CONFIG" --no-build --logger "trx;LogFileName=pass-$pass.trx" --results-directory "$results")
  [ -n "$filter" ] && args+=(--filter "$filter")
  t0=$(date +%s)
  "${run[@]}" dotnet "${args[@]}" 2>&1 | tee "$log"
  rc=${PIPESTATUS[0]}
  last=$(($(date +%s) - t0))
  counts_line="$(grep -E '(Passed|Failed)! +- ' "$log" | tail -n 1 | sed -E 's/^ *//; s/ +/ /g')"
  if [ "$rc" -eq 0 ]; then
    rows+=("| $pass | ${last} s | passed | ${counts_line:-?} |")
  else
    failed=$((failed + 1))
    rows+=("| $pass | ${last} s | **failed (exit $rc)** | ${counts_line:-?} |")
    while IFS= read -r line; do
      seeds+=("pass $pass: $line")
    done < <(grep -E 'Set seed|Failed [A-Za-z_.]+ \[' "$log" | sed -E 's/^ *//' | awk '!seen[$0]++')
    [ "$keep_going" -eq 1 ] || break
  fi
done
total=$(($(date +%s) - start))

echo
echo "fuzz-soak: $pass pass(es) in ${total} s, $failed failed"
for s in "${seeds[@]}"; do echo "  $s"; done
if [ "$failed" -gt 0 ]; then
  echo "Replay a failure: scripts/fuzz-soak.sh --depth $depth --seed <seed>${filter:+ --filter '$filter'}" \
    "(or CsCheck_Seed=<seed> with the same VOCATERRA_FUZZ_ITERATIONS* values)"
fi

if [ -n "${GITHUB_STEP_SUMMARY:-}" ]; then
  {
    echo "### Fuzz soak"
    echo
    echo "Depth \`$depth\` ($(describe_depth))${filter:+, filter \`$filter\`}${seed:+, replaying seed \`$seed\`}: $pass pass(es) in $((total / 60)) min, $failed failed."
    echo
    echo "| Pass | Time | Result | Counts |"
    echo "|---|---|---|---|"
    for r in "${rows[@]}"; do echo "$r"; done
    if [ "${#seeds[@]}" -gt 0 ]; then
      echo
      echo "**Failures** (replay with \`scripts/fuzz-soak.sh --depth $depth --seed <seed>\`, or run the workflow with the seed input):"
      echo
      echo '```'
      for s in "${seeds[@]}"; do echo "$s"; done
      echo '```'
    fi
  } >> "$GITHUB_STEP_SUMMARY"
fi

[ "$failed" -eq 0 ]
