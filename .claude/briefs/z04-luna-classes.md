# Z04: Luna's two classes, «¿Qué es esto?» and «Tengo y necesito»

You are implementing Z04, lessons 2 and 3 of the rebuilt series, for the Vocaterra repository (C#, .NET 10). The language core is the
engine Vocaterra.Nlp, the Spanish pack Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects; the game is Vocaterra.Game.Core
(the engine-free logic), Vocaterra.Game (MonoGame), Vocaterra.Host and tools/Vocaterra.SpeechRender. This milestone is a content milestone
of the game: two lessons, their phrase rows, Luna's new lines and their speech, the prompts and answer sets they need, their checks and
their English.

Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/z04`, already on branch `Z04-luna-classes` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `Z04: `. Do not push your branch: it stays
local and the gate merges it from there. Never push or merge `feature/lessons` or `main`. When you finish, leave the worktree on your
branch, clean, and remove any extra worktree you made.

## Read first (the sections named, not whole files: every line you read stays in your context)

- `CLAUDE.md`.
- `docs/game/curriculum-plan.md`: sections 1, 3.1, 3.2, 3.5, 3.6, 3.8 and 3.9. **This brief replaces the step lists of 3.5 and 3.6**
  (the plan's lists did not fit the budget once Z05 counted them; the orchestrator re-cut them below and updates the plan).
- `docs/game/decisions.md`: D-game-10, D-game-12 and D-game-38 only.
- `docs/game/lessons.md`: the sections "The player's name and build steps (Z02, D-game-38)", "The recycling check (Z05, D-game-38)" and
  the new lesson 1 text (Z03).
- `docs/nlp/api.md`: the section "Negation: `Verdict.Negated` and `Verdict.ClauseNegation` (Z01b, M103)".
- `content/README.md` (how to edit content, the edit loop, a step's fields, `build`, `{player}`); `content/PHRASES.md`: its header and
  column notes, then only the rows you touch (grep them).
- Lesson 1 as Z03 built it, as the model to follow: `content/game-v1/game/lessons/first-words.json`, its English
  (`lesson.first-words.*`), the tests `HolaLessonTests` and `HolaSpokenTests`.
- The lesson you replace: `content/game-v1/game/lessons/first-class.json`, its English (`lesson.first-class.*`), its checks
  (`"lesson": "first-class"` in `game/checks.json`); `game/lessons.json` (the order) and `requiredLessons` in `game/world.json`.
- Z02c's code, for the negation in a step: `LessonRunner.NegationOf` and the `negationRetry` key.
- **Do not read** `docs/game/speech-checklist.md`, `content/game-v1/manifest.json`, the goldens or the whole of `PHRASES.md`: grep.

## What is already in `feature/lessons`

- **Lesson 1 (Z03):** `first-words`, «Hola», 16 steps `h1`…`h16`. It teaches: hola, me llamo {player}, bien gracias, qué tal, otra vez
  por favor, hola me llamo {player}, adiós. Heard: ¿Cómo te llamas?, ¡Mucho gusto!, Muy bien gracias, Necesitas madera y frutas, ¡Hasta
  luego!. Prompts `lesson-my-name`, `lesson-wellbeing`, `lesson-bye`. Until you land, sí and no, ¿qué es esto?, no sé and más despacio
  are taught by no lesson; their rows, lines and recordings are in the bundle for you, and their checks were removed (you bring them back).
- **Z02 and Z02b:** `{player}`, the `build: true` flag, the name passed to the recognizer on turns that allow `ask_name`.
- **Z01b and Z02c:** the verdict says whether a line, clause by clause, is negated; a step credits a line only when its negation matches the
  phrase's (read by the core from the phrase's own Spanish), with `lesson.<id>.<step>.negationRetry` as the miss's text. `confirm`, `deny`
  and `dont_know` phrases are not compared. A typed comma after a leading `no` makes it an answer particle («No, tengo madera.» is
  affirmative); spoken, `no tengo madera` is one transcript and is read as negated (plan principle 7).
- **Z05:** `LessonMetrics`, `LessonBudgetTests` and `RewrittenLessons` (today `first-words`); `--validate-content` prints the table.

## The budget (changed by the orchestrator for this milestone)

Z05 counts every noun and particle as an item, which the plan's estimates did not. Lessons 2 and 3 get their own rows in
`LessonBudget.For`: **new items at most 8** (was 6) for both; **reuse share at least 30% for lesson 2** and at least 40% for lesson 3; every
other limit as the plan's 3.2 (steps 12 to 18, speaking at least 55%, spine tokens at least 3, English at most 45 words a text, build steps
at least 3). Add `¿qué es esto?` to `LessonMetrics.Chunks` (a fixed question, taught whole, like «qué tal»). If a lesson as written below
misses a limit, change the content within the design (bring a known chunk back once more, cut a step), not the limits, and say what you
changed. Add both lessons to `RewrittenLessons` and paste their metrics rows in the report.

## Lesson 2: «¿Qué es esto?» (`first-class`, kept under that id)

`after: first-words`, `autoStart: false`, level `a1`, title "¿Qué es esto?: Luna's first class". New for the player to say: ¿qué es esto?,
es, madera, agua, no sé, sí, no, quiero (eight items; fruta is heard only here). Luna holds things up as she does today (the text says
what she holds). The steps' ids group them in units for the book (`q0-…` to `q8-…`; the book's Lessons page groups by the prefix before
the first `-`).

| # | Step id | Type | Luna's line (pool id: Spanish) | The player's phrase (Spanish) | Notes |
| --- | --- | --- | --- | --- | --- |
| 1 | `q0-how` | answer | `guide.review.phrase.muy_bien.1`: «¿Qué tal?» | `bien-gracias` | warm-up; the text welcomes the player back |
| 2 | `q0-name` | answer, `person: "1sg"` | `guide.lesson.your_name.1`: «¿Cómo te llamas?» | `me-llamo-player` | warm-up |
| 3 | `q1-ask` | repeat | | `que-es-esto` «¿Qué es esto?» | she holds up a log |
| 4 | `q1-wood` | model | new `guide.lesson.es_madera.1`: «Es madera.» | | |
| 5 | `q1-say-wood` | repeat | | new `es-madera-said` «Es madera.» (variant «esto es madera») | the Spanish shown, the first time |
| 6 | `q1-ask-again` | repeat, `build: true` | | `que-es-esto` | she holds up her bottle of water |
| 7 | `q1-water` | model | new `guide.lesson.es_agua.1`: «Es agua.» | | |
| 8 | `q2-name-wood` | answer, `build: true` | `guide.review.ask.1`: «Mira. ¿Qué es esto?» | `es-madera-said` | the log |
| 9 | `q2-name-water` | answer, `build: true` | `guide.review.ask.2`: «A ver, ¿qué es esto?» | new `es-agua` «Es agua.» (variant «esto es agua») | the bottle |
| 10 | `q3-dont-know` | answer | `guide.review.ask.3`: «¿Qué es esto? Mira bien.» | `no-se` «No sé.» | a fruit, not named yet; the text gives «No sé» (noh SEH) |
| 11 | `q3-fruit` | model | new `guide.lesson.es_fruta.1`: «Es una fruta.» | | una means a |
| 12 | `q4-yes` | answer | `guide.lesson.is_water.1`: «¿Es agua?» | `si` «Sí.» | the bottle |
| 13 | `q4-no` | answer | `guide.lesson.is_wood.1`: «¿Es madera?» | `no` «No.» | the fruit |
| 14 | `q5-want-water` | answer, `person: "1sg"` | `guide.review.phrase.si_por_favor.1`: «¿Quieres agua?» | new `si-quiero-agua` «Sí, quiero agua.» | the Spanish shown (quiero is new) |
| 15 | `q5-want-wood` | answer, `build: true`, `person: "1sg"` | new `guide.lesson.want_wood.1`: «¿Quieres madera?» | new `si-quiero-madera-por-favor` «Sí, quiero madera, por favor.» | |
| 16 | `q5-no-thanks` | answer, `build: true` | `guide.lesson.offer.1`: «¿Quieres fruta?» | `no-gracias` «No, gracias.» | |
| 17 | `q6-what` | answer, `build: true`, `person: "1sg"` | `guide.lesson.want.1`: «¿Qué quieres?» | new `quiero-agua-por-favor` «Quiero agua, por favor.» | |
| 18 | `q7-recap` | recap | | | "You can ask what something is, name it, say I don't know, yes and no, and say what you want." |

## Lesson 3: «Tengo y necesito» (new, `tengo-y-necesito`)

`after: first-class`, `autoStart: false`, level `a1`, NPC `guide`, title "Tengo y necesito: Luna's second class". Insert it after
`first-class` in `game/lessons.json` and in `requiredLessons`; `personas` gains `after: tengo-y-necesito` (check what `after` and
`requiredLessons` change for the ending and the book, and say so). New for the player to say: tengo, tienes, y, fruta, pero, necesito,
más despacio (seven items). Ids `t0-…` to `t6-…`.

| # | Step id | Type | Luna's line | The player's phrase | Notes |
| --- | --- | --- | --- | --- | --- |
| 1 | `t0-what` | answer, `build: true` | `guide.review.ask.1`: «Mira. ¿Qué es esto?» | `es-madera-said` | warm-up, the log |
| 2 | `t0-want` | answer, `build: true`, `person: "1sg"` | `guide.lesson.want.1`: «¿Qué quieres?» | new `quiero-madera-por-favor` «Quiero madera, por favor.» | warm-up, recombined |
| 3 | `t1-have` | model | new `guide.lesson.tengo_agua.1`: «Tengo agua.» | | she shows her bottle; tengo means I have |
| 4 | `t1-have-wood` | answer, `person: "1sg"` | new `guide.lesson.tienes_madera.1`: «¿Tienes madera?» | new `si-tengo-madera` «Sí, tengo madera.» | the Spanish shown, the first time |
| 5 | `t1-no-water` | answer, `person: "1sg"` | new `guide.lesson.tienes_agua.1`: «¿Tienes agua?» | new `no-tengo-agua` «No tengo agua.» (variant «no, no tengo agua») | no before the verb; a `negationRetry` |
| 6 | `t2-chain-1` | repeat, `build: true`, `person: "1sg"` | | new `tengo-madera` «Tengo madera.» | cue: "Say: I have wood." |
| 7 | `t2-chain-2` | repeat, `build: true`, `person: "1sg"` | | new `tengo-madera-y-fruta` «Tengo madera y fruta.» | y is and; fruta is fruit |
| 8 | `t2-chain-3` | repeat, `build: true`, `person: "1sg"` | | new `tengo-madera-pero-no-agua` «Tengo madera y fruta, pero no tengo agua.» | pero is but; a `negationRetry` |
| 9 | `t3-need` | answer, `person: "1sg"` | `guide.lesson.need.1`: «¿Qué necesitas?» | `necesito-agua` «Necesito agua.» | the Spanish shown, the first time |
| 10 | `t3-need-wood` | answer, `build: true`, `person: "1sg"` | new `guide.lesson.necesitas_madera.1`: «¿Necesitas madera?» | new `no-gracias-tengo-madera` «No, gracias. Tengo madera.» | see the readings below |
| 11 | `t4-ask` | repeat | | new `tienes-agua-said` «¿Tienes agua?» | the player asks her |
| 12 | `t4-long` | model | new `guide.lesson.hay_agua.1`: «No, no tengo agua. Hay agua en el pueblo.» | | at normal speed |
| 13 | `t4-slower` | repeat | | `mas-despacio` «Más despacio, por favor.» | Luna says step 12's line again, slowly |
| 14 | `t4-where` | listen, `correct: 0` | `guide.lesson.hay_agua.1` | | "Where is there water?": in the village / at the shop / at the camp |
| 15 | `t5-build` | repeat, `build: true`, `person: "1sg"` | | new `necesito-agua-pero-no-tengo` «Necesito agua, pero no tengo agua.» | |
| 16 | `t6-recap` | recap | | | "You can say what you want, have and need, with no, y and pero, and ask for it slowly." |

`verbs`: lesson 2 `querer 1sg pres`; lesson 3 `tener 1sg pres`, `tener 2sg pres` (the player asks «¿Tienes agua?») and `necesitar 1sg
pres`. A form the player does not say is not declared; a form belongs to one lesson (move or drop the forms `first-class` declares today
and say where each went).

## The Spanish

The Spanish in the two tables was read by the orchestrator (Opus 5.5, 2026-12-01): use it as written. Any other Spanish you add
(variants, error examples, aliases, intent examples), list it in the report for the orchestrator's read before the merge.

**Readings to try on the CLI first** (through a wrapper script; the sandbox refuses the word `eval`), at the step's prompt, typed and as
the spoken transcript (no punctuation). Each said phrase must read with the intent its row names and the negation it should have:

- `es madera`, `esto es madera`, `es agua` as `name_object`; `sí quiero agua`, `sí quiero madera por favor`, `quiero agua por favor` as
  `state_want` (or what the core gives a want; check that a bare `sí` does **not** credit steps 14 and 15: if it does, say so);
- `sí tengo madera`, `tengo madera`, `tengo madera y fruta` as `state_have`, not negated; `no tengo agua` and `no no tengo agua` negated;
  `tengo madera y fruta pero no tengo agua` with the second clause negated and the first not; `necesito agua pero no tengo agua` the same;
- `no gracias tengo madera` (step 10, spoken): the plan wants it read as a polite no and an affirmative «tengo madera». If the core reads
  it as one negated clause, or as `deny` only, do not patch the game: split step 10 into two steps («No, gracias.» at `t3-need-wood`, then
  a build step «Tengo madera.» with the cue "Tell her you have wood"), say so, and report the reading as a core gap;
- `tienes agua` (step 11, the player asks): find the intent the core gives a question about what the listener has, at an existing prompt.
  If the core has none, report it as a core gap and use the nearest reading it has, saying which.

## What to build

1. **The two lessons**, as in the tables. Reuse a pool or line that already says the same thing in Luna's voice rather than adding a
   duplicate (grep `dialogue.json`); render the new lines in Luna's voice. Step 13 relies on the game's existing «más despacio» behaviour
   (Luna says her last line again, slowly): check it with step 12's line.
2. **The English** (`content/locale/en/lessons.json`): each step text at most 45 words, no grammar block; a note is one or two sentences
   after the player has said the form (plan principle 4). Build steps give only the English cue; their help gives the Spanish.
   Pronunciation hints for a chunk met for the first time («¿Qué es esto?» (keh ehs EHS-toh), «Sí» (SEE), «No sé» (noh SEH), «Quiero»
   (KYEH-roh), «Tengo» (TEHN-goh), «Necesito» (neh-seh-SEE-toh), «Pero» (PEH-roh), «Más despacio, por favor» (mahs dehs-PAH-syoh)). A
   `negationRetry` on steps 5, 8 and 15 that says what was missed ("Say no before the verb: No tengo agua."). Retire the old
   `lesson.first-class.*` keys no step uses.
3. **Phrase rows** (`content/PHRASES.md` first, then `game/phrases.json` and the locale glosses), each with the sheet's columns, the
   reviewer `llm-opus (provisional)` and the date 2026-12-01. Each said row has a graded learner-error example tried on the CLI first (a
   slip the core does not grade is not an example). Extend the notes and prompt of a row the lessons now use (`que-es-esto`, `no-se`,
   `si`, `no`, `no-gracias`, `necesito-agua`, `mas-despacio`, `es-madera` (Luna's «¿Es madera?»)). **Rows a later lesson reviews or a
   check uses stay** (`quiero-madera`, `tengo-fruta`, `necesito-agua`, `si-por-favor`, `gracias` and any other: grep the lessons'
   `candidates`, `phrase` and the checks). If a later lesson's review candidate names a phrase no earlier lesson teaches any more (the
   lesson book refuses it), change the candidate to an equivalent phrase lessons 1 to 3 teach, and list each change.
4. **Prompts and answer sets.** Use the existing ones where they allow the intent (`lesson-what`, `lesson-yesno`, `lesson-offer`,
   `lesson-want`, `lesson-have`, `lesson-need`, `lesson-unstuck`, `lesson-wellbeing`, `lesson-my-name`); add a constrained prompt where none
   fits (for example `lesson-name-it` for `name_object`, `dont_know` and the help intents), following `lesson-my-name` as the model. Each
   answer set holds the words its steps need (y, pero, no, fruta, agua, madera, gracias, por favor) so the constrained grammar can hear
   them. Provenance entries for each.
5. **Restore** the `n8-no` review step of `numeros-y-pan` (Z03 removed it because nothing taught «no»; lesson 2 now does) and its
   English, as it was before Z03 (`git show 6a40754b:content/game-v1/game/lessons/numeros-y-pan.json`).
6. **Checks** (`game/checks.json`): the checks follow the new content. `first-class`: hear `es-madera` («¿Es madera?»), say
   `que-es-esto`, `si`, `no`, `no-se`, `si-quiero-agua` and the naming row; `tengo-y-necesito`: say `no-tengo-agua`, `necesito-agua`,
   `mas-despacio`, `si-tengo-madera`, hear `hay-agua` (step 12's line, a heard row). Remove the checks for what left `first-class`. Then
   re-derive `PRE_PICKS` and `POST_PICKS` in `scripts/scripted-runs.sh` from the `check order:` line (you may edit that script), and update
   the battery's size in `docs/game/playtest.md`.
7. **Tests** updated, not deleted: every test that pins `first-class` (grep `first-class` in `tests/`) follows the new steps. Add
   `QueEsEstoLessonTests` and `TengoNecesitoLessonTests` in the style of `HolaLessonTests`: each step's crediting with the right line and a
   miss with the wrong one; the negation steps (5, 8, 15: the affirmative is a miss with the `negationRetry` text; spoken `no no tengo
   agua` and typed «No, no tengo agua.» credited at step 5); the build steps' view; step 13's slow repeat of step 12's line; a bare `sí`
   at steps 14 and 15 (credited or not, pinned as the core reads it). With models: `QueEsEstoSpokenTests` and `TengoNecesitoSpokenTests`
   as `HolaSpokenTests`, over the said rows.

## The content loop (D-game-10 and D-game-12; content/README.md "The edit loop")

- **Try the core first** on every said phrase, variant and error example at its prompt. A wrong grade is a core gap: report it, never
  patch it in the game.
- **After each round of content edits** run `scripts/content-loop.sh --grammar --speech` directly (never under `scripts/limited.sh`).
  Read every grammar finding; fix the content or waive with a reason.
- **When the goldens or the identity baseline move,** re-record them in a commit of their own, listing which entries moved and why, and
  re-run `scripts/test.sh project tests/Vocaterra.Nlp.Golden.Tests` (Z03 found that the loop's `--tier full` runs against a stale Release
  build: use `scripts/test.sh full` for the full run). Never weaken a fuzz oracle.
- **Scripted runs:** `scripts/scripted-runs.sh` before and after for the runs that touch lessons or checks (r04, r05, r06, r09, r10, r16
  and any that runs `first-class`); explain every difference.
- **The learner's route:** a new world from the title with a typed name, lesson 1, then talk to Luna again: lesson 2 is offered and runs;
  then lesson 3; then `personas` is offered after it. Your estimate of each lesson's time in minutes (target 5 to 8).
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
  `content/README.md`, `content/grammar`, `content/speech-index.json`, `assets/`, `docs/game/` and, for this milestone,
  `scripts/scripted-runs.sh`; it takes the core as it is (except re-recording goldens and the identity baseline a content edit moved).
  Engine code only in `src/Vocaterra.Game`; no System.Random and no clock in the evaluation path.
- Do not edit either implementation-plan.md, either decisions.md, `docs/game/curriculum-plan.md`, `docs/README.md`,
  `docs/game/running.md`, `docs/game/lessons.md` or `docs/game/architecture.md`: give the text for them in your report.
- A regression check is a C# test, never a script with text baselines. Never create or edit anything under `.github/workflows/`.

## Gate (from the repository root)

`scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings); `scripts/test.sh full` (about 14,800 passed on
`feature/lessons`); `scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh scripts/content.sh
validate` passes, with the lint at A2 clean and `--validate-content` holding both lessons at A1. Do not commit bin/, obj/ or artifacts/.

Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_01F9jKDfob4CetWsAfjxrM23

## Report, one page

Branch, commit SHAs, worktree path, `git diff --stat` against `feature/lessons`; both lessons' metrics rows, and any content you changed
to meet the budget; every new Spanish string that is not in this brief; the rows added and changed; the review candidates changed; the
prompts and answer sets added; the lines reused; the CLI results for each said phrase, variant and error example, with the negation
readings; steps 10 and 11 (as planned or split, and why); the scripted runs' differences; the route check and the time estimates; test
counts from the full run, with and without models; goldens re-recorded or not, and why; bugs found and fixed; core gaps found;
known-not-fixed with reasoning; the text for `docs/game/lessons.md` (Luna's two classes) for the orchestrator to paste; anything left undone
and why.
