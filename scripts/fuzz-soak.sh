#!/usr/bin/env bash
# Long soak of the NLP fuzz suite (tests/Vocaterra.Nlp.Fuzzing.Tests): runs the suite again and again, each pass with fresh CsCheck seeds,
# until a time budget is spent or a pass fails. The nightly and on-demand `fuzz-soak` workflow (.github/workflows/fuzz-soak.yml) runs it;
# it runs the same way locally, where every build and pass goes through scripts/limited.sh.
#
#   scripts/fuzz-soak.sh                         120 minutes at the soak depth, stopping at the first failing pass
#   scripts/fuzz-soak.sh --keep-going            the same, but run on past failing passes (the nightly run does this)
#   scripts/fuzz-soak.sh --minutes 30 --depth deep
#   scripts/fuzz-soak.sh --filter 'FullyQualifiedName~PipelineFuzzTests'   soak one oracle
#   scripts/fuzz-soak.sh --seed 6VTk-wxfywU1     replay a failure: one pass with CsCheck_Seed set
#
# Every failed test of every pass gets one record: the pass, the test (Class.Method), its CsCheck seed and its oracle line (the `[O…` line
# of the error). The console and the job summary list the records, each with a replay command that filters to that one test:
#   scripts/fuzz-soak.sh --depth <depth> --seed <seed> --filter 'FullyQualifiedName~<Class>.<Method>'
# (a seed replayed without the filter runs the whole suite, 20 to 80 minutes; the test alone takes under a minute or two).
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
#   --keep-going     do not stop at the first failing pass; every pass runs and every failure is listed (the nightly run passes it).
#                    Locally the default is to stop at the first failing pass.
#   --results DIR    where the logs and TRX files go (default .claude/test-timings/fuzz-soak-<stamp>).
#   --no-build       skip the build.
#
# Exit code: 0 if every pass passed, 1 if a pass failed, 2 on a usage error, the build's code if it failed.
# On GitHub Actions ($GITHUB_STEP_SUMMARY set) the job summary gets the passes table, a failures table (pass, test, seed, oracle line)
# and one replay command per distinct failing test.
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT" || exit 1
PROJECT=tests/Vocaterra.Nlp.Fuzzing.Tests/Vocaterra.Nlp.Fuzzing.Tests.csproj
CONFIG="${VOCATERRA_CONFIG:-Release}"

usage() {
  awk 'NR > 1 && /^#/ { sub(/^# ?/, ""); print; next } NR > 1 { exit }' "$0" >&2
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

# The replay command for one failure: its seed, and a filter on its own test (a user's own --filter is left out: the test's is narrower).
# Fields: Class (the short class name), Method, seed. A failure without a TRX record has no class and gets no filter.
replay_command() {
  local cls="$1" method="$2" seed_value="$3" cmd="scripts/fuzz-soak.sh --depth $depth"
  [ -n "$seed_value" ] && cmd+=" --seed $seed_value"
  [ -n "$cls" ] && cmd+=" --filter 'FullyQualifiedName~$cls.$method'"
  echo "$cmd"
}

# Appends one record per failed test of pass $1 (its TRX file $2; the console log $3 when the TRX is missing) to the failures array.
# A record has five fields separated by the unit separator (\x1f, not a whitespace IFS character so empty fields survive):
# pass, class (short name), method, seed, oracle line.
failures=()
collect_failures() {
  local pass_no="$1" trx="$2" log_file="$3" line found=0 full
  if [ -f "$trx" ]; then
    while IFS= read -r line; do
      IFS=$'\x1f' read -r _ cls method seed_value oracle <<< "$line"
      failures+=("$pass_no"$'\x1f'"${cls##*.}"$'\x1f'"$method"$'\x1f'"$seed_value"$'\x1f'"$oracle")
      found=1
    done < <(python3 -I "$ROOT/scripts/lib/fuzz-failures.py" "$trx" "$pass_no")
  fi
  if [ "$found" -eq 0 ]; then
    # No TRX record (the run died before writing it): take the seed and oracle line from the console log, with no test name.
    local seed_value oracle
    seed_value="$(grep -o 'Set seed: "[^"]*"' "$log_file" 2>/dev/null | head -n 1 | sed -E 's/^Set seed: "//; s/"$//')"
    oracle="$(grep -m 1 '^\[O' "$log_file" 2>/dev/null | cut -c1-300)"
    failures+=("$pass_no"$'\x1f'""$'\x1f'"(no TRX record, see $log_file)"$'\x1f'"$seed_value"$'\x1f'"$oracle")
  fi
}

echo "fuzz-soak: ${minutes} min budget, depth $depth ($(describe_depth))${filter:+, filter \"$filter\"}${seed:+, replaying seed $seed}; logs in $results"

budget=$((minutes * 60))
start=$(date +%s)
pass=0
failed=0
last=0
rows=()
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
    collect_failures "$pass" "$results/pass-$pass.trx" "$log"
    [ "$keep_going" -eq 1 ] || break
  fi
done
total=$(($(date +%s) - start))

echo
echo "fuzz-soak: $pass pass(es) in ${total} s, $failed failed"
if [ "${#failures[@]}" -gt 0 ]; then
  echo "Failures (${#failures[@]}):"
  for record in "${failures[@]}"; do
    IFS=$'\x1f' read -r pass_no cls method seed_value oracle <<< "$record"
    echo "  pass $pass_no: ${cls:+$cls.}${method:-?}${seed_value:+, seed $seed_value}"
    [ -n "$oracle" ] && echo "    oracle: $oracle"
    echo "    replay: $(replay_command "$cls" "$method" "$seed_value")"
  done
  echo "Replay a failure as above (or CsCheck_Seed=<seed> with the same VOCATERRA_FUZZ_ITERATIONS* values)."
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
    if [ "${#failures[@]}" -gt 0 ]; then
      distinct=$(for record in "${failures[@]}"; do IFS=$'\x1f' read -r _ cls method _ _ <<< "$record"; echo "$cls.$method"; done | sort -u | wc -l)
      echo
      echo "**${#failures[@]} failure(s) across $distinct distinct test(s).**"
      echo
      echo "| Pass | Test (\`Class.Method\`) | Seed | Oracle line |"
      echo "|---|---|---|---|"
      for record in "${failures[@]}"; do
        IFS=$'\x1f' read -r pass_no cls method seed_value oracle <<< "$record"
        test_cell="${cls:+\`$cls.$method\`}"
        test_cell="${test_cell:-$method}"
        oracle="${oracle//|/\\|}"
        echo "| $pass_no | $test_cell | \`${seed_value:--}\` | ${oracle:--} |"
      done
      echo
      echo "Replay one per distinct test (its first failure's seed):"
      echo
      echo '```'
      printf '%s\n' "${failures[@]}" | awk -F$'\x1f' '!seen[$2 "." $3]++' | while IFS=$'\x1f' read -r _ cls method seed_value _; do
        replay_command "$cls" "$method" "$seed_value"
      done
      echo '```'
    fi
  } >> "$GITHUB_STEP_SUMMARY"
fi

[ "$failed" -eq 0 ]
