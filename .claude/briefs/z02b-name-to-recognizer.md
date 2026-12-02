# Z02b: the name to the recognizer, and the build column

You are implementing Z02b for the Vocaterra repository (C#, .NET 10). The language core is the engine Vocaterra.Nlp, the Spanish pack
Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects; the game is Vocaterra.Game.Core (the engine-free logic), Vocaterra.Game
(MonoGame), Vocaterra.Host and tools/Vocaterra.SpeechRender. This milestone's work is in the game.

Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/z02b`, already on branch `Z02b-name-to-recognizer` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `Z02b: `. Do not push your branch: it stays
local and the gate merges it from there. Never push or merge `feature/lessons` or `main`. When you finish, leave the worktree on your
branch, clean, and remove any extra worktree you made.

Resources (the machine has crashed from overload): run every dotnet restore, build, test, format and run through scripts/limited.sh (for
example `scripts/limited.sh dotnet build Vocaterra.sln -warnaserror -m:4`; tests with `-m:2`). scripts/test.sh calls it itself: run it
directly. Never start two heavy commands at once (no `&`, no background builds, no parallel test runs). **Waiting**: run a long command
with the Bash tool's `run_in_background: true`, end your turn and wait for its notification; never poll with `sleep`, `until grep ...;
do sleep` or `pgrep -f` loops, and never start a run with `nohup ... &`. While iterating run `scripts/test.sh fast` plus the test classes
you touch (`scripts/test.sh project <test project>` with a `--filter`); **merge `feature/lessons` into your branch before your one full
run**, then run `scripts/test.sh full` once and report only after it has finished. Exit 137 means the cap killed it: lower the
parallelism, do not work around the cap.
Environment: prefix every command inline with PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1 (the sandbox may
reject a bare `export`, and it refuses a command line containing the words `eval` or `hash`).

Read first: CLAUDE.md; docs/game/curriculum-plan.md section 3.3 (the last bullet, "To the recognizer"); docs/nlp/api.md, the section
"Host phrases for a constrained recognition (Z01, M102)"; then `src/Vocaterra.Game.Core/Language/Speech/SpokenUtteranceEvaluator.cs`
(its `Analyze`, about lines 90 to 115), `src/Vocaterra.Game.Core/Npc/NpcService.cs` (about line 640 to 660, where a spoken turn is
analysed, and wherever a retry turn is analysed again), `VoxelSession.PlayerName` (Z02), `src/Vocaterra.Game.Core/Language/Lessons/LessonMetrics.cs`
(`BuildFlagAvailable`, `Measure`) and `tests/Vocaterra.Game.Core.Tests/Language/Lessons/LessonBudgetTests.cs`. Read the sections named,
never whole long files.

## What to build

1. **The name to the recognizer.** On every spoken turn whose prompt allows `ask_name`, the game passes two host phrases to the core,
   «me llamo <name>» and «soy <name>», with the player's name (`VoxelSession.PlayerName`), through `SpokenUtteranceEvaluator.Analyze` and
   on to the pipeline's `hostPhrases` argument. Turns at prompts that do not allow `ask_name` pass none. A retry of the same turn (the
   repair step's retry, if the game makes one) passes them again: the core does not keep them. One place builds the list; no copy of
   the rule per call site. Typed turns are unaffected (no recognizer).
2. **Tests** (C# only): with the scripted recognizer, a turn at a prompt that allows `ask_name` gives the recognizer a grammar holding
   «me llamo sam» and «soy sam» (with the default name `Sam`, and with another name); a turn at a prompt that does not allow `ask_name`
   gives none; the free-talk open decode is unaffected.
3. **Z05's build column.** Z02's `build` flag is now in `feature/lessons`: set `LessonMetrics.BuildFlagAvailable` to true (or remove it,
   if nothing else needs it), count `step.Build` in `Measure`, and replace the test that pinned the column as not available with one
   that counts build steps on a fixture lesson. The budget's build minimum then applies to the lessons in `RewrittenLessons` (still
   empty, unless Z03 has merged first: if `first-words` is in the list when you merge `feature/lessons` in, check it still passes).
4. **With models** (`VOCATERRA_MODELS_DIR=$HOME/.local/share/vocaterra/models`), if a test fixture makes it cheap: one spoken round trip of
   a rendered «me llamo sam» at a prompt that allows `ask_name` is heard with the name. If it is not cheap, say so and leave it.

## Rules

A game milestone edits only the game projects, their tests, content/locale and docs/game/, and takes the core as it is (do not edit a
Vocaterra.Nlp project or docs/nlp/; a missing core call stops that part: report it). This milestone does not edit `content/game-v1`. A
regression check is a C# test, never a script with text baselines. Never create or edit anything under .github/workflows/; do not edit
either implementation-plan.md or either decisions.md, or docs/README.md, docs/game/running.md, docs/game/lessons.md and
docs/game/architecture.md (the orchestrator does: give the text for them in your report). No System.Random and no clock in the
evaluation path.

## Gate (from the repository root)

`scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings); `scripts/test.sh full` (about 14,560 passed
on `feature/lessons`); `scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh scripts/content.sh
validate` passes. Do not commit bin/, obj/ or artifacts/.

Commit messages end with
Co-Authored-By: Claude Haiku 5.5 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_01F9jKDfob4CetWsAfjxrM23

## Report, half a page

Branch, commit SHAs, worktree path, `git diff --stat` against `feature/lessons`; where the host phrases are built and passed, and whether
a retry turn exists and passes them; test counts from `test.sh full`; the build column on today's lessons; bugs found and fixed;
known-not-fixed; a short paragraph for docs/game/lessons.md for the orchestrator to paste; anything left undone and why.
