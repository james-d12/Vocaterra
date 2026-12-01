# Z04b: the owner's review of lessons 1 to 3 applied

You are implementing Z04b for the Vocaterra repository (C#, .NET 10). The language core is the engine Vocaterra.Nlp, the Spanish pack
Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects; the game is Vocaterra.Game.Core (the engine-free logic), Vocaterra.Game
(MonoGame), Vocaterra.Host and tools/Vocaterra.SpeechRender. This is a content milestone of the game: it reworks the first three lessons
(Luna's, the guide) after the owner's review, with their phrase rows, Luna's lines and their speech, their English and their tests.

Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/z04b`, already on branch `Z04b-lesson-review` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `Z04b: `. Do not push your branch: it stays
local and the gate merges it from there. Never push or merge `feature/lessons` or `main`. When you finish, leave the worktree on your
branch, clean, and remove any extra worktree you made.

## Why

The owner read lesson 1 and said of step `h10-long` («Aquí todos hablamos español, y tú también vas a hablar español.», said fast so the
player has a reason to ask «Otra vez, por favor»): "this is confusing to the player. Why do we have this in here? its also too
complicated". And: "the first lesson we end it by saying me llamo james again. Which can be fine, as we need to repeat and test the user,
but it doesnt come across natural." An Opus review of the three lessons followed: **read `.claude/briefs/z04b-review.md` in full first**
(about 100 lines; its step tables quote every line). Its verdict: the spine and the short lines are right; the odd moments come from
steps that exist to trigger a feature rather than from the conversation. **The owner accepted all of its proposals** ("yes apply all
changes") and chose the new camp-task line «Necesitas madera, frutas y agua.» for the fast line.

## Read first (the sections named, not whole files)

CLAUDE.md; `.claude/briefs/z04b-review.md` (all); `docs/game/curriculum-plan.md` sections 3.1 to 3.6 (the principles, the budgets, the
three lessons as planned); `docs/game/lessons.md` (search for the step types you touch: `model`, `listen`, `repeat`, `answer`, `build`,
`explain`, `recap`, and "Luna's two classes (Z04"); the three lessons `content/game-v1/game/lessons/first-words.json`, `first-class.json`,
`tengo-y-necesito.json` and `personas.json` (`p0-hello` only); their English in `content/locale/en/lessons.json`; the rows they use in
`content/game-v1/game/phrases.json` and `content/locale/en/phrases.json`; Luna's lines in `content/game-v1/dialogue/dialogue.json`; the
tests that pin these lessons (`tests/Vocaterra.Game.Core.Tests/Language/Lessons/HolaLessonTests.cs`, the Z04 lesson tests next to it,
`LessonBudgetTests.cs` and its `RewrittenLessons`); `content/README.md` "The edit loop". Use `.claude/briefs/z04-luna-classes.md` as a
reference for how Z04 built these lessons (its CLI checks, its step tables).

## What to change

### Lesson 1, «Hola» (`first-words`; 16 steps to 15)

1. **The fast line.** `h10-long` no longer plays «Aquí todos hablamos español…». Luna tells the player what the camp needs, at normal
   speed: **«Necesitas madera, frutas y agua.»** ("You need wood, fruit and water."; a new Luna line, rendered; it matches the camp list in
   `objectives/camp.json`). The step's English: "{npc:guide} tells you what the camp needs. She speaks fast. Did you catch it?" (rename
   the step id if you like, e.g. `h10-fast`). Remove the old line, its phrase row `todos-hablamos-espanol`, its English and its speech
   files when nothing else uses them.
2. **The English must not give the answer away.** Find out (code and a screenshot) whether a `model` step shows its translation at once.
   If it does, the player has nothing to catch and the quiz in `h12` is answered before it is asked: make the English of that line appear
   only after the quiz, by the smallest change (a content-only route if one exists, such as a different step type; else a small runner or
   drawing change in the game projects, with a test). Say which route you took.
3. **`h11-again`** («Otra vez, por favor») stays: she repeats her last line, now the camp-task line.
4. **`h12-task`** quizzes that line ("What does the camp need?"): the right option is wood, fruit and water; **no wrong option names
   anything on the camp list** (today's "You need water and bread" is half true). Decide whether `guide.lesson.task.1` («Necesitas madera y
   frutas.») is still needed anywhere; drop it if not.
5. **Cut `h14-introduce`** (the second «Me llamo {player}»). The lesson ends on the goodbye (`h15-bye`, «¡Hasta luego!» then «Adiós»), then
   the camp controls (`h13-camp`, moved after the goodbye so it is the last thing read before play), then the recap. Fix the recap's English
   if it lists the cut step.
6. **«¿Y tú?» at `h8-ask-how`.** Accept it as asking back if the core reads it so at that prompt (check on the CLI). If it does not, it is
   a core gap: report it, do not patch it.
7. **The budget.** Lesson 1 must stay within its plan budget (the new items, and at least 40 percent speaking steps; the review counts 6
   of 15). If the speaking share falls under the floor, add «Gracias» after the task with Luna's existing «De nada.» heard, as the review
   suggests, and say so.

### Lesson 2, «¿Qué es esto?» (`first-class`; 18 steps)

1. **`q0-name`**, Luna asking a name she already knows, becomes the player asking her back «¿Qué tal?» (a build step) and Luna answering
   with her existing «Muy bien, gracias.».
2. **Cut `q1-say-wood`** (the player only echoes «Es madera»); `q2-name-wood` becomes a plain answer step, the first time the player says
   it.
3. **`q4-yes`'s help** drops the sentence that «si» without the accent means "if" (the plan removed it).
4. **What Luna "holds up".** Check whether anything is drawn for the log, the bottle or the fruit she shows. If nothing is, make each
   step's English say what she points at (a log by the fire, the water bottle, a fruit), so «esto» refers to something.
5. **The offer** «¿Quieres una clase? ¿Sí o no?» comes before «Sí» is taught (`q4-yes`): make its English tell the player what to say
   («Sí» = yes) so the first answer is not a guess.

### Lesson 3, «Tengo y necesito» (`tengo-y-necesito`; 18 steps to 17)

1. **The contradiction.** `t1-have` has Luna say «Tengo agua.» and `t4-long` has her say «No, no tengo agua.». `t1-have` becomes **«Tengo
   madera.»** (a new Luna line, rendered), so her later «¿Necesitas madera?» is a real offer of her wood. Retune the English and any step
   that leaned on «Tengo agua».
2. **Move `t5-build`** («Necesito agua, pero no tengo agua.») to just after `t3-have-wood`, before she says where the water is: the lesson
   runs problem, question, answer, «Más despacio», thanks. Check the line is still credited after the move (the negation match).
3. **Cut `t2-chain-1`** (it repeats «Sí, tengo madera» from two steps before). Have Luna ask **«¿Qué tienes?»** (a new line, heard)
   before the chain, if the core reads the player's answers there; else leave it out and say why.
4. **The warm-up `t0-what`** copies lesson 2's `q2-name-wood`: use the fruit and «Es una fruta.» instead (a new phrase row if needed).

### Across the lessons

1. **The name comes back when a new person asks it.** In `personas` `p0-hello`, the villager asks «¡Hola! ¿Cómo te llamas?» and the player
   answers «Hola, me llamo {player}.» (reuse Z02's `me-llamo-player` row and the prompt it uses). Look at Rosa's (the innkeeper's) first
   greeting on day 1: if her free talk can ask the name with the existing `ask_name` handling and one line, do it; else report what it
   would take. Do not touch the rest of `personas` (its long "Session 2" block is phase 2's).
2. **Luna's free-talk greetings** above what lessons 1 to 3 teach («¿Qué buscas?», «¿En qué te ayudo?» and any like them in her greeting
   pool): replace them with lines built from those lessons («¡Hola, {player}! ¿Qué tal?», «Hola. ¿Quieres agua?» and the like). Keep the
   pool's size and ids where you can; render the new lines.
3. **Fruit** comes as «frutas», «una fruta» and «fruta» across the three lessons: keep the forms each line needs, and make each phrase's
   English card gloss the form it uses.
4. **Small follow-up:** `game/checks.json`'s `about` still says the pilot's battery is 31 items; it is 36 since Z04 (check the number the
   battery tests pin after your changes).

### Limits

Every new Spanish line A1, short, from what the lessons teach; no new intent; each lesson within its budget in `LessonBudgetTests`
(update `RewrittenLessons` to the new metrics and say what moved). If a proposal does not work in the game or the core (a line the core
misreads, a budget the change breaks), choose the nearest version that does and say why. A wrong grade is a core gap to report, never
something to patch in the game.

## Tests

Update the lessons' own tests for the new steps and lines (the step id lists, the lines, the credits, the build and answer steps), and add
tests for what this milestone fixes: the camp-task line and its quiz (no wrong option on the camp list), no second «Me llamo» in lesson 1,
the translation not shown before `h12` (if you changed how it is shown), lesson 3's order (the build before `t4-where`), `p0-hello`'s name
answer with a non-default player name. A regression check is a C# test, never a script with text baselines.

## The content loop (D-game-10 and D-game-12; content/README.md "The edit loop")

- **Try the core first** on every said phrase, variant and error example at its prompt
  (`tools/Vocaterra.Nlp.Cli -- eval --transcript "<text>" --prompt <id> --content content/game-v1`, built once to your scratchpad).
- **After each round of content edits** run `scripts/content-loop.sh --grammar --speech` directly (never under `scripts/limited.sh`). Read
  every grammar finding; fix the content or waive with a reason.
- **When the goldens or the identity baseline move,** re-record them in a commit of their own, listing which entries moved and why, and
  re-run `scripts/test.sh project tests/Vocaterra.Nlp.Golden.Tests`. Never weaken a fuzz oracle.
- **Scripted runs:** `scripts/scripted-runs.sh` before and after for the runs that touch lessons or checks (r04, r05, r06, r09, r10, r16
  and any that runs `first-words`, `first-class` or `tengo-y-necesito`); explain every difference.
- **The learner's route:** a new world from the title with a typed name, lesson 1, then lessons 2 and 3, then `personas` offered; a
  screenshot of lesson 1's fast line and of its quiz. Your estimate of each lesson's time in minutes.
- **CI's case:** the full suite once without models (`VOCATERRA_MODELS_DIR` an empty folder under your scratchpad).

## Resources, environment and output

- Run every dotnet restore, build, test, format and run, every `scripts/content.sh` call, every speech render and every screenshot run
  through `scripts/limited.sh` (builds `-m:4`, tests `-m:2`); `scripts/test.sh` and `scripts/content-loop.sh` call it themselves. Never
  start two heavy commands at once (no `&`, no background builds). **Waiting**: run a long command with the Bash tool's
  `run_in_background: true`, end your turn and wait for its notification; never poll with `sleep` or `pgrep` loops, never `nohup ... &`.
  **Merge `feature/lessons` into your branch before your one full run** (`scripts/test.sh full`), and report only after it has finished.
  **After your full run, if you change anything, run `scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` and the touched
  test classes again.** Exit 137 means the cap killed it: lower the parallelism.
- Prefix every command inline with `PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1`; the sandbox refuses a command
  line with the words `eval` or `hash` (use a wrapper script in your scratchpad); model-gated tests read
  `VOCATERRA_MODELS_DIR=$HOME/.local/share/vocaterra/models`; game runs need `DISPLAY=:0`, a Release build, `--far-view off`, scratch
  `--saves-dir` and `--settings-file`.
- Heavy output to log files in your scratchpad; print at most 30 lines; `sed -n` ranges under about 150 lines.

## Rules

- A game milestone edits the game projects and their tests, `content/game-v1`, `content/locale`, `content/schema`, `content/PHRASES.md`,
  `content/README.md`, `content/grammar`, `content/speech-index.json`, `assets/`, `docs/game/` and `scripts/scripted-runs.sh`; it takes the
  core as it is (except re-recording goldens and the identity baseline a content edit moved). Engine code only in `src/Vocaterra.Game`; no
  System.Random and no clock in the evaluation path.
- Do not edit either implementation-plan.md, either decisions.md, `docs/game/curriculum-plan.md`, `docs/README.md`,
  `docs/game/running.md`, `docs/game/lessons.md` or `docs/game/architecture.md`: give the text for them in your report.
- Never create or edit anything under `.github/workflows/`. The save format stays version 14.

## Gate (from the repository root)

`scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings); `scripts/test.sh full` (about 15,600 passed on
`feature/lessons`); `scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh scripts/content.sh
validate` passes, with the lint at A2 clean and `--validate-content` holding the three lessons at A1. Do not commit bin/, obj/ or
artifacts/.

Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_01F9jKDfob4CetWsAfjxrM23

## Report, one page

Branch, commit SHAs, worktree path, `git diff --stat` against `feature/lessons`; each of the three lessons' step list after the change
(id, type, line) and its metrics row (old and new); every proposal of the review as applied, changed (and why) or not done (and why); the
translation route for the fast line; every new Spanish line and the rows added, changed and removed; the CLI results for each said phrase
and variant; the scripted runs' differences; the route check, the screenshots' paths and the time estimates; test counts from the full
run, with and without models; goldens re-recorded or not, and why; bugs found and fixed; core gaps found; known-not-fixed with reasoning;
the text for `docs/game/lessons.md` and for `docs/game/curriculum-plan.md` sections 3.4 to 3.6 for the orchestrator to paste; anything left
undone and why.
