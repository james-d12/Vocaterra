# Z10b: the fixes from the review of PR #90 (lessons 6 and 7)

You are implementing Z10b for the Vocaterra repository (C#, .NET 10). The game is Vocaterra.Game.Core (the engine-free logic),
Vocaterra.Game (MonoGame), Vocaterra.Host and tools/Vocaterra.SpeechRender; the language core is Vocaterra.Nlp and Vocaterra.Nlp.Es, which
you take as they are. A review of PR #90 (`feature/lessons` at `840d072d` against `main`) found three bugs and one grading gap in what
Z09 (lesson 6 `numeros-y-pan`) and Z10 (lesson 7 `gente-del-pueblo`, `holdShop`, the bake offer, sessions 3 to 5) built. The owner asked
for them to be fixed before the PR is merged (2026-12-04).

Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/z10b`, already on branch `Z10b-review-fixes` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `Z10b: `. Do not push your branch; never push
or merge `feature/lessons` or `main`. When you finish, leave the worktree on your branch, clean. Another agent (Z11, lessons 8 and 9) works
in its own worktree on `como-es` and `personas` and will use `holdShop`; do not edit those two lessons.

## Read first (the sections named)

CLAUDE.md; `.claude/briefs/z09-report.md` and `.claude/briefs/z10-report.md`; `docs/game/lessons.md` sections "Lesson 6", "Lesson 7"
(with `holdShop` and "The class before an offer"); the code and files each item names. Verify each finding against the code before you
change anything; if one is wrong, say so with the evidence and leave it.

## The findings and the fixes

1. **High: `holdShop` stops the shop's miss replies but not the sales.** `NpcService.AnswerMisses` (about line 874) short-circuits
   `Miss(...)` when `scene.LessonHolds`, but the Sell and Buy host events (`baker.sell_bread`, `smith.sell_goods`, `*.buy_wood`) stay in
   `turn.HostEvents`, and `GuideSession.AfterTurn` (about 1481-1484) and `VoxelSession` (about 755-760) apply them. The schema
   (`content/schema/lesson.schema.json` about 173-176), `LessonBook.cs` (about 160) and the PR say the NPC makes no sale or purchase from a
   held step; `GuideTurn.cs` (about 131) says the opposite. Failure paths: at lesson 6's `b4-two` (prompt `baker-open`) «quiero un pan, por
   favor» (a listed variant) or «quiero pan, por favor» with two coins silently buys one loaf and spends the two coins lesson 7's axe needs;
   with four coins (the oven order delivered before the class, or a replay) the exact answer «Quiero dos panes, por favor.» buys both loaves
   at `b4-two` and leaves `b12-buy` short (`NumerosYPanLessonTests` about 714-717 grants four coins to get past it); at lesson 7's
   `g5-want` a want or an offer of something Domingo trades makes a real trade. **Fix:** while a step holds the shop, no Sell or Buy event
   of that NPC is applied (strip them in `NpcService` with the miss answers, or guard them where host events are applied with the held
   NPC); one rule, in one place, named in `GuideTurn.cs`'s comment, the schema and `LessonBook.cs` alike. Tests: `b4-two` with 0, 2, 3 and 4
   coins and with «quiero un pan» / «quiero pan»: no coin spent and no loaf given at that step, and `b12-buy` still sells two loaves; remove
   the `GrantItems(ItemId.Coin, 4)` workaround in `AnOrderAlreadyDeliveredBeforeTheClassIsNotAskedForAgainEitherAndItsWoodStepsEndByThemselves`
   (the player must reach `b12-buy` with the coins they had); `g5-want` with a want for something Domingo sells and with «vendo madera»: no
   trade. Check the lessons that teach the miss reply without `holdShop` (`como-es` `c3-want`, `el-mercado` `k2-sell`) still sell.
2. **High: four of lesson 7's five build steps print the Spanish answer in their English cue.** Lessons 1 to 6 hold the answer back on
   every `build: true` step until help or a miss. In `gente-del-pueblo.json` (about 26-112) and `content/locale/en/lessons.json` (about
   535-568): `g1-name` («Me llamo {player}»), `g3-what` («Domingo quiere madera»), `g4-name` («¿Cómo te llamas?»), `g5-want` («Quiero el
   hacha, por favor»). **Fix:** for an answer the learner can build from what they know (`g1-name`, `g3-what`), keep `build: true` and
   remove the Spanish from the cue (lessons 4 and 5 say "Say yours, as before."); for a line met for the first time (`g4-name`, `g5-want`,
   like lesson 6's `b4-two` and `b6-help`), set `build: false` and keep the Spanish shown. Check the fifth build step (`g5-plan`) too. Say
   lesson 7's build-step count after the change and keep `LessonBudgetTests` and the metrics in step. Strengthen
   `ABuildStepShowsOnlyTheEnglishCueUntilHelp` in `GenteDelPuebloLessonTests` to assert the English does not contain the target Spanish
   (without its final punctuation), and add the same check over every `build: true` step of every lesson (one test, all lessons), so
   lessons 8 to 13 are held to it as they are rebuilt.
3. **Medium: the bake offer is made on "Practise again".** `GuideSession.Activities.cs` (about 255), `BakeOfferOf`, lacks the
   `Lessons.OwnsConversation(npc)` guard that `GuideSession.OrderOffer.cs` (about 70) and `GuideSession.LandOffer.cs` (about 22) have. On a
   replay of `numeros-y-pan` before any bake, `ClassOfferedAt("baker")` is null (the lesson is completed), so the offer is made: the
   day's one bake offer is spent (`NoteOffer`) though its line is stripped, and Luz's agent starts the replay in `offering_bake`, where a
   «sí» can open the baking station mid-lesson. **Fix:** add `|| Lessons.OwnsConversation(npc)` to the guard; tests: the replay opens Luz in
   `idle`, the day's offer is not spent, and a «sí» during the replay does not start a bake.
4. **Medium: the checks cannot tell «tengo» from «no tengo», or «puedo» from «voy a».** `CheckGrader.IsCorrect`
   (`src/Vocaterra.Game.Core/Language/Checks/CheckGrader.cs` about 105) checks only `communicated` and the intent. The new checks in
   `content/game-v1/game/checks.json` (about 530-553): `say.no-tengo-cuatro-monedas` (`state_have`) grades «Tengo cuatro monedas.» correct;
   `say.si-puedo-buscar-madera` and `say.voy-a-buscar-madera` (both `state_action` at `lesson-wood-plan`) each pass the other. **Fix:** let a
   check item carry the same constraints a lesson step does where its phrase needs them (negation as `negationRetry` reads it, the finite
   verb's `lemma`, and `person`/`tense` if the runner's code is shareable), read by `CheckGrader` the way `LessonRunner` reads them (share
   the code, do not copy it); set them on the three checks above and on any other check in the bank whose phrase is told apart only by
   negation, verb or person (list them). Schema, loader and tests (each of the three checks with its right and its wrong answer). If the
   check bank's identity or the scripted runs' picks move, follow them and say why.
5. **Minor: lesson 6's tests still set up session 5.** `NumerosYPanLessonTests` (about 31-37) uses `SessionFiveAtBaker` (`Day = 5;
   Sitting = 5`) and asserts `CompletedSession == 5`. Move it to session 4 and add a test that `numeros-y-pan` is offered on session 4 once
   `el-pueblo` is done. Check `GenteDelPuebloLessonTests` for the same (session 5 is right there).
6. **Minor, for the record only (no change):** inside `b7-order` and `g5-order` the order is given when the step begins and a «no» there
   retries the step with the order kept; only a «no» to the NPC's free-talk offer puts the order off. Confirm this from the code and tests
   and give one sentence for `docs/game/lessons.md`.

## Rules

A game milestone edits the game projects and their tests, `content/game-v1`, `content/locale`, `content/schema`, `content/PHRASES.md`,
`content/README.md`, `content/grammar`, `content/speech-index.json`, `docs/game/speech-checklist.md` and `scripts/scripted-runs.sh`; it
takes the core as it is (except re-recording goldens and the identity baseline a content edit moved). No change to a grammar, keyword or
slot rule in `intents.json`. Engine code only in `src/Vocaterra.Game`. Do not edit either implementation-plan.md or decisions.md,
`docs/game/curriculum-plan.md`, `docs/game/findings.md`, `docs/README.md`, `docs/game/running.md`, `docs/game/lessons.md` or
`docs/game/architecture.md`: give the text for them in your report. Do not edit `personas.json` or `como-es.json`.

## Resources, environment and output

- **Memory (the owner, 2026-12-04: a game run was killed for memory today).** Before each test run or game run, check `free -h` and start
  it only with at least 8 GB available; run one heavy command at a time; never raise a cap. Another agent and another session build on this
  machine. This milestone needs no game runs or screenshots unless a test cannot show a fix; prefer C# tests.
- Run every dotnet restore, build, test, format and run, and every `scripts/content.sh` call through `scripts/limited.sh` (builds `-m:4`,
  tests `-m:2`); `scripts/test.sh` and `scripts/content-loop.sh` call it themselves. No `&`, no background builds. **Waiting**: run a long
  command with the Bash tool's `run_in_background: true`, end your turn and wait for its notification; never poll with `sleep` or `pgrep`
  loops (a hook refuses a sleep over 30 seconds), never `nohup ... &`. While iterating run `scripts/test.sh fast` and the test classes you
  touch. **Merge `feature/lessons` into your branch before your one full run** (`scripts/test.sh full`; a `content/game-v1/manifest.json`
  conflict is resolved by taking either side and running `scripts/rehash-bundle.sh`), and report only after it has finished. After it, if
  you change anything, run `scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` and the touched test classes again. Exit 137
  or 143 is the cap: rerun once when memory is free, and report it.
- Prefix every command inline with `PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1`; the sandbox refuses a command
  line with the words `eval` or `hash` (use `scripts/rehash-bundle.sh` or a wrapper script in your scratchpad); model-gated tests read
  `VOCATERRA_MODELS_DIR=$HOME/.local/share/vocaterra/models`.
- After any edit of `content/game-v1`: `scripts/content-loop.sh --grammar --speech` directly (not under `scripts/limited.sh`); build Release
  before it. When the end-to-end goldens or the identity baseline move, re-record them in a commit of their own, listing which entries moved
  and why (`VOCATERRA_RECORD_GOLDEN=1`). Never weaken a fuzz oracle.
- Heavy output to log files in your scratchpad; print at most 30 lines; `sed -n` ranges under about 150 lines; never read
  `speech-checklist.md`, `manifest.json` or the whole of `PHRASES.md`.
- **CI's case:** the full suite once without models (`VOCATERRA_MODELS_DIR` an empty folder under your scratchpad).

## Gate (from the repository root)

`scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings); `scripts/test.sh full` (16,415 passed at
`feature/lessons` `840d072d`, plus yours); `scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh
scripts/content.sh validate` passes; the A2 lint `scripts/content.sh lint content/game-v1 --strict --level a2 --fail-on-level --host-pools
'guide.*'` clean. Do not commit bin/, obj/ or artifacts/. A regression check is a C# test. Never create or edit anything under
`.github/workflows/`. No System.Random and no clock in the evaluation path. The save format stays 14.

Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>

## Report, one page

Branch, commit SHAs, worktree path, `git diff --stat` against `feature/lessons`; for each finding: confirmed or not (with the evidence),
the cause, the fix and the rule, the tests added; the checks given constraints (list); lesson 7's build steps after item 2; test counts
from the full run, with and without models; goldens or baseline re-recorded or not, and why; anything Z11 must know (the `holdShop` rule,
the all-lessons build-cue test, the check constraints); known-not-fixed; the text for `docs/game/lessons.md` and `docs/game/findings.md`.
