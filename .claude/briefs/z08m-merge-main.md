# Z08m: merge main into the lessons series

You are implementing Z08m, "Merge main", for the Vocaterra repository (C#, .NET 10). The language core is the engine Vocaterra.Nlp, the
Spanish pack Vocaterra.Nlp.Es and the Vocaterra.Nlp.* projects; the game is Vocaterra.Game.Core (the engine-free logic), Vocaterra.Game
(MonoGame), Vocaterra.Host and tools/Vocaterra.SpeechRender. The task (the owner, 2026-12-02: "we also need to merge from main at some
point and fix any conflicts"): merge `origin/main` into `feature/lessons` and resolve every conflict so that both sides' behaviour
survives.

Where to work: `/home/james/Dev/Vocaterra/.claude/worktrees/z08m`, already on branch `Z08m-merge-main` cut from `feature/lessons`. Start
every command with `cd /home/james/Dev/Vocaterra/.claude/worktrees/z08m &&` and use absolute paths for file tools. Run `git fetch origin`
and `git merge origin/main` (no rebase, no squash). Commit the merge once its conflicts are resolved and the solution builds (message
`Z08m: Merge origin/main (PRs #87 and #88) into the lessons series`, listing the conflicted files and how each was resolved in the
body); commit later fixes separately with the prefix `Z08m: `. Do not push your branch. Never push or merge `feature/lessons` or `main`.
When you finish, leave the worktree on your branch, clean, with no process of yours still running.

## What each side did (the merge base is `c8f24f09`, the last main merge)

- **Main (PRs #87, #88; 24 commits, 188 files):** G01 undergrowth plants (targetable, picked, placed, rooted; nouns `flor`, `helecho`,
  `junco` and word cards); G02 short grass cleared by hand and modular placement requirements (plants on grass); G03 the game finds its
  speech models by itself and downloads the Vosk model in game; G04 rivers begin as springs, the water is exactly the channel,
  procedural rivers flow (`ProceduralGenerator.Version` moved); the save keeps `LeafDecay` and `GeneratorVersion` and refuses (strict) or
  migrates a save from another generator, and its digest is `ComputeSaveDigest` (no trash, no held stack) — **main left the save at
  version 13**; Settings "<" arrow, the workbench and inventory keys, the dialogue's text box history (Up/Down), test fonts per thread,
  clouds of varied shapes. Main's docs: `docs/game/findings.md`, `running.md`, `playtest.md`, its plan rows.
- **Lessons (this branch):** the Z series (lessons 1 to 5 rebuilt; the player's name; build steps; `LessonMetrics`, `LessonBudgetTests`;
  the first-meeting event; one small-talk set for every NPC; `pointPlace`/`pointWhile`; `OrderOfStepKnown`), core M102 to M106 (the
  opening's readings, negation, the spine's readings, the person of each clause, a transition's `negated` condition); **save version 14**
  (the player's name and K01's state byte), fixture `save-v14.json`; many new NPC lines and speech; the book's new lesson order.

## The rules for the meeting points

- **The save stays version 14** (current and oldest readable), carrying both sides' fields (`LeafDecay`, `GeneratorVersion`, the
  player's name, the state byte); no migration code (the game is unreleased). Main's generator check and `ComputeSaveDigest` apply. Bring
  main's fixture edits (`save-v13.json`, `save-v13-generator5.json`) into this branch's version 14 fixtures (a `save-v14-generator5.json`
  if main's tests need the old-generator case) and say what you did; tests that pinned version 13 follow version 14.
- **Code:** `SaveGame`, `SaveDocument`, `GuideSession`, `TitleScreen`, `AppGame`, `Program.cs`, `LaunchOptions` (both sides' options and
  help text), `WorldStart`, `LocaleText`: keep every feature of both sides. Tests: keep both sides' tests; where one side's test assumed
  the other's absence, change it to the merged behaviour and list it.
- **The bundle** (`content/game-v1`: `world.json`, `lexicon/game.json`, `cefr/a1.txt`, `provenance.json`, `GameDataTests`' counts,
  `SpeechLinesTests`' counts, `content/locale/en/*.json`, `content/speech-index.json`, the grammar strings and cache): a union of both
  sides' entries; the grammar cache merged by key. After a content merge, look for keys the auto-merge doubled (agent transitions, pools,
  English lines, lexicon entries), not only conflict markers. Then `scripts/rehash-bundle.sh` (takes either `manifest.json` side),
  validate, the A2 content gate (`scripts/content.sh lint content/game-v1 --strict --level a2 --fail-on-level --host-pools 'guide.*'`),
  and `scripts/content-loop.sh --grammar --speech` (directly, never under limited.sh); render only lines that have no speech and say
  which. Re-record the identity baseline and the end-to-end goldens only where the merge moved them, in their own commits, saying why.
- **The world:** G04 changed the generator, so the lessons' places (Luna's camp, the bakery beacon at 282,37,204, Mar's bridge, the well
  `pointPlace`) may have moved or changed: check that each lesson's `pointPlace`, beacon and route still lead to a reachable place (the
  lesson tests and a run in the game), and report any that moved.
- **The documents:** a union, keeping both sides' entries in order: `CLAUDE.md`, `docs/README.md`, `docs/open-items.md`,
  `docs/handovers/README.md`, `docs/game/decisions.md` (the register's rows for both), `docs/game/implementation-plan.md`,
  `docs/game/findings.md`, `docs/game/README.md`, `running.md`, `playtest.md`, `saves.md` (one description: version 14 with both sides'
  fields), `speech-checklist.md` (regenerate if it is generated), `src/Vocaterra.Game.Core/README.md`. For this milestone you may edit
  those files, only to resolve the merge; change no decision's wording.

## Resources and environment

Run every dotnet restore, build, test, format and run, every `scripts/content.sh` call, the prerender and every screenshot or scripted run
through `scripts/limited.sh` (builds `-m:4`, tests `-m:2`); `scripts/test.sh` and `scripts/content-loop.sh` call it themselves. Never
start two heavy commands at once; another agent may build on this machine, so a heavy command may wait for a slot: let it wait. Run a long
command with `run_in_background: true`, end your turn and wait for its notification; never poll with `sleep` loops, `pgrep -f` loops or
`nohup … &`. Exit 137 means the cap killed it: lower the parallelism. Set `VOCATERRA_RUNS_WORK` to a folder in your scratchpad for every
`scripts/scripted-runs.sh` call. Prefix every command with PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1 (the
sandbox refuses a command line containing the words `eval` or `hash`: use a wrapper script in your scratchpad). Model-gated tests read
VOCATERRA_MODELS_DIR=$HOME/.local/share/vocaterra/models (empty on this machine today; G03 may download the Vosk model in game — do not
download models in tests).

## Checks after the merge

1. The gate below.
2. Runs in the game from a new world (through limited.sh, `--mute --far-view off`): lesson 1 from the title with a typed name to its
   first steps (the arrow to the well while the camp's water is open); `--skip-to-session 2` Pablo's class to its end; `--skip-to-session
   4` Mar's class to `r6-where` (the beacon to the bakery); a save and load with the name and an edited block (the strict mode refuses a
   save from another generator, as main's tests say). Screenshots into your scratchpad: the river near the village under G04, a
   cleared patch of grass, Pablo's class.
3. The scripted runs r04, r05, r06, r09, r10, r16, r20, r30 before (on `feature/lessons`) and after: report each difference and its
   cause (G04's land, G01's plants, the lessons). Do not re-baseline anything the runs pin unless a test requires it, and say which.

## Gate (from your worktree's root)

`scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings); `scripts/test.sh full` (report the count and
compare with the two sides': `feature/lessons` at the commit you merge into, from `.claude/briefs/` reports or the last gate, and main's
from a run if you need it); `scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh
scripts/content.sh validate` passes; the A2 content gate clean; the full suite once without models (`VOCATERRA_MODELS_DIR` an empty
folder) passes; `bash scripts/license-scan.sh --offline` PASSED. Do not commit bin/, obj/ or artifacts/.

Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_01F9jKDcpKNUVTvRmAqwVv6Q

## Report, one page

Branch, commit SHAs, worktree path; the conflicted files and the resolution of each (one line each, grouped); the silent duplicates found;
the behaviour decisions where the two sides met (the save, the fixtures, the tests changed); the bundle hash and anything rendered or
recorded again; test counts with and without models; the runs in the game and the lesson places that moved; the scripted runs'
differences; anything Z07b and Z09 should know; known-not-fixed with reasoning. Leave out how you searched.
