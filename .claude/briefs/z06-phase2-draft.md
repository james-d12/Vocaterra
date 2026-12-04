# Z06: phase 2 specified, the village lessons re-cut round the spine (draft for the owner)

Status: draft, 2026-12-01. Read-only design work; nothing in the repository changed except this file. Every Spanish line below was tried on the core's CLI
(`content/game-v1`, Release build) unless it is marked "heard" (the player only hears it). Where a fix to the core's content was needed, I tried it on a scratch
copy of the bundle (the copy is in the session scratchpad, not in the repository) and say so.

## Summary

1. Ten village lessons follow 3.7's order with four changes: numbers are heard first and said only when a need arises (`dos`, `tres`, later `quince`, `veinte`),
   `personas` loses `usted` (no village NPC says it to the player) and keeps the nosotros forms, `ayer-y-manana` is folded into lessons 5, 6, 8 and 10 and deleted,
   `en-la-panaderia` becomes optional and leaves the pass's `requiredLessons`.
2. One story runs through lessons 4 to 6 so the spine is said again with something added: you want bread (4, the stall), you have no coins and learn where the
   bakery is and earn coins from the fisher (5), you earn coins from the baker's oven order and buy two loaves (6). `quiero comprar pan, pero no tengo monedas` is built
   in 4 and recombined as `necesito ...` in 5; `voy a` arrives in 5 and `voy a buscar madera` in 6.
3. Lessons 4 to 6 meet the budgets with one rule change: three fixed question formulas (`cuánto cuesta`, `dónde está`, `cómo te llamas`) count as one item each, like
   `qué es esto` and `qué tal` do today. Without it lesson 4 has 6 new items (5 and 6 are fine either way); lesson 7 could not be built at all.
4. Four core gaps block the lessons as written, all fixable in the bundle's `intents.json` (tried): `quiero comprar pan` is not an order at a shop, only `comprar`
   is read as an infinitive after the spine, a person's name before `quiere` is bound as the item, and a step cannot tell `puedo` from `voy a` (a game step check).
5. Z07 (lesson 4) to Z14 (lessons 12 and 13) follow after one small core milestone (M104) and one small game milestone; the name question is done inside lessons 4, 5
   and 7 and in Rosa's free talk, not in every NPC's.

## 1. The order of lessons 4 to 13

New items count every word or chunk of the player's own lines that no earlier lesson in book order said, as `LessonMetrics` counts (articles and plurals included;
`voy a`, `tengo que`, `me llamo` are chunks). Numbers in the table are counted with the three added chunks (1: "Changes" below); the strict count differs only where noted.

