# Z10: lesson 7, «Gente del pueblo» (the villager, then Domingo), re-cut round the spine; and Luz's coins line at lesson 6's `b4-two`

You are implementing Z10 for the Vocaterra repository (C#, .NET 10). The language core is the engine Vocaterra.Nlp, the Spanish pack
Vocaterra.Nlp.Es and the Vocaterra.Nlp.* projects; the game is Vocaterra.Game.Core (the engine-free logic), Vocaterra.Game (MonoGame),
Vocaterra.Host and tools/Vocaterra.SpeechRender. This is a content milestone of the game: the fourth village lesson of the rebuilt series
replaces today's 28-step `gente-del-pueblo` with a lesson that meets the villager and then Domingo the smith, with its phrase rows, the
lines and their speech, its English, the axe order given inside the lesson, and its tests. It also fixes one small fault Z09 left in
lesson 6 (item 2 below), at the owner's request (2026-12-04: "go ahead with Z10 and include the Luz fix").

Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/z10`, already on branch `Z10-gente-del-pueblo` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `Z10: `. Do not push your branch; never push or
merge `feature/lessons` or `main`. When you finish, leave the worktree on your branch, clean.

## Why

The owner asked for lessons that build on each other, after Paul Noble's courses (D-game-38), and accepted the phase 2 draft whole. Lessons
4 (Pablo, the stall), 5 (Mar, the bridge, the fruit order) and 6 (Luz, the bakery, the oven order, two loaves bought) are merged. Lesson 7
is where the player first meets people by name and job and first hears and says the third person of the spine («Domingo quiere madera»),
and where the smith's axe order is given. **Read `.claude/briefs/z06-phase2-draft.md` section 1 (the lesson table, row 7), section 3
item 7 (your specification, with the orchestrator's changes below), section 4 («Every first meeting asks your name») and section 5 (the
core gaps; G4 is fixed by core M104)**, then `.claude/briefs/z08-report.md` and `.claude/briefs/z09-report.md` (lessons 5 and 6 as built)
and `.claude/briefs/z04b-review.md` (the owner's accepted rules: no step that exists only to trigger a feature, no echo of a line just
said, conversations that open and close as real ones do, facts consistent across lessons, nothing asked before it is taught, the English
says what is pointed at).

## Read first (the sections named, not whole long files)

CLAUDE.md; the draft and reports above; `docs/game/curriculum-plan.md` 3.1 to 3.3 and 3.7 ("Lesson 4 as built", "Lesson 5 as built",
"Lesson 6 as built"); `docs/game/lessons.md` (the step types and the flags `build`, `holdEnglish`, `lemma`, `alsoOn`, `negationRetry`,
`personRetry`, `person`, `pointPlace`/`pointWhile`; "Lesson 5", "Lesson 6", "The person retry in a two-clause line"); `docs/game/findings.md`
(the Z07c entry: `g6-works`' variant «trabaja en la herrería» reads as a 2sg imperative; the Z09 entry); the lessons
`content/game-v1/game/lessons/numeros-y-pan.json` and `el-pueblo.json` as models; today's `gente-del-pueblo.json`; the villager's and the
smith's agents (`content/game-v1/agents/villager.json`, `smith.json`: their states, `ask_name` and `smith_name`, the negated twins Z07b
added, `smith-order-offer`), their prompts and lines (`guide.lesson.villager.*`, `guide.lesson.smith.*`, `smith_*`); the objective
`game/objectives/axe-handle.json` (`lesson`, `lessonStep: g4-offer`, its `about`) and how Z08 and Z09 hand an order to a lesson step
(`GuideSession.OrderOfStepKnown`); `LessonBudgetTests`; `personas.json` (it comes after this lesson and must still start correctly).

## What to build

1. **Lesson 7 `gente-del-pueblo`** as the draft's section 3 item 7 specifies (the villager, then Domingo at the smithy; `after:
   numeros-y-pan`, `level: a1`; keep today's `session` value, the renumbering is Z14), with these changes from the orchestrator:
   - **The villager's first meeting.** He opens with «¡Hola! ¿Cómo te llamas?» → «Me llamo {player}.» (with a non-default player name in
     the tests), then «¿Qué tal?» only if it does not make the opening an echo of lessons 4 to 6. He tells who is who: «Domingo es el
     herrero» (said by the player: `el`, `herrero`), «Domingo quiere madera» (heard first, then said: `quiere`, next to the player's
     «quiero»).
   - **The third person.** Check the core reads every third-person line at its prompt (G4 is fixed by M104: «Domingo quiere madera» reads
     `state_want {madera}`, not `{item: domingo}`). The draft notes `es herrero` without the article reads `unknown`: the lesson says «es el
     herrero»; check how a learner who drops the article is answered (a hint, not a dead end). Where a step expects the third person, set
     its `person` so a «quiero» there is retried as Z07c's rule does, and test it both ways. If a step needs a prompt that allows
     `state_have` beside `state_want` (the draft's risk for lessons 7 and 8), add a lesson prompt in content (no code).
   - **The player asks a name for the first time.** At the smithy: «¿Cómo te llamas?» (the chunk; the smith answers with `smith_name`, «Me
     llamo Domingo» or as his agent has it), then «Mucho gusto.» if it fits without echo.
   - **The axe order inside the lesson.** `axe-handle` keeps `lesson`/`lessonStep` (re-pointed to the new order step); «Quiero el hacha,
     por favor.» (`hacha`) and the order's spine heard («Necesito dos bloques de madera y dos monedas.»). The order cases as Z08's and
     Z09's: fresh (given at the step), already taken or done (the step skipped when advancing, not on resume or load), put off (a «no»).
     Reuse `OrderOfStepKnown`; a test for each case.
   - **Coins, consistent with lessons 5 and 6.** The axe costs two coins and two wood (`axe-handle`). After lesson 6 a learner has two coins
     if the fruit order was delivered (2 + 4 − 4) and none if not. Nothing the lesson says may be false for either learner (as Z09's «No
     tengo cuatro monedas.»): say what the lesson does for a learner with no coins (for example the order is still given and the fruit order
     named as the way to the two coins), and test both. Update `axe-handle`'s `about` if it no longer describes the order.
   - **`trabaja` and the Z07c finding.** The draft makes `necesita`, `vive`, `trabaja` heard only. No said phrase or variant may read as a
     2sg imperative (the old `g6-works` variant «trabaja en la herrería»): check every said line's person with the CLI and the lesson's
     person rule, and say what became of `g6-works`.
   - **What moves out:** the old `g6` retelling in the past («hizo un hacha») moves to lesson 11 (Z13 re-cuts it): remove it from this
     lesson; keep any row another lesson or NPC still uses.
   - **Closes** with «Gracias. Adiós.» to Domingo, then the recap.
   - **Refusals:** check a «no» at the lesson's yes/no and order steps reads as the lesson expects (`negationRetry` where a step expects
     «sí»); since Z07b NPCs answer a negated want with a refusal.
2. **Lesson 6's `b4-two` (the owner asked for this fix).** In route A of Z09 (two coins), the learner's «Quiero dos panes, por favor.» at
   `b4-two` drew Luz's shop reply «Necesitas más monedas.» (`baker_cant_pay`, host event `baker.cant_pay`), and the next step `b5-coins`
   then asks «Dos panes, cuatro monedas. ¿Tienes cuatro monedas?»: the answer comes before the question. Find why a lesson `answer` step
   lets the shop's purchase path run (or the NPC's reply play) and fix it so that, during a lesson step that is not a buy or `do` step, the
   learner's request is the step's answer and Luz's shop reply does not play; the buy step `b12-buy` (`do`, `item_given` pan) must still
   sell the loaves. Check whether lessons 4, 5 and your lesson 7 have the same pattern (a request said at a shop NPC during an `answer` step)
   and fix them by the same rule. A C# test for lesson 6 with two coins and with none: no `cant_pay` reply before `b5-coins`, and the loaves
   still bought at `b12-buy`. Say the cause and the rule in your report. If the fix needs a core change, stop and report it instead.
3. **The rows and lines.** New rows to `content/PHRASES.md` (the source of truth) and `game/phrases.json` with the LLM pass
   (`llm-opus (provisional)`, D-game-12 step 3); the villager's and Domingo's new lines rendered in their voices; the English in
   `content/locale/en/lessons.json` and `phrases.json` (and `checks.json`, `lines.json` where they change). The old lesson's rows stay while
   another lesson or NPC uses them; remove a row nothing uses, and its line if nothing else says it (say which). Intent examples in
   `intents.json` for the new said rows (`Host.PhraseSheetTests` asks for them); the save fixture's phrase records follow the sheet (Z09
   added blank records for its rows in sheet order).
4. **Tests.** The lesson's own test class (as lessons 5 and 6: the step list, the lines, the credits of each said phrase with a non-default
   player name, the build steps, the order cases, the coins either way, the `person` cases); `LessonBudgetTests` gets `gente-del-pueblo` (at
   most 5 new items, reuse at least 60 percent, speaking at least 40 percent); the order and scripted-run tests that named the old steps.

## The content loop (D-game-10 and D-game-12; content/README.md "The edit loop")

- **Try the core first** on every said phrase, variant and error example at its prompt (the CLI). A wrong grade is a core gap: report it,
  never patch it in the game.
- **After each round of content edits** run `scripts/content-loop.sh --grammar --speech` directly (never under `scripts/limited.sh`). Read
  every grammar finding; fix the content or waive with a reason. The loop's build step builds Debug while its tests run Release
  `--no-build` (a known flaw): build Release yourself before it, or run `scripts/test.sh` for the tests.
- **Scripted runs:** `scripts/scripted-runs.sh` before and after for the runs that touch lessons, the villager, the smith, the axe order,
  the bakery or the lesson order (Z09 used r04, r05, r06, r09, r10, r16, r18, r20, r21, r22, r23, r27, r30; add any that meets Domingo);
  set `VOCATERRA_RUNS_WORK` to your scratchpad; explain every difference.
- **The learner's route:** `--skip-to-session` to the session after lesson 6 with a typed name, lessons 5 and 6 done (Z09's route scripts
  show how), then the villager offers lesson 7 and it runs to the end, the axe order given, the wood and coins delivered and the axe handed
  over; screenshots of its first step, the name exchange, a third-person step, the order step and the recap. Also the route with no coins
  (the fruit not delivered). Also lesson 6 with two coins up to `b5-coins`, to show item 2 fixed. Your estimate of lesson 7's time.
- **CI's case:** the full suite once without models (`VOCATERRA_MODELS_DIR` an empty folder under your scratchpad).

## Rules

A game milestone edits the game projects and their tests, `content/game-v1`, `content/locale`, `content/schema`, `content/PHRASES.md`,
`content/README.md`, `content/grammar`, `content/speech-index.json`, `assets/`, `docs/game/speech-checklist.md` and
`scripts/scripted-runs.sh`; it takes the core as it is (except re-recording goldens and the identity baseline a content edit moved). Engine
code only in `src/Vocaterra.Game`. Do not edit either implementation-plan.md or decisions.md, `docs/game/curriculum-plan.md`,
`docs/game/findings.md`, `docs/README.md`, `docs/game/running.md`, `docs/game/lessons.md` or `docs/game/architecture.md`: give the text for
them in your report.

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

`scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings); `scripts/test.sh full` (16,351 passed at
`feature/lessons` `6c306b65`, plus yours); `scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh
scripts/content.sh validate` passes; the A2 lint `scripts/content.sh lint content/game-v1 --strict --level a2 --fail-on-level --host-pools
'guide.*'` clean. Do not commit bin/, obj/ or artifacts/. A regression check is a C# test, never a script with text baselines. Never
create or edit anything under `.github/workflows/`. No System.Random and no clock in the evaluation path. The save format stays 14.

Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>

