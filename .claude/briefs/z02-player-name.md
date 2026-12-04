# Z02: the player's name and the build step

You are implementing Z02, the player's name and the build step, for the Vocaterra repository (C#, .NET 10). The language core is the
engine Vocaterra.Nlp, the Spanish pack Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects; the game is Vocaterra.Game.Core
(the engine-free logic), Vocaterra.Game (MonoGame), Vocaterra.Host and tools/Vocaterra.SpeechRender. This milestone's work is in the game.

Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/z02`, already on branch `Z02-player-name` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `Z02: `. Do not push your branch: it stays
local and the gate merges it from there. Never push or merge `feature/lessons` or `main`. When you finish, leave the worktree on your
branch, clean, and remove any extra worktree you made.

Resources (the machine has crashed from overload): run every dotnet restore, build, test, format and run, every scripts/content.sh call
and screenshot run through scripts/limited.sh (for example `scripts/limited.sh dotnet build Vocaterra.sln -warnaserror -m:4`; tests with
`-m:2`). scripts/test.sh calls it itself: run it directly. Never start two heavy commands at once (no `&`, no background builds, no
parallel test runs). **Waiting**: run a long command with the Bash tool's `run_in_background: true`, end your turn and wait for its
notification; never poll with `sleep`, `until grep ...; do sleep` or `pgrep -f` loops, and never start a run with `nohup ... &`. While
iterating run `scripts/test.sh fast` plus the test classes you touch (`scripts/test.sh project <test project>` with a `--filter`);
**merge `feature/lessons` into your branch before your one full run**, then run `scripts/test.sh full` once and report only after it has
finished. Exit 137 means the cap killed it: lower the parallelism, do not work around the cap.
Game runs (screenshots): a Release build; `scripts/limited.sh timeout 900 <command>`; `--far-view off`; one batch script for all the
screenshots. Always pass scratch `--saves-dir` and `--settings-file`; never touch `~/.local/share/vocaterra/saves` or the real
`settings.json`.
Environment: prefix every command inline with PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1 (the sandbox may
reject a bare `export`, and it refuses a command line containing the words `eval` or `hash`).

Read first: CLAUDE.md; docs/game/curriculum-plan.md sections 3.3, 3.4 and 3.8 (this milestone builds them); docs/game/decisions.md
D-game-37 and D-game-38; docs/game/implementation-plan.md section 4.18 (the Z02 row) and section 6; docs/game/architecture.md (the title
and lesson parts only); docs/process/code-guidelines.md; then the files to change: `src/Vocaterra.Game.Core/Title/` (`TitleScreen.cs`,
`TitleTypes.cs`, `TextField.cs`), `src/Vocaterra.Game/UI/Title/TitleDrawer.cs`, `src/Vocaterra.Game.Core/Worlds/WorldMeta.cs` and
`WorldStore.cs`, `src/Vocaterra.Game.Core/Save/SaveGame.cs` (`CurrentVersion = 12`), `src/Vocaterra.Game/Startup/LaunchOptions.cs`
(read only the parts you change), `src/Vocaterra.Game.Core/Content/LocaleText.cs` (the `{npc:…}` and `{key:…}` placeholders),
`src/Vocaterra.Game.Core/Language/Lessons/LessonBook.cs` (step parsing), `LessonRunner.cs` (`View` about line 456, `MatchesPhrase` about
line 1230), `src/Vocaterra.Game.Core/Npc/Greeting.cs`, `content/schema/lesson.schema.json`, `content/locale/en/ui.json` and the tests in
`tests/Vocaterra.Game.Core.Tests/` for the title, saves, locale and lessons. Read the sections named, never whole long files.

## What to build

1. **The name on the New game page.** A **Your name** text field above the world name: 1 to 20 characters of letters (any script),
   spaces, apostrophes and hyphens, trimmed, inner spaces collapsed. Start is refused while it is empty or invalid, with a short message
   in the page's existing style. Keyboard and mouse as the other text fields. The strings go in `content/locale/en/ui.json` and the
   menu's key list.
2. **Stored per world.** The name goes in the save (`SaveGame` version 13; no migration, an older save is refused as today for an old
   version) and in the world's metadata, so Load shows it in the world's detail line. A session exposes it to the lesson and locale code
   (one place, read-only after the world starts).
3. **Automation.** `--name <text>` sets it for a run that skips the title (`--no-title`, `--seed`, `--load` refuses it with a clear
   message since the save holds the name, `--world`, `--playtest`, a scripted run). Without the flag a skipped title uses a fixed default
   (`Sam`; check that the Vosk model knows it by searching the model's `graph/Gr.fst` symbol table for the length-prefixed bytes, as the
   plan's 2.3 did, and pick another short common name if not). A bad name is refused like the other flags. Add it to the help text.
   Grep `scripts/` and `tests/` and keep every existing launch working.
4. **`{player}` in text.** `LocaleText` fills `{player}` with the name wherever lesson text, a translation, a help or retry line, the
   recap, the summary card or the book shows a string; the validator accepts `{player}` as known. A phrase's Spanish may carry it too
   (the coming row `me-llamo-player`, «Me llamo {player}.»): the strip, the book's phrase list and the summary card show it filled. The
   core is never given `{player}`: grading uses what the player said.
5. **The name step and the joined step.** Check with a test fixture lesson (in the tests, not in `content/game-v1`) that an `answer` step
   whose phrase has intent `ask_name` and `person: "1sg"` credits `me llamo ana`, `me llamo siobhan` and a bare `me llamo` (the name lost
   to the recognizer's `[unk]`), and gives the person retry for `¿cómo te llamas?`. Then a joined step: a phrase «Hola, me llamo
   {player}.» with intent `ask_name` must credit `hola me llamo ana` (the line read through `Greeting.Rest`, as NPC turns are) and give the
   ordinary retry for a bare `hola`. If lesson turns do not go through `Greeting.Rest` today, route them through it the way the NPC
   turn does (one shared path, not a copy).
6. **The build flag.** A `repeat` or `answer` step may carry `build: true` (schema, `LessonBook`, the validator). While such a step
   waits, the strip shows the step's English text and no Spanish of the phrase; pressing H (help) shows it, and after the player's turn
   the strip shows the right Spanish as it does after a miss today. Grading, retries, fail-forward and review spacing are unchanged. An
   `answer` step's NPC line is still shown.
7. **Tests** (C# only, in the owning test projects): name validation (accepted and refused examples, including a name with an accent,
   a hyphen and an apostrophe), the save round trip at version 13 and refusal of 12, the metadata in the Load list, `--name` parsing and
   the default, `{player}` filling and its validator rule, the name and joined steps (item 5), the build flag's view before help, after
   help and after a turn.
8. **Screenshots** (one batch script, Release, `--far-view off`, scratch saves and settings): the New game page with a name typed, and
   with the empty-name message, at 1920 x 1080 and at 800 x 600 at 150 percent text; the Load page showing the name. Look at each picture
   and fix what overlaps or clips. List the files in your report (not committed).

## Rules

A game milestone edits only the game projects, their tests, content/locale, assets/ and docs/game/, and takes the core as it is (do not
edit a Vocaterra.Nlp project or docs/nlp/; a missing core call stops that part: report it). This milestone does not edit
`content/game-v1`; the lesson, its rows and the prompt `lesson-my-name` are Z03's. Passing the name to the recognizer is Z02b's, after the
core's Z01. A regression check is a C# test, never a script with text baselines. Never create or edit anything under .github/workflows/;
do not edit either implementation-plan.md or either decisions.md, or docs/README.md, docs/game/running.md, docs/game/saves.md,
docs/game/lessons.md and docs/game/architecture.md (the orchestrator does: give the text for them in your report). Engine code only in
src/Vocaterra.Game (D-game-1): the field's model and validation belong in Vocaterra.Game.Core/Title, the drawing in Vocaterra.Game/UI/Title.
No System.Random and no clock in the lesson or title logic.

## Gate (from the repository root)

`scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings); `scripts/test.sh full` (about 14,400 passed
on `main`); `scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh scripts/content.sh validate`
passes. Do not commit bin/, obj/ or artifacts/.

Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_01F9jKDfob4CetWsAfjxrM23

## Report, one page

Branch, commit SHAs, worktree path, `git diff --stat` against `feature/lessons`; the default name and how you checked the model knows it;
whether lesson turns went through `Greeting.Rest` before, and what you changed; test counts from `test.sh full`; the screenshot files and
what you fixed after looking at them; bugs found and fixed (where, symptom, fix, test); known-not-fixed with reasoning; files touched
outside the title, save, locale and lesson code; a short paragraph each for docs/game/running.md (`--name`), docs/game/saves.md (version
13) and docs/game/lessons.md (`build`, `{player}`) for the orchestrator to paste; anything left undone and why.
