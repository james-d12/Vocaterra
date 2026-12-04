# Z02c: negation in a lesson step

You are implementing Z02c for the Vocaterra repository (C#, .NET 10). The language core is the engine Vocaterra.Nlp, the Spanish pack
Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects; the game is Vocaterra.Game.Core (the engine-free logic), Vocaterra.Game
(MonoGame), Vocaterra.Host and tools/Vocaterra.SpeechRender. This milestone's work is in the game.

Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/z02c`, already on branch `Z02c-negation-in-steps` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `Z02c: `. Do not push your branch: it stays
local and the gate merges it from there. Never push or merge `feature/lessons` or `main`. When you finish, leave the worktree on your
branch, clean, and remove any extra worktree you made.

Resources (the machine has crashed from overload): run every dotnet restore, build, test, format and run through scripts/limited.sh (for
example `scripts/limited.sh dotnet build Vocaterra.sln -warnaserror -m:4`; tests with `-m:2`). scripts/test.sh calls it itself: run it
directly. Never start two heavy commands at once (no `&`, no background builds, no parallel test runs). **Waiting**: run a long command
with the Bash tool's `run_in_background: true`, end your turn and wait for its notification; never poll with `sleep`, `until grep ...;
do sleep` or `pgrep -f` loops, and never start a run with `nohup ... &`. While iterating run `scripts/test.sh fast` plus the test classes
you touch (`scripts/test.sh project <test project>` with a `--filter`); **merge `feature/lessons` into your branch before your one full
run**, then run `scripts/test.sh full` once and report only after it has finished. **After your full run, if you change anything, run
`scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` and the touched test classes again** (Z02b's gate failed on one
space added after its full run). Exit 137 means the cap killed it: lower the parallelism, do not work around the cap.
Environment: prefix every command inline with PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1 (the sandbox may
reject a bare `export`, and it refuses a command line containing the words `eval` or `hash`).

Read first: CLAUDE.md; docs/game/curriculum-plan.md sections 3.1 (principle 7), 3.5 and 3.6 (the lines Luna's classes will use);
docs/nlp/api.md, the section "Negation: `Verdict.Negated` and `Verdict.ClauseNegation` (Z01b, M103)"; then
`src/Vocaterra.Game.Core/Language/Lessons/LessonRunner.cs` (`OnTurn` about line 750 to 830, `MatchesPhrase` about line 1230, how the
person and tense retries are chosen: `personRetry`, `tenseRetry`), the game's turn record the runner receives (find where the core's
verdict becomes it: its `Intent`, `Communicated` and fields), `LessonBook.cs` (the step's retry keys), and the lesson tests in
`tests/Vocaterra.Game.Core.Tests/Language/Lessons/` that use a fixture lesson. Read the sections named, never whole long files.

## Why

The lessons are being rebuilt round sentences said again with something added (D-game-38), negation among them: «No tengo agua», «Tengo
madera, pero no tengo agua». A step credits a line today when its intent matches the phrase's, so «Tengo agua» credits a step that
expects «No tengo agua». The core now says whether a line is negated, clause by clause (Z01b); the game compares that with the phrase.
The game never reads Spanish words itself: the phrase's expected negation comes from the core too.

## What to build

1. **The turn carries the negation.** The game's turn record gets the verdict's `Negated` and `ClauseNegation`, wherever it is built
   from a verdict (spoken and typed).
2. **The phrase's expected negation, from the core.** For a step's phrase, the game reads its Spanish (with `{player}` filled, as the
   sheet holds it) through the typed evaluator at the step's prompt, once, and keeps its `Negated` and `ClauseNegation` (memoised per
   phrase and prompt; no per-turn re-analysis). If the phrase's own reading does not communicate, it is not compared (and a test notes
   which phrase).
3. **The comparison.** A step credits a line only when, in addition to today's checks, its negation matches the phrase's: the same
   `Negated`, and, when the phrase has a `ClauseNegation`, the same list. Not compared: phrases whose intent is `confirm`, `deny` or
   `dont_know` (answer particles: «No» and «no quiero» both answer no), and `review` candidates behave like the step they stand for. A
   mismatch is a miss with the step's `negationRetry` text when the locale has one (`lesson.<id>.<step>.negationRetry`), else its ordinary
   retry, the way `personRetry` and `tenseRetry` work; the validator accepts the new key. Free talk crediting (`Credits`, the phrases a
   lesson taught) uses the same match, so «Tengo agua» said in free talk does not count as a use of «No tengo agua».
4. **Tests** (C# only, with fixture lessons and phrases built in the tests, not in `content/game-v1`):
   - a step expecting «No tengo agua.»: `no tengo agua`, `no no tengo agua` and the typed «No, no tengo agua.» credited; `tengo agua` a
     miss with the `negationRetry` text;
   - a step expecting «Tengo agua.»: `no tengo agua` a miss; the typed «No, tengo agua.» credited (the comma makes `no` an answer);
   - a step expecting «Tengo madera, pero no tengo agua.»: `tengo madera pero no tengo agua` credited; `tengo madera y tengo agua` and
     `no tengo madera pero tengo agua` misses;
   - a yes and no step expecting «No.»: `no` and `no quiero` credited;
   - a step expecting «No sé.»: `no sé` credited;
   - free talk: «Tengo agua» does not credit the phrase «No tengo agua».
   - every lesson in `content/game-v1` still loads and its existing tests pass (no shipped phrase changes its crediting unless its Spanish
     is negated; list any that do).

## Rules

A game milestone edits only the game projects, their tests, content/locale, content/schema and docs/game/, and takes the core as it is
(do not edit a Vocaterra.Nlp project or docs/nlp/; a missing core call stops that part: report it). This milestone does not edit
`content/game-v1`. A content milestone (Z03, the new first lesson) runs beside you and edits the lesson tests that pin `first-words`:
keep your test changes to new test classes and the runner's own tests, so the merges stay clean. A regression check is a C# test, never
a script with text baselines. Never create or edit anything under .github/workflows/; do not edit either implementation-plan.md or either
decisions.md, or docs/README.md, docs/game/running.md, docs/game/lessons.md and docs/game/architecture.md (the orchestrator does: give
the text for them in your report). No System.Random and no clock in the evaluation path.

## Gate (from the repository root)

`scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings); `scripts/test.sh full` (about 14,780 passed
on `feature/lessons`); `scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh scripts/content.sh
validate` passes. Do not commit bin/, obj/ or artifacts/.

Commit messages end with
Co-Authored-By: Claude Haiku 5.5 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_01F9jKDfob4CetWsAfjxrM23

## Report, half a page

Branch, commit SHAs, worktree path, `git diff --stat` against `feature/lessons`; where the expected negation is computed and cached; the
comparison rule as built; any shipped phrase whose crediting changed; test counts from `test.sh full`; bugs found and fixed;
known-not-fixed; a short paragraph for docs/game/lessons.md (the rule and `negationRetry`) for the orchestrator to paste; anything left
undone and why.