## Report, one page

Branch, commit SHAs, worktree path, `git diff --stat` against `feature/lessons`; the lesson's step list as built (id, type, the NPC's
line, the player's line) and its metrics row; every change from the draft and the orchestrator's notes, and why (the coins first); the
order cases and what the lesson does in each; the `person` cases; what became of `g6-works`; item 2's cause, the rule and the lessons it
touched; the rows and lines added and removed; the CLI results for each said phrase and variant; the scripted runs' differences; the
routes, the screenshots' paths and the time estimate; test counts from the full run, with and without models; goldens re-recorded or not,
and why; bugs found and fixed; core gaps found; known-not-fixed; the text for `docs/game/lessons.md`, `docs/game/curriculum-plan.md` and
`docs/game/findings.md`.

## Addendum (the owner, 2026-12-04: "Can you also fix the 2 smaller issues as well, the bake offer and session number")

5. **Luz's bake offer before the class.** In Z09's routes, talking to Luz when lesson 6 is offered shows her W10 offer «¿Quieres hacer
   pan?» before the class's first line (with the [L] start-the-lesson button). Fix it so that when a class is offered or started at an NPC,
   the NPC's own opening offer (Luz's bake offer; check Domingo's `smith_offer` and any other NPC whose opening asks a yes-or-no offer) is
   not spoken before the class: the class's first line comes first, and the offer comes back in a later talk (after the class, or when no
   class is offered). Say the cause and the rule; a C# test for Luz with lesson 6 offered and with no class offered.
6. **Session numbers of the rebuilt lessons.** The draft (section 1 and the lesson headers) numbers them `en-la-tienda` 2, `el-pueblo` 3,
   `numeros-y-pan` 4, so set `el-pueblo` to 3, `numeros-y-pan` to 4 and your `gente-del-pueblo` to 5 (it overrides the brief's "keep
   today's `session` value"). The lessons not yet rebuilt keep theirs until Z14. `session` orders the Lessons page only (`lessons.md`);
   check nothing else reads it (orders, `--skip-to-session`, the book, the check plan, scripted runs) and follow any test or run that named
   the old numbers.
