# Z07: lesson 4, «En la tienda» (Pablo, the stall), and the book's new order

You are implementing Z07 for the Vocaterra repository (C#, .NET 10). The language core is the engine Vocaterra.Nlp, the Spanish pack
Vocaterra.Nlp.Es and the Vocaterra.Nlp.* projects; the game is Vocaterra.Game.Core (the engine-free logic), Vocaterra.Game (MonoGame),
Vocaterra.Host and tools/Vocaterra.SpeechRender. This is a content milestone of the game: the first village lesson of the rebuilt series,
its phrase rows, Pablo's lines and their speech, its prompt, its English and its tests, and the lesson order that puts it fourth.

Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/z07`, already on branch `Z07-en-la-tienda` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `Z07: `. Do not push your branch; never push or
merge `feature/lessons` or `main`. When you finish, leave the worktree on your branch, clean, and remove any extra worktree you made.

## Why

The owner asked for lessons that build on each other, after Paul Noble's courses (D-game-38). Phase 1 rebuilt Luna's three lessons;
the owner accepted the phase 2 draft whole ("go with all recommendations", D-game-38 "Phase 2"). **Read `.claude/briefs/z06-phase2-draft.md`
sections 1, 2 (lesson 4 in full: your specification), 4 and 6 first**, and `.claude/briefs/z04b-review.md` (the owner's accepted review of
lessons 1 to 3: its lessons are design rules: no step that exists only to trigger a feature, no echo of a line just said, conversations
that open and close as real ones do, nothing asked before it is taught, the English says what is pointed at).

## Read first (the sections named, not whole long files)

CLAUDE.md; the draft (above); `docs/game/curriculum-plan.md` 3.1 to 3.3, 3.7 and 3.9; `docs/game/lessons.md` (the step types, the flags
`build`, `holdEnglish`, `lemma`, `alsoOn`, `negationRetry`, `personRetry`; "The owner's review of the three Luna lessons (Z04b)"; how a class
is offered); the Z04 and Z04b briefs (`.claude/briefs/z04-luna-classes.md`, `.claude/briefs/z04b-lesson-review.md`) for how those lessons
were built and checked; `content/game-v1/game/lessons/tengo-y-necesito.json` as the model of a rebuilt lesson; the shopkeeper's agent
(`content/game-v1/agents/shopkeeper.json`), his prompts (`stall-need` and the others) and lines; `VoxelSession.Renewal.cs` (`GiftRequired`);
`content/game-v1/game/world.json` (`requiredLessons`); the lesson order (`after`, `session`) of every lesson; `LessonBudgetTests`.

## What to build

1. **Lesson 4 `en-la-tienda`** as the draft's section 2 specifies (16 steps, Pablo at the stall, `after: tengo-y-necesito`, `level: a1`),
   with these changes from the orchestrator:
   - **Step 11** («Quiero comprar pan, pero no tengo monedas.») must not be an instruction to restate what was just said ("tell him in one
     sentence"). Make the full sentence the natural answer to a question (for example: after the price, Pablo asks «¿Quieres comprar pan?»
     and the player answers «Quiero comprar pan, pero no tengo monedas.», folding steps 9 to 11 so the build happens inside the exchange),
     keeping «No tengo monedas» said once somewhere it is the answer to «¿Tienes monedas?» if the budget and flow allow. Say what you chose.
   - **Step 13** (the player asks Pablo for bread in free talk): M104 is merged, so «Quiero comprar pan», «Quiero pan, por favor» and
     «Necesito pan» all read `request_item {pan}` at `stall-need`; credit all three.
   - **The same-day replay** (Pablo's free loaf is once a day: `shop_gift_used`, «Hoy no tengo más pan.»): check whether `GiftRequired`
     already makes him give while the lesson's `do` step waits on `item_given` at him. If it does, add a test that pins it and nothing else.
     If it does not, raise a world event for the refused gift (a `WorldEvents` constant, data-driven, no NPC id in code) and use Z06b's
     `alsoOn` on the step, with a test.
2. **The rows, lines and prompt** the draft lists: new phrase rows to `content/PHRASES.md` (the source of truth) and `game/phrases.json` with
   the LLM pass (`llm-opus (provisional)`, D-game-12 step 3); Pablo's new lines (`guide.lesson.shop.*`) rendered in his voice; the prompt
   `lesson-price` and its answer set; the English in `content/locale/en/lessons.json` and `phrases.json`; the intents' examples if a new
   line needs one. «Mucho gusto» is said for the first time here (lesson 1 had it heard).
3. **The book's order.** `en-la-tienda` is offered after `tengo-y-necesito`; `el-pueblo` after `en-la-tienda`; `personas` moves after
   `gente-del-pueblo` (it keeps its old content until Z11); the other old lessons keep their content, and the order follows the draft's
   section 1 as far as the lessons that exist allow (say what you did with `ayer-y-manana` meanwhile: the draft folds it later and deletes
   it in Z14; it must not block the new order). `requiredLessons` in `world.json` gains `en-la-tienda`. The class offers, the session
   numbers and the scripted runs follow.
4. **Tests.** Lesson 4's own test class (as `HolaLessonTests` and the Z04 lesson tests do: the step list, the lines, the credits of each
   said phrase with a non-default player name, the build steps, the negation retry, the free-talk step with all three request lines, the
   replay); `LessonBudgetTests` gets `en-la-tienda` (at most 5 new items with the three question chunks counted as one each, reuse at least
   60 percent, speaking at least 40 percent); the order tests.

## The content loop (D-game-10 and D-game-12; content/README.md "The edit loop")

- **Try the core first** on every said phrase, variant and error example at its prompt (the CLI). A wrong grade is a core gap: report it,
  never patch it in the game.
- **After each round of content edits** run `scripts/content-loop.sh --grammar --speech` directly (never under `scripts/limited.sh`). Read
  every grammar finding; fix the content or waive with a reason. The loop's build step builds Debug while its test step runs Release
  `--no-build` (a known flaw): build Release yourself before it, or run `scripts/test.sh` for the tests.
- **Scripted runs:** `scripts/scripted-runs.sh` before and after for the runs that touch lessons, the shopkeeper or the lesson order (r04,
  r05, r06, r09, r10, r16, r20 and any that meets Pablo); explain every difference.
- **The learner's route:** a new world from the title with a typed name, lessons 1 to 3 (`--lesson-run` is fine), then Pablo offers lesson
  4 and it runs to the end; screenshots of its first step, the price, the free-talk step and the recap. Your estimate of its time.
- **CI's case:** the full suite once without models (`VOCATERRA_MODELS_DIR` an empty folder under your scratchpad).

## Rules

A game milestone edits the game projects and their tests, `content/game-v1`, `content/locale`, `content/schema`, `content/PHRASES.md`,
`content/README.md`, `content/grammar`, `content/speech-index.json`, `assets/`, `docs/game/` and `scripts/scripted-runs.sh`; it takes the
core as it is (except re-recording goldens and the identity baseline a content edit moved). Engine code only in `src/Vocaterra.Game`. Do not
edit either implementation-plan.md or decisions.md, `docs/game/curriculum-plan.md`, `docs/README.md`, `docs/game/running.md`,
`docs/game/lessons.md` or `docs/game/architecture.md`: give the text for them in your report. Another agent (Z06c) is changing Rosa the
innkeeper and adding a first-meeting event at the same time; keep to your files and expect to merge `feature/lessons` before your full run.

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

## Report, one page

Branch, commit SHAs, worktree path, `git diff --stat` against `feature/lessons`; the lesson's step list as built (id, type, Pablo's line, the
player's line) and its metrics row; every change from the draft and why (step 11 first); the rows, lines and prompt added; the CLI results
for each said phrase and variant; the replay (covered by `GiftRequired` or the new event); the new lesson order and `requiredLessons`; the
scripted runs' differences; the route, the screenshots' paths and the time estimate; test counts from the full run, with and without
models; goldens re-recorded or not, and why; bugs found and fixed; core gaps found; known-not-fixed; the text for `docs/game/lessons.md` and
`docs/game/curriculum-plan.md` for the orchestrator to paste.
