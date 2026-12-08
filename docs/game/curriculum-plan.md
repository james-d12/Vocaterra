# Lessons that build on each other: the Z series

Status: **planned** (2026-11-30). Phase 1 (Z01 to Z05) is specified here in full; phase 2 (the village lessons) is outlined in section
3.7 and is specified by Z06 before it is built. The owner's decision is D-game-38 (`decisions.md`). Branch `feature/lessons`, worktree
`.claude/worktrees/lessons`, cut from `main` on 2026-11-30.

## 1. The request

The owner, 2026-11-30, after reading the twelve lessons of `content/game-v1/game/lessons/`:

1. "I think the first lesson is a bit too much, and doesnt teach core spanish. For example it doesnt teach how to say me llamo. The
   words we are showing to the player are not really logical considering they are jsut starting out."
2. "We need to be inspired by someone like Paul Nobel's series. Where repition of useful verbs / phrases, nouns, etc, that build up and
   are repeated throughout. This is what we are missing currently."
3. "For the me llamo, lets allow the player to pick a name at the beginning."

Paul Noble's courses (Collins), like Michel Thomas's before them, keep the vocabulary very small, repeat a few key structures all the way
through, and have the learner put sentences together themselves rather than recite stock ones; they tell the learner not to try to
remember, because the course brings everything back. This plan takes those ideas into the game's lessons.

## 2. What the review found (2026-11-30, `main` at `37bfe84d`)

### 2.1 The first lesson

`first-words` (25 steps, about eight minutes) is built around the camp task (wood, fruit, a torch), not around what someone starting
Spanish needs:

- **`Me llamo` is listen-only.** Step `u1-name` says "You only need to understand this one, not say it." In fact no lesson has the player
  say their own name. `¿Cómo te llamas?` is first spoken in session 6, and only to ask other people.
- **The words are the quest's:** madera, agua, fruta, botella, piedra, antorcha. Botella and piedra appear once and never again;
  `u5-fast` plays «La madera es para la antorcha» on purpose, so that the player will not understand it.
- **Hard phrases early, easy ones missing.** By minute five the player says «¿Qué es esto?» and «Más despacio, por favor», but never
  «¿Qué tal?» and «Bien, gracias», «Mucho gusto» or «Adiós» (first said in session 4).
- **Grammar a beginner does not need yet:** count and mass nouns (`u3-is-2`: why madera and agua take no una), and that si without its
  accent means "if" (`u2-yes`).
- **The player listens more than they speak:** they speak in 9 of the 25 steps.

### 2.2 The series

Measured over the twelve lessons' `repeat` and `answer` steps (review steps aside):

| Lesson | Lines said | New word types | Words said in an earlier lesson |
| --- | --- | --- | --- |
| first-words | 9 | 13 | 0% |
| first-class | 5 | 8 | 27% |
| personas | 6 | 6 | 50% |
| ayer-y-manana | 6 | 12 | 16% |
| el-pueblo | 8 | 14 | 26% |
| numeros-y-pan | 6 | 8 | 47% |
| gente-del-pueblo | 8 | 13 | 37% |
| como-es | 8 | 13 | 54% |
| ayer-en-el-pueblo | 6 | 8 | 63% |
| manana-en-el-pueblo | 4 | 5 | 61% |
| el-mercado | 9 | 12 | 62% |
| en-la-panaderia | 4 | 2 | 80% |

- **Nothing is built on.** The player says 79 lines in the whole series. Only one line is said again in a later lesson outside the one
  review step a lesson has. `quiero` is said 6 times in twelve lessons, `tengo` 4, `necesito` 2 (both in sessions 1 and 2, never
  again), `puedo` once.
- **The order follows the world's errands.** Each village lesson tells its errand in three times (village-plan 3.5), so the preterite
  arrives in session 3. That comes before numbers (session 5), asking a name (session 6) or saying what something is like (session 7).
- **Some lessons carry too much.** `personas` teaches he, she, we, they, usted and ustedes, ser against estar and `vamos`: 12 verb forms
  in one sitting. `ayer-y-manana` teaches ir in five persons, `ir a` with an infinitive and six past forms.
- **Basics never taught:** buenos días, ¿qué tal? and bien (the phrase row `que-tal` exists, and the NPCs answer «Bien, gracias» in eight
  lines, but no lesson teaches it), mucho gusto, no entiendo, ¿cómo se dice…?, perdón, ¿de dónde eres?, soy and estoy about yourself.
- **Long English grammar blocks:** `ayer-y-manana` `f2-intro` is 92 words and `manana-en-el-pueblo` `m0-intro` 82; the welcome promises
  "one phrase at a time".
- **An unlock gap:** `personas` has no `after`, so the villager offers it as soon as he is met, even before `first-class`, whose forms
  it calls "a reminder from last time".

### 2.3 What the language core reads today (the CLI on `content/game-v1`, 2026-11-30)

| Read correctly | Not read, or misread |
| --- | --- |
| `me llamo james`, `me llamo siobhan`, a bare `me llamo` (`ask_name`, M70); `hola me llamo james` (`greet`) | `es madera`, `es agua` (unknown; `es la madera` and `es una fruta` work); `esto es madera` (read as the question `ask_what`); `no es agua` |
| `qué tal`, `cómo estás`; `bien gracias`, `estoy bien`, `muy bien`; `bien gracias y tú` | `y tú` alone (unknown) |
| `otra vez por favor`, `más despacio por favor`, `no entiendo` and `no sé` (`dont_know`), `adiós`, `hasta luego`, `buenos días` | `mucho gusto` (read as `state_like`); `encantado`; `soy james` |
| negation: `no tengo pan`, `no quiero agua`, `no no tengo agua` | `lo quiero`, `no lo quiero`, `lo tengo`, `quiero comprarlo` (object pronouns) |
| the infinitive chunks: `quiero comprar pan`, `necesito comprar pan`, `puedo comprar pan`, `tengo que comprar pan`, `voy a comprar pan` | `puedes ayudarme`; `¿cómo se dice…?`; `no es posible`; `hablo un poco de español` |
| joining: `tengo madera pero no tengo agua`, `quiero madera para el fuego`, `quiero pan y agua`, `también quiero agua`, `quiero agua porque tengo sed` | |
| the learner asking: `tienes pan`, `quieres fruta`; `es posible` (`describe`) | |

