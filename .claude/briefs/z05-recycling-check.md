# Z05: the recycling check

You are implementing Z05, the recycling check, for the Vocaterra repository (C#, .NET 10). The language core is the engine
Vocaterra.Nlp, the Spanish pack Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects; the game is Vocaterra.Game.Core (the
engine-free logic), Vocaterra.Game (MonoGame), Vocaterra.Host and tools/Vocaterra.SpeechRender. This milestone's work is in the game.

Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/z05`, already on branch `Z05-recycling-check` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `Z05: `. Do not push your branch: it stays
local and the gate merges it from there. Never push or merge `feature/lessons` or `main`. When you finish, leave the worktree on your
branch, clean, and remove any extra worktree you made.

Resources (the machine has crashed from overload): run every dotnet restore, build, test, format and run, and every scripts/content.sh
call through scripts/limited.sh (for example `scripts/limited.sh dotnet build Vocaterra.sln -warnaserror -m:4`; tests with `-m:2`).
scripts/test.sh calls it itself: run it directly. Never start two heavy commands at once (no `&`, no background builds, no parallel test
runs). **Waiting**: run a long command with the Bash tool's `run_in_background: true`, end your turn and wait for its notification; never
poll with `sleep`, `until grep ...; do sleep` or `pgrep -f` loops, and never start a run with `nohup ... &`. While iterating run
`scripts/test.sh fast` plus the test classes you touch (`scripts/test.sh project <test project>` with a `--filter`); **merge
`feature/lessons` into your branch before your one full run**, then run `scripts/test.sh full` once and report only after it has
finished. Exit 137 means the cap killed it: lower the parallelism, do not work around the cap.
Environment: prefix every command inline with PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1 (the sandbox may
reject a bare `export`, and it refuses a command line containing the words `eval` or `hash`).

Read first: CLAUDE.md; docs/game/curriculum-plan.md sections 2.2, 3.1 and 3.2 (the measures and the budgets); docs/game/implementation-plan.md
section 4.18 (the Z05 row) and section 6; docs/process/code-guidelines.md; then `src/Vocaterra.Game.Core/Language/Lessons/LessonBook.cs`
(the lesson and step model), the phrase sheet's loader (find where `game/phrases.json` is read into `Phrases`), `LocaleText.cs`, the
host's `--validate-content` (find it in `src/Vocaterra.Host`) and the existing content tests in `tests/Vocaterra.Game.Core.Tests/` that
load the real bundle. Read the sections named, never whole long files.

## What to build

1. **`LessonMetrics` in Vocaterra.Game.Core** (beside the lesson book): for each lesson, in the order of `game/lessons.json`, computed
   from the lesson book, the phrase sheet and the English locale:
   - steps; speaking steps (`repeat`, `answer`, `review`) and their share;
   - the player's lines: the Spanish of each `repeat` and `answer` step's phrase, and of each `review` step's candidates;
   - new items: the word types of the player's lines not said in an earlier lesson, lower-cased, punctuation and `{player}` dropped,
     with a fixed list of chunks counted as one item each (`me llamo`, `qué tal`, `por favor`, `otra vez`, `más despacio`, `no sé`, `de
     nada`, `mucho gusto`, `hasta luego`, `buenos días`, `voy a`, `tengo que`; a constant beside the measure, documented);
   - the reuse share: of the player's word tokens in the lesson, the share said in an earlier lesson;
   - spine verbs said: tokens of the forms of querer, tener, necesitar, poder and ir (a constant list of forms), with the number of
     different verbs;
   - the longest English `text` of a step, in words;
   - build steps: steps with `build: true`, if Z02 (the flag) is in `feature/lessons` when you merge it in; otherwise report the
     column as not available and say so.
2. **The table.** The host's `--validate-content` prints the metrics table after its other checks (one row a lesson). Keep its existing
   output and exit code otherwise.
3. **The budgets.** A test (`LessonBudgetTests` or similar) that loads the real bundle and fails when a lesson in the list of rewritten
   lessons breaks the plan's budget for its place (section 3.2: lesson 1, lessons 2 and 3, from lesson 4). The list is a constant the
   content milestones extend; today it is empty, so the test passes and prints the table. A second test pins the measure on a small
   fixture lesson book (built in the test) so the numbers are known exactly. A third checks that today's bundle gives the numbers of the
   plan's 2.2 for `first-words` (9 lines, 13 new word types before chunking, 0 percent reuse) so the measure matches the review.
4. Run it on the bundle and put the table in your report.

## Rules

A game milestone edits only the game projects, their tests, content/locale, assets/ and docs/game/, and takes the core as it is (do not
edit a Vocaterra.Nlp project or docs/nlp/). This milestone does not edit `content/game-v1`. A regression check is a C# test, never a script
with text baselines. Never create or edit anything under .github/workflows/; do not edit either implementation-plan.md or either
decisions.md, or docs/README.md, docs/game/running.md, docs/game/lessons.md and docs/game/architecture.md (the orchestrator does: give the
text for them in your report). No System.Random and no clock.

## Gate (from the repository root)

`scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings); `scripts/test.sh full` (about 14,400 passed
on `main`); `scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh scripts/content.sh validate`
passes. Do not commit bin/, obj/ or artifacts/.

Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_01F9jKDfob4CetWsAfjxrM23

## Report, one page

Branch, commit SHAs, worktree path, `git diff --stat` against `feature/lessons`; the metrics table for today's twelve lessons; any
difference from the plan's 2.2 and why; test counts from `test.sh full`; bugs found and fixed; known-not-fixed with reasoning; a short
paragraph for docs/game/lessons.md (the measure and the budgets) for the orchestrator to paste; anything left undone and why.
