# Z06b: the lesson measures and the step check for phase 2

You are implementing Z06b for the Vocaterra repository (C#, .NET 10). The language core is the engine Vocaterra.Nlp, the Spanish pack
Vocaterra.Nlp.Es and the Vocaterra.Nlp.* projects; the game is Vocaterra.Game.Core (the engine-free logic), Vocaterra.Game (MonoGame),
Vocaterra.Host and tools/Vocaterra.SpeechRender. This milestone is in the game.

Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/z06b`, already on branch `Z06b-measures-and-checks` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `Z06b: `. Do not push your branch; never push
or merge `feature/lessons` or `main`. When you finish, leave the worktree on your branch, clean.

## Why

The owner accepted the phase 2 draft of the village lessons (`.claude/briefs/z06-phase2-draft.md`; D-game-38 "Phase 2"). Before its first
lesson is built, the game needs three small things the draft names (its sections 5 and 6, rows Z06b, and lesson 4's risk (a)). Read the
draft's sections 2 (lesson 4 and lesson 6), 5 (G3) and 6 first; `docs/game/lessons.md` (search: `personRetry`, `tenseRetry`,
`negationRetry`, `do`, the metrics); `src/Vocaterra.Game.Core/Language/Lessons/LessonMetrics.cs`, `LessonBook.cs` (how a step's `person`
and `tense` and their retries are read), `LessonRunner.cs` (where those checks are applied, and how a `do` step waits); the lesson tests in
`tests/Vocaterra.Game.Core.Tests/Language/Lessons/` that use fixture lessons, and `LessonBudgetTests`.

## What to build

1. **The three question chunks.** `LessonMetrics.Chunks` gains «cuánto cuesta», «dónde está» and «cómo te llamas», each counted as one new
   item like «qué es esto» (the owner's decision 4). Update the docs comment and any budget test whose numbers move (none of the shipped
   lessons should, unless one already says them: say which).
2. **The step's verb check (G3).** A `repeat`, `answer` or `review` step may name the spine verb its line must use: a step field `lemma`
   (for example `"lemma": "poder"`), checked against the verdict's finite verb the way `person` and `tense` are, with an optional locale
   text `lesson.<id>.<step>.lemmaRetry` (else the ordinary retry); the validator and the lesson schema accept both. So a step expecting
   «Sí, puedo buscar madera» does not credit «Voy a buscar madera», and the other way round. Find what the verdict offers (the runner
   already reads the finite verb for `person` and `tense`); if the core does not expose the verb's lemma for a periphrasis like «voy a
   buscar», say so and stop that part (a core change is a core milestone). Tests with fixture lessons built in the tests: `puedo buscar
   madera` against a `poder` step and a `ir` step; `quiero comprar pan` against a `querer` step; a step without `lemma` unchanged. (Until
   M104 lands, `puedo buscar madera` reads `unknown` on the shipped bundle: use lines the bundle reads today, such as `quiero comer pan`,
   `necesito comer pan`, `voy a comer pan`, or a fixture grammar, and add one test with `buscar` that you mark to switch on with M104 only if
   the suite can express that cleanly; else leave it to Z09.)
3. **A gift `do` step fails forward.** Lesson 4's step 13 waits for Pablo to give bread (`item_given shopkeeper pan`), but his free loaf is
   once a day (`shop_gift_used`, «Hoy no tengo más pan.»), so a replay the same day leaves the step waiting. Give a `do` step a way to pass
   when its trigger cannot happen: the smallest data-driven rule (for example a step field listing the host events that also complete it,
   such as the refusal event), not special code for one NPC. Tests with a fixture lesson. Say what you chose.

## Rules

A game milestone edits the game projects and their tests, `content/schema`, `content/locale` and `docs/game/` (not either
implementation-plan.md or decisions.md, `docs/game/curriculum-plan.md`, `docs/README.md`, `docs/game/running.md`, `docs/game/lessons.md`
or `docs/game/architecture.md`: give the text for them in your report). It takes the core as it is and does not edit `content/game-v1`
(no shipped lesson changes). Another agent is editing the bundle's `intents.json` (M104) and another the innkeeper and a `<npc>.meet` event
(Z06c) at the same time; keep your test changes to new test classes and the runner's own tests.

## Resources, environment and output

- Run every dotnet restore, build, test, format and run, every `scripts/content.sh` call, every speech render and every screenshot run
  through `scripts/limited.sh` (builds `-m:4`, tests `-m:2`); `scripts/test.sh` and `scripts/content-loop.sh` call it themselves. Never
  start two heavy commands at once (no `&`, no background builds). Other agents build on this machine at the same time; the cap queues
  you, do not work around it. **Waiting**: run a long command with the Bash tool's `run_in_background: true`, end your turn and wait for
  its notification; never poll with `sleep` or `pgrep` loops, never `nohup ... &`. While iterating run `scripts/test.sh fast` and the test
  classes you touch. **Merge `feature/lessons` into your branch before your one full run** (`scripts/test.sh full`; another milestone may
  have landed meanwhile: a `content/game-v1/manifest.json` conflict is resolved by taking either side and running
  `scripts/rehash-bundle.sh`), and report only after the full run has finished. **After your full run, if you change anything, run
  `scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` and the touched test classes again.** Exit 137 means the cap killed
  it: lower the parallelism.
- Prefix every command inline with `PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1`; the sandbox refuses a command
  line with the words `eval` or `hash` (use a wrapper script in your scratchpad, or `scripts/rehash-bundle.sh`); model-gated tests read
  `VOCATERRA_MODELS_DIR=$HOME/.local/share/vocaterra/models`; game runs need `DISPLAY=:0`, a Release build, `--far-view off`, scratch
  `--saves-dir` and `--settings-file`. The core's CLI: `dotnet run --project tools/Vocaterra.Nlp.Cli -c Release -- eval --transcript
  "<text>" --prompt <id> --content content/game-v1` (or build it once to your scratchpad).
- After any edit of `content/game-v1`: `scripts/content-loop.sh` (directly, not under limited.sh; `--grammar` when Spanish changed), or at
  least `scripts/limited.sh scripts/content.sh refresh`. When the end-to-end goldens or the identity baseline move, re-record them in a
  commit of their own, listing which entries moved and why (`VOCATERRA_RECORD_GOLDEN=1`), and run
  `scripts/test.sh project tests/Vocaterra.Nlp.Golden.Tests` on a fresh Release build. Never weaken a fuzz oracle.
- Heavy output to log files in your scratchpad; print at most 30 lines; `sed -n` ranges under about 150 lines.

## Gate (from the repository root)

`scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings); `scripts/test.sh full` (about 15,630 passed on
`feature/lessons`); `scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh scripts/content.sh
validate` passes. Do not commit bin/, obj/ or artifacts/. A regression check is a C# test, never a script with text baselines. Never
create or edit anything under `.github/workflows/`. No System.Random and no clock in the evaluation path. The save format stays 14.

Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_01F9jKDfob4CetWsAfjxrM23

## Report, half a page

Branch, commit SHAs, worktree path, `git diff --stat` against `feature/lessons`; the chunks' effect on each shipped lesson's metrics; the
`lemma` check as built (where the verb comes from, the rule, the retry), or why it stopped; the `do` fail-forward rule as built; test
counts from the full run; bugs found and fixed; known-not-fixed; the text for `docs/game/lessons.md` (the new fields) for the orchestrator
to paste.