**Since Z01 (core M102, 2026-11-30)** `es madera`, `es agua`, `esto es madera`, `mucho gusto`, `encantado`, `soy <name>` and a lone `¿y tú?` are read, and the game can add
phrases to a turn's grammar (`hostPhrases`). `no es agua` reads as `es agua`: the core has no negation, so «No tengo agua» and «Tengo agua» are one reading until Z01b (M103).

**The recognizer and names.** Speech goes through Vosk with a constrained grammar: each prompt's answer set gives a phrase list, and
speech outside it comes back as `[unk]` (`GrammarBuilder`, `UtterancePipeline` line 307). The model knows most common names, English
ones included (james, john, sarah, chloe, liam, mohammed, maría, josé), but not rarer ones (siobhan, aoife, priya, wojciech, zoë).
A player will also often say their name with English sounds. So «me llamo …» must work when the name comes back as `[unk]`: the core
reads the remaining `me llamo` as `ask_name`, communicated. To show the name in the heard line when the model can hear it, the game must
be able to add phrases to a turn's grammar; the core has no call for that today.

## 3. Design

### 3.1 Principles

1. **A small spine, used everywhere.** A handful of chunks is taught early and used in every lesson after it: `me llamo`, `quiero`,
   `tengo`, `necesito`, `puedo`, `voy a`, `tengo que`, with `no`, `y`, `pero`, `por favor`, `gracias`. A new verb arrives as an
   infinitive that slots into the spine: one new verb gives six sentences (`quiero comprar`, `necesito comprar`, `puedo comprar`, `voy a
   comprar`, `tengo que comprar`, `no quiero comprar`). The present of the spine with an infinitive says wants, needs, ability, obligation
   and plans before any new tense.
2. **Build up, don't swap.** Inside a lesson each new item is attached to something known, and sentences grow: `pan`, `quiero pan`,
   `quiero pan, por favor`, `no quiero pan`, `quiero comprar pan`, `quiero comprar pan, pero no tengo monedas`.
3. **The player puts the Spanish together.** The main step is "How would you say…?": the strip gives the English and the player builds
   the Spanish from parts they know; the Spanish shows only on help or after the turn. Repeat-after-me is kept for a sound or chunk the
   first time it is met.
4. **Don't try to remember: the game remembers.** No grammar block before a form is used; a note is one or two sentences, after the
   player has said it. Every lesson opens with a warm-up of earlier sentences, recombined rather than copied, and older items keep
   coming back inside the new material. The review steps and their spacing (D-game-6) stay for the gaps between lessons.
5. **Few words, used often.** A core set of nouns comes back in every lesson: agua, pan, fruta, madera, moneda, and the places (tienda,
   panadería, río, casa, campamento, pueblo). A lesson adds few new words, and each new word is a thing in the world the player handles.
6. **The order serves the learner; the world adapts.** What a beginner needs comes first (greetings, a name, wants and needs, numbers,
   places, people); the errands are chosen to need those words, not the other way round. Persons beyond yo and tú, gender agreement,
   ser against estar and the tenses come late and light.
7. **One meaning per transcript.** The recognizer gives no punctuation, so no expected line may hang on a comma («No, es una fruta» and
   «No es una fruta» are one transcript). Split such a turn into two steps.

### 3.2 The budget of a lesson

Checked by Z05 for every lesson this series rewrites:

| Measure | Lesson 1 | Lessons 2 and 3 | From lesson 4 |
| --- | --- | --- | --- |
| Steps | 12 to 16 | 12 to 18 | 12 to 20 |
| New items for the player to say (a word, or a fixed chunk such as «otra vez» or «por favor», as Z05 counts them) | at most 8 | at most 8 | at most 5 |
| Share of steps where the player speaks (`repeat`, `answer`, `review`) | at least 40% | at least 55% | at least 60% |
| Share of the player's words already said in earlier lessons | none | at least 30% (lesson 2), 40% (lesson 3) | at least 60% |
| Spine verbs said by the player | | at least 3 | at least 5, three different verbs |
| Words in one English text | at most 45 | at most 45 | at most 45 |
| Build steps (Spanish hidden until help) | at least 1 | at least 3 | at least 4 |

Z05 counts every noun and particle as an item, which the first estimates did not: lesson 1's limit went from 6 to 8 with Z03, lessons 2
and 3's from 6 to 8 with Z04, and lesson 2's reuse floor to 30%, since lesson 1 leaves few words to reuse (the orchestrator, 2026-12-01).
«¿Qué es esto?» counts as one chunk. The limits from lesson 4 stand until Z06 measures the village lessons.

### 3.3 The player's name

- **Chosen at the start.** The New game page (D-game-37) gains a **Your name** field above the world name: 1 to 20 letters, spaces,
  apostrophes or hyphens, trimmed; required (Start is refused while it is empty, with a short message). It is stored per world in the
  save (`SaveGame` version 13; no migration, the game is unreleased). Load shows it in the world's detail line.
- **Automation.** `--name <text>` sets it for a run that skips the title (`--no-title`, `--seed`, `--load`, `--world`, `--playtest`, a
  scripted run); without the flag a skipped title uses a fixed default name (Z02 picks one the model knows, for example `Sam` or
  `Ana`), so scripted runs and tests stay deterministic.
- **In text.** The locale gains a `{player}` placeholder, filled wherever lesson text, a translation, a help line or the book shows
  it. Luna's recorded audio never says the name (her lines are pre-rendered).
- **In the lesson.** The phrase row `me-llamo-player` («Me llamo {player}.») is taken by an `answer` step at a prompt that allows
  `ask_name` (a new constrained prompt `lesson-my-name`). The step credits `ask_name` said about yourself with any name, the chosen
  one or another (a name is never wrong), and a bare `me llamo` (the name lost to `[unk]`). Its person check takes 1sg (`me llamo`), so
  `te llamas` is a miss with the retry.
