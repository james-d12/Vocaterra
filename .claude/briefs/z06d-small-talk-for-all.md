# Z06d: the same small talk with every NPC, and the way to the village in lesson 1

You are implementing Z06d for the Vocaterra repository (C#, .NET 10). The language core is the engine Vocaterra.Nlp, the Spanish pack
Vocaterra.Nlp.Es and the Vocaterra.Nlp.* projects; the game is Vocaterra.Game.Core (the engine-free logic), Vocaterra.Game (MonoGame),
Vocaterra.Host and tools/Vocaterra.SpeechRender. This is a content milestone of the game (with a game test, and a small game change only if
the arrow needs one).

Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/z06d`, already on branch `Z06d-small-talk-for-all` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `Z06d: `. Do not push your branch; never push or
merge `feature/lessons` or `main`. When you finish, leave the worktree on your branch, clean.

## Why: the owner's words (2026-12-01)

1. "we can ask 'que haces' for the blacksmith and farmer, but we should be able to ask these for all npcs ... like commenting on the
   weather".
2. "when asking que tal, the npcs come back with 'fine', but they dont ask you how you are".
3. "shouldn't the guide point you in the direction of the village in some way? Perhaps teaching you the word for village?"

The orchestrator's audit of the eight agents (`content/game-v1/agents/*.json`, transitions by intent): every agent takes `greet`,
`ask_wellbeing`, `state_wellbeing`, `ask_weather`, `state_weather`, `thank`, `confirm`, `deny`, `dont_know`, `ask_help` and `farewell`. But
`ask_activity` («¿Qué haces?») only the smith and the farmer; `ask_name` («¿Cómo te llamas?», the player asking the NPC's name) only the
smith, the farmer and the guide; `ask_directions` («¿Dónde está…?») only the fisher, the guide and the villager; `ask_repeat` and
`ask_slower` («Otra vez», «Más despacio») only the baker and the guide; and seven `<npc>_well.1` replies are «Bien, gracias.» (only the
villager's adds «¿Y tú?»).

## Read first (the sections named, not whole long files)

CLAUDE.md; the eight agents and their prompts (`content/game-v1/prompts/prompts.json`), the lines in `dialogue/dialogue.json`, the NPC
files `game/npcs/*.json` (names, places); how the smith and the farmer answer `ask_activity` and `ask_name`, how the fisher and the villager
answer `ask_directions` (the places, `fisher.point`, the beacon), how the baker and the guide answer `ask_repeat`/`ask_slower`, and how the
game handles «otra vez» and «más despacio» outside the agents (the talk panel's Repetir and Más despacio buttons, `RepeatUses`); the
existing tests that require every state and prompt to take the social and weather intents (find them: Z06c found them when it added Rosa's
`meeting` state); lesson 1 `content/game-v1/game/lessons/first-words.json` (steps `h10-fast` to `h14-camp`) and its English; the camp
objective `game/objectives/camp.json` (`onComplete: point-inn`) and how a beacon target is set; `docs/game/lessons.md` "The owner's review
of the three Luna lessons (Z04b)".

## What to build

1. **One small-talk set for every NPC.** Each of the eight agents answers, in every free-talk state where the weather is answered today:
   - **«¿Qué haces?»** (`ask_activity`): the NPC's job in one short A1 line in their voice (for example the baker «Hago pan.», the fisher
     «Pesco en el río.», the shopkeeper «Vendo cosas en la tienda.»; Luna's must fit her role as the guide); keep the smith's and the
     farmer's.
   - **«¿Cómo te llamas?»** (`ask_name`, the player asking): «Me llamo <name>.» (or «Soy <name>.») with the name the content gives each NPC;
     keep the existing ones. (This is the player asking the NPC; the NPCs asking the player stay as decided: lessons 4, 5, 7 and Rosa.)
   - **«¿Qué tal?»** (`ask_wellbeing`): «Bien, gracias. ¿Y tú?» for all eight; the player's answer («Bien», «Muy bien, gracias») is taken by
     the existing `state_wellbeing` transitions, which must answer it fittingly after the question (check each NPC's reply reads well
     after «¿Y tú?»).
   - **«¿Dónde está…?»** (`ask_directions`): every NPC can point the player to the village places the way the fisher or the villager does
     (reuse their lines or pattern; an NPC who cannot know a place says so in A1).
   - **«Otra vez» and «Más despacio»:** find out whether the game handles them for every NPC already (outside the agents); if it does, say
     so and add a test that pins it for an NPC without the transitions; if not, make them work for all eight.
   - Each NPC's prompts allow these intents (and the answer sets list the player's lines); every new line rendered in the NPC's voice; the
     English in `content/locale/en/lines.json`.
2. **A test that keeps it so:** extend the existing small-talk/weather test (or add one beside it) so that every agent, in every free-talk
   state, takes the whole set (`ask_activity`, `ask_name`, `ask_wellbeing` with «¿Y tú?», `ask_directions`, and «otra vez»/«más despacio»
   by whichever route serves them), so a new NPC or state cannot miss one.
3. **Lesson 1: the way to the village.** After the camp task, Luna says **«Hay agua en el pueblo.»** (a heard line in her voice, with the
   English "There is water in the village (el pueblo)" and the step's text saying she points down the road), replacing the English-only
   "Water is in the village." in `h14-camp`. Place it where it reads naturally (after the quiz on the camp task, before the goodbye, or as
   part of the controls step); the player only hears it, so lesson 1's new-item budget does not move (check `LessonBudgetTests`). Lesson 3's
   «No, no tengo agua. Hay agua en el pueblo.» stays as the callback.
4. **The arrow while water is open.** While the camp's water step is open, the beacon (the on-screen arrow) points at the village's water
   (where `bottle_filled` can happen); after the camp it points at the inn as today. Data-driven if the objective data allows (a step-level
   pointer, or an effect on the objective's start); else the smallest game change, with a test. No NPC or place id in code.

## The content loop

- **Try the core first** on every line the player says to each NPC at that NPC's prompt (the CLI): «¿qué haces?», «¿cómo te llamas?», «¿qué
  tal?» then «bien, gracias», «¿dónde está la panadería?», «otra vez», «más despacio». A wrong grade is a core gap: report it.
- **After each round of content edits** run `scripts/content-loop.sh --grammar --speech` directly (not under `scripts/limited.sh`); build
  Release yourself first (the loop's build is Debug while its test step runs Release `--no-build`).
- **Scripted runs:** `scripts/scripted-runs.sh` before and after for the runs that talk to NPCs in free talk or run lesson 1 (r04, r05,
  r06, r09, r10, r16, r20, r30, r40 and any other that does); explain every difference.
- A screenshot of lesson 1 at Luna's new line and one of the arrow pointing to the village during the camp.

## Rules

A game milestone edits the game projects and their tests, `content/game-v1`, `content/locale`, `content/schema`, `content/PHRASES.md`,
`content/grammar`, `content/speech-index.json`, `docs/game/` and `scripts/scripted-runs.sh` (not either implementation-plan.md or
decisions.md, `docs/game/curriculum-plan.md`, `docs/README.md`, `docs/game/running.md`, `docs/game/lessons.md` or
`docs/game/architecture.md`: give the text in your report). It takes the core as it is. **Another agent (Z07) is building lesson 4 with
Pablo the shopkeeper at the same time and may edit `shopkeeper.json`, his prompts and lines:** do the shopkeeper last, keep your edits to
his agent small and separate, and merge `feature/lessons` before your full run (a `manifest.json` conflict: take either side and run
`scripts/rehash-bundle.sh`; resolve an agent-file conflict by keeping both sides' transitions).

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

Branch, commit SHAs, worktree path, `git diff --stat` against `feature/lessons`; a table of the eight NPCs and their new lines for each
question; how «otra vez» and «más despacio» are served; the test that guards the set; lesson 1's new line and where it sits, and its
metrics; how the arrow is done; the CLI results; the scripted runs' differences; the screenshots' paths; test counts from the full run;
goldens re-recorded or not; bugs found and fixed; core gaps found; known-not-fixed; the text for `docs/game/lessons.md` and the NPC docs
for the orchestrator to paste.
