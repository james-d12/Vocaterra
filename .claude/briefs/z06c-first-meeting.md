# Z06c: a first-meeting event, and Rosa asks the player's name

You are implementing Z06c for the Vocaterra repository (C#, .NET 10). The language core is the engine Vocaterra.Nlp, the Spanish pack
Vocaterra.Nlp.Es and the Vocaterra.Nlp.* projects; the game is Vocaterra.Game.Core (the engine-free logic), Vocaterra.Game (MonoGame),
Vocaterra.Host and tools/Vocaterra.SpeechRender. This milestone is in the game and its content.

Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/z06c`, already on branch `Z06c-first-meeting` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `Z06c: `. Do not push your branch; never push
or merge `feature/lessons` or `main`. When you finish, leave the worktree on your branch, clean.

## Why

The rebuilt lessons teach «Me llamo {player}» in lesson 1, and the owner wants the name to come back naturally when a new person asks it
(D-game-38; the owner's review: repeating the name "doesnt come across natural" when someone who knows it asks). The owner accepted the
phase 2 draft (`.claude/briefs/z06-phase2-draft.md`): the name is asked inside lessons 4, 5 and 7, and **in free talk only by Rosa, the
innkeeper, on day 1**, because the player meets her before any village lesson. Read the draft's section 4 first (what it takes per NPC:
Rosa opens on `innkeeper.offer`, «¿Quieres una habitación?», `when: first`, with no `ask_name` transition); then the innkeeper's agent
(`content/game-v1/agents/innkeeper.json`), her NPC file (`game/npcs/innkeeper.json`), her prompts (`prompts/prompts.json`: `inn-offer`
and the others she uses), her lines in `dialogue/dialogue.json`, how the smith and the farmer already answer `ask_name` (`smith_name`,
`farmer_name` in their agents), `GuideSession.HasMet` and where an NPC's opening host event is raised, and the tests that drive Rosa (the
Y06 tests, the scripted runs r20 and r40 that answer «sí» to her first line).

## What to build

1. **A first-meeting event.** When the player opens talk with an NPC they have not met (`HasMet` false), the game raises a host event
   `<npc>.meet` that the NPC's agent can open on; an agent that has no transition on it behaves exactly as today (nothing else changes for
   the other NPCs). Data-driven: no NPC id in code.
2. **Rosa on day 1.** Her first opening greets and asks the name: «¡Hola! Soy Rosa. ¿Cómo te llamas?» (or the nearest A1 line her voice
   renders well); the player's «Me llamo {player}» (also «Hola, me llamo {player}», «Soy {player}») is read as `ask_name` (allow it at that
   prompt; the recognizer gets the name through Z02b's host phrases on turns that allow `ask_name`); she answers «Mucho gusto, {player}…»
   only if rendered speech can carry the name — else «Mucho gusto.» — and goes on to her room offer as today («¿Quieres una habitación?»).
   A miss or «no sé» falls forward to the offer (she never blocks the player). From the second meeting on she opens on the offer as today.
3. **Speech and content.** New lines in her voice, rendered (`scripts/prerender-speech.sh` or the loop's `--speech`); their English; the
   prompt and answer set; the content loop and the lint clean.
4. **Tests.** The event raised once per NPC on the first opening and never again (saved with `metNpcs`); Rosa's exchange with a non-default
   name (for example «Siobhán»), a miss, and the second meeting; the existing Y06 tests and the scripted runs r20 and r40 updated for the new
   first exchange, not weakened (run `scripts/scripted-runs.sh` before and after for r20, r40 and any run that meets Rosa; explain every
   difference).

## Rules

A game milestone edits the game projects and their tests, `content/game-v1`, `content/locale`, `content/schema`, `content/PHRASES.md`,
`content/grammar`, `content/speech-index.json`, `docs/game/` and `scripts/scripted-runs.sh` (not either implementation-plan.md or
decisions.md, `docs/game/curriculum-plan.md`, `docs/README.md`, `docs/game/running.md`, `docs/game/lessons.md` or
`docs/game/architecture.md`: give the text in your report). It takes the core as it is: a line the core misreads is a core gap to report,
never to patch in the game. Another agent is editing the bundle's `intents.json` (M104) and another the lesson code (Z06b) at the same
time: keep your changes to Rosa's files and the event, and expect to merge `feature/lessons` (with a `manifest.json` conflict resolved by
`scripts/rehash-bundle.sh`) before your full run.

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

Branch, commit SHAs, worktree path, `git diff --stat` against `feature/lessons`; the event as built (where it is raised, how saved); Rosa's
new states, lines and prompt; the CLI results for the player's name lines at her prompt; the scripted runs' differences; test counts from
the full run; bugs found and fixed; core gaps found; known-not-fixed; the text for `docs/game/lessons.md` or the NPC docs for the
orchestrator to paste.
