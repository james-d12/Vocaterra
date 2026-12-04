# Z03: lesson 1, «Hola» (the new `first-words`)

You are implementing Z03, the new first lesson, for the Vocaterra repository (C#, .NET 10). The language core is the engine
Vocaterra.Nlp, the Spanish pack Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects; the game is Vocaterra.Game.Core (the
engine-free logic), Vocaterra.Game (MonoGame), Vocaterra.Host and tools/Vocaterra.SpeechRender. This milestone is a content milestone of
the game: the lesson, its phrase rows, Luna's new lines and their speech, the prompts and answer sets it needs, its checks and its English.

Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/z03`, already on branch `Z03-hola` cut from `feature/lessons`.
Commit after each item that builds and passes its tests, with the prefix `Z03: `. Do not push your branch: it stays local and the gate
merges it from there. Never push or merge `feature/lessons` or `main`. When you finish, leave the worktree on your branch, clean, and
remove any extra worktree you made.

## Read first (the sections named, not whole files: every line you read stays in your context)

- `CLAUDE.md`.
- `docs/game/curriculum-plan.md`: sections 1, 2.1, 2.3, 3.1, 3.2, 3.3, 3.4 (your lesson, step by step), 3.8 and 3.9.
- `docs/game/decisions.md`: D-game-10, D-game-12, D-game-25 and D-game-38 only.
- `docs/game/lessons.md`: the sections "Lessons are optional classes", "The opening, the guide's lesson and the ending (S17)", "The
  recycling check (Z05)".
- `content/README.md` (how to edit content, the edit loop, a step's fields, `build`, `{player}`); `content/PHRASES.md`: its header and
  column notes, then only the rows you touch (grep them: `hola`, `me-llamo`, `que-tal`, `otra-vez`, `adios`, `necesitas-madera`,
  `como-te-llamas`).
- The lesson today: `content/game-v1/game/lessons/first-words.json` and its English (`content/locale/en/lessons.json`, the keys
  `lesson.first-words.*`); the guide's lesson lines in `content/game-v1/dialogue/dialogue.json` (grep `guide.lesson.`); the prompts
  `lesson-hello` and `lesson-unstuck` in `content/game-v1/prompts/prompts.json` and their answer sets in `content/game-v1/answer-sets/`;
  the checks with `"lesson": "first-words"` in `content/game-v1/game/checks.json`; Luna's voice in `content/game-v1/game/npcs/guide.json`.
- `docs/nlp/api.md`, the section "Host phrases for a constrained recognition (Z01, M102)".
- **Do not read** `docs/game/speech-checklist.md`, `content/game-v1/manifest.json`, the goldens or the whole of `PHRASES.md`: grep.

## What is already in `feature/lessons`

- **Z01 (core M102):** `me llamo <any name>`, a bare `me llamo`, `soy <name>` read as `ask_name`; `hola me llamo ana` as `greet` (the
  game then reads its rest as `ask_name`, `Greeting.Rest`); `bien gracias`, `muy bien`, `estoy bien` as `state_wellbeing`; `qué tal`,
  `¿y tú?` as `ask_wellbeing`; `mucho gusto`, `encantado`, `encantada` as `greet`; `otra vez por favor` as `ask_repeat`; `adiós`,
  `hasta luego` as `farewell`. The CLI's `eval` takes `--host-phrase <text>` (repeatable; it matters only with `--models` and `--wav`).
  **The core reports no negation yet** (Z01b, M103, is running): lesson 1 uses none.
- **Z02:** the player's name (`--name <text>`, default `Sam`; `--title-player` on the title); `{player}` in any locale string and in a
  phrase's Spanish (such a row is never recorded: `NamesPlayer`); the step flag `build: true` on `repeat` and `answer` steps (a build
  repeat step hides its Spanish until H or a failed turn).
- **Z05:** `LessonMetrics` and `LessonBudgetTests` (the plan's 3.2 budgets for the lessons in `RewrittenLessons`, today empty); the host's
  `--validate-content` prints the metrics table.
- **Z02b** (the name passed to the recognizer as host phrases) may be running beside you; you do not need it, but check the voice case
  (deliverable 7) through the CLI's `--host-phrase`.

## What to build

1. **The lesson `first-words`**, kept under that id, `autoStart` as today, level `a1`, title "Hola: your first words with Luna", `verbs`
   `[{ "lemma": "llamar", "person": "1", "number": "sg", "tense": "pres" }]`. The sixteen steps of the plan's 3.4, with these ids and
   lines (the Spanish below was read by the orchestrator, Opus 5.5, on 2026-11-30: use it as written; any other Spanish you add, list it
   in the report for the orchestrator's read before the merge):

   | # | Step id | Type | Luna's line (pool id: Spanish) | The player's phrase | Prompt |
   | --- | --- | --- | --- | --- | --- |
   | 1 | `h1-welcome` | explain | | | |
   | 2 | `h2-hello` | model | `guide.lesson.hello.1`: «¡Hola!» (exists) | | |
   | 3 | `h3-say-hello` | repeat | | `hola` | `lesson-hello` |
   | 4 | `h4-her-name` | model | `guide.lesson.name.1`: «Me llamo Luna.» (exists) | | |
   | 5 | `h5-your-name` | answer, `person: "1sg"` | `guide.lesson.your_name.1`: «¿Cómo te llamas?» | `me-llamo-player` | `lesson-my-name` |
   | 6 | `h6-nice` | model | `guide.lesson.nice.1`: «¡Mucho gusto!» | | |
   | 7 | `h7-how` | answer | `guide.lesson.how.1`: «¿Qué tal?» | `bien-gracias` | `lesson-wellbeing` |
   | 8 | `h8-ask-how` | repeat, `build: true` | | `que-tal` | `lesson-hello` |
   | 9 | `h9-fine` | model | `guide.lesson.fine.1`: «Muy bien, gracias.» | | |
   | 10 | `h10-long` | model | `guide.lesson.everyone.1`: «Aquí todos hablamos español, y tú también vas a hablar español.» | | |
   | 11 | `h11-again` | repeat | | `otra-vez` | `lesson-unstuck` |
   | 12 | `h12-task` | listen, `correct: 0` | `guide.lesson.task.1`: «Necesitas madera y frutas.» (exists; keep its WAV) | | |
   | 13 | `h13-camp` | explain | | | |
   | 14 | `h14-introduce` | repeat, `build: true` | | `hola-me-llamo-player` | `lesson-my-name` |
   | 15 | `h15-bye` | answer | `guide.lesson.bye.1`: «¡Hasta luego!» | `adios` | `lesson-bye` |
   | 16 | `h16-recap` | recap | | | |

   Reuse a pool or line that already says the same thing in Luna's voice rather than adding a duplicate (grep `dialogue.json` first);
   say which you reused. Step 11 relies on the game's existing «otra vez» behaviour (Luna repeats her last line, step 10's); check it.
2. **The English** (`content/locale/en/lessons.json`, `lesson.first-words.*`): from the plan's 3.4 table, each step text at most 45 words,
   no grammar block. Step 5's text asks for the name in English and does not quote the Spanish ("Tell her: My name is {player}."); its
   help gives «Me llamo {player}.». Steps 8 and 14 (build) give only the English cue. Pronunciation hints as today for a new chunk
   («Hola» (OH-lah), «Bien, gracias» (byen, GRAH-see-ahs), «Otra vez, por favor» (OH-trah behs, por fah-VOR), «Adiós» (ah-DYOHS)). The
   title, `text`, `summary` and the recap follow the plan's 3.4. Retire the old step keys that no step uses any more.
3. **Phrase rows** (`content/PHRASES.md` first, then `game/phrases.json` and the locale glosses), each with the sheet's columns, the
   reviewer `llm-opus (provisional)` and the date 2026-11-30:
   - said: `me-llamo-player` «Me llamo {player}.» (`ask_name`; variants: «soy {player}», «yo me llamo {player}»); `bien-gracias` «Bien,
     gracias.» (`state_wellbeing`; variants: «muy bien, gracias», «bien», «estoy bien»); `hola-me-llamo-player` «Hola, me llamo {player}.»
     (`ask_name`, read through `Greeting.Rest`); reuse `hola`, `que-tal`, `otra-vez`, `adios` (extend a row's notes and prompt where the
     lesson now uses it; do not change a row another lesson or NPC relies on without checking);
   - heard: `mucho-gusto` «¡Mucho gusto!», `muy-bien-gracias` «Muy bien, gracias.», `todos-hablamos-espanol` (step 10's line),
     `hasta-luego` «¡Hasta luego!»; and Luna's «¿Cómo te llamas?» on the existing `como-te-llamas` row's audio lines if the row's
     shape allows a guide line, else a heard row of its own.
   - each said row has a graded learner-error example, tried on the CLI first (for example `me llama sam` or `te llamas sam` for
     `conj.person`, if the core grades them; a slip the core does not grade is not an example).
4. **Prompts and answer sets:** `lesson-my-name` (Constrained; allows `ask_name`, `greet`, `ask_help`, `dont_know`, `ask_repeat`,
   `ask_slower`; its answer set holds `me llamo`, `hola me llamo`, `soy` and the help phrases, so a name the recognizer cannot hear comes
   back as `[unk]` and leaves `me llamo`), `lesson-wellbeing` (Constrained; `state_wellbeing`, `ask_wellbeing` and the help intents),
   `lesson-bye` (Constrained; `farewell` and the help intents). Follow `lesson-hello` and its answer set as the model. A bare `hola` at
   step 14 is a miss with the retry (the step expects `ask_name`); `¿cómo te llamas?` at step 5 is the person retry.
5. **Checks** (`game/checks.json`, `"lesson": "first-words"`): the checks follow the new content (hear `me-llamo`, `necesitas-madera`,
   `mucho-gusto`; say `hola`, `me-llamo-player`, `bien-gracias`, `que-tal`, `otra-vez`, `adios`), about 8 items. Remove the checks for
   what left the lesson (`es-madera`, `si`, `no`, `que-es-esto`, `mas-despacio`): Z04 brings them back with Luna's classes.
6. **What stays for Z04.** The lines, WAVs and rows the old lesson used and the new one does not (`guide.lesson.is_wood`, `is_water`,
   `it_is.*`, `look`, `fast`, `review.ask`; the rows `si`, `no`, `que-es-esto`, `no-se`, `mas-despacio`, `es-madera`, `quieres-fruta`)
   stay in the bundle: Z04's classes reuse them. Until Z04, sí and no, ¿qué es esto?, no sé and más despacio are taught by no lesson on
   `feature/lessons`; that is expected.
7. **The voice case** (the plan's section 5): render «Me llamo James.» once with an English Kokoro voice from the models folder (and once
   with Luna's Spanish voice, as a control), then run the CLI with `--models`, `--wav`, `--prompt lesson-my-name` and `--host-phrase "me
   llamo james" --host-phrase "soy james"`, through a wrapper script. Report what is heard each way and the reading (`ask_name`, with or
   without the name). Do the same for «Me llamo Siobhán.», a name the model does not know. Keep the WAVs out of the repository.