- **To the recognizer.** With Z01's host phrases the game adds «me llamo {player}» and «soy {player}» to the grammar of the turns that
  allow `ask_name`, so the heard line shows the name when the model knows it, and «me llamo «…»» when it does not.

### 3.4 Lesson 1: «Hola» (`first-words`, the required introduction)

The id stays `first-words` (code, tests and QA runs name it); the title becomes "Hola: your first words with Luna". It keeps
`autoStart` and ends with the camp task. Fifteen steps; the player speaks in seven; six new chunks: «Hola», «Me llamo …», «Bien,
gracias», «¿Qué tal?» (heard, then said), «Otra vez, por favor», «Adiós». Heard only: «¿Cómo te llamas?», «¡Mucho gusto!», «Necesitas
madera y fruta».

| # | Type | Luna says | The player says | The strip (English) |
| --- | --- | --- | --- | --- |
| 1 | explain | | | This is Luna, the guide. You learn by talking with her. Don't try to remember: she brings every phrase back. Enter goes on, H helps, K skips. |
| 2 | model | ¡Hola! | | Luna waves: hello. |
| 3 | repeat | | Hola. | Say hello back: Hola (OH-lah). The h is silent. |
| 4 | model | Me llamo Luna. | | She tells you her name. Me llamo means "my name is". |
| 5 | answer | ¿Cómo te llamas? | Me llamo {player}. | She asks your name. Tell her: "My name is {player}." (help shows the Spanish) |
| 6 | model | ¡Mucho gusto! | | "Nice to meet you!" |
| 7 | answer | ¿Qué tal? | Bien, gracias. | She asks how you are. Say: "Bien, gracias" (fine, thanks). |
| 8 | repeat (build) | | ¿Qué tal? | Now ask her how she is, with her own words. |
| 9 | model | Muy bien, gracias. | | She is fine too. |
| 10 | model | (a natural longer line, said at normal speed) | | Luna says something longer. Did you catch it? |
| 11 | repeat | | Otra vez, por favor. | Ask her to say it again: "Otra vez, por favor" (again, please). She repeats it. |
| 12 | listen | Necesitas madera y fruta. | | What does the camp need? (three English options) |
| 13 | explain | | | The camp, as now: the list top right, collect wood and fruit, make a torch at the workbench, set it on the fire ring. |
| 14 | repeat (build) | | Hola, me llamo {player}. | In the village people will want to meet you. Say hello and your name in one go. |
| 15 | answer | ¡Hasta luego! | Adiós. | She says see you later. Say goodbye: "Adiós" («Hasta luego» counts too). |

Then the recap ("You can greet, say your name, say how you are and ask someone, ask for something again and say goodbye. Every one of
them comes back."), the sixteenth step. Step 10's line is written by Z03 with the LLM pass; every Spanish line is A1 and passes the
content gate. Step 14 joins a greeting and a name: the core reads «hola me llamo james» as `greet`, so the step credits it only when
the name part is said too (the game already reads a greeting and its rest as two lines, `Greeting.cs`); a bare «Hola» gets the retry.

Built by Z03 (`960a2267`, 2026-12-01) as above, with step 8 at the prompt `lesson-wellbeing` (`lesson-hello`'s answer set has no «qué
tal») and step 7's «¿Qué tal?» Luna's existing review line. Its metrics: 16 steps, 7 spoken (44%), 8 new items, 2 build steps.

### 3.5 Lesson 2: «¿Qué es esto?» (`first-class`, Luna's first class)

The id stays `first-class` (`after: first-words`), offered when the player next talks to Luna. Eighteen steps (re-cut on 2026-12-01 to
the budget; the brief `.claude/briefs/z04-luna-classes.md` holds the step ids and lines). New for the player to say: ¿qué es esto?, es,
madera, agua, no sé, sí, no, quiero (eight items; fruta is heard only).

1. Warm-up: «¿Qué tal?» → «Bien, gracias»; «¿Cómo te llamas?» → «Me llamo {player}».
2. «¿Qué es esto?» (repeat), Luna holding a log → «Es madera.» → the player says «Es madera» (repeat).
3. She holds up her bottle → the player asks again (build) → «Es agua.»
4. **The player names things** (build): the log, «Mira. ¿Qué es esto?» → «Es madera»; the bottle → «Es agua».
5. Something not met yet: «¿Qué es esto?» → «No sé» → «Es una fruta.» (heard).
6. Yes and no: «¿Es agua?» (the bottle) → «Sí»; «¿Es madera?» (the fruit) → «No».
7. «Quiero»: «¿Quieres agua?» → «Sí, quiero agua» (the Spanish shown); «¿Quieres madera?» → «Sí, quiero madera, por favor» (build);
   «¿Quieres fruta?» → «No, gracias» (build); «¿Qué quieres?» → «Quiero agua, por favor» (build).
8. Recap.

### 3.6 Lesson 3: «Tengo y necesito» (new, `tengo-y-necesito`)

Luna's second class (`after: first-class`); `personas` gains `after: tengo-y-necesito`. Sixteen steps. New: tengo, tienes, y, fruta,
pero, necesito, más despacio (seven items).

1. Warm-up (build): «Mira. ¿Qué es esto?» → «Es madera»; «¿Qué quieres?» → «Quiero madera, por favor».
2. «Tengo agua.» (Luna shows her bottle) → «¿Tienes madera?» → «Sí, tengo madera» (the Spanish shown).
3. «¿Tienes agua?» → «No tengo agua» (no before the verb; «No, no tengo agua» counts too).
4. A build chain, one step each: «Tengo madera.» → «Tengo madera y fruta.» → «Tengo madera y fruta, pero no tengo agua.»
5. «¿Qué necesitas?» → «Necesito agua»; «¿Necesitas madera?» → «No, gracias. Tengo madera» (build; never «No, tengo madera», which is
   one transcript with «No tengo madera», principle 7; split into two steps if the core does not read it as one polite no and «tengo»).
6. The player asks Luna «¿Tienes agua?» → her longer answer («No, no tengo agua. Hay agua en el pueblo.») → «Más despacio, por favor» →
   she says it slowly → a listen step on it (where the water is).
7. Build: «Necesito agua, pero no tengo agua.» → recap: quiero, tengo, necesito, with no, y and pero.

The verbs lists name the forms the player says: lesson 2 querer 1sg; lesson 3 tener 1sg and 2sg (the 2sg asked by the player) and
necesitar 1sg, so the book shows them.

Built by Z04 (`820d5665`, 2026-12-01) as above, with three changes: step 5's «No, gracias. Tengo madera» is two steps (the core reads
«no gracias tengo madera» as `deny` alone); «¿Tienes agua?» is read as `state_have` with `person: "2sg"` (the core has no question
intent for it); and a last step, Luna's «Toma una fruta.» → «Gracias», teaches the thank-you the village lessons review. Lesson 3 has
18 steps. Metrics: lesson 2, 18 steps, 14 spoken (78%), 8 new items, 32% reuse, 6 build steps; lesson 3, 18 steps, 14 spoken (78%),
7 new items, 58% reuse, 3 spine verbs, 8 build steps.

