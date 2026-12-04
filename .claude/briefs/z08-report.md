# Z08 report (the agent's, 2026-12-02; saved by the orchestrator)

Branch `Z08-el-pueblo`, worktree `.claude/worktrees/z08`, clean, HEAD `c89330bd` (`b572551b` lesson, `c891f0e2` baseline, `4eb1842b` four
dead fisher pools removed, `d2503d14` baseline, `c89330bd` merge of `feature/lessons`: docs only). 76 files, +1644/-1168.

## Steps (12, `after: en-la-tienda`, session 4, a1)

| Step | Mar | Player |
| --- | --- | --- |
| `r1-meet` | ¡Hola! Me llamo Mar. ¿Y tú? | Me llamo {player}. (build) |
| `r2-seek` | Mucho gusto. ¿Qué buscas? | Necesito monedas, pero no tengo. (build) |
| `r3-buy` | ¿Quieres comprar algo? | Sí, quiero comprar pan. (build) |
| `r4-order` | Tengo hambre. ¿Puedes buscar tres frutas? Te doy dos monedas. | Sí, por favor. (gives `fruit-for-mar`) |
| `r5-thanks` | ¡Gracias! Hay fruta en el campamento de Luna. (model) | |
| `r6-where` | Y hay pan en la panadería. | ¿Dónde está la panadería? (beacon set) |
| `r7-left` | En el pueblo, mira la torre. La panadería está a la izquierda. (listen, holdEnglish) | option 1 |
| `r8-right` | Y la herrería está a la derecha. | Gracias. |
| `r9-going` | Y con las monedas, ¿adónde vas? | Voy a la panadería del pueblo. (build; «voy al pueblo» a variant) |
| `r10-plan` | ¿Qué vas a hacer allí? | Voy a comprar pan. (build, ir-a) |
| `r11-bye` | ¡Adiós! Hasta luego. | Adiós. |
| `r12-recap` | | |

Metrics: 12 steps, 9 said (75%), 6 new items (dónde está, la, panadería, voy a, del, pueblo), reuse 60%, 5 spine tokens, 4 spine verbs,
longest text 40, 5 build steps; `LessonBudgetTests` MaxNewItems 6.

## Changes from the draft

Row `necesito-monedas-pero-no-tengo` (for 5 spine tokens and 60% reuse) instead of `necesito-monedas`; «Voy al pueblo, a la panadería»
gave 8 new items, so «Voy a la panadería del pueblo.»; `session` stays 4; `r4-order` a new A1 line (`traer` is A2); no walk, do or review
step. The villager's review `went_bakery` → `going_bakery` «¡Hola! ¿Adónde vas?»; `gente-del-pueblo` g0-review candidate
`voy-a-la-panaderia-del-pueblo`; `adonde-vas` Spanish matches Mar. Intents: state_want and state_action examples, `(sí)?` on the
state_want comprar grammar, `((del|en el) pueblo)?` on the state_action place grammars. `fisher.json`: `state_want` → `answer_accepted`,
`confirm` → `fisher_ok` in idle and pointing; `fisher-open` allows `state_want`. Game code: `OrderOfStepKnown` (GuideSession, overridden
in VoxelSession); `LessonRunner.Enter(..., advanced)` skips `r4-order` (Skipped «order known») when the order is taken or done, not on
resume or load; the validator no longer requires a delivery `do` step when the objective has a `LessonStep`. `fruit-for-mar` gains
`lesson: el-pueblo`, `lessonStep: r4-order`.

Order cases (ElPuebloLessonTests, OrderOfferTests): fresh (given at r4), taken before (r4 skipped), delivered before (r4 skipped, r5
thanks still plays: known), put off (offered next talk or asked again at r4), paused/resumed/loaded (no skip).

Rows 207 → 210, check items 103 → 102; pools 479 → 480 (5 fisher pools and the villager's `going_bakery` added; `went_bakery`, fisher
more, well, hungry, end removed).

## Checks

CLI: every taught phrase understood at its prompt. Scripted runs r04, r05, r06, r09, r10, r16, r19, r20, r21, r30 before and after: exit 0;
speech counts 970/1940 → 978/1956, el-pueblo units 24 → 12, +3 phrase records. Route: `--skip-to-session 4 --name Marta --seed 42`, 12 of
12 steps done, `order_accepted` at r4, `beacon_set` bakery at r6; delivery not played (C# test only). Screenshots in the session scratchpad
`route/` (r1, r4, r6, r7, r12, beacon). The HUD after the class tracks the fruit order. Estimate 4 to 6 minutes. Build 0 warnings; full run
with models all pass (Host 189, Game 2226/6 skipped, Golden 17, Game.Core 6496, Nlp.Es 2372, WorldPreview 33, Nlp 4590/3 skipped) and
without models all pass; format clean; validate passes; content loop `--grammar --speech` 0 new findings; goldens unmoved. An earlier full
run's two failures read TRX paths under the m105 and m106 worktrees (runs mixed); a clean re-run passed.

## Known, not fixed

Dead rows `esta-lejos`, `hay-un-pozo`, `esta-cerca`, `hay-tres-casas`, `fuiste-a-la-panaderia`, `el-letrero`, `fui-a-la-panaderia`; pools
fisher.{near,hay,went}, villager.sign; answer sets and prompts lesson-far, lesson-hay, lesson-went-there (and prompt lesson-sign): a
cleanup milestone. «Delivered before» still plays r5's thanks. Core gap: the two-clause person (M105) affects r2 and r9.
