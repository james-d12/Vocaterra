# Z06d report (the agent's, 2026-12-01; saved by the orchestrator, gate not yet run to the end)

**Branch** `Z06d-small-talk-for-all`, worktree `/home/james/Dev/Vocaterra/.claude/worktrees/z06d`, clean, cut from `feature/lessons` at
`b941a29f` (nothing landed since). Commits: `1ea2de85` (the set, the arrow, tests), `f07c6e87` (identity baseline: 375 moved, 35 new),
`188570e6` (the shopkeeper; Luna's line moved into the controls step), `9c145920` (identity baseline: 137 moved, 7 new), `e5c8b70b` (an
`explain` step may say a line; tests follow). `git diff --stat feature/lessons`: 151 files, +3437/-735 (about 90 new WAVs, the manifest,
provenance, speech index, grammar cache, strings).

The agent's own checks: `scripts/test.sh full` 15,797 passed, 0 failed, 9 skipped; Release build 0 warnings; format clean; `content.sh
validate` passes; end-to-end goldens did not move.

**The orchestrator's gate** (2026-12-01 ~23:15) merged it (`05a4002e`, local only) and had built when the owner stopped the day; the gate
was stopped and `feature/lessons` reset to `origin/feature/lessons` (`b941a29f`). Re-run it as is.

## Lines per NPC

«¿Qué tal?» is «Bien, gracias. ¿Y tú?» for all eight. Directions «Mira, está allí.» or «Está por allí, mira.», with «No sé dónde está.» for
an unknown place. «Otra vez» / «Más despacio»: «Claro. Otra vez.» / «Claro. Más despacio.».

| NPC | ¿Qué haces? | ¿Cómo te llamas? |
| --- | --- | --- |
| baker | Hago pan. Trabajo en la panadería. | Me llamo Luz. |
| farmer | (kept) | (kept) |
| fisher | Soy el pescador. Pesco en el río. | Me llamo Mar. |
| guide | Soy la guía. Te ayudo. | (kept) Me llamo Luna. |
| innkeeper | Trabajo en la posada. | Me llamo Rosa. |
| shopkeeper | Vendo cosas en la tienda. | Me llamo Pablo. |
| smith | (kept) | (kept) |
| villager | Soy el alcalde. Trabajo en el pueblo. | Me llamo Tomás. |

Rosa's `meeting` state asks the player's name, so `ask_name` there stays «¡Mucho gusto!…». Luna's `state_wellbeing` reply is now
`guide_nice` «¡Qué bien!» («¡Eso es!» read badly after «¿Y tú?»). All of it holds in every state that answers the weather (the free-talk
states): their prompts allow the intents, and the answer sets gained name, job, again, slower and five where-rows (bakery, smithy, well,
shop, river).

**Otra vez / Más despacio.** An agent raises `guide.repeat` / `guide.repeat_slow` and `GuideSession` replays the NPC's last line (slowly
for «más despacio»); only the baker's teaching state and the guide had the transitions. Now every free-talk state of all eight, each with
its own voiced pool.

**The guard.** `SmallTalkTests` (`tests/Vocaterra.Game.Core.Tests/Npc/SmallTalkTests.cs`): every NPC in every free-talk state has the
intents on its prompt and a transition for each, grades nine lines right, asks «¿Y tú?» back, names itself, points (`<npc>.point`, with
`unknown_place`), raises the repeat events, and the recognizer grammar holds the lines. Two session tests: repeat and slower, and the arrow
to the well, for all eight.

## Lesson 1 and the arrow

- Luna's «Hay agua en el pueblo.» (`guide.lesson.village.1`, heard only) is said in the controls step `h14-camp`; no new step (a new step
  dropped the speaking share to 38 percent, under 40) and no phrase row (a row breaks the save fixtures' 205 phrase records). The English
  "Water is in the village." is gone; English words 45 (budget 45), steps 15, new items unchanged; `LessonBudgetTests` pass. Game change:
  an `explain` step may carry `line`.
- A lesson step may carry `pointPlace` (also on `model` and `explain`) and `pointWhile: "camp.water"`. `h14-camp` has `pointPlace: "well"`,
  `pointWhile: "camp.water"`: the beacon goes to the well (label "pozo") only while the camp's water step is open; when the camp is done,
  `point-inn` takes over. Code: `LessonBook`, `LessonRunner`, `GuideSession`, `VoxelSession`, a `GameDataValidator` check, the lesson
  schema. Tests: `CampWaterPointerTests`.

## Checks

- CLI after the edits: «¿qué haces?», «¿cómo te llamas?», «¿qué tal?», «bien, gracias», «muy bien», «¿dónde está la panadería?», «otra
  vez», «más despacio» grade to the right intent, communicated, at baker/farmer/fisher/smith/villager/guide-open, guide-offer, inn-offer,
  inn-meet, inn-given, mayor-stake, baker-offer, smith-order-offer (they were off-prompt at the baker before).
- Scripted runs, base against new, r03, r04, r05, r06, r09, r10, r16, r19, r20, r24, r27, r30: `h14-camp` `step_started` has the detail
  `guide.lesson.village.1`; a new `beacon_set` "pozo at 296,37,229"; `voice: guide.lesson.village.1`; speech files 1830 to 1914; r30's
  save and replay hashes follow; the rest environmental.
- Screenshots (session scratchpad, may be cleared): `shots/luna-village-line.png`, `shots/arrow-to-well-during-camp.png`.
- Bugs fixed on the way: answer-set edits that doubled a closing brace; «Pablo» not a known word (added to the lexicon supplement and
  `cefr/a2.txt`).

## Core gaps (not fixed, as briefed)

- «qué vas a hacer mañana» reads `ask_activity` (not `state_action`) at a free-talk prompt that takes both: the smith and the farmer
  already; now the villager too (`LineQuestionsTests`' row updated and commented).
- «me llamo marta» / «hola, me llamo marta» at a prompt that takes `ask_name` reads `ask_name`, so a player introducing themselves gets the
  NPC's name back (already so at the smith and the farmer).

## Known, not fixed

- On Luna's panel, the English under her heard line is the step text (its quote shows the Spanish), not the line's own gloss.
- The loop's `--tier fast` tests run Release `--no-build` while the loop builds Debug (build Release first); its goldens check right
  after `--record` fails once on the stale build (a fresh `scripts/test.sh project tests/Vocaterra.Nlp.Golden.Tests` passes).

## Text for the orchestrator to paste

- `docs/game/lessons.md`: "Z06d: Lesson 1's controls step (`h14-camp`) has Luna say «Hay agua en el pueblo.» (heard only,
  `guide.lesson.village.1`, no phrase row) and point down the road: `pointPlace: well` with `pointWhile: camp.water` sends the arrow to the
  village well while the camp's water is open; the camp done, `point-inn` takes over. Lesson 3's «No, no tengo agua. Hay agua en el
  pueblo.» stays as the callback."
- NPC docs: "Every NPC answers, in every state that answers the weather, `ask_activity`, `ask_name` (Rosa's `meeting` state excepted),
  `ask_wellbeing` with «Bien, gracias. ¿Y tú?», `ask_directions` (`<npc>.point` with `unknown_place`), and `ask_repeat` / `ask_slower` (the
  agent raises `guide.repeat` / `guide.repeat_slow`; the game repeats the last line). `SmallTalkTests` keeps it so."
- `content/PHRASES.md` already has a note bullet for these lines (the agent added it).
