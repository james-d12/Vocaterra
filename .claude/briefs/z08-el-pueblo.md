# Z08: lesson 5, «El pueblo» (Mar, the bridge), re-cut round the spine

You are implementing Z08 for the Vocaterra repository (C#, .NET 10). The language core is the engine Vocaterra.Nlp, the Spanish pack
Vocaterra.Nlp.Es and the Vocaterra.Nlp.* projects; the game is Vocaterra.Game.Core (the engine-free logic), Vocaterra.Game (MonoGame),
Vocaterra.Host and tools/Vocaterra.SpeechRender. This is a content milestone of the game: the second village lesson of the rebuilt series
replaces the old 24-step `el-pueblo` with a 12-step lesson at Mar's bridge, with its phrase rows, Mar's lines and their speech, its English,
the fisher's order given inside the lesson, and its tests.

Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/z08`, already on branch `Z08-el-pueblo` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `Z08: `. Do not push your branch; never push or
merge `feature/lessons` or `main`. When you finish, leave the worktree on your branch, clean, and remove any extra worktree you made.

## Why

The owner asked for lessons that build on each other, after Paul Noble's courses (D-game-38), and accepted the phase 2 draft whole ("go
with all recommendations"). Lesson 4 (`en-la-tienda`, Z07, merged) has the player meet Pablo, ask for bread, learn it costs two coins, say
they have none, and receive one loaf as a gift for the day. Lesson 5 is where the player earns coins (Mar's fruit order) and learns the way
to the bakery, where lesson 6 buys bread. **Read `.claude/briefs/z06-phase2-draft.md` sections 1 and 2 (lesson 5 in full: your
specification, with the orchestrator's changes below), and `.claude/briefs/z04b-review.md`** (the owner's accepted review: no step that
exists only to trigger a feature, no echo of a line just said, conversations that open and close as real ones do, facts consistent across
lessons, nothing asked before it is taught, the English says what is pointed at).

**Lesson 4 as merged (2026-12-02, `551836ac`):** read `.claude/briefs/z07-report.md` for its 16 steps. Z07 dropped the «¿Tienes
monedas?» step and the row `no-tengo-monedas` (the player says «Quiero comprar pan, pero no tengo monedas.» once, at `s3-buy`) and added
«¿Tienes agua?» asked of Pablo; the stall's `stall-need` prompt no longer allows `deny`. Lesson 5 must not repeat lesson 4's lines as
new, and must keep its facts (the gift loaf, two coins, no coins).

## Read first (the sections named, not whole long files)

CLAUDE.md; the draft (above); `docs/game/curriculum-plan.md` 3.1 to 3.3, 3.7 and 3.9; `docs/game/lessons.md` (the step types, the flags
`build`, `holdEnglish`, `lemma`, `alsoOn`, `negationRetry`, `pointPlace`/`pointWhile`; "The owner's review of the three Luna lessons
(Z04b)"; how a class is offered); `content/game-v1/game/lessons/en-la-tienda.json` (lesson 4 as built, and its test class) as the model
and for what the player already says; the old `el-pueblo.json`; the fisher's agent (`content/game-v1/agents/fisher.json`), his prompts and
lines (`fisher_greet`, `fisher_offer_order`, `fisher_order_yes`, `fisher_bye`, `guide.lesson.fisher.*`); the objective
`game/objectives/fruit-for-mar.json` and how `oven-wood` and `axe-handle` hand their orders to a lesson step (`lesson`, `lessonStep`, V14);
`LessonBudgetTests`.

## What to build

1. **Lesson 5 `el-pueblo`** as the draft's section 2 specifies (Mar at the bridge, `after: en-la-tienda` (Z07 may already have set it),
   `level: a1`, `verbs`: ir 1sg present), with these changes from the orchestrator. They keep lesson 4's facts true: the player was just
   given a loaf by Pablo, so telling Mar «Quiero pan» at once would be odd; what the player lacks is coins.
   - **Step 2** (`r2-seek`): Mar «Mucho gusto. ¿Qué buscas?» (his free-talk greeting is «¿Qué buscas?»; «Mucho gusto» answers the name
     just given), the player answers «Necesito monedas.» (new row `necesito-monedas`, `state_want`, build step; the strip says bread costs
     coins and they have none). The draft's `quiero-pan-por-favor` row is not made.
   - **Step 3** (`r3-buy`): Mar «¿Quieres comprar algo?», the player answers «Sí, quiero comprar pan.» (a new row
     `si-quiero-comprar-pan`, `state_want`, variants «quiero comprar pan», «yo quiero comprar pan»: Z07 folded the draft's step 9 into
     «Quiero comprar pan, pero no tengo monedas.» and did not make it; every word is known, so it adds no new item; «algo» is heard: Pablo
     said «¿Algo más?»). This replaces the draft's «¿Tienes monedas?» step, which would echo the step before. Check `en-la-tienda.json`
     as merged for the rows lesson 4 really has.
   - **Step 4** (`r4-order`): Mar's existing «Tengo hambre. ¿Me traes tres frutas? Te doy dos monedas.»; the player accepts with «Sí, por
     favor.» (existing row `si-por-favor`, which takes «sí, gracias» too; use a prompt that reads `confirm`, as lesson 2's yes step
     does). The draft's `si-necesito-monedas` row is not made (it repeats step 2). The fisher's order is given here (`fruit-for-mar` gets
     `lesson: el-pueblo`, `lessonStep: r4-order`). **Check the cases the free talk allows before the lesson:** the order already taken
     (Mar offers it when his talk opens), already delivered, or put off with «no». The lesson must not ask for an order the player has
     already taken or done: say what the code does today and make the step fit (for example a line that acknowledges the fruit, or the
     step skipped as done), with a test for each case.
   - **Step 9** (`r9-going`): Mar asks where the player goes with the coins, not just «¿Adónde vas?» (the fruit comes first, so the
     bakery is where they go after): for example «Y con las monedas, ¿adónde vas?» (heard: «con las»), the player answers «Voy a la
     panadería.». The strip says it.
   - The rest as the draft: `r1-meet` («¡Hola! Me llamo Mar. ¿Y tú?» / «Me llamo {player}.»), `r5-thanks`, `r6-where` («¿Dónde está la
     panadería?»), `r7-left` (`holdEnglish`), `r8-right` («Gracias.»), `r10-plan` («Voy a comprar pan.»), `r11-bye`, `r12-recap`.
   - **«Pueblo» is said in this lesson** (the owner, 2026-12-02: "el or al is fine for lesson 5"; D-game-38): the player says «pueblo»
     once with «el» or «al» at a step where it is natural and echoes nothing, for example the answer at `r9-going`, «Voy al pueblo, a la
     panadería.», or another step you find reads better (say which and why). Mar's «En el pueblo, mira la torre…» stays heard. Check the
     line on the CLI at its prompt. It is the lesson's sixth new item: `LessonBudgetTests` allows `el-pueblo` six (an exception like lesson
     1's eight); the others keep five.
   - **The way to the bakery:** after the lesson the objective line and the beacon lead to the bakery (the draft: `fisher.point` already
     points there; check it, and use `pointPlace` on a step if it does not).
   - Mar's free-talk first meeting (Z06d gave every NPC «Me llamo …» for «¿Cómo te llamas?»): if the player has already talked to Mar,
     `r1-meet` is still a fair introduction (he never told his name in free talk unless asked); if he has, say what you did.
2. **The rows and lines.** New phrase rows `necesito-monedas` «Necesito monedas.» (`state_want`, variants «necesito dinero» only if the core
   reads it, «yo necesito monedas») and `si-quiero-comprar-pan` (item 1, step 3) to `content/PHRASES.md` (the source of truth) and `game/phrases.json` with the LLM pass
   (`llm-opus (provisional)`, D-game-12 step 3). Mar's new lines (`guide.lesson.fisher.*`: `meet.1`, `seek.1` «Mucho gusto. ¿Qué
   buscas?», `buy.1` «¿Quieres comprar algo?», `bread.1` «Y hay pan en la panadería.», the new `going` line) rendered in his voice; reuse
   the existing lines the draft names. The English in `content/locale/en/lessons.json` and `phrases.json`. The old lesson's rows stay in the
   sheet while another lesson or NPC uses them; remove a row nothing uses, and its line if nothing else says it (say which).
3. **Tests.** The lesson's own test class (as lesson 4's: the step list, the lines, the credits of each said phrase with a non-default
   player name, the build steps, the order cases of item 1, the beacon after the lesson); `LessonBudgetTests` gets `el-pueblo` (at most 6
   new items, «pueblo» with «el»/«al» the sixth; reuse at least 60 percent, speaking at least 40 percent); the order and scripted-run tests that named the old steps.

## The content loop (D-game-10 and D-game-12; content/README.md "The edit loop")

- **Try the core first** on every said phrase, variant and error example at its prompt (the CLI). The orchestrator found, on the bundle
  after Z06d: «necesito monedas» and «sí necesito monedas» `state_want {moneda}` at `lesson-need`; «sí quiero comprar pan» `state_want
  {pan}` at `lesson-want`; «sí por favor» and «sí gracias» `confirm` at `lesson-yesno`; «voy a la panadería» `state_action {panadería}` at
  `lesson-going`. A wrong grade is a core gap: report it, never patch it in the game.
- **After each round of content edits** run `scripts/content-loop.sh --grammar --speech` directly (never under `scripts/limited.sh`). Read
  every grammar finding; fix the content or waive with a reason. The loop's build step builds Debug while its tests run Release
  `--no-build` (a known flaw): build Release yourself before it, or run `scripts/test.sh` for the tests.
- **Scripted runs:** `scripts/scripted-runs.sh` before and after for the runs that touch lessons, the fisher, the fruit order or the lesson
  order (r04, r05, r06, r09, r10, r16, r20 and any that meets Mar); explain every difference.
- **The learner's route:** a new world from the title with a typed name, lessons 1 to 4 (`--lesson-run` is fine), then Mar offers lesson
  5 and it runs to the end; the fruit delivered pays two coins; screenshots of its first step, the order step, the left/right step and the
  recap, and the beacon after it. Your estimate of its time.
- **CI's case:** the full suite once without models (`VOCATERRA_MODELS_DIR` an empty folder under your scratchpad).

## Rules

A game milestone edits the game projects and their tests, `content/game-v1`, `content/locale`, `content/schema`, `content/PHRASES.md`,
`content/README.md`, `content/grammar`, `content/speech-index.json`, `assets/`, `docs/game/` and `scripts/scripted-runs.sh`; it takes the
core as it is (except re-recording goldens and the identity baseline a content edit moved). Engine code only in `src/Vocaterra.Game`. Do not
edit either implementation-plan.md or decisions.md, `docs/game/curriculum-plan.md`, `docs/README.md`, `docs/game/running.md`,
`docs/game/lessons.md` or `docs/game/architecture.md`: give the text for them in your report.

## Resources, environment and output

- Run every dotnet restore, build, test, format and run, every `scripts/content.sh` call, every speech render and every screenshot run
  through `scripts/limited.sh` (builds `-m:4`, tests `-m:2`); `scripts/test.sh` and `scripts/content-loop.sh` call it themselves. Never
  start two heavy commands at once (no `&`, no background builds). Other agents build on this machine at the same time; the cap queues
  you, do not work around it. **Waiting**: run a long command with the Bash tool's `run_in_background: true`, end your turn and wait for
  its notification; never poll with `sleep` or `pgrep` loops, never `nohup ... &`. While iterating run `scripts/test.sh fast` and the test
  classes you touch. **Merge `feature/lessons` into your branch before your one full run** (`scripts/test.sh full`; a
  `content/game-v1/manifest.json` conflict is resolved by taking either side and running `scripts/rehash-bundle.sh`), and report only
  after the full run has finished. **After your full run, if you change anything, run `scripts/limited.sh dotnet format Vocaterra.sln
  --verify-no-changes` and the touched test classes again.** Exit 137 means the cap killed it: lower the parallelism.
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

`scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings); `scripts/test.sh full` (all passing on
`feature/lessons`); `scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh scripts/content.sh
validate` passes. Do not commit bin/, obj/ or artifacts/. A regression check is a C# test, never a script with text baselines. Never
create or edit anything under `.github/workflows/`. No System.Random and no clock in the evaluation path. The save format stays 14.

Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_01F9jKDfob4CetWsAfjxrM23

## Report, one page

Branch, commit SHAs, worktree path, `git diff --stat` against `feature/lessons`; the lesson's step list as built (id, type, Mar's line, the
player's line) and its metrics row; every change from the draft and the orchestrator's notes, and why; the order cases (taken, delivered,
put off) and what the lesson does in each; the rows and lines added and removed; the CLI results for each said phrase and variant; the
scripted runs' differences; the route, the screenshots' paths and the time estimate; test counts from the full run, with and without
models; goldens re-recorded or not, and why; bugs found and fixed; core gaps found; known-not-fixed; the text for `docs/game/lessons.md` and
`docs/game/curriculum-plan.md` for the orchestrator to paste.
