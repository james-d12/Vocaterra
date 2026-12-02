# Z09: lesson 6, «Números y pan» (Luz, the bakery), re-cut round the spine

You are implementing Z09 for the Vocaterra repository (C#, .NET 10). The language core is the engine Vocaterra.Nlp, the Spanish pack
Vocaterra.Nlp.Es and the Vocaterra.Nlp.* projects; the game is Vocaterra.Game.Core (the engine-free logic), Vocaterra.Game (MonoGame),
Vocaterra.Host and tools/Vocaterra.SpeechRender. This is a content milestone of the game: the third village lesson of the rebuilt series
replaces today's `numeros-y-pan` with a lesson at Luz's bakery, with its phrase rows, Luz's lines and their speech, its English, the oven
order given inside the lesson, and its tests.

Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/z09`, already on branch `Z09-numeros-y-pan` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `Z09: `. Do not push your branch; never push or
merge `feature/lessons` or `main`. When you finish, leave the worktree on your branch, clean.

## Why

The owner asked for lessons that build on each other, after Paul Noble's courses (D-game-38), and accepted the phase 2 draft whole. Lesson
4 (Pablo: the player has no coins and is given one loaf) and lesson 5 (Mar: «Necesito monedas, pero no tengo.», the fruit order that pays
two coins, the way to the bakery, «Voy a comprar pan.») are merged. Lesson 6 is where the player earns more coins at the bakery (the oven
order) and buys two loaves. **Read `.claude/briefs/z06-phase2-draft.md` sections 1 and 2 (lesson 6 in full: your specification, with the
orchestrator's changes below), `.claude/briefs/z07-report.md` and `.claude/briefs/z08-report.md` (lessons 4 and 5 as built), and
`.claude/briefs/z04b-review.md`** (the owner's accepted rules: no step that exists only to trigger a feature, no echo of a line just said,
conversations that open and close as real ones do, facts consistent across lessons, nothing asked before it is taught, the English says
what is pointed at).

## Read first (the sections named, not whole long files)

CLAUDE.md; the draft and reports above; `docs/game/curriculum-plan.md` 3.1 to 3.3 and 3.7 ("Lesson 4 as built", "Lesson 5 as built");
`docs/game/lessons.md` (the step types and the flags `build`, `holdEnglish`, `lemma`, `alsoOn`, `negationRetry`, `personRetry`,
`pointPlace`/`pointWhile`; "Lesson 4", "Lesson 5", "The person retry in a two-clause line"); `content/game-v1/game/lessons/el-pueblo.json`
and `en-la-tienda.json` as models; today's `numeros-y-pan.json`; the baker's agent (`content/game-v1/agents/baker.json`: its states, the
negated twins Z07b added, `baker-order-offer`), its prompts and lines (`guide.lesson.baker.*`, `baker_*`); the objective
`game/objectives/oven-wood.json` and how `fruit-for-mar` hands its order to a lesson step (`lesson`, `lessonStep`, `OrderOfStepKnown`,
Z08); `LessonBudgetTests`.

## What to build

1. **Lesson 6 `numeros-y-pan`** as the draft's section 2 specifies (Luz at the bakery, `after: el-pueblo`, `level: a1`, `session: 4`,
   `verbs`: poder 1sg present, ir 1sg), with these changes from the orchestrator:
   - **Coins, consistent with lesson 5.** Lesson 5's fruit order pays two coins on delivery; the player may or may not have delivered it
     when lesson 6 starts. The draft's `b6-coins` («¿Tienes monedas?» / «No tengo monedas.», row `no-tengo-monedas`, which Z07 dropped)
     would be false for a player with two coins. Re-cut the coins exchange so it is true either way, for example two loaves cost four
     coins and the player answers «No tengo cuatro monedas.» (or «Tengo dos monedas, pero necesito cuatro.» shown only when the host
     knows the player has two: say what the lesson can read), and the oven order pays the rest. Keep the step a build step and say what
     you chose; no echo of lesson 5's «Necesito monedas, pero no tengo.» in the same words.
   - **The order line (`b8-order`).** `traer` is A2 and the level rule refuses it in an a1 lesson (Z08 met the same): reword Luz's
     «¿Me traes cinco bloques de madera…?» at A1 (for example «¿Puedes buscar cinco bloques de madera para el horno? Te doy cuatro
     monedas.»), and avoid repeating `b7-help`'s question word for word; merge `b7-help` and `b8-order` if that reads better, keeping the
     budget.
   - **The oven order inside the lesson:** `oven-wood` keeps `lesson`/`lessonStep` (now the order step); the order cases as Z08's: fresh
     (given at the step), already taken or done (the step skipped when advancing, not on resume or load), put off (a «no»). Reuse Z08's
     `OrderOfStepKnown`; tests for each case.
   - **G2 and G3 are fixed** (core M104 reads «puedo buscar madera» as `state_action {madera}`; Z06b's `lemma` flag tells `poder` from
     `ir`): give `b7`'s «Sí, puedo buscar madera.» `lemma: poder` and `b9`'s «Voy a buscar madera.» `lemma: ir`, and test that each
     refuses the other.
   - **Refusals:** since Z07b the baker answers «no quiero pan» with a refusal; check a «no» at the lesson's yes/no and order steps still
     reads as the lesson expects (`negationRetry` where a step expects «sí»).
   - The rest as the draft: `b1-how` (review), `b2-want`, `b3-count` (listen, `holdEnglish`), `b4-two`, `b5-cost`, `b9-plan`, the two `do`
     steps, `b12-pay`, `b13-buy`, `b14-do`, `b15-bye`, `b16-recap`.
2. **The rows and lines.** New rows to `content/PHRASES.md` (the source of truth) and `game/phrases.json` with the LLM pass
   (`llm-opus (provisional)`, D-game-12 step 3); Luz's new lines (`guide.lesson.baker.*`) rendered in her voice; the English in
   `content/locale/en/lessons.json` and `phrases.json`. The old lesson's rows stay while another lesson or NPC uses them; remove a row
   nothing uses, and its line if nothing else says it (say which).
3. **Tests.** The lesson's own test class (as lessons 4 and 5: the step list, the lines, the credits of each said phrase with a non-default
   player name, the build steps, the order cases, the `lemma` cases, the coins either way); `LessonBudgetTests` gets `numeros-y-pan` (at
   most 5 new items, reuse at least 60 percent, speaking at least 40 percent); the order and scripted-run tests that named the old steps.

## The content loop (D-game-10 and D-game-12; content/README.md "The edit loop")

- **Try the core first** on every said phrase, variant and error example at its prompt (the CLI). A wrong grade is a core gap: report it,
  never patch it in the game.
- **After each round of content edits** run `scripts/content-loop.sh --grammar --speech` directly (never under `scripts/limited.sh`). Read
  every grammar finding; fix the content or waive with a reason. The loop's build step builds Debug while its tests run Release
  `--no-build` (a known flaw): build Release yourself before it, or run `scripts/test.sh` for the tests.
- **Scripted runs:** `scripts/scripted-runs.sh` before and after for the runs that touch lessons, the baker, the oven order or the lesson
  order (r04, r05, r06, r09, r10, r16, r20 and any that meets Luz); set `VOCATERRA_RUNS_WORK` to your scratchpad; explain every difference.
- **The learner's route:** `--skip-to-session 4` with a typed name, Mar's class (lesson 5) with the fruit delivered (two coins), then Luz
  offers lesson 6 and it runs to the end, the wood gathered and delivered and two loaves bought; screenshots of its first step, the count,
  the order step, a `do` step and the recap. Also the route with the fruit not delivered (no coins). Your estimate of its time.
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
  start two heavy commands at once (no `&`, no background builds). Other sessions build on this machine; the cap queues you, do not work
  around it. **Waiting**: run a long command with the Bash tool's `run_in_background: true`, end your turn and wait for its notification;
  never poll with `sleep` or `pgrep` loops, never `nohup ... &`. While iterating run `scripts/test.sh fast` and the test classes you touch.
  **Merge `feature/lessons` into your branch before your one full run** (`scripts/test.sh full`; a `content/game-v1/manifest.json`
  conflict is resolved by taking either side and running `scripts/rehash-bundle.sh`; after a content merge, look for keys the auto-merge
  doubled), and report only after the full run has finished. **After your full run, if you change anything, run `scripts/limited.sh dotnet
  format Vocaterra.sln --verify-no-changes` and the touched test classes again.** Exit 137 means the cap killed it: lower the parallelism.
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

`scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings); `scripts/test.sh full` (16,263 passed at
`feature/lessons` `e993e9a7`, plus yours); `scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh
scripts/content.sh validate` passes; the A2 lint `scripts/content.sh lint content/game-v1 --strict --level a2 --fail-on-level --host-pools
'guide.*'` clean. Do not commit bin/, obj/ or artifacts/. A regression check is a C# test, never a script with text baselines. Never
create or edit anything under `.github/workflows/`. No System.Random and no clock in the evaluation path. The save format stays 14.

Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_01F9jKDcpKNUVTvRmAqwVv6Q

## Report, one page

Branch, commit SHAs, worktree path, `git diff --stat` against `feature/lessons`; the lesson's step list as built (id, type, Luz's line,
the player's line) and its metrics row; every change from the draft and the orchestrator's notes, and why (the coins first); the order
cases and what the lesson does in each; the `lemma` cases; the rows and lines added and removed; the CLI results for each said phrase and
variant; the scripted runs' differences; the routes, the screenshots' paths and the time estimate; test counts from the full run, with and
without models; goldens re-recorded or not, and why; bugs found and fixed; core gaps found; known-not-fixed; the text for
`docs/game/lessons.md` and `docs/game/curriculum-plan.md`.
