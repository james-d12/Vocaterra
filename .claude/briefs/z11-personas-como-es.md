# Z11: lessons 8 and 9, «Personas» (`personas`) and «¿Cómo es?» (`como-es`), re-cut round the spine

You are implementing Z11 for the Vocaterra repository (C#, .NET 10). The language core is the engine Vocaterra.Nlp, the Spanish pack
Vocaterra.Nlp.Es and the Vocaterra.Nlp.* projects; the game is Vocaterra.Game.Core (the engine-free logic), Vocaterra.Game (MonoGame),
Vocaterra.Host and tools/Vocaterra.SpeechRender. This is a content milestone of the game: the fifth and sixth village lessons of the rebuilt
series replace today's `personas` (22 steps) and `como-es` (20 steps), each with its phrase rows, lines and their speech, English, and
tests; lesson 9 gives León's water order inside the lesson.

Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/z11`, already on branch `Z11-personas-como-es` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `Z11: ` (one lesson at a time: finish and
commit lesson 8 before lesson 9). Do not push your branch; never push or merge `feature/lessons` or `main`. When you finish, leave the
worktree on your branch, clean.

## Why

The owner asked for lessons that build on each other, after Paul Noble's courses (D-game-38), and accepted the phase 2 draft whole.
Lessons 4 to 7 are merged (Pablo's stall; Mar and the fruit order; Luz, the oven order and two loaves; the villager, Domingo and the axe
order). Lesson 8 brings the `nosotros` forms of the spine and «tengo que»; lesson 9 brings «me gusta» and the first adjectives, with León's
water order. **Read `.claude/briefs/z06-phase2-draft.md` section 1 (the lesson table, rows 8 and 9), section 3 items 8 and 9 (your
specification, with the orchestrator's changes below), section 4 and section 5**, then `.claude/briefs/z09-report.md` and
`.claude/briefs/z10-report.md` (lessons 6 and 7 as built, the `holdShop` flag, the bake-offer rule, the session renumbering) and
`.claude/briefs/z04b-review.md` (the owner's accepted rules: no step that exists only to trigger a feature, no echo of a line just said,
conversations that open and close as real ones do, facts consistent across lessons, nothing asked before it is taught, the English says
what is pointed at).

## Read first (the sections named, not whole long files)

CLAUDE.md; the draft and reports above; `docs/game/curriculum-plan.md` 3.1 to 3.3 and 3.7 ("Lesson 5 as built" to "Lesson 7 as built");
`docs/game/lessons.md` (the step types and flags: `build`, `holdEnglish`, `lemma`, `person`, `alsoOn`, `negationRetry`, `personRetry`,
`holdShop`, `pointPlace`/`pointWhile`; "Lesson 6", "Lesson 7"); `docs/game/findings.md` (the Z09 and Z10 entries); the lessons
`content/game-v1/game/lessons/gente-del-pueblo.json` and `numeros-y-pan.json` as models; today's `personas.json` and `como-es.json`; the
agents and prompts of the villager, the shopkeeper (`stall-need`) and the farmer (`content/game-v1/agents/farmer.json`, `farmer_*`,
`farmer.sell_apples`, `farmer_cant_pay`); the objective `game/objectives/water-for-plants.json` (`lesson: como-es`, `lessonStep`, its
`about`); `GuideSession.OrderOfStepKnown`; `LessonBudgetTests`; `TaughtInFreeTalkTests` (its `CoreGaps`).

## What to build

1. **Lesson 8 `personas`** as the draft's section 3 item 8 (the villager and Pablo; `after: gente-del-pueblo`, `level: a1`, `session: 6`),
   with these changes:
   - Opens with Pablo, whom the player has met («¿Qué tal?» → «Bien, gracias.»), no name question; closes at the stall.
   - «Queremos pan y agua» (`state_want`; the step credits the intent), «Tenemos fruta» when asked «¿Qué tienen?» (`tienen` heard),
     «Necesitamos monedas», «Tengo que comprar pan» (`tengo que`), «¿Hay pan?». Every `nosotros` step sets `person` so a 1sg answer is
     retried, tested both ways. The draft's risks: `tenemos pan` is `unknown` at `lesson-we`, so add a lesson prompt that allows
     `state_have` beside `state_want` (content, no code); `queremos pan y agua` is `unknown` at `stall-need`, so the step uses a lesson
     prompt. A «¿Hay pan?» said at Pablo must not run a purchase or a shop miss answer before the step's line (`holdShop` where it fits).
   - The «who's with you» frame must be true in the game: say who «we» is (the villager beside the player at the stall, as the draft) and
     make the English and the scene agree.
   - The old `usted` and `ellos` lines become `listen` steps or go; the draft says `usted` is not said here.
   - Facts consistent with lessons 4 to 7 (coins: after lesson 7 a learner who delivered everything has none; nothing may claim
     otherwise).
2. **Lesson 9 `como-es`** as the draft's section 3 item 9 (León at the field; `after: personas`, `session: 7`; the draft says A1; today's
   file says a2: set the level the lesson's content needs and say which, the lint decides), with these changes:
   - **León's opening.** Lesson 7 no longer meets León, so the player may not have met him. Open with «¡Hola! ¿Cómo te llamas?» → «Me
     llamo {player}.» if the player has not met him, otherwise «¿Qué tal?», as the draft says (say what the lesson can read, `HasMet` or
     as lesson 7 does), and test both. Fix every text that says the player met León earlier (the Lessons page, the lesson's English, the
     objective's `about`): Z10 reported such a text for `como-es`; find it and say where it was.
   - «Me gusta la manzana», «Quiero una manzana roja, por favor», «La manzana es grande», «Me gusta mucho»; `gustan`, `caro`, `barato`
     and the plural colours heard; «me gustan las manzanas» moves to lesson 13 (out of this lesson).
   - **The water order inside the lesson.** `water-for-plants` keeps `lesson`/`lessonStep` (re-pointed to the new order step); «Voy a
     buscar agua», the `do` steps, the delivery. The order cases as Z08 to Z10's: fresh, already taken or done (skipped when advancing,
     not on resume or load), put off (a «no»); a test for each. **The past is not taught until lesson 10:** today's «fui al río» step (and
     the objective's "three times") goes; update the `about`.
   - **Coins and apples.** León's apples cost one coin each and a learner may have none: «Quiero una manzana roja, por favor» must not draw
     «Necesitas más monedas.» before the lesson means it to (`holdShop`), and the apples come from the water order. Nothing León says may
     be false for a learner with or without coins.
   - The draft's risk: `la manzana roja` loses its item slot at `state_like` (the step does not need it); check the CEFR level of `roja`,
     `grande` against the lesson's level.
3. **For both lessons:** a «no» at each yes/no and order step reads as the lesson expects (`negationRetry` where a step expects «sí»); at
   most 5 new items each (no exception: the owner allowed six only for lessons 5 and 7), reuse at least 60 percent, speaking at least 40
   percent; `LessonBudgetTests` gets both.
4. **The rows and lines.** New rows to `content/PHRASES.md` (the source of truth) and `game/phrases.json` with the LLM pass
   (`llm-opus (provisional)`, D-game-12 step 3); the NPCs' new lines rendered in their voices; the English in `content/locale/en/lessons.json`
   and `phrases.json` (and `checks.json`, `lines.json` where they change); intent examples in `intents.json` for the new said rows (examples
   only: no grammar change, see Rules); the save fixtures' phrase records follow the sheet. The old lessons' rows stay while another lesson
   or NPC uses them (lessons 10 to 13 are not rebuilt yet: check them); remove a row nothing uses, and its line if nothing else says it
   (say which).
5. **Tests.** Each lesson's own test class (as lessons 6 and 7: the step list, the lines, the credits of each said phrase with a
   non-default player name, the build steps, the `person` cases, the order cases, León met and not met, coins either way); the order,
   check-battery and scripted-run tests that named the old steps.

## The content loop (D-game-10 and D-game-12; content/README.md "The edit loop")

- **Try the core first** on every said phrase, variant and error example at its prompt (the CLI). A wrong grade is a core gap: report it,
  never patch it in the game.
- **After each round of content edits** run `scripts/content-loop.sh --grammar --speech` directly (never under `scripts/limited.sh`). Read
  every grammar finding; fix the content or waive with a reason. The loop's build step builds Debug while its tests run Release
  `--no-build` (a known flaw): build Release yourself before it, or run `scripts/test.sh` for the tests.
- **Scripted runs:** `scripts/scripted-runs.sh` before and after for the runs that touch lessons, the villager, Pablo's stall, León, the water order,
  the check battery or the lesson order (Z10 used r04, r05, r06, r09, r10, r16, r18, r20, r21, r22, r23, r27, r30; add any that meets León);
  set `VOCATERRA_RUNS_WORK` to your scratchpad; explain every difference.
- **The learner's routes:** with a typed name and lessons 4 to 7 done (Z09's and Z10's route scripts in the briefs' reports show how):
  `--skip-to-session 6`, lesson 8 offered and run to the end; then `--skip-to-session 7`, lesson 9 run to the end with the water order
  given, the water fetched and delivered and the apples given. Screenshots of each lesson's first step, a `nosotros` step, the «me gusta»
  step, the order step and each recap. Your estimate of each lesson's time.
- **CI's case:** the full suite once without models (`VOCATERRA_MODELS_DIR` an empty folder under your scratchpad).

## Rules

A game milestone edits the game projects and their tests, `content/game-v1`, `content/locale`, `content/schema`, `content/PHRASES.md`,
`content/README.md`, `content/grammar`, `content/speech-index.json`, `assets/`, `docs/game/speech-checklist.md`,
`docs/game/scripted-runs.md` and `scripts/scripted-runs.sh`; it takes the core as it is (except re-recording goldens and the identity
baseline a content edit moved). **No change to a grammar, keyword or slot rule in `intents.json`** (they are the core's readings: Z10's
first build widened one and it was reverted); a line the core reads wrongly at an open prompt is a core gap for the report, pinned in
`TaughtInFreeTalkTests.CoreGaps` as Z10 did. Engine code only in `src/Vocaterra.Game`. Do not edit either implementation-plan.md or
decisions.md, `docs/game/curriculum-plan.md`, `docs/game/findings.md`, `docs/README.md`, `docs/game/running.md`, `docs/game/lessons.md` or
`docs/game/architecture.md`: give the text for them in your report.

## Resources, environment and output

- Run every dotnet restore, build, test, format and run, every `scripts/content.sh` call, every speech render and every screenshot run
  through `scripts/limited.sh` (builds `-m:4`, tests `-m:2`); `scripts/test.sh` and `scripts/content-loop.sh` call it themselves. Never
  start two heavy commands at once (no `&`, no background builds). Other sessions build on this machine; the cap queues you, do not work
  around it. **Waiting**: run a long command with the Bash tool's `run_in_background: true`, end your turn and wait for its notification;
  never poll with `sleep` or `pgrep` loops, never `nohup ... &` (a hook refuses a sleep over 30 seconds). While iterating run
  `scripts/test.sh fast` and the test classes you touch. **Merge `feature/lessons` into your branch before your one full run**
  (`scripts/test.sh full`; a `content/game-v1/manifest.json` conflict is resolved by taking either side and running
  `scripts/rehash-bundle.sh`; after a content merge, look for keys the auto-merge doubled), and report only after the full run has
  finished. **After your full run, if you change anything, run `scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` and the
  touched test classes again.** Exit 137 means the cap killed it: lower the parallelism.
- Prefix every command inline with `PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1`; the sandbox refuses a command
  line with the words `eval` or `hash` (use a wrapper script in your scratchpad, or `scripts/rehash-bundle.sh`); model-gated tests read
  `VOCATERRA_MODELS_DIR=$HOME/.local/share/vocaterra/models`; game runs need `DISPLAY=:0`, a Release build, `--far-view off`, scratch
  `--saves-dir` and `--settings-file`, through `scripts/limited.sh timeout 900`. The core's CLI: build `tools/Vocaterra.Nlp.Cli` once in
  Release to your scratchpad and run `dotnet <folder>/Vocaterra.Nlp.Cli.dll eval --transcript "<text>" --prompt <id> --content
  content/game-v1` from a wrapper script.
- After any edit of `content/game-v1`: the content loop. When the end-to-end goldens or the identity baseline move, re-record them in a
  commit of their own, listing which entries moved and why (`VOCATERRA_RECORD_GOLDEN=1`), and run `scripts/test.sh project
  tests/Vocaterra.Nlp.Golden.Tests` on a fresh Release build. Never weaken a fuzz oracle.
- Heavy output to log files in your scratchpad; print at most 30 lines; `sed -n` ranges under about 150 lines; never read
  `speech-checklist.md`, `manifest.json` or the whole of `PHRASES.md`.

## Gate (from the repository root)

`scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings); `scripts/test.sh full` (16,415 passed at
`feature/lessons` `d130e6d9`, plus yours); `scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh
scripts/content.sh validate` passes; the A2 lint `scripts/content.sh lint content/game-v1 --strict --level a2 --fail-on-level --host-pools
'guide.*'` clean. Do not commit bin/, obj/ or artifacts/. A regression check is a C# test, never a script with text baselines. Never
create or edit anything under `.github/workflows/`. No System.Random and no clock in the evaluation path. The save format stays 14.

Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>

## Report, one page

Branch, commit SHAs, worktree path, `git diff --stat` against `feature/lessons`; each lesson's step list as built (id, type, the NPC's
line, the player's line) and its metrics row; every change from the draft and the orchestrator's notes, and why; the `person` cases; León
met and not met; the order cases; the coins; the rows and lines added and removed; the CLI results for each said phrase and variant; the
scripted runs' differences; the routes, the screenshots' paths and the time estimates; test counts from the full run, with and without
models; goldens re-recorded or not, and why; bugs found and fixed; core gaps found; known-not-fixed; the text for `docs/game/lessons.md`,
`docs/game/curriculum-plan.md` and `docs/game/findings.md`.