Revised by Z04b (`2d67f684`, 2026-12-01) after the owner's review of lessons 1 to 3 (they found lesson 1's long line «Aquí todos
hablamos español…» confusing and too complicated and its closing «Me llamo» unnatural; the review is `.claude/briefs/z04b-review.md`,
accepted whole). Lesson 1: the fast line is the camp task «Necesitas madera, frutas y agua.», its English held until the quiz
(`holdEnglish`); the closing introduction cut, the lesson ending on the goodbye. Lesson 2: the warm-up asks «¿Qué tal?» back instead of
the name; the echo step `q1-say-wood` cut. Lesson 3: Luna says «Tengo madera.» (not «Tengo agua.», which her «No, no tengo agua» later
contradicted), asks «¿Qué tienes?» before the chain, and the «Necesito agua, pero no tengo agua» build comes before «¿Tienes agua?»; the
warm-up names the fruit («Es una fruta.»). The name is said once in lesson 1 and asked again by the villager in `personas` (a review of
«Me llamo»). Metrics after Z04b: lesson 1, 15 steps, 6 spoken (40%), 8 new items, 1 build step; lesson 2, 18 steps, 13 spoken (72%),
8 new items, 34% reuse, 6 build steps; lesson 3, 17 steps, 13 spoken (76%), 8 new items, 55% reuse, 7 build steps. Fruit comes as
«frutas» (the task line), «una fruta» (one) and «fruta» (in general), each card glossing its form.

### 3.7 Phase 2: the village (outline; Z06 specifies it)

**Specified by Z06 (2026-12-01):** the lesson-by-lesson draft is `.claude/briefs/z06-phase2-draft.md` (lessons 4 to 6 in full, 7 to 13
in outline, the core gaps, the milestones); the owner accepted all of its recommendations (D-game-38, "Phase 2"). Where it differs from
the table below, the draft holds: numbers heard first and said when a task needs one; `personas` without `usted`; `ayer-y-manana`
folded into lessons 5, 6, 8 and 10; `en-la-panaderia` optional after `el-mercado`, out of `requiredLessons`; the name asked in lessons
4, 5 and 7 and by Rosa on day 1.

The village lessons keep their NPCs, places and orders; their content and order change to follow the spine. Proposed:

| # | Lesson (id kept where it fits) | Teacher | New (at most 5) | The spine in use |
| --- | --- | --- | --- | --- |
| 4 | `en-la-tienda` (new) | the shopkeeper | an infinitive after quiero and necesito (comprar, comer, beber); ¿hay…?; ¿cuánto cuesta?; uno to cinco; «Mucho gusto» said | every first meeting asks the name (below); quiero, tengo, necesito, no, pero |
| 5 | `el-pueblo` (re-cut) | the fisher | ¿dónde está…?; cerca and lejos; a la izquierda, a la derecha; voy a and a place; tengo que ir | quiero comprar, hay, the numbers |
| 6 | `numeros-y-pan` (re-cut) | the baker | puedo and an infinitive; voy a and an infinitive (a plan); seis to diez | the oven order told with the whole spine |
| 7 | `gente-del-pueblo` (re-cut) | the smith, the farmer | soy and es with a job; ¿qué haces?; the él and ella forms of the spine (quiere, tiene, necesita, puede, va a, tiene que) | names at each meeting |
| 8 | `personas` (re-cut) | the villager, the shopkeeper | the nosotros forms of the spine; usted said | all |
| 9 | `como-es` | the farmer | me gusta and me gustan, with a noun or an infinitive; adjectives | all |
| 10 | `ayer` (from `ayer-y-manana` and `ayer-en-el-pueblo`) | the villager | the past, first on verbs the player already uses (fui, comí, compré, hice, tuve que) | every spine sentence moved to yesterday |
| 11 | `ayer-en-el-pueblo` | the villager, the smith, the fisher | the past for él, ella, nosotros, ellos | all |
| 12 | `manana-en-el-pueblo` | the baker | the one-word future (A2), against voy a | all |
| 13 | `el-mercado` | the baker, the farmer, the shopkeeper | 11 to 20; más … que | all |
| opt. | `en-la-panaderia` | the baker | the commands at the oven | all |

`ayer-y-manana` is folded into lessons 5, 6 and 10. **Every first meeting asks your name:** each NPC's first conversation opens with
«¡Hola! ¿Cómo te llamas?» and «¿Qué tal?», so «Me llamo {player}» and «Bien, gracias» come back with every new person (NPC data:
the opening event and two lines a person). The later core gaps (object pronouns `lo quiero`, `¿cómo se dice…?`, `no es posible`) are
core milestones that Z06 schedules if its lessons use them. Cognates (es posible, es normal, es importante), a quick win in these audio
courses, are an option for Z06.