| # | id | Teacher, place | New items said (at most 5) | Heard only | Spine in use | Level | What the player does in the game |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 4 | `en-la-tienda` (new) | Pablo, the stall | pan, comprar, mucho gusto, cuánto cuesta, monedas (5; 6 strict) | agua y pan, dos, hay | quiero, necesito, tengo + no, pero, por favor, gracias | a1 | asks Pablo for bread (the free-talk `do` step); first coins talk |
| 5 | `el-pueblo` (re-cut) | Mar, the bridge | dónde está, la, panadería, voy a (4; 5 strict) | izquierda, derecha, cerca, lejos, hay, tres, torre | quiero, tengo, necesito, voy a + comprar | a1 | takes the fruit order (3 fruits for 2 coins); beacon to the bakery |
| 6 | `numeros-y-pan` (re-cut) | Luz, the bakery | dos, panes, puedo, buscar (4) | uno a cinco, cuatro, cinco, cuesta | quiero, tengo, puedo, voy a + buscar | a1 | takes the oven order (5 wood for 4 coins), gathers, delivers, buys two loaves |
| 7 | `gente-del-pueblo` (re-cut) | the villager, then Domingo | cómo te llamas, el, herrero, quiere, hacha (5; 7 strict) | necesita, vive, trabaja | quiero, quiere, necesito, tengo + el | a1 | takes the axe order (2 wood, 2 coins); asks the smith's name |
| 8 | `personas` (re-cut) | the villager, Pablo | queremos, necesitamos, tenemos, tengo que, hay (5) | usted, ellos, tenemos que | the nosotros forms; tengo que + comprar | a1 | shops with the villager; the stall's stock |
| 9 | `como-es` | León, the farmer | gusta, manzana, roja, grande, mucho (5) | gustan, caro, barato | me gusta + noun, quiero + noun + colour, voy a buscar | a1 (file says a2; check the lint) | takes the water order, buys apples |
| 10 | `ayer` (new, from `ayer-y-manana` and `ayer-en-el-pueblo`) | the villager | ayer, compré, comí, fui, tuve (5) | quise, necesité | every spine sentence moved to yesterday (compré, tuve, fui) | a2 | tells yesterday's errands |
| 11 | `ayer-en-el-pueblo` | the villager, Domingo, Mar | compró, hizo, fue, fuimos, comieron (5) | pescó, vendió | the same, for him, her, us, them | a2 | retells the village's yesterday |
| 12 | `manana-en-el-pueblo` | Luz, Domingo, Mar | mañana, compraré, iré, buscaré, haré (5) | hará, tendré, trabajará, pescará | `voy a` against the one-word future | a2 | promises tomorrow's errands |
| 13 | `el-mercado` | Luz, León, Pablo | quince, veinte, vender, caro, barato (5) | once to veinte, más ... que, todo | quiero vender, puedo, cuánto cuesta | a2 | sells wood, buys apples (V15's `buy`) |
| opt. | `en-la-panaderia` | Luz | the oven commands (heard, as today) | pon, mezcla, saca, haz | puedo, voy a hacer | a2 | the bake at the oven |

**Changes from 3.7, with the reason.**
- **Lesson 4 is split from 3.7's:** 3.7 gave it an infinitive, `¿hay...?`, `¿cuánto cuesta?`, `uno a cinco` and `mucho gusto` (at least eleven items). Numbers go to lesson 6 and are
  heard; `hay` goes to lesson 8, where the stall's stock is the topic.
- **Numbers.** 3.7 had `uno a cinco` said in 4 and `seis a diez` in 6: eleven items, two whole lessons of budget. Instead the counts are `listen` steps (lessons 6 and 13) and
  the player says a number when something needs it: `dos` and `tres` in 6, `quince` and `veinte` in 13. Say-able numbers beyond that arrive with the first real need.
- **Lesson 5 loses `a la izquierda`, `a la derecha`, `cerca`, `lejos` from the said list** (they are `listen` steps with the English held, as `t4-where` does) and gains `buscar`'s
  slot in lesson 6. The fisher is the first lesson NPC on the road, so the coins come before the bakery (a player who skips lesson 5 can still get coins from Luz in lesson 6).
- **`personas` loses `usted`.** Pablo, Mar, Luz, Domingo and León all say `tú` to the player in every free-talk line (`¿Qué necesitas?`); `usted` is heard only in the old `personas`
  lines. It is heard (the two `usted` lines stay as `listen` steps), not said. This also removes the old shop contradiction.
- **`tengo que`** moves from 3.7's lesson 5 to lesson 8 (it needs an infinitive the player already has: `comprar`).
- **`ayer-y-manana` is deleted.** Its present of `ir` is split: `voy a` (lesson 5), `vamos` (lesson 8); its preterite `comí`, `fui` (lesson 10); its `voy a comer` plan is replaced by
  `voy a comprar` and `voy a buscar`. Its rows stay in the sheet while another lesson or NPC uses them.
- **`en-la-panaderia` becomes optional** (3.7 already lists it as optional, but today it is in `requiredLessons`). It is about a station procedure (`pon`, `mezcla`, imperatives at A2) and
  does not use the spine. `after: el-mercado`.
- **Lessons 7, 8, 9 take one grammar point each,** the third person (7), the first person plural (8), liking and colours (9), so no lesson carries what `personas` carried (12 verb forms).

**`requiredLessons` becomes:** `first-words`, `first-class`, `tengo-y-necesito`, `en-la-tienda`, `el-pueblo`, `numeros-y-pan`, `gente-del-pueblo`, `personas`, `como-es`, `ayer`,
`ayer-en-el-pueblo`, `manana-en-el-pueblo`, `el-mercado` (13). `ayer-y-manana` leaves (when it is deleted, in Z14) and `en-la-panaderia` leaves. The validator checks each exists, so the list is
changed in the milestone that adds the id and the one that deletes the old one. The `after` chain is one line from `tengo-y-necesito` to `el-mercado`; `session` is renumbered 2 to 11 (it only orders the
Lessons page; orders do not depend on it, `lessons.md`).

**The measurement rule change I propose (an owner question below).** `LessonMetrics.Chunks` gains `cuánto cuesta`, `dónde está`, `cómo te llamas`. They are fixed question formulas the
learner takes whole, as `qué es esto` and `qué tal` already are; the player never builds them. Without this lesson 4 has 6 new items (cuánto, cuesta apart) and lesson 7 has 7.

## 2. Lessons 4, 5 and 6 in full

Common to the three: speech lines are pre-rendered in the NPC's voice (the prefix `guide.lesson.<shop|fisher|baker>.*`); every Spanish line below passes the A1 lint if its
words are on the A1 list (the milestone checks; `tuve`, `quise`, `monedas`, `panadería` are already used by the old lessons). Each class is offered by the teacher's
usual offer line («¿Quieres una clase? ¿Sí o no?», existing). The `build` flag means the strip shows the English only until help.

### Lesson 4: «En la tienda» (`en-la-tienda`, Pablo the shopkeeper, the stall)

`after: tengo-y-necesito`, `autoStart: false`, `level: a1`, `session: 2`. `verbs`: none new (querer, necesitar, tener 1sg are Luna's). Situation: the player meets the
shopkeeper, asks for bread, asks the price, has no coins and is given a loaf for the day. 16 steps. Pablo knows nothing about the player, so everyone is introduced.

| # | Step | Type | Pablo says | The player says | The strip (English, short) | Phrase / prompt |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | s1-how | answer, build | ¡Hola! ¿Qué tal? | Bien, gracias. | Pablo runs the stall. He greets you and asks how you are. Answer as you did with Luna. | `bien-gracias` / `lesson-wellbeing` |
| 2 | s1-name | answer, build | Me llamo Pablo. ¿Cómo te llamas? | Me llamo {player}. | He tells you his name and asks yours. | `me-llamo-player` / `lesson-my-name` |
| 3 | s1-nice | answer | Mucho gusto. | Mucho gusto. | "Nice to meet you." Say it back: Mucho gusto (MOO-cho GOO-sto). | `mucho-gusto-said` (new) / `lesson-hello` |
| 4 | s2-have | model | Tengo agua y pan. | | Pablo points at the water and the loaves on his stall. «Pan» is bread. | line `shop.have.1` |
| 5 | s2-need | answer | ¿Qué necesitas? | Necesito pan. | He asks what you need. Say: Necesito pan, "I need bread". | `necesito-pan` / `lesson-need` |
| 6 | s2-water | answer, build | ¿Quieres agua? | Quiero agua, por favor. | He offers water. Ask for it politely. | `quiero-agua-por-favor` / `lesson-want` |
| 7 | s2-price | repeat | | ¿Cuánto cuesta? | Ask how much the bread costs: Cuánto cuesta (KWAN-to KWES-ta). | `cuanto-cuesta` / `lesson-price` (new) |
| 8 | s2-cost | model | El pan cuesta dos monedas. | | "Two coins" (monedas). Dos = two. | existing `shop_price.1` |
| 9 | s3-buy | answer | ¿Quieres comprar pan? | Sí, quiero comprar pan. | «Comprar» is "to buy". It follows quiero, like any verb after it. | `si-quiero-comprar-pan` (new) / `lesson-want` |
| 10 | s3-coins | answer, build | ¿Tienes monedas? | No tengo monedas. | You have no coins. No goes before «tengo». (`negationRetry`) | `no-tengo-monedas` (new) / `lesson-have` |
| 11 | s3-join | repeat, build | | Quiero comprar pan, pero no tengo monedas. | Tell him in one sentence: you want to buy bread, but you have no coins. | `quiero-comprar-pan-pero-no-tengo-monedas` (new) / `lesson-want` |
| 12 | s3-gift | model | No hay problema. Hoy el pan es para ti. | | He is kind: today the bread is a gift. Now ask him for it. | line `shop.gift.1` |
| 13 | s4-ask | do | (the stall's normal talk) | free talk: «Quiero pan, por favor» or «Necesito pan» | Ask Pablo for bread yourself. | waits `item_given` shopkeeper `pan, request` |
| 14 | s4-more | answer, build | Aquí tienes el pan. ¿Algo más? | No, gracias. | He hands you the bread and asks if you want anything else. | `no-gracias` / `lesson-offer` |
| 15 | s5-bye | answer | ¡Hasta luego! | Adiós. | He says see you later. Say goodbye. | `adios` / `lesson-bye` (existing `shop_done.1`) |
| 16 | s6-recap | recap | | | You can ask for things, ask the price, say what you do and don't have. They all come back. | |

**New phrase rows** (sheet and `phrases.json`, `llm-opus (provisional)`): `mucho-gusto-said` «Mucho gusto.» (`greet`, variants «encantado»), `si-quiero-comprar-pan` «Sí, quiero comprar pan.»
(`state_want`, variants «quiero comprar pan», «yo quiero comprar pan»), `no-tengo-monedas` «No tengo monedas.» (`state_have`, negated, variants «no, no tengo monedas»), `quiero-comprar-pan-pero-no-tengo-monedas`
(`state_want`, clause list `[false, true]`). Reused: `bien-gracias`, `me-llamo-player`, `necesito-pan`, `quiero-agua-por-favor`, `cuanto-cuesta`, `no-gracias`, `adios`.
**New prompt:** `lesson-price` (`ask_price`, `ask_help`, `dont_know`, `ask_repeat`, `ask_slower`; agent shopkeeper; its answer set lists «¿cuánto cuesta?», «¿cuánto cuesta el pan?», «¿cuánto es?»).
**Intents needed, all read today** (CLI): `bien gracias`/`muy bien gracias` `state_wellbeing`; `me llamo sam` and a bare `me llamo` `ask_name`; `mucho gusto`/`encantado` `greet`; `necesito pan` `state_want {pan}`;
`quiero agua por favor`, `sí quiero comprar pan` `state_want`; `cuánto cuesta`, `cuánto es` `ask_price`; `no tengo monedas` `state_have {moneda}` negated; `quiero comprar pan pero no tengo monedas` `state_want {pan}`, clauses `[false, true]`;
`no gracias` `deny`. The free-talk step 13 at `stall-need`: `quiero pan por favor` and `necesito pan` read `request_item {pan}`; **`quiero comprar pan` reads `state_action` and gets no bread (gap G1).**
**New Pablo lines** (`guide.lesson.shop.*`, shopkeeper's voice): `how.1` «¡Hola! ¿Qué tal?», `name.1` «Me llamo Pablo. ¿Cómo te llamas?», `nice.1` «Mucho gusto.», `have.1` «Tengo agua y pan.», `water.1` «¿Quieres agua?»,
`buy.1` «¿Quieres comprar pan?», `coins.1` «¿Tienes monedas?», `gift.1` «No hay problema. Hoy el pan es para ti.», `more.1` «Aquí tienes el pan. ¿Algo más?». Reused: `shop_need.1`, `shop_price.1`, `shop_done.1`.
**Warm-up:** steps 1 to 3 replay lesson 1's greeting with a stranger (qué tal, me llamo, mucho gusto: the name is asked because Pablo is a new person), steps 5 and 6 replay lesson 2's quiero and lesson 3's necesito
with the new noun `pan`. **Recap:** «quiero, necesito, tengo with comprar and pan; no and pero; cuánto cuesta».
**Metrics (with the chunks added):** 16 steps; 11 speaking (69%); 5 new items (pan, comprar, mucho gusto, cuánto cuesta, monedas; 6 strict); reuse 65% (20 of 31 words); spine tokens 6, three verbs (quiero, necesito, tengo); build steps 6.
**Risks:** (a) the stall's own `shop_price` says bread costs two coins while the stall also hands out a loaf: step 12's line says it is a gift today; the gift is once a day (`shop_gift_used`: «Hoy no tengo más pan.»), so a
replay the same day leaves step 13 waiting (the `do` step can be skipped with K; same as `n6-buy` today, and the retry is that Pablo has no more bread). Game question: should `do` steps that depend on a free gift fail forward after two misses? (b) G1.

### Lesson 5: «El pueblo» (`el-pueblo`, Mar the fisher, the bridge)

`after: en-la-tienda`, `level: a1`, `session: 3`. `verbs`: ir 1sg pres (voy; replaces `ayer-y-manana`'s `ir` table). 12 steps. The re-cut drops the old 24-step walk (`v5-bakery`, `v5-smithy`, the
signpost, the return and the preterite `fui a la panadería`). The player leaves with the fruit order and the way to the bakery; the objective line says `Go to the bakery (la panadería)` (the beacon already points
there from `fisher.point`). The past tense waits for lesson 10.

| # | Step | Type | Mar says | The player says | The strip | Phrase / prompt |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | r1-meet | answer, build | ¡Hola! Me llamo Mar. ¿Y tú? | Me llamo {player}. | Mar fishes at the bridge. He says his name and asks yours. | `me-llamo-player` / `lesson-my-name` |
| 2 | r2-seek | answer, build | ¿Qué buscas? | Quiero pan, por favor. | He asks what you are looking for. You want bread. | `quiero-pan-por-favor` (new) / `lesson-want` |
| 3 | r3-coins | answer, build | El pan cuesta dos monedas. ¿Tienes monedas? | No tengo monedas. | He knows the price too. You have no coins. | `no-tengo-monedas` / `lesson-have` |
| 4 | r4-order | answer | Tengo hambre. ¿Me traes tres frutas? Te doy dos monedas. | Sí, necesito monedas. | Mar is hungry: three fruits for two coins. Accept: you need coins. (Gives the order here.) | `si-necesito-monedas` (new) / `lesson-need`; `fruit-for-mar` gets `lesson: el-pueblo`, `lessonStep: r4-order` |
| 5 | r5-thanks | model | ¡Gracias! Hay fruta en el campamento de Luna. Y hay pan en la panadería. | | He thanks you. Fruit grows at Luna's camp, and the bread is in the bakery (la panadería). | existing `fisher_order_yes.1`, then line `fisher.bread.1` |
| 6 | r6-where | repeat | | ¿Dónde está la panadería? | Ask where the bakery is: Dónde está (DON-de es-TA) la panadería. | `donde-esta-la-panaderia` / `lesson-place` |
| 7 | r7-left | listen | En el pueblo, mira la torre. La panadería está a la izquierda. | | Mar points. Which side of the tower is the bakery? Three options. English held until you answer. | existing `guide.lesson.fisher.left.1`, `holdEnglish` |
| 8 | r8-right | answer | Y la herrería está a la derecha. | Gracias. | He also names the smithy (la herrería): right of the tower. Thank him. | `gracias` / `lesson-thanks` (line existing `guide.lesson.fisher.right.1`) |
| 9 | r9-going | answer, build | ¿Adónde vas? | Voy a la panadería. | He asks where you are going. «Voy a» is "I am going to". | `voy-a-la-panaderia` / `lesson-going` |
| 10 | r10-plan | answer, build | ¿Qué vas a hacer allí? | Voy a comprar pan. | And what will you do there? «Voy a» + comprar: you know comprar. | `voy-a-comprar-pan` / `lesson-plan-there` |
| 11 | r11-bye | answer | ¡Adiós! Hasta luego. | Adiós. | Say goodbye. | `adios` / `lesson-bye` (existing `fisher_bye.1`) |
| 12 | r12-recap | recap | | | You can ask where a place is, say where you are going and what you are going to do. | |

**New phrase rows:** `quiero-pan-por-favor` «Quiero pan, por favor.» (`state_want`, variants «quiero pan», «pan, por favor»), `si-necesito-monedas` «Sí, necesito monedas.» (`state_want`). Reused rows, existing and unchanged: `donde-esta-la-panaderia`,
`voy-a-la-panaderia`, `voy-a-comprar-pan`, `no-tengo-monedas`, `gracias`, `adios`, `me-llamo-player`. **Prompts:** all existing (`lesson-place`, `lesson-going`, `lesson-plan-there`, `lesson-need`, `lesson-want`, `lesson-have`, `lesson-thanks`).
**Intents, all read today** (CLI): `dónde está la panadería` `ask_directions {panadería}`; `voy a la panadería` `state_action {place: panadería}`; `voy a comprar pan` `state_action {item: pan}`; `sí necesito monedas` `state_want {moneda}`.
**New Mar lines** (`guide.lesson.fisher.*`): `meet.1` «¡Hola! Me llamo Mar. ¿Y tú?», `coins.1` «El pan cuesta dos monedas. ¿Tienes monedas?», `bread.1` «Y hay pan en la panadería.» (said after the existing `fisher_order_yes.1`). Reused: `fisher_greet.1`, `fisher_offer_order.1`, `fisher_order_yes.1`,
`guide.lesson.fisher.left.1`, `.right.1`, `.going.1`, `.plan.1`, `fisher_bye.1`. **Warm-up:** steps 1 to 3 (name; quiero + pan; no tengo monedas, said to a new person after lesson 4). **Recap:** «dónde está, voy a, with comprar».
**Metrics:** 12 steps; 9 speaking (75%); 4 new items (dónde está, la, panadería, voy a; 5 strict); reuse 62% (16 of 26 words, the lowest of the three: the new chunks are long); spine tokens 5, four verbs; build steps 5.
**Risks:** none in the core. The `fruit-for-mar` hook is a data edit (`lesson`, `lessonStep` on the objective, as `oven-wood` has). The walk to the bakery is the objective line and the beacon, not a `do` step.

### Lesson 6: «Números y pan» (`numeros-y-pan`, Luz the baker, the bakery)

`after: el-pueblo`, `level: a1`, `session: 4`. `verbs`: poder 1sg pres (puedo), ir 1sg (voy). 16 steps. The old lesson's three times (plan, now, report) stay as the oven order's loop:
`voy a buscar madera` (the plan), the gathering and delivery (`do`), the coins. The report in the preterite (`compré dos panes`) waits for lesson 10.

| # | Step | Type | Luz says | The player says | The strip | Phrase / prompt |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | b1-how | review | ¡Hola! ¿Qué tal? | Bien, gracias. | (a review step: asked only when «Bien, gracias» is due; Luz greets either way) | candidate `bien-gracias`, line `baker.how.1` |
| 2 | b2-want | answer, build | ¿Qué quieres? | Quiero pan, por favor. | Luz is the baker. She asks what you want: bread. | `quiero-pan-por-favor` / `lesson-want` |
| 3 | b3-count | listen | Tengo cinco panes. | | How many loaves does she have? One, five or ten. English held. | line `baker.loaves5.1` (preceded by the existing `guide.lesson.baker.five.1`, «Uno, dos, tres, cuatro, cinco.», as a model) |
| 4 | b4-two | answer | ¿Cuántos panes quieres? | Quiero dos panes, por favor. | She asks how many. Two: dos panes (the plural adds -es). | `quiero-dos-panes` (existing) / `lesson-want` |
| 5 | b5-cost | model | El pan cuesta dos monedas. Dos panes, cuatro monedas. | | Two loaves, four coins. | existing `baker_price.1` then `baker.total.1` |
| 6 | b6-coins | answer, build | ¿Tienes monedas? | No tengo monedas. | You have none. | `no-tengo-monedas` / `lesson-have` |
| 7 | b7-help | answer | Necesito madera para el horno. ¿Puedes buscar madera? | Sí, puedo buscar madera. | The oven needs wood. She asks if you can find it. «Puedo» = "I can". | `si-puedo-buscar-madera` (new) / `lesson-wood-plan` |
| 8 | b8-order | answer | ¿Me traes cinco bloques de madera para el horno? Te pago cuatro monedas. | Sí. | Five blocks of wood for four coins. Say yes. (Gives the order.) | `si` / `baker-order-offer`; `oven-wood` keeps `lessonStep` (now `b8-order`) |
| 9 | b9-plan | answer, build | ¿Qué vas a hacer hoy? | Voy a buscar madera. | What are you going to do? You know «voy a». | `voy-a-buscar-madera` / `lesson-wood-plan` |
| 10 | b10-wood | do | | | Gather five wood (the trees at the edge). | waits `item_picked_up madera` |
| 11 | b11-back | do | | | Bring it to Luz. | waits `order_delivered baker oven-wood` |
| 12 | b12-pay | answer | ¡Gracias! Toma cuatro monedas. | Gracias. | She pays you. Thank her. | `gracias` / `lesson-thanks` (existing `baker_delivered.1`) |
| 13 | b13-buy | answer, build | ¿Qué quieres? | Quiero dos panes, por favor. | Now you have coins. Buy two loaves, as you asked before. | `quiero-dos-panes` / `lesson-want` |
| 14 | b14-do | do | | | Buy the bread (Luz sells at two coins). | waits `item_given baker pan, request` |
| 15 | b15-bye | answer | ¡Adiós! Hasta luego. | Adiós. | Say goodbye. | `adios` / `lesson-bye` (existing `baker_bye.1`) |
| 16 | b16-recap | recap | | | You can say what you can do and what you are going to do, with quiero, tengo, puedo, voy a. | |

**New rows:** `si-puedo-buscar-madera` «Sí, puedo buscar madera.» (`state_action` once G2 is fixed; variants «puedo buscar madera», «sí, yo puedo buscar madera»). Reused: `quiero-pan-por-favor`, `quiero-dos-panes`, `no-tengo-monedas`,
`si`, `voy-a-buscar-madera`, `gracias`, `adios`, `bien-gracias`. **Prompts:** all existing. **Intents:** `quiero dos panes por favor` `state_want {pan, qty 2}` at `lesson-want`, `request_item` at `baker-open`; `voy a buscar madera`
`state_action {madera}`; **`puedo buscar madera` is `unknown` today (G2), `state_action {madera}` after the fix I tried.** **New Luz lines** (`guide.lesson.baker.*`): `how.1` «¡Hola! ¿Qué tal?», `loaves5.1` «Tengo cinco panes.», `total.1`
«Dos panes, cuatro monedas.», `coins.1` «¿Tienes monedas?», `help.1` «Necesito madera para el horno. ¿Puedes buscar madera?». Reused: `baker_greet.1`, `guide.lesson.baker.five.1`, `.how_many.1`, `baker_price.1`, `baker_offer_order.1`, `bake_plan.1`, `baker_delivered.1`, `baker_bye.1`.
**Warm-up:** steps 1, 2 (hello and want, as in 4 and 5), 6 (no tengo monedas, third time, now with a reason: she needs wood and you need coins). **Recap:** «quiero, tengo, puedo, voy a: all four, with buscar».
**Metrics:** 16 steps; 10 speaking (63%); 4 new items (dos, panes, puedo, buscar); reuse 77% (23 of 30 words); spine tokens 6, four verbs; build steps 5. **Risks:** G2 and G3 (`voy a buscar madera` credits «puedo buscar madera» and the other way round: the same intent, item and prompt; fix below).
The `do` steps are the old lesson's own (V11), which the tests already run.

## 3. Lessons 7 to 13 in outline

**7. `gente-del-pueblo` (the villager, then Domingo; A1).** The villager (a new person, so he opens with «¡Hola! ¿Cómo te llamas?» → «Me llamo {player}», the line Z04b gave `personas p0-hello`) tells the player who is who:
«Domingo es el herrero» (the player says it: `el`, `herrero`), «Domingo quiere madera» (`quiere`: the third-person form arrives next to the first). At the smithy the player asks «¿Cómo te llamas?» (the first time they ask a name; `cómo te llamas` is the chunk) and
`el hacha`: «Quiero el hacha, por favor» (`hacha`), the axe order's spine («Necesito dos bloques de madera y dos monedas» is heard). Closes with «Gracias. Adiós.» to Domingo. Items: cómo te llamas, el, herrero, quiere, hacha. Heard: `necesita`, `vive`, `trabaja`. The old lesson's `g6` retelling in
the past (`hizo un hacha`) moves to 11. **Risks:** G4 (`Domingo quiere madera` binds `item: domingo`); `es herrero` without the article is `unknown` (the lesson says `es el herrero`, which reads `name_object`).

**8. `personas` (the villager, Pablo; A1).** The player and a friend at the stall: «Queremos pan y agua» (read as `state_want`; `y agua` is ignored, which is fine: the step credits the intent), «Tenemos fruta» when the villager asks what they have («¿Qué tienen?»: heard `tienen`), «Necesitamos monedas», «Tengo que comprar pan» (`tengo que`), «¿Hay pan?» (`hay`, at `stall-need`: `ask_availability {pan}`). The old `usted` and `ellos` lines become `listen` steps. Opens with Pablo
(no name question: they have met) «¿Qué tal?» → «Bien, gracias.»; closes at the stall. Items: queremos, necesitamos, tenemos, tengo que, hay. **Risks:** `tenemos pan` is `unknown` at `lesson-we` (its prompt allows `state_want` only), so the lesson needs a prompt that allows `state_have` too (`lesson-have-we`, content, no code); `queremos pan y agua` at `stall-need` is `unknown`, so the step uses a lesson prompt, not the stall's.

**9. `como-es` (León the farmer; A1, a2 in the file today).** Opens with León's «¡Hola! ¿Cómo te llamas?» only if the player has not met him; otherwise «¿Qué tal?». «Me gusta la manzana» (`gusta`, `manzana`; `me`, `la` are known), «Quiero una manzana roja, por favor» (`roja`: `quiero` + noun + colour), «La manzana es grande» (`grande`),
«Me gusta mucho» (`mucho`). The water order: «Voy a buscar agua» (reused `voy a`), the `do` steps, the delivery. Items: gusta, manzana, roja, grande, mucho. Heard: `gustan`, `caro`, `barato`, the plural colours. `me gustan las manzanas` moves out (three new words: gustan, las, manzanas) to lesson 13. **Risks:** `la manzana roja` loses its item slot at
`state_like` (it reads `state_like {}`; the step does not need the slot); the CEFR level of `roja`/`grande` against `a1` (the lint decides).

**10. `ayer` (the villager; A2).** The new first past lesson, replacing `ayer-y-manana` and the first half of `ayer-en-el-pueblo`: the villager asks what the player did yesterday; every spine sentence is moved a day back, with something added: «Ayer compré pan» (`compré`, `ayer`), «Ayer no tuve monedas» (`tuve`),
«Ayer fui a la panadería» (`fui`), «Ayer comí fruta» (`comí`); `quise` and `necesité` are heard (the villager says «Ayer quise pan y no tuve monedas»). The report is real because the player has done each (the bought bread, the coins, the walk): a `listen` plus an `answer` per errand. Items: ayer, compré, comí, fui, tuve. **Risks:**
none in the core (all read: `ayer compré pan`, `ayer no tuve monedas` at a prompt that allows `state_have`, `ayer fui a la panadería`; `ayer tuve que ir al río` reads as `state_obligation`); the step's `tense: pret` check works from the word readings, as `y1-ate` does today.

**11. `ayer-en-el-pueblo` (the villager, Domingo, Mar; A2).** The village's yesterday told by others and retold by the player: «Luz hizo pan», «Mar fue al río», «Domingo compró madera», «Fuimos al río», «Ellos comieron pan». Items: compró, hizo, fue, fuimos, comieron. Heard: `pescó`, `vendió`. The old lesson already does this in 16 steps; the re-cut drops the preterite of `yo`
(lesson 10's) and the `tengo que ir` step (lesson 8's). **Risks:** `fue` is also `ser` (the core reads it as an action verb with an object); names as the subject are bound as the item in `state_want` and `state_have`, not in `state_action` (which has the name slot).

**12. `manana-en-el-pueblo` (Luz, Domingo, Mar; A2).** The one-word future against `voy a`, which the player has said since lesson 5: «Mañana compraré pan» (`mañana`, `compraré`), «Iré al río», «Buscaré madera», «Haré pan»; the NPCs say `tendré`, `trabajará`, `pescará`, `hará`. The step credits `voy a` and a present with a time word as correct Spanish with a note (existing `futureNote`), so a player who still prefers `voy a` is not
told off. Items: mañana, compraré, iré, buscaré, haré. **Risks:** `mañana tendré monedas` is `unknown` at `state_action`-only prompts (use `tendré` heard). Shorter than the others (the one the owner may want to drop or shrink, question 1).

**13. `el-mercado` (Luz, León, Pablo; A2).** The market day: the counts 11 to 20 are `listen` steps; «Tengo quince manzanas» (`quince`, `veinte`), «Quiero vender madera» (`vender`, offered to Luz and to León), «Es caro» / «Es barato» (`caro`, `barato`), «¿Cuánto cuesta?» (lesson 4's), «Puedo pagar con fruta» heard.
The sell loop (`buy`, V15) gives the spine its end: quiero vender, puedo, tengo. Items: quince, veinte, vender, caro, barato. `todo`, `más ... que`, `me gustan` are heard. **Risks:** `tengo quince manzanas` is `unknown` at `lesson-sell` (its prompt allows `offer_item` only) and `state_have` at `lesson-have`; the lesson uses a prompt that allows both.

## 4. «Every first meeting asks your name»

What it takes **per NPC**, found in the agents: `smith` and `farmer` already answer `ask_name` (`smith_name`, `farmer_name`) when the player asks; `shopkeeper`, `fisher`, `baker`, `villager` and `innkeeper` have no
`ask_name` transition, and their prompts (`stall-need`, `fisher-open`, `baker-open`, `villager-open`, `inn-offer`) do not allow it for the NPC's side. Rosa opens on `innkeeper.offer` («¿Quieres una habitación?», `when: first`) with no `ask_name` transition, as Z04b found; the
shopkeeper has `when: first` too, the fisher, baker, smith, farmer and villager have `when: always`, so none has a first-meeting event. For each NPC it is: a first-meeting state in the agent (the opening line asks «¿Cómo te llamas?» after hello), an `ask_name` transition
back to the usual state with a reply («Mucho gusto.»), a prompt change that allows `ask_name`, two or three new lines with speech, the answer set's «me llamo» phrases and tests. Plus one shared game change: a `<npc>.meet` host event on the first opening of an NPC the player has not met
(`HasMet` exists; the fisher, baker, smith, farmer and villager need it, the shopkeeper and innkeeper already open on `first`). That is one milestone M for the mechanism and Rosa, then S per NPC: not one line.

**Recommendation:** inside the lessons for lessons 4, 5 and 7 (steps `s1-name`, `r1-meet`, and the villager's opening), because the lesson owns the conversation and the name has a reason there; Luz and León get «¿Qué tal?» instead (the name is a review, not a fourth identical exchange); Domingo's and León's names are asked by the player (lesson 7: the
first time the player asks a name). In free talk, only **Rosa on day 1** (the Z04b open item: the player meets her before any lesson). The other NPCs' free-talk first meetings wait until the owner has played lessons 4 to 7 and says it is missing. A player who declines a class meets Pablo, Mar and Luz as today, with no name asked: nothing breaks.

## 5. Core gaps

Evidence from the CLI at the prompt named (Release build of `tools/Vocaterra.Nlp.Cli`, bundle `content/game-v1`). Proposed fixes were tried on a scratch copy of `intents.json` (the bundle's content, not code); the owning milestone runs the core suite and re-records goldens.

| # | Gap | Evidence | Proposed fix |
| --- | --- | --- | --- |
| G1 | `quiero|necesito|puedo comprar <item>` is a statement, not an order, at a shop | `stall-need`: `quiero comprar pan` → `state_action {pan}` ("¡Qué bien!", no bread); `quiero pan por favor` → `request_item {pan}` | add three `request_item` slot grammars (`[VERB:querer\|necesitar\|poder] comprar [ART]? [NUM:qty]? [NOUN:item] [ADJ]? (por favor)?`); tried: all three read `request_item {pan}`, `voy a comprar pan` stays `state_action`. **Core M104.** Lesson 4's `s4-ask` needs it if the player says the chunk they just learned. |
| G2 | The spine takes an infinitive for `comprar`, `comer`, `beber` and `ir` only | `lesson-wood-plan`: `puedo buscar madera`, `quiero buscar madera`, `necesito buscar madera` → `unknown`; `puedo hacer pan` unknown; `voy a buscar madera` → `state_action {madera}` | `state_action` keyword rules for `buscar`, `hacer`, `vender` (`requiresSlots: ["item"]`, `slotFromNoun: "item"`); tried: all read `state_action {item}`. **M104.** Lesson 6's `si-puedo-buscar-madera` needs it. |
| G3 | The verdict does not say which modal was used, so a step credits `voy a buscar madera` for «puedo buscar madera» (same intent, slot, prompt) | after G2: `puedo`, `quiero`, `necesito`, `voy a` + `buscar madera` all read `state_action {madera}` | a game step field `lemma` (like `person` and `tense`: the runner already reads the finite verb), with a `lemmaRetry`. **Game, S**, before lesson 6. |
| G4 | A person's name before `quiere`/`necesita`/`tiene` is bound as the item | `lesson-she`: `domingo quiere madera` → `state_want {item: domingo}`; `luz necesita pan` → `{item: luz}`; `lesson-have`: `domingo tiene madera` → `{item: domingo}`; `él necesita madera` is right | add `(luz\|domingo\|mar\|león\|luna)?` before `[PRON]?` in the `state_want` and `state_have` grammars (`state_action` has it); tried: all read `{item: madera}`. **M104.** The step credits the intent, so lesson 7 would pass, but `item` is wrong for any NPC that reacts to it. |
| G5 | Two nouns joined by `y` after the spine (low priority) | `stall-need`: `quiero pan y agua` → `unknown`; `lesson-want` reads `state_want {pan}` and drops `agua` | optional: add the `y` tail of `state_have` to `request_item` and `state_want`. Needed only if lesson 8 wants the real purchase of two things; not scheduled. |
| G6 | `necesito ... pero no tengo ...` at an open prompt (already in the handover) | `fisher-open`: `necesito monedas pero no tengo` → `unknown`, `NEG [false, true]` | not needed: the lessons say it at `lesson-need` (reads `state_want {moneda}`, clauses `[false, true]`). Left open. |
| - | Resolved by this check | `¿y tú?` and `bien, gracias, ¿y tú?` read `ask_wellbeing` at `lesson-wellbeing` (the Z04b engine risk); `mucho gusto` and `encantado` read `greet`; `soy sam` reads `ask_name` | lesson 1's step 8 may accept «¿Y tú?» |

Not a core gap but a risk found on the way: the old `el-pueblo` etc. say `usted` lines; `lesson-we`, `lesson-she`, `lesson-usted` allow one intent only, so lessons 7 and 8 need prompts that allow `state_have` beside `state_want` (content).

## 6. Milestones (Z07 onward)

Content milestones touch the same bundle files, so they run one after another. Each is the 3.9 routine (rows, lines, speech, locale, lint, `rehash`, whole suite, goldens, the `LessonBudgetTests` list gets the id).

| Id | Milestone | Needs | Size | Model |
| --- | --- | --- | --- | --- |
| M104 | **Core: spine readings.** G1, G2, G4 in `intents.json` with examples; goldens re-recorded if they move; the lesson prompts' answer sets stay content | | S | Sonnet 5.5 medium |
| Z06b | **Game: measures and the step check.** `Chunks` gains the three question formulas (`LessonMetrics`, docs, budget test); step field `lemma` + `lemmaRetry` (G3; schema, validator, tests); `do` steps may fail forward after two misses where a free gift is the trigger (the risk of lesson 4) | | S | Sonnet 5.5 medium |
| Z06c | **Game: Rosa's first meeting.** The `<npc>.meet` event and Rosa's name exchange (section 4); prompt `inn-offer` allows `ask_name` | | M | Sonnet 5.5 medium |
| Z07 | **Lesson 4 `en-la-tienda`**, and the book: new order in `lessons.json`, `personas` after `gente-del-pueblo` (it keeps its old content until Z11), `el-pueblo` after it | M104, Z06b | L | Sonnet 5.5 high |
| Z08 | **Lesson 5 `el-pueblo`** (the old 24 steps replaced; `fruit-for-mar` gets its lesson hook) | Z07 | L | Sonnet 5.5 high |
| Z09 | **Lesson 6 `numeros-y-pan`** (G2, G3 in use; the oven hook moves to `b8-order`) | Z08 | L | Sonnet 5.5 high |
| Z10 | **Lesson 7 `gente-del-pueblo`** (the axe hook; the villager's first meeting; `lesson-have`-style prompts for the third person) | Z09, G4 | L | Sonnet 5.5 high |
| Z11 | **Lessons 8 and 9 together** (`personas`, `como-es`), two small lessons of one grammar point each | Z10 | L | Sonnet 5.5 high |
| Z12 | **Lesson 10 `ayer`** (the first past; `ayer-y-manana` is not yet deleted) | Z11 | M | Sonnet 5.5 medium |
| Z13 | **Lessons 11 and 12** (`ayer-en-el-pueblo`, `manana-en-el-pueblo`) | Z12 | L | Sonnet 5.5 high |
| Z14 | **Lesson 13 `el-mercado`, the optional bakery and the clean-up**: `en-la-panaderia` after `el-mercado`, `ayer-y-manana` deleted, `requiredLessons` final, `checks.json`, docs | Z13 | L | Sonnet 5.5 high |

Z06b and Z06c can run beside M104 (different files). Z07 should wait for M104 and Z06b (G1 for the free-talk step, G3 from lesson 6). While only some lessons are rebuilt the old ones keep their old content, `after` and `session`, and the book plays in
the new order; `requiredLessons` is changed in the milestone that adds or deletes an id. The Lessons page's `session` numbers are renumbered in Z14.

## 7. Questions for the owner (five)

1. **The order of the past and the future.** Recommended: past first (lessons 10 and 11), the one-word future last and shorter (12), because `voy a` has covered plans since lesson 5 and the simple future adds the least. Alternative: swap 12 before 10 so «mañana compraré» comes beside `voy a`.
2. **The optional bakery lesson.** Recommended: keep it, optional, after `el-mercado`, and take it out of the pass's `requiredLessons` (it teaches oven commands, not the spine). Alternative: drop it and keep the oven as a free-talk station.
3. **Whether the name question goes into every NPC.** Recommended: lessons 4, 5 and 7 and Rosa on day 1 only (section 4); the rest later, if missed. Alternative: every NPC's free talk now (one M and one S per NPC).
4. **Counting `cuánto cuesta`, `dónde está` and `cómo te llamas` as one item each** (the measurement rule). Recommended: yes, as `qué es esto` and `qué tal` are. Alternative: keep the strict count and let lessons 4, 5 and 7 carry 6, 5 and 7 new items, or cut `monedas` from 4 and `cómo te llamas` from 7.
5. **Numbers and the stall's bread.** Recommended: numbers are heard (`listen`) first and said only when a task needs one (`dos`, `tres`, `quince`, `veinte`), not 1 to 10 in lessons 4 and 6 as 3.7 had; and the stall keeps its once-a-day free loaf, with Pablo's «Hoy el pan es para ti» as the reason. Alternative: add `uno a cinco` and `seis a diez` as heard-then-said lessons of their own, or make the stall's bread cost coins (a game change).
