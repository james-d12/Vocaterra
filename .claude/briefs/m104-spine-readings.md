# M104: the spine's readings for phase 2 (bundle `intents.json`)

You are implementing M104 for the Vocaterra repository (C#, .NET 10). The language core is the engine Vocaterra.Nlp, the Spanish pack
Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects; the game is Vocaterra.Game.Core, Vocaterra.Game, Vocaterra.Host and
tools/Vocaterra.SpeechRender. This milestone is a core milestone done entirely in the bundle's intent grammar
(`content/game-v1/intents/intents.json`, which the core reads; the core's tests and goldens run on this bundle).

Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/m104`, already on branch `M104-spine-readings` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `M104: `. Do not push your branch; never push
or merge `feature/lessons` or `main`. When you finish, leave the worktree on your branch, clean.

## Why

The village lessons of the game's Z series, phase 2 (D-game-38; the owner accepted the draft `.claude/briefs/z06-phase2-draft.md`), need
the core to read three kinds of line it misreads today. The draft's section 5 has the CLI evidence and fixes it tried on a scratch copy of
the bundle: **read section 5 (gaps G1, G2, G4) first**, then the lessons that use them (sections 2 and 3: lesson 4 step 13, lesson 6 step 7,
lesson 7).

## What to build

1. **G1, buying with the spine.** At a shop prompt (`stall-need`, `baker-open`, and any other prompt where `request_item` is allowed),
   `quiero comprar pan`, `necesito comprar pan`, `puedo comprar pan` (with an article, a number and «por favor» optional) read as
   `request_item {item}` like `quiero pan, por favor` does. `voy a comprar pan` stays `state_action` (a plan, not an order), and at a
   lesson prompt that allows `state_want` but not `request_item` (`lesson-want`) `quiero comprar pan` still reads `state_want` (check it).
2. **G2, more infinitives after the spine.** `buscar`, `hacer` and `vender` work after `quiero`, `necesito`, `puedo`, `voy a`, `tengo que`
   like `comprar`, `comer`, `beber` and `ir` do: `puedo buscar madera`, `quiero buscar madera`, `necesito buscar madera`, `puedo hacer pan`,
   `quiero vender fruta` read `state_action {item}` at `lesson-wood-plan` and the open prompts that allow `state_action`.
3. **G4, a person's name as the subject.** `domingo quiere madera`, `luz necesita pan`, `domingo tiene madera`, `mar tiene fruta` read with
   `{item: madera}` (etc.), not the name as the item, in `state_want` and `state_have`, as `state_action` already does. Use the NPCs' names
   (`luz`, `domingo`, `mar`, `león`, `luna`, `pablo`, `rosa`, `tomás` or whoever the content names; check `game/npcs/`), not a guess.
4. **Examples and tests.** Each new reading gets examples in `intents.json` (the file's own example lists) and C# tests in the core's test
   projects at the prompts above (a test class of your own, so other milestones' merges stay clean), including the negative cases: `voy a
   comprar pan` stays `state_action`; a slip like `yo quiere comprar pan` is still graded as a person slip; the negated forms (`no quiero
   comprar pan`) keep their negation.
5. Nothing that read correctly before reads differently: run the core suite and the goldens; re-record the end-to-end goldens or the
   identity baseline only if this edit moved them, in a commit of their own, with every moved entry explained.

## Rules

Edit only `content/game-v1/intents/` (and the bundle's `manifest.json` through the content tools), the core's test projects, the goldens
and baselines this edit moves, and `docs/nlp/` only for the intents' documentation if it lists grammar rules. No engine code (if a fix needs
engine code, stop that item and report it). Do not edit either implementation-plan.md or decisions.md, `docs/README.md` or `docs/game/`:
give the text in your report. Another agent is changing game code (Z06b) and another the innkeeper's content (Z06c) at the same time; keep
to your files.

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

Branch, commit SHAs, worktree path, `git diff --stat` against `feature/lessons`; the rules added (quoted); the CLI results for every line
named above, before and after, at each prompt; goldens or baseline re-recorded or not, and which entries moved; test counts from the full
run; anything that did not work and why; core gaps found on the way.