**Lesson 4 as built (Z07, 2026-12-02).** `en-la-tienda`, Pablo, `after: tengo-y-necesito`, session 2, 16 steps: «Bien, gracias.», «Me
llamo {player}.», «Mucho gusto.» (said for the first time), «¿Tienes agua?» (lesson 3's phrase, asked of Pablo), «Necesito pan.», «Quiero
agua, por favor.», «¿Cuánto cuesta?» (prompt `lesson-price`), «Quiero comprar pan, pero no tengo monedas.» (the answer to «¿Quieres comprar
pan?»; the player says they have no coins once), Pablo's free loaf, a free-talk request (`request_item {pan}`, waits for `item_given`), «No,
gracias.», «Adiós.». The draft's steps 9 to 11 fold into that one answer; the «¿Tienes monedas?» step and its row `no-tengo-monedas` were
dropped (the no-echo rule), and «¿Tienes agua?» added to keep five spine-verb tokens. Metrics: 10 said (63%), 5 new items (mucho gusto,
pan, cuánto cuesta, monedas, comprar), reuse 69%, 5 spine tokens of 3 verbs, 5 build steps. The same-day replay is `GiftRequired`'s.

**Lesson 5 as built (Z08, 2026-12-02).** `el-pueblo`, Mar at the bridge, `after: en-la-tienda`, session 4, 12 steps (was 24): «Me llamo
{player}.», «Necesito monedas, pero no tengo.», «Sí, quiero comprar pan.», the fruit order given inside the lesson at `r4-order` («Tengo
hambre. ¿Puedes buscar tres frutas? Te doy dos monedas.» / «Sí, por favor.»; skipped when the order is already taken or done), «¿Dónde está
la panadería?» (the beacon to the bakery), left and right heard (`holdEnglish`), «Gracias.», «Voy a la panadería del pueblo.» («voy al
pueblo» a variant), «Voy a comprar pan.», «Adiós.». Metrics: 9 said (75%), 6 new items (dónde está, la, panadería, voy a, del, pueblo; the
owner allowed a sixth for «pueblo»), reuse 60%, 5 spine tokens of 4 verbs, 5 build steps. The villager's review is now «¡Hola! ¿Adónde
vas?» / «Voy a la panadería del pueblo.».

### 3.8 The build step (game)

A `repeat` step today shows its phrase's Spanish on the strip. A build step needs the English only. The lesson schema gains a step flag
`build: true` on `repeat` and `answer` steps: the strip shows the step's English text and no Spanish until the player presses H (help)
or has spoken (after the turn the strip shows the right Spanish, as today after a miss). The flag changes nothing else: grading,
retries, fail-forward and the review spacing are as today. An `answer` step already shows only the NPC's line, so for it the flag
matters only where the text would quote the answer.

### 3.9 What a content milestone of this series does

New phrase rows go to `content/PHRASES.md` (the source of truth) and `game/phrases.json` with the LLM pass (`llm-opus (provisional)`,
D-game-12 step 3); new lines to `dialogue/dialogue.json` and pre-rendered speech in Luna's voice (`tools/Vocaterra.SpeechRender`,
`scripts/prerender-speech.sh`); the English to `content/locale/en/lessons.json` and `phrases.json`; then the lint at the A1 ceiling,
`scripts/rehash-bundle.sh`, the whole suite, and the end-to-end goldens re-recorded if they moved. Tests that pin a lesson's steps
(`--lesson-run first-words`, the lesson book's tests) are updated, not deleted. Retired phrase rows stay in the sheet if another lesson
or NPC still uses them; rows nothing uses are removed with their speech.

## 4. Milestones

| Id | Milestone | Needs | Size | Model | Status |
| --- | --- | --- | --- | --- | --- |
| Z01 | **Core (M102): the opening's Spanish.** (a) Naming without an article and in the negative: `es madera`, `es agua`, `esto es madera` read as `name_object` (not `ask_what`), `no es agua` read as a negated `name_object`; (b) `mucho gusto`, `encantado`, `encantada` read as a greeting, not `state_like`; (c) `soy <name>` read like `me llamo <name>`; (d) `¿y tú?` alone read as `ask_wellbeing`; (e) host phrases: a turn may add phrases to its answer set's constrained grammar (the player's name), documented in `docs/nlp/api.md`. Regression tests in the owning modules; goldens unchanged unless a reading improves | | M | Sonnet 5.5 high | done 2026-11-30 (`bdc034dd`) |
| Z02 | **Game: the player's name and the build step.** The name field on the New game page, `SaveGame` version 13, `--name`, the default for skipped titles, `{player}` in the locale text and the book, the prompt `lesson-my-name` and the step's crediting (3.3), a joined greeting step credited only with its rest (3.4, step 14); the `build` flag (3.8); schema, validator and tests | | M | Sonnet 5.5 medium | done 2026-11-30 (`6d697b46`) |
| Z02b | **Game: the name to the recognizer.** Pass «me llamo {player}» and «soy {player}» as host phrases on turns that allow `ask_name`; switch on Z05's build column | Z01, Z02 | S | Haiku 5.5 | done 2026-11-30 (`6a40754b`) |
| Z01b | **Core (M103): negation in the verdict.** Found by Z01: the core ignores `no`, so a lesson cannot tell «Tengo agua» from «No tengo agua». The verdict says whether the main clause is negated; the spoken ambiguity («No, tengo madera») is read as negated and documented | Z01 | M | Sonnet 5.5 high | done 2026-11-30 (`b62f9724`) |
| Z02c | **Game: negation in a lesson step.** A step credits a line only when its negation matches the phrase's (read by the core from the phrase's own Spanish) | Z01b | S | Haiku 5.5 | done 2026-11-30 (`bdbca427`) |
| Z03 | **Content: lesson 1, «Hola»** (3.4): the new `first-words`, its rows, Luna's new lines and speech, the locale, the gate | Z01, Z02 | L | Sonnet 5.5 high | done 2026-12-01 (`960a2267`) |
| Z04 | **Content: Luna's two classes** (3.5, 3.6): `first-class` rewritten, `tengo-y-necesito` new, `personas` after it | Z03, Z02c | L | Sonnet 5.5 high | done 2026-12-01 (`820d5665`) |
| Z05 | **Game: the recycling check.** A test over the lesson book and the phrase sheet that measures each lesson (3.2): steps, speaking share, new items, reuse share, spine verbs, English length, build steps. It prints the table for every lesson and fails when a lesson this series has rewritten breaks its budget (the list of rewritten lessons is a constant the content milestones extend) | | S | Sonnet 5.5 medium | done 2026-11-30 (`c3266015`) |
| Z06 | **Design: phase 2 specified** (3.7) lesson by lesson, with the owner | Z04 | M | Sonnet 5.5, high, then the owner | done 2026-12-01: `.claude/briefs/z06-phase2-draft.md`, accepted whole |
| M104 | **Core: the spine's readings** (the draft's G1, G2, G4, in `intents.json`) | | S | Sonnet 5.5, medium | done 2026-12-01 (`e9f40174`, 15,695 passed, none flaky): `quiero/necesito/puedo comprar <item>` read `request_item` at the stall and the bakery (`voy a comprar` stays `state_action`); `puedo/quiero/necesito buscar`, `puedo hacer`, `puedo/quiero vender` read `state_action {item}` (`quiero hacer X` stays `state_want`, pinned by the smith's tests, so lesson 6 says «puedo hacer»); names (`luz`, `domingo`, `mar`, `león`, `luna`, `rosa`, `tomás`; `pablo` is not in the lexicon) as subjects of `quiere/necesita/tiene`; identity baseline re-recorded |
| Z06b | **Game: measures and the step check** (the three chunks, `lemma`, gift `do` steps fail forward) | | S | Sonnet 5.5, medium | done 2026-12-01 (`7d3864c0`, 15,642 passed) |
| Z06c | **Game: Rosa's first meeting** (`<npc>.meet`, the name on day 1) | | M | Sonnet 5.5, medium | done 2026-12-01 (`dc2753f3`, 15,720 passed) |
| Z06d | **Content: one small-talk set for every NPC** (the owner's asks: «¿Qué haces?», «¿Cómo te llamas?», «¿Dónde está…?», «Bien, gracias. ¿Y tú?», «otra vez», «más despacio»), Luna's «Hay agua en el pueblo.» in lesson 1, the arrow to the well while the camp's water is open | Z06c | M | Sonnet 5.5, medium | done (`a29a37e8`, 15,797 passed) |
| Z07 to Z14 | **Content: lessons 4 to 13** as the draft's section 6 orders them | M104, Z06b | L each | Sonnet 5.5, high | Z07 done (`551836ac`), Z08 done (`c243dda2`); Z09 to Z14 planned |

Z01, Z02 and Z05 can run at once; Z02b after Z01 and Z02; Z03 after Z01 and Z02 (beside Z02b and Z01b); Z02c after Z01b; Z04 after Z03 (content milestones touch the same bundle files,
so they run one after another).

## 5. Risks and open points

- **Saves break** at version 13 (no migration, the game is unreleased).
- **Names the model cannot hear** come back as `[unk]`; the step credits a bare `me llamo`. Check it with a recorded WAV of an English
  name (the speech checklist) before Z03 is gated.
- **Speech.** Every new Luna line is pre-rendered in her voice; a line the voice says badly is rewritten, not kept.
- **Native review.** The new rows are `llm-opus (provisional)` until a Spanish speaker checks them, like every row before them.
- **Phase 2 moves teaching, not the world.** The orders (fruit for Mar, the oven wood, the axe, the water for the plants) stay; which
  lesson teaches their Spanish changes, and village-plan 3.5's "three times in every lesson" and its ladder are superseded for the
  rewritten lessons.
- **The old content.** Until a lesson is rewritten it stays as it is and passes its old gate; Z05 reports it but does not fail on it.

## 6. The owner's decision

D-game-38 (2026-11-30): the three statements of section 1. The orchestrator's choices within it, open to the owner's change: the spine
of 3.1, the budgets of 3.2, the name rules of 3.3 (required, per world, any name credited), the lesson ids kept, «Mucho gusto» heard in
lesson 1 and said from lesson 4, and the phase 2 order of 3.7 (the past moved to lesson 10).

**Lesson 6 as built (Z09, 2026-12-04).** `numeros-y-pan`, Luz at the bakery, `after: el-pueblo`, session 5 (renumbering is Z14), 16 steps
(was 23): `b1-how` (review, skipped when nothing is due), «Quiero pan, por favor.», the count heard (`holdEnglish`: «Uno, dos, tres,
cuatro, cinco. Tengo cinco panes.»), «Quiero dos panes, por favor.», «Dos panes, cuatro monedas. ¿Tienes cuatro monedas?» / «No tengo cuatro
monedas.» (true with zero or two coins; a «tengo» is retried, `negationRetry`), «¿Puedes buscar madera?» / «Sí, puedo buscar madera.»
(`lemma: poder`), the oven order inside the lesson at `b7-order` («Cinco bloques de madera. Te doy cuatro monedas. ¿Está bien?» / «Sí, por
favor.»), «Voy a buscar madera.» (`lemma: ir`), the wood gathered and delivered (`do`), «Gracias.», two loaves bought (`do`), «Mañana hay más
pan. ¿Qué vas a hacer?» / «Voy a comprar pan.», «Adiós.», the recap. Two loaves cost four coins; the oven order pays four. Build steps b2,
b5, b8, b13. Metrics within the budget (`LessonBudgetTests`: at most 5 new items). Rows added: `tengo-cinco-panes`,
`quiero-pan-por-favor`, `no-tengo-cuatro-monedas`, `si-puedo-buscar-madera`; eleven rows nothing used removed.

**Lesson 7 as built (Z10, 2026-12-04).** `gente-del-pueblo`, the villager then Domingo, `after: numeros-y-pan`, session 5, 17 steps
(was 28): with the villager, «¿Cómo te llamas?» / «Me llamo {player}.», a review («Necesito pan.» or «Voy a comprar pan.»), «Es el
herrero.», «Domingo quiere madera.» (the third person said, `person` checked: «quiero» there is retried); at the smithy, «¿Cómo te
llamas?» asked by the player for the first time, «Mucho gusto.», «Quiero el hacha, por favor.», the axe order inside the lesson at
`g5-order` («Sí, por favor.»), «Voy a buscar madera.», the wood and the delivery (two wood, two coins; a learner with no coins is told Mar
pays two for three fruits), «Gracias.», «Adiós.», the recap. Metrics: 11 said (65%), 6 new items (cómo te llamas, Domingo, el, hacha,
herrero, quiere; the owner allowed a sixth, D-game-38), 5 build steps. The old past retelling (`g6`) moves to lesson 11; León is no
longer met here. Lessons 5 to 7 are sessions 3, 4 and 5 now (their orders too).

**Lessons 8 and 9 as built (Z11, 2026-12-04).** `personas` (a1, session 6, 13 steps): the villager's «¿Qué queremos?» / «Queremos pan y
agua», «Tenemos fruta», «Necesitamos monedas» (the nosotros forms, `person` checked), «Tengo que comprar pan» (build); at the stall, Pablo's
«¿Qué tal?» / «Bien, gracias», «¿Hay pan?» (`holdShop`), «Sí, hay pan. Cuesta dos monedas.», a review, «No, gracias», «Adiós», the recap.
Metrics: 9 said (69%), 5 new items, reuse 80%, 4 build steps. `como-es` (a2, session 7, 14 steps since Z11b): León's «¿Cómo te llamas?» on a first
meeting or «¿Qué tal?» after one (the new step flag `meeting`, `first` or `again`), a review, «Son rojas y grandes.», «Me gusta la
manzana», «Me gusta mucho», «La manzana es grande» (build), «Quiero una manzana roja, por favor» (`holdShop`), «Una manzana cuesta una
moneda.», «Voy a buscar agua» (gives `water-for-plants` inside the lesson, `lessonStep: c4-plan`), the river, the delivery in Spanish
(León's «¡Gracias! Toma tres manzanas.» is the delivery's own reply), a review, the recap. Metrics: 9 said (64%), 5 new items, reuse 80%, 4 build steps; «me gusta» counts as
one chunk (the owner, D-game-38). The past («fui al río») left lesson 9 for lesson 10 on. Z11b removed the step `c5-thanks`, which said the thanks a second time.

**Lesson 10 as built (Z12, 2026-12-07).** `ayer` (the villager, a2, `after: como-es`, session 8, 11 steps): «¿Qué tal?» / «Bien, gracias», a review, the villager's model «Ayer fui a la tienda. Quería pan, pero no tenía monedas.» (heard imperfects; one short English note on the past), «Ayer compré pan», «Ayer fui a la panadería», «Ayer comí una manzana», «Ayer tuve que ir a la panadería» (build; the owner's natural-Spanish decision, D-game-38, 2026-12-07, in place of «Ayer no tuve monedas»; `necesité` dropped), «Ayer fui a la panadería y compré pan» (build), a review, «Adiós», the recap. Every past answer checks `person` 1sg and `tense: pret`. Metrics: 7 said (64%), 5 new items (ayer, compré, comí, fui, tuve). True for a learner after lessons 4 to 9 (the bread in 6, the bakery in 5 and 6, lesson 9's apples, the errand of 6 and lesson 8's «tengo que»). `ayer-y-manana` moved after `ayer` (session 8, its two preterite forms now `ayer`'s) until Z14 deletes it.

*Correction (Z13, 2026-12-07):* `LessonMetrics` counts lesson 10's new items as 8 (ayer, compré, fui, a, comí, tuve, que, ir), not 5, and its steps as 11; the budget test did not list it. The owner allowed the 8 items (`docs/game/decisions.md`, "Lesson 10's budget"); Z14 lists it with `MaxNewItems = 8` and adds a step.

**Lesson 11 as built (Z13, 2026-12-07).** `ayer-en-el-pueblo` (the villager, Domingo, Mar; a2, `after: ayer`, session 9, 14 steps; the player speaks in 10, 71%, 5 build steps). New items exactly hizo, fue, fuimos, comieron, compró; reuse 89%; spine 5 tokens of 4 verbs (a warm-up review of lesson 10's present lines). Each fact is told by an NPC with the names first, and the learner retells it changing the person, in known words: «Hizo pan.», «Fue a la panadería.», «Fuimos a la panadería.», «Comieron pan.», «Domingo compró madera.» (the names and «al río» were cut to stay within 5 new items). Each answer checks `person` (3sg, 1pl, 3pl) and `tense: pret`, with a negation retry (the core does not read negation). `pescó` heard. A bye after every conversation. Listed in `LessonBudgetTests.RewrittenLessons`.

**Lesson 12 as built (Z13, 2026-12-07).** `manana-en-el-pueblo` (Luz, Domingo, Mar; a2, `after: ayer-en-el-pueblo`, session 10, 14 steps; the player speaks in 9, 64%, 4 build steps). New items exactly mañana, compraré, iré, buscaré, haré; reuse 86%; spine 5 tokens of 4 verbs. «¿Qué harás mañana?» / «Mañana compraré pan» (Luz), «Buscaré madera» and «Iré a la panadería» (Domingo: Luz's oven needs wood), Mar's day told (hará, trabajará, pescaré heard), «Haré pan» (a plan). Every future answer checks `person` 1sg and `tense: fut`; «voy a» and a present with a time word are credited with the `futureNote`. Listed in `RewrittenLessons`. The book after it: `el-mercado` (session 11), `en-la-panaderia`, `ayer-y-manana` (Z14 deletes it).

**Lesson 13 as built (Z14, 2026-12-07).** `el-mercado` (Luz, León, Pablo; a2, `after: manana-en-el-pueblo`, session 11, 19 steps; the
player speaks in 12, 63%; 5 build steps; reuse 90%; spine 8 tokens of 4 verbs; longest English 43 words). New items exactly quince,
veinte, vender, caro and barato. Steps: k0-how, k0-review, k1-fifteen, k1-loaves, k1-twenty, k1-more, k2-help, k2-wood, k2-back,
k3-sell, k3-bye, k4-walk, k4-cheap, k4-buy, k5-walk, k5-ask, k5-dear, k5-bye, k6-recap. Luz counts her loaves to 15 and 20 and the
learner says «Tienes quince panes» and «Tienes veinte panes»; the learner fetches wood and sells it («Quiero vender madera», one coin a
block); León's apple costs one coin («Es barato», then «Quiero una manzana roja, por favor» buys one); Pablo's coat costs ten («¿Cuánto
cuesta?», «Es caro»). Every price told is the game's own (wood 1, apple 1, bread 2, coat 10). Changes from the draft: «tienes … panes»
instead of «tengo quince manzanas»; vender said once and no `vendo`; `me gustan` and «Puedo pagar con fruta» (false in the game) cut;
Pablo's coat scene added; no `verbs` declared (`tener` 2sg pres belongs to an earlier lesson). An Opus review passed every learner line
before the speech was rendered. Report: `.claude/briefs/z14b-report.md` (local).

**The book's end as built (Z14, 2026-12-07).** `ayer-y-manana` is deleted (its prompts with it); `requiredLessons` holds the thirteen
lessons of the book, and the pass opens with `en-la-panaderia` not done (`PassLockTests`). `en-la-panaderia` is optional after
`el-mercado`; its two review steps now name phrases earlier lessons teach (`quiero-vender-madera`, `quiero-agua-por-favor`). Lesson 10
`ayer` has 12 steps (`y2-more`, «Compré agua.») and is listed in `RewrittenLessons` with `MaxNewItems = 8` (the owner, 2026-12-07).
Lessons 10 to 13 are all held to the budget by `LessonBudgetTests`.

## 7. Progress

| Date | What |
| --- | --- |
| 2026-11-30 | Review of the twelve lessons; plan written; D-game-38 recorded. |
| 2026-11-30 | Z01, Z02 and Z05 launched, each in its own worktree cut from `feature/lessons` at `7fb92037`. |
| 2026-11-30 | Z05 gated and merged (`c3266015`, 14,435 passed): the metrics table in `--validate-content`, the budgets in `LessonBudgetTests` (no lesson held yet). Its build-step column reads n/a until Z02 lands; then `LessonMetrics.BuildFlagAvailable` becomes true and `Measure` counts `step.Build` (a follow-up for whoever merges Z02). |
| 2026-11-30 | Z02 gated and merged (`6d697b46`, 14,545 passed): the name on the New game page, save version 13, `{player}`, the build flag. Z01 gated and merged (`bdc034dd`, 14,663 passed): the opening's readings and host phrases; it found that the core ignores negation, so Z01b (core M103) and Z02c join the plan before Z04, and lesson 1's new-item limit is 8 (Z05 counts «bien», «gracias», «otra vez» and «por favor» apart). |
| 2026-11-30 | Z02b, Z01b and Z03 launched, each in its own worktree cut from `feature/lessons` at `a5ab1326`. |
| 2026-11-30 | Z02b gated and merged (`6a40754b`, 14,668 passed; its first gate failed on format and was re-run after the fix): the name to the recognizer, Z05's build column live. Z01b gated and merged (`b62f9724`, 14,772 passed): `Verdict.Negated` and `ClauseNegation`; a typed comma after a leading `no` makes it an answer. Z02c launched. |
| 2026-11-30 | Z02c gated and merged (`bdbca427`, 14,788 passed): a step compares the line's negation with its phrase's (`negationRetry`). Z04 waits only for Z03. |
| 2026-12-01 | Z03 gated and merged (`960a2267`, 14,834 passed): lesson 1, «Hola», 16 steps, 8 new items; `numeros-y-pan` lost its `n8-no` review until a lesson teaches «no» again. Lessons 2 and 3 re-cut to the budget (3.2, 3.5, 3.6). Z04 launched in its own worktree cut from `feature/lessons` at the record commit. |
| 2026-12-01 | Z04 gated and merged (`820d5665`, 14,969 passed): Luna's two classes, «¿Qué es esto?» (18 steps) and «Tengo y necesito» (18 steps), `personas` after them, the check battery 36 items. The first report swapped two village reviews of «Gracias» for «Bien, gracias»; sent back, lesson 3 now teaches «Gracias» and the reviews are as they were. Phase 1 of the series is done; Z06 (phase 2 with the owner) is next. |
| 2026-12-01 | Z04b (`2d67f684`), Z06 (the phase 2 draft, accepted whole), Z06b (`7d3864c0`), M104 (`e9f40174`) and Z06c (`dc2753f3`) gated and merged. Z06d built (its gate stopped when the owner ended the day, to re-run as is); Z07 (lesson 4) stopped before its full run; Z08's brief written. Restart steps in the open handover. |
| 2026-12-02 | Z06d gated and merged (`a29a37e8`, 15,797 passed, timing 24, no flaky): all eight NPCs answer «¿Qué tal?» with «Bien, gracias. ¿Y tú?», and «¿Qué haces?», «¿Cómo te llamas?», «¿Dónde está…?», «otra vez» and «más despacio»; Luna's «Hay agua en el pueblo.» in lesson 1's controls step; the arrow to the well while the camp's water is open. |
| 2026-12-02 | Z07 gated and merged (`551836ac`, 15,864 passed, timing 24, no flaky): lesson 4 «En la tienda», 16 steps (steps listed in 3.7). The owner decided «pueblo» is said in lesson 5 with «el»/«al» (its new-item limit six). Z08 launched. |
| 2026-12-02 | M106 (`2cebd849`) and M105 (`36f5663a`) gated: a transition's `negated` condition and the person of each clause (the owner: "yes fix the gaps"; Z07b uses them). Z08 gated and merged (`c243dda2`, 16,010 passed): lesson 5 «El pueblo», 12 steps at Mar's bridge (3.7). Z08m (merge main) next, then Z07b. |
| 2026-12-04 | Z09 resumed, gated and merged (`4d8c3dc8`, 16,351 passed, timing 24, no flaky): lesson 6 «Números y pan», 16 steps (3.7, "Lesson 6 as built"); without models 16,300 passed. |
| 2026-12-04 | Z10 gated and merged (`ff6154d9`, 16,415 passed, timing 24, no flaky): lesson 7 «Gente del pueblo», 17 steps (3.7, "Lesson 7 as built"); lesson 6's `b4-two` no longer says «Necesitas más monedas.» (`holdShop`); Luz's bake offer waits while a class is offered; sessions 3, 4, 5. |
| 2026-12-04 | Z11 gated and merged (`b6dc38bd`, 16,557 passed, timing 24, no flaky) after PR #90: lessons 8 «Personas» (13 steps) and 9 «¿Cómo es?» (15 steps) (3.7, "Lessons 8 and 9 as built"); the step flag `meeting`; «me gusta» one chunk. |