8. **The budget.** Add `first-words` to `RewrittenLessons` in `LessonBudgetTests`. The recycling check counts lesson 1's new items as
   eight (hola, me llamo, bien, gracias, qué tal, otra vez, por favor, adiós), over the plan's six: raise lesson 1's new-item limit in
   `LessonBudget` to 8 (the orchestrator updates the plan's 3.2) and keep every other limit. Paste the lesson's metrics row in your report.
9. **Tests** updated, not deleted: every test that pins the old lesson (grep `first-words` in `tests/`: lesson book, level, class,
   learner record, book pages and speech, locale, bread pilot, plot purchase and others) follows the new steps; add tests in the style of
   the existing lesson tests for: the name step (credited with `me llamo ana`, `me llamo siobhan`, a bare `me llamo`; the person retry for
   `¿cómo te llamas?`), the joined step (credited with `hola me llamo ana`; a retry for a bare `hola`), the build steps' view, step 11's
   repeat of step 10's line, and `{player}` filled in step 5's help and in the recap.

## The content loop (D-game-10 and D-game-12; content/README.md "The edit loop")

- **Try the core first**, on every said phrase, variant and error example at its prompt, through a CLI wrapper script (the sandbox refuses
  the word `eval`). A wrong grade is a core gap: report it, never patch it in the game.
- **After each round of content edits** run `scripts/content-loop.sh --grammar --speech` directly (never under `scripts/limited.sh`: it
  calls it itself and refuses to run nested). Read every grammar finding it prints; fix the content or waive with a reason (`Luna` as the
  moon takes a text waiver, as names did before). WAVs in Luna's existing voice; the checklist rows are for the owner.
- **When the goldens move,** run it with `--record` and commit the goldens and the identity baseline in a commit of their own, listing
  which entries moved and why. Run it once with `--tier full` before the report. Never weaken a fuzz oracle.
- **With models:** the spoken round trip (as the existing `*SpokenTests` do) over the new said rows: `bien gracias`, `qué tal`, `me llamo
  sam`, `hola me llamo sam`, `adiós` heard.
- **Scripted runs:** `scripts/scripted-runs.sh` before and after; explain every difference (r04, r05, r06, r10 and r16 run
  `--lesson-run first-words`).
- **The learner's route,** not only `--lesson-run`: a new world from the title with a typed name (`--title-player Ana`, then create), walk
  to Luna, the lesson starts by itself, `{player}` reads Ana, the camp objectives follow as today. Then your estimate of the lesson's time
  in minutes (target 5 to 8), counting reading, audio, turns.
- **CI's case:** the full suite once without models (`VOCATERRA_MODELS_DIR` an empty folder under your scratchpad); report any wall-clock
  test within 4 times of its budget.

## Resources, environment and output

- Run every dotnet restore, build, test, format and run, every `scripts/content.sh` call, every speech render and every screenshot run
  through `scripts/limited.sh` (builds `-m:4`, tests `-m:2`); `scripts/test.sh` and `scripts/content-loop.sh` call it themselves. Never
  start two heavy commands at once (no `&`, no background builds). **Waiting**: run a long command with the Bash tool's
  `run_in_background: true`, end your turn and wait for its notification; never poll with `sleep` or `pgrep` loops, never `nohup ... &`.
  **Merge `feature/lessons` into your branch before your one full run** (the content loop's `--tier full`), and report only after it has
  finished. Exit 137 means the cap killed it: lower the parallelism.
- Prefix every command inline with `PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1`; the sandbox refuses a command
  line with the words `eval` or `hash` (use a wrapper script in your scratchpad); model-gated tests read
  `VOCATERRA_MODELS_DIR=$HOME/.local/share/vocaterra/models`; game runs need `DISPLAY=:0`, a Release build, `--far-view off`, scratch
  `--saves-dir` and `--settings-file`.
- Heavy output to log files in your scratchpad; print at most 30 lines; `sed -n` ranges under about 150 lines.

## Rules

- A game milestone edits the game projects and their tests, `content/game-v1`, `content/locale`, `content/schema`, `content/PHRASES.md`,
  `content/README.md`, `content/grammar`, `content/speech-index.json`, `assets/` and `docs/game/`, and takes the core as it is (except
  re-recording goldens and the identity baseline a content edit moved). Engine code only in `src/Vocaterra.Game`; no System.Random and no
  clock in the evaluation path.
- Do not edit either implementation-plan.md, either decisions.md, `docs/game/curriculum-plan.md`, `docs/README.md`,
  `docs/game/running.md`, `docs/game/lessons.md` or `docs/game/architecture.md`: give the text for them in your report.
- A regression check is a C# test, never a script with text baselines. Never create or edit anything under `.github/workflows/`.

## Gate (from the repository root)

`scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings); `scripts/test.sh full` (about 14,650 passed on
`feature/lessons`); `scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh scripts/content.sh
validate` passes, with the content gate's lint at A2 clean and `--validate-content` holding `first-words` at A1. Do not commit bin/, obj/
or artifacts/.

Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_01F9jKDfob4CetWsAfjxrM23

## Report, one page

Branch, commit SHAs, worktree path, `git diff --stat` against `feature/lessons`; the lesson's metrics row; every new Spanish string that is
not in this brief; the rows added and changed; the prompts and answer sets added; the lines reused; the CLI results for each said phrase,
variant and error example; the voice case (deliverable 7); the scripted runs' differences; the route check and the time estimate; test
counts from the full run, with and without models; goldens re-recorded or not, and why; bugs found and fixed; core gaps found; known-not-
fixed with reasoning; the text for `docs/game/lessons.md` (the introduction's new content, replacing the S17 and L01 descriptions of
units u1 to u6) for the orchestrator to paste; anything left undone and why.
