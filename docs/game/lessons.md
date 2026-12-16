# Lessons and sessions

How the game teaches: the English guidance, the guide's lesson, verbs and tenses, the village's sessions 4 to 10, sleeping into the
next session, and the summary card with its second try. Each section names the milestones that built it.

## Lessons are optional classes (L01, D-game-25)

L01 supersedes every rule below that says a lesson "starts by itself", "unlocks on a play session" or holds the night, an order or the beacon. The rules now:

- **One required introduction (Z03, D-game-38).** `first-words`, «Hola», is Luna's first meeting on day 1: fifteen steps since Z04b, `h1-welcome` to `h15-recap`, and about four to six
  minutes. It alone has `autoStart` and Luna's greeting within 5 blocks (`GuideApproach`). The player hears hello and her name, says hello, says their own name
  (`me llamo {player}`; any name is credited, and so is a bare `me llamo` when the recognizer lost the name), hears «¡Mucho gusto!», answers «¿Qué tal?» with «Bien, gracias», asks
  it back from the English cue alone (a build step), hears a longer line («Aquí todos hablamos español…») and asks «Otra vez, por favor», which makes Luna say that line again. Then the
  camp task (`listen`, `necesitas-madera`), the camp explained, «Hola, me llamo {player}» in one go (a build step: a bare «Hola» gets the retry), «Adiós» to her «¡Hasta luego!», and
  the recap. Seven steps have the player speak (44%); eight new items; no grammar block. Three prompts serve it: `first-words.my_name` (`ask_name`, `greet`), `first-words.wellbeing`
  (`state_wellbeing`, `ask_wellbeing`) and `first-words.bye` (`farewell`). In free talk Luna answers a name with «Me llamo Luna.» (`guide.open` and `guide.review` allow `ask_name`).
  The camp objectives are unchanged.
- **Luna's two classes (Z04, D-game-38).** Her first class, «¿Qué es esto?» (`first-class`, `after: first-words`, `autoStart: false`), has 18 steps in units `q0` to `q7`. After a
  warm-up of lesson 1 («Bien, gracias», «Me llamo {player}») the player asks «¿Qué es esto?» of a log and names it («Es madera.», «Es agua.», the first two after Luna's model); says
  «No sé» of a fruit not met yet; answers «¿Es agua?» with «Sí» and «¿Es madera?» with «No»; and says what they want («Sí, quiero agua.», «Sí, quiero madera, por favor.», «No,
  gracias.», «Quiero agua, por favor.»). Six steps are build steps. Her second class, «Tengo y necesito» (`tengo-y-necesito`, `after: first-class`), has 18 steps (17 since Z04b) in units `t0` to
  `t6`: a warm-up («Es madera.», «Quiero madera, por favor.»), «Sí, tengo madera.», «No tengo agua.» (no before the verb), a chain of three build steps («Tengo madera.», «… y
  fruta.», «…, pero no tengo agua.»), «Necesito agua.», the polite no and «Tengo madera.» as two steps (the core reads «no gracias tengo madera» as `deny` alone), «¿Tienes agua?»
  asked of Luna (`person: "2sg"`), her longer line «No, no tengo agua. Hay agua en el pueblo.» said again slowly on «Más despacio, por favor», a listen step on where the water
  is, «Necesito agua, pero no tengo agua.», and «Gracias» when she gives a fruit. `personas` follows both (`after: tengo-y-necesito`; `tengo-y-necesito` is in `requiredLessons`).
  A step with the wrong negation gets the step's `negationRetry`, the wrong person its `personRetry`. Metrics: lesson 2 has 8 new items and 32% reuse; lesson 3 has 7 new items and
  58% reuse. The prompt `first-class.name_it` (`name_object`, `dont_know`) is new; `state_have` and `state_want` in `intents/intents.json` take an optional leading «sí» or «no» and
  an «y …» or «pero no tengo …» tail.
- **The owner's review of the three Luna lessons (Z04b, 2026-12-01).** The owner found lesson 1's long line «Aquí todos hablamos español…»
  confusing and too complicated, and its second «Me llamo {player}» at the end unnatural; an Opus review (`.claude/briefs/z04b-review.md`)
  followed, and the owner accepted all of it. Lesson 1 (15 steps): Luna says the camp task «Necesitas madera, frutas y agua.» at normal
  speed (`h10-fast`), «Otra vez, por favor» makes her say it again, and a `listen` step quizzes it with no wrong option on the camp list;
  the lesson ends on the goodbye (`h13-bye`), the controls (`h14-camp`) and the recap; the name is said once. Lesson 2 (18 steps): the
  warm-up has the player ask «¿Qué tal?» back and Luna answer «Muy bien, gracias.»; `q1-say-wood` is cut, so `q2-name-wood` is the first
  «Es madera»; each step's English says what Luna points at (nothing is drawn in her hands); her offer's English says to answer «Sí» or
  «No». Lesson 3 (17 steps): Luna has wood («Tengo madera.») and no water; after the fruit warm-up («Es una fruta.») she asks «¿Qué
  tienes?» before the chain; «Necesito agua, pero no tengo agua.» (`t3-build`) comes before «¿Tienes agua?». In `personas`, `p0-hello`
  reviews «Me llamo» with the mayor's «¡Hola! ¿Cómo te llamas?» (a review step, so it is asked when «Me llamo» is due). Luna's free-talk
  greetings are now «¡Hola! ¿Qué tal?», «Hola. ¿Quieres agua?» and «Hola otra vez. ¿Qué tal?».
- **`holdEnglish` (Z04b).** On a `listen` step, `"holdEnglish": true` withholds the English gloss of the step's line wherever the lesson
  plays it (the model step before it, the «otra vez» repeat) until the step is answered, so the quiz is not answered by the gloss
  (`LessonRunner.HoldsEnglishOf`, read by `GuideSession.SupportForNpcLine`). Used at `first-words` `h12-task` and `tengo-y-necesito`
  `t4-where`.
- **Luna points down the road (Z06d).** Lesson 1's controls step (`h14-camp`) has Luna say «Hay agua en el pueblo.» (heard only,
  `first-words.village.1`, no phrase row) and point down the road: `pointPlace: well` with `pointWhile: camp.water` sends the arrow to the
  village well while the camp's water is open; the camp done, `point-inn` takes over. An `explain` step may carry a `line`; `pointPlace`
  also works on `model` and `explain` steps (`CampWaterPointerTests`). Lesson 3's «No, no tengo agua. Hay agua en el pueblo.» stays as the
  callback.
- **`lemma` and `alsoOn` (Z06b).** A `repeat`, `answer` or `review` step may carry `"lemma"` (`poder`, `ir`, `querer`): the lemma of
  the spine verb its line must use, checked against the core's finite verbs after `person` and `tense` and before the negation, so «Voy a
  comer pan» does not credit a `poder` step; a line with no finite verb, or with a `conj.*` error, is not judged by it; the retry is
  `lesson.<id>.<step>.lemmaRetry`, else the step's `retry`. A `do` step may carry `alsoOn`, a list of triggers shaped like `trigger`, any of
  which also completes it: the way forward when the main trigger cannot happen. `LessonMetrics.Chunks` also counts «cuánto cuesta»,
  «dónde está» and «cómo te llamas» as one new item each (D-game-38, phase 2, the owner's decision 4).
- **Every other lesson is a class.** Nothing starts a class by itself. When the player talks to a teacher with a class open, the teacher adds one line, the offer
  (`<npc>.class_offer.1`, «¿Quieres una clase? ¿Sí o no?»), beside the usual greeting and trade prompt. «Sí» (or «claro», «vale»...) starts the class; «No», «No, gracias» and
  walking away cost nothing: the offer is dropped, the NPC's prompt is where it was, and the teacher does not ask again that day. Any other line withdraws the offer, so a later «sí» is
  the NPC's own question's. The player can also ask: «¿Me enseñas?» (the core has no intent for it, so `game/words.json` `classAnswers` lists the plain forms the game reads from the
  turn's text; a core gap, reported) or the Lessons page's **Ask for a class** button (P key), which sends the beacon to the teacher and starts the class on the next talk. A class owns
  the conversation only once accepted.
- **Esc pauses.** Closing the panel on a class at a talk step pauses it and frees its NPC; a class at a `do` step (walk to the bush, the stall) stays engaged until the world event it waits for,
  and holds nothing back. A paused class holds back no sleep, trade, order or delivery; the teacher offers it again, or the Lessons page asks for it, and it resumes where it stopped.
  A save never keeps a lesson engaged: a loaded class is paused.
- **What opens a class:** having met its teacher (`GuideSession.HasMet`: the panel opened on them once; saved as `metNpcs`, and for a save from before L01 every NPC counts as met from
  day 2) and its `after` lesson done where the grammar needs it (the preterite before session 8's retelling). Never the day: a lesson's `session` only orders the Lessons page and the
  skip aid. A teacher with several classes open offers the first of the series that is not done.
- **Sleep.** Day 1 keeps its ending (the introduction, the camp, the fire; `SessionComplete`). From day 2 the lit fire offers sleep whenever the sleep drive is below 75
  (`VoxelSession.SleepWanted`); above it E there shows the player's line «No tengo sueño.» with "I'm not sleepy." beside it, text only. No lesson, class, objective or order holds sleep back
  (`CanSleep` is a lit fire and a session at rest). The test aids `--sleep` and the scripted sleep step sleep whatever the drive says (`--needs off` keeps it full).
- **Orders** are tasks the player takes on (issue #54, D-game-30; before, they showed once their NPC was met). An order shows, counts and can be delivered only once given
  (`VoxelSession.Shown`, `GuideSession.HasOrder`, saved as `givenOrders`). The NPC offers it when the talk opens, a yes-or-no question in its agent's `offering_order` state
  (Mar «Tengo hambre. ¿Me traes tres frutas? Te doy dos monedas.», Luz «¿Me traes cinco bloques de madera para el horno? Te pago cuatro monedas.», Domingo «¿Quieres un hacha?
  Necesito dos bloques de madera y dos monedas.», León «Mis plantas necesitan agua. ¿Me traes agua del río? Te doy tres manzanas.»), with the English note "… asks you for a
  favour. It is up to you". «Sí» gives it (the NPC thanks and says where the goods are); «No» costs nothing and the NPC asks again from the next day; another line or walking away
  leaves the offer for the next talk. Goods carried before the order is given stay in the bag: the next talk asks for them (D-game-27). A class at the same NPC waits for the
  answer and is offered right after it in the same talk. A class that tells an order gives it at its step (`lessonStep`: `numeros-y-pan` at `n3-oven`, `gente-del-pueblo` at
  `g4-offer`, `como-es` at `c3-plan`), and while the teacher would offer that class, the order is not offered on its own; a «no» to the class lets the order be offered at the
  next talk. So the goods of a class's order are handed over at the step that waits for them. No lesson holds a delivery (`HoldsOrder` is gone). The order's `session` field
  only says when `--skip-to-session` delivers it (the skip gives the orders it delivers).
- **Cards:** every scaffold phrase has its card from rung 1, whether or not a class taught it.
- **The beacon and the objective line** follow the tracked objective; neither names a class or its teacher. The Lessons page lists every class with who teaches it
  (`open: ask Luna for a class`), what it needs (`meet Luna first`, `after “Personas”`) and the **Ask for a class** button; it never shows a next required lesson, except the
  introduction (`next: talk to Luna`).
- **Tests and runs:** `--skip-to-session n` counts the classes before n as done and the teachers of n's classes as met; `r30-no-classes` plays days 1 to 3 taking no class
  (`docs/game/scripted-runs.md`).

## English guidance and the lesson runner (S16)

English is drawn, never spoken (D-game-13): an English line under the guide's Spanish in its own colour (`English: ...`), the bilingual camp checklist, plain-English
feedback after each turn, optional tips and the controls in the menu (Esc); the support ladder starts with English and fades per phrase (see
[src/Vocaterra.Game/README.md](../../src/Vocaterra.Game/README.md)). A data-driven lesson runner (`content/game-v1/game/lessons.json`) walks the learner through the
guide's lesson (L starts it, Enter continues, K skips a step, H helps; S16 shipped a two-step sample, which S17 replaced with the real lesson). A scripted run
through it prints each step and its outcome:

```bash
DISPLAY=:0 dotnet run --project src/Vocaterra.Game -- --seed 42 --mute --talk guide --lesson first-words --lesson-next --lesson-next --say hola --screenshot /tmp/s16.png --frames 60
```

## The opening, the guide's lesson and the ending (S17)

- **The opening.** No quiz at the spawn. When requested with `--tips` or in Settings, tips come one at a time, each at its delay (`delay` seconds in `game/tips.json`; their text is the locale's since C03): look at 0 s, walk at 9 s, jump at 18 s,
  the note on the ledge at 28 s (no tent since Y08) (English, with the one Spanish word `camino`, saying the guide's camp is down the trail), collecting at 50 s; the first
  pickup then teaches the inventory. The objective area says `Go down the trail and find the guide` until the guide is met (the panel opened on her, or the first
  step of the checklist). The beacon points at her camp from the start.
- **The guide's lesson** (`first-words`, `game/lessons.json`). Luna, the guide, greets the player who comes within five blocks of her
  (`GuideApproach`; the same call as the E key, once per approach; Esc closes the panel and the lesson waits): the lesson starts by itself. Its content since Z03 is described
  under "Lessons are optional classes" above (S17's six units and 34 steps, cut to 25 by L01, were replaced by «Hola»'s sixteen steps); it ends with the camp's task and a
  recap that opens the book's phrases page. «Otra vez, por favor» and «Más despacio, por favor» still do what they say with Luna at any time. While a lesson step takes a turn the guide's ordinary reply is not
  shown (the lesson speaks for her); a turn the core did not understand keeps her not-understood line and the English help.
- **The ending (Y07).** Day one ends with the introduction, Luna's camp task and a room at the inn (D-game-32). The complete checklist (`camp.json`'s hook `point-inn`)
  stands the beacon on the inn (`session.json`'s `innBeacon`, the place `inn`, shown as `posada`) and Luna says «¡Muy bien! Ahora ve a la posada.» (pool
  `guide.camp.inn`, her voice, shown as a hint with its English); the objective line is `Go to the inn (la posada) and ask for a room` (`inn-room`, whose step waits for
  `lodging_granted`, restored from the save's lodging). Taking the room from Rosa completes the session. The ending is hers: the closing pool is `innkeeper_night`
  (`Buenas noches. Tu cama está allí.`, her voice), said and shown with its English on a `Session complete` card once the talk that gave the room has closed
  (`SessionEnding` waits for `TalkOpen` to be false). In a playtest the post-check follows (the transfer offer first: she greets the player with it when they pass
  through her camp). The fire ring at the guide's camp keeps its role: the checklist's torch step. Lighting your own fire moved to the campsite (Y12); the mountain's ring is gone (Y08), and the torch at Luna's ring only lights
  the fire bed and makes her fire a place to sleep. Outside a playtest the card offers the next session (`Enter: sleep until morning and start
  session 2`) and the objective line says `Session complete: go to bed to start session 2` (V12c, "The next session: sleep at the fire" below); a playtest says
  `Session complete: you have a room at the inn`.
- **English on the buttons.** `[R] Repetir (repeat)`, `[S] Más despacio (slower)`, `[H] Ayuda (help)`, `[N] No sé (I don't know)`, `[W] Escribir (type)` and the hold-to-talk
  hint carry their English until the button (or its phrase) has been used three times; the keys and buttons work the same without it.

```bash
# the whole lesson with typed answers (every step and its outcome is printed), then the book's phrases page
DISPLAY=:0 dotnet run --project src/Vocaterra.Game -- --seed 42 --mute --lesson-run first-words --journal --journal-phrases --screenshot /tmp/s17-journal.png --frames 30
```

## Verbs in the lessons, sessions and replay (S26, D-game-19)

- **The verb unit** (in `first-words`, after "please and thank you", five steps): the present yo and tú of `querer`, `tener` and `necesitar`. Luna asks `¿Qué quieres?`, `¿Tienes una fruta?` and
  `¿Qué necesitas?`, and the learner answers with the yo forms (`Quiero madera.`, `Tengo una fruta.`, `Necesito agua.`; the fruit is the one the learner just picked). The English names the
  pattern once (-o is I, -as or -es is you) and then thins. The answers are statements (`state_want`, `state_have`), so nothing is handed over; a tú form after `yo` is a `conj.person` slip
  and `teno` for `tengo` a `conj.irregular` one, and the step goes on either way (fail-forward).
- **Sessions.** A lesson has a `session` in `lessons.json` (default 1) and is offered only once the play session has reached it; the session is the save's day (a load keeps it; only a sleep moves it).
  A lesson of a later session also has an English `objective` that names it: the objective area shows it (and the beacon points at the lesson's NPC) while the lesson is unlocked and not begun.
  `--session <n>` starts a run as play session n (`--session 2 --screenshot x.png --frames 120` shows session 2 opening at the camp: `Session 2: go to the village and talk to the mayor to start
  the lesson “Personas”`, with the beacon on the mayor). It only names the session: a lesson that comes `after` another still waits for it, so `--session 4` points at session 3's lesson.
  `--skip-to-session <n>` (V12c, a test aid) starts a new game where a learner who did sessions 1 to n-1 would stand, so session n's own lesson is open ("The next session" below). Since village-plan V10 a lesson may also name the lesson it comes `after`, and is offered only once that one is done: sessions 4 to 10
  (`--session 4` to `--session 10`) unlock `el-pueblo` after `ayer-y-manana`, `numeros-y-pan` after `el-pueblo`, `gente-del-pueblo` after `numeros-y-pan`, `como-es` after `gente-del-pueblo`,
  `ayer-en-el-pueblo` after `como-es`, `manana-en-el-pueblo` after `ayer-en-el-pueblo` and `el-mercado` after `manana-en-el-pueblo` ("The village: sessions 4 to 10" below), so `--session n`
  alone opens no village lesson; `--skip-to-session n` (2 to 10) does. `--lesson-run <id>` starts a lesson whatever came before.
- **Personas** (session 2, the mayor then the shopkeeper, 22 steps since village-plan V10 added its two `review` steps, `autoStart`): él, ella, usted, nosotros, ustedes and ellos of `querer`, `tener`, `necesitar`, `ser`, `estar` and `ir`. The learner
  says what Luna wants, what we need and what we want and answers the shopkeeper's `usted` questions about themself; the other forms are heard (listen steps) and listed once. A step may name its NPC
  (`npc`), and a `do` step may wait for the panel to open on an NPC (`at`): the walk from the mayor to the stall. While such a step waits the objective says `Walk to the stall and talk to the
  shopkeeper`. The mayor's and the shopkeeper's lines are in pools named `personas.*` (CL09: `<lesson>.<name>`; the lesson's `speakers` table gives each pool its NPC's voice; `scripts/lib/host-pools.sh` lists each lesson's `<id>.*` for the content lint).
  `--session 2 --lesson-run personas` runs it with typed answers, walking from the mountain ledge to the mayor and then the stall.
- **The forms a lesson teaches.** `lessons.json` declares them (`verbs`: lemma, person 1 to 3, number sg or pl, tense): the yo and tú of the three verbs (`first-words`) and the third person singular, the
  first and the third person plural of the verbs it uses (`personas`, 12 forms: only those heard, said or named; the conjugation of `ir` waits for session 3). A test checks each is a word the learner meets in the lesson and that the core's morphology knows it; the book's conjugation
  tables (S28) read them.
- **The level a lesson keeps to.** Every lesson declares `level`, `a1` or `a2` (village-plan V08; the six lessons of sessions 1 to 6 are `a1`, the four of sessions 7 to 10 `a2`). The host's `--validate-content` holds the Spanish it
  teaches and says to the bundle's CEFR lists up to that level, its phrases' variants to A2 (the bundle's ceiling), and its tenses to the level's (`fut` only at `a2`); `content/README.md`, "A
  lesson's level", has the rule.
- **Practise again.** A completed lesson's heading on the book's Lessons page has a `Practise again` button (a click, or P with the page open). It closes the book, sets the objective line (`Practise
  again: talk to the guide to start “First words with Luna”`) and the beacon, and the lesson starts from its first step when the learner talks to its NPC. It stays done while it runs again.
  `--book-practise <id>` presses the button in a scripted run (`--lesson-run first-words --book-practise first-words --lesson-run first-words`).
- **The person of the answer's verb.** A step may declare the person and number its answer's verb must have (`person`: `1sg`, `3sg`, `1pl`...; and a `personRetry` line that names the ending).
  The runner reads the finite verb's person and number from the turn's word readings; a mismatch the core did not flag (no subject pronoun, so no `conj.person`: `quieres madera` at `¿Qué quieres?`,
  `quiero fruta` at `¿Qué quiere Luna?`) is a miss, not a success: the step stays, the retry names the ending, and after the step's attempts it moves on (fail-forward). The log's retry line says
  `wrong person: said 2sg, expected 1sg`. A wrong person next to a pronoun (`yo quieres`) stays a slip the core grades. Every verb step of both lessons declares its person.
- **The save** is version 4 (1 to 3 still load): each lesson keeps whether it was ever completed (`everCompleted`; a completed lesson of an older save counts) and the save keeps a replay that was asked for. Since C07 it is version 5 (1 to 4 still load): the objective's steps are keyed `<objective>.<step>` (`camp.wood`), and an older save's keys are mapped on load.

## Yesterday and tomorrow, the tense check (S27, D-game-19)

- **Ayer y mañana** was deleted in Z14 (2026-12-07); its forms are taught in lessons 5, 6, 8 and 10 (`docs/game/curriculum-plan.md` 3.7). The tense check below stays.
- **A value the intent does not see (Z16).** A step may declare `slot` (`qty=15`, `item=madera`: a slot value the core reads from the answer) or `word` (`barato`: a lemma one word of the answer must have, where the reading has no slot for it), with a
  `valueRetry` line (`lesson.<id>.<step>.valueRetry`). An answer with the right intent and another value (`tienes veinte panes` for `tienes quince panes`, `es caro` for `es barato`) is a miss with that retry line, not a use of the phrase; a slot
  the answer lacks is the other value, so use `word` where an answer may leave the slot out (a place said without `a la`). A check item in `game/checks.json` carries the same two fields, graded without a retry line. The validator rejects a `slot` or
  `word` its own phrase's Spanish does not hold.
- **The tense of the answer's verb.** A step may declare `tense` (`pres`, `pret`, `ir-a` or, since V16, `fut`; below) with a `tenseRetry` line, next to S26's `person`. The runner reads the answer's finite verbs from the turn's word readings:
  for `pret` and `pres` one finite verb with that tense is enough; for `ir-a` it looks for a form of `ir` in the present, then `a`, then an infinitive (`voy a comer`; `vamos` is read as an imperative or a present, both count;
  `iba a comer` is a past, V16).
  A mismatch the core did not flag (a bare `como pan` or `comí pan` at `¿Qué vas a comer mañana?`, `voy a comer fruta` at `¿Qué comiste ayer?`) is a miss like a wrong person: the step stays, the retry names the form,
  the log says `wrong tense: said pres, expected ir-a`, and after the attempts the step moves on. Person is judged first. **Correct Spanish is never a miss:** a plan said in the present with a future-time word (`mañana voy al río`, `mañana como pan`; the words are `game/words.json`'s `nearFuture.timeWords`) is credited (the step ends Done, the log says `present for a plan, credited`)
  and the next step opens with a gentle English note naming the form the step practises (`That is right too. Here we practise “voy a ir”: Mañana voy a ir al río.`; the step's `presentNote`). A tense next to a time word is the core's `conj.tense` (M49: `mañana comí pan`,
  `ayer como fruta`, `voy a como pan`): a slip, the step ends. A miss shows none of the core's correction line (its recast would praise the learner's own wrong words).
- **A miss is not a use.** A turn the lesson counts as a miss for the person or the tense is no use of the phrase: it adds no phrase use (so no credit, no support step, no word of the phrase's progress); the
  right answer after it is the phrase's one use.
- **The near future in the conjugation tables.** `lessons.json` declares a taught form as `lemma`, `person`, `number`, `tense`; the tenses are `pres`, `pret`, `ir-a` (the near future) and `fut` (the simple future, A2; a step may
  expect it since V16, below). `ir-a` is a periphrastic form: it has no word of its own, so a form `{ "lemma": "comer", "person": "1", "number": "sg", "tense": "ir-a" }` is `voy a comer`: `ir` in the present for that person and
  number, `a`, then the lemma as the infinitive. The lemma of an `ir-a` form is the verb that follows the `a`. The book's table for a verb (S28) therefore has a column "future (ir a)" whose cells are built from the
  `ir` row of its present column and the verb's infinitive, never typed by hand; `TaughtVerbForm.Text(morphology)` gives the text of any declared form (`voy a comer`, `comí`, `fuiste`). The column and the preterite
  column stay hidden until a lesson declares a form of that tense.

## The simple future at a step (village-plan V16, phase B)

Session 9 ("Mañana en el pueblo", V17) teaches the simple future (`compraré`, `iré`, `hará`) against `ir a`; V16 made the runner and the book ready for it. Its four
answer steps are the bundle's `fut` steps (`TomorrowLessonTests`); `SimpleFutureStepTests` keeps V16's fixture lessons.

- **A `fut` step.** A repeat or answer step may declare `"tense": "fut"`, in an `a2` lesson only (the validator; V08 held a lesson's `verbs` to the same rule). Its answer is a finite
  verb the core reads in the future: the core's tense label is the lexicon's feature `fut`, mood `ind` (`compraré`, `iré`, `hará`), and the runner compares that as it is.
- **Correct Spanish for the future is never a miss.** At a `fut` step the near future (`voy a comprar pan`, `mañana voy a comprar pan`) and a plan in the present with a time word
  (`mañana compro pan`, `la semana que viene compro pan`) are credited: the step ends Done, and the next step opens with the step's `futureNote` (`That is right too. Here we
  practise “compraré”: …`). One note serves both, since it names the form the step practises whichever other form was said; a `fut` step has no `presentNote`. At an `ir-a` step
  the simple future (`mañana compraré pan`, `compraré pan`) is credited with the step's `presentNote`, which names the step's form in the same way, so a learner who has met the
  future in session 9 is not told off at a later `ir a` step. The log says `near future for a plan, credited`, `present for a plan, credited` or `simple future for a plan, credited`.
- **A wrong tense.** A preterite or a present without a time word at a `fut` step (`compré pan`, `compro pan`, `iba a comprar pan`) is the lesson's miss with the step's
  `tenseRetry`, as at the other tense steps. A wrong tense next to a time word is the core's `conj.tense` (`mañana compré pan` expects `voy a comprar`; `ayer compraré pan`
  expects `compré`): a slip, and the step ends.
- **The time words** (`game/words.json`, `nearFuture.timeWords`): `mañana`, `luego`, `después`, `pasado mañana` (V10) and the core's markers of a time noun with `próximo` or
  `que viene` for `semana`, `día`, `mes` and `año` (`próxima semana`, `semana que viene`, ...). A time word of several words is matched as a whole, its words in order, never one
  of them alone (`NearFutureWords.Mark`), and a verb inside one (the `viene` of `la semana que viene`) is not the answer's verb. `luego` and `después` are no markers to the core
  (`después compré pan` is narration, so the lesson judges it); `el día que viene` is left out, since it may be a relative clause (`el día que viene Luz`). Since V17 (after the
  core's M57) `state_action` takes the later markers at either end as phrases of its grammars (`pasado mañana`, `la semana que viene`, `el mes que viene`, `el año que viene`,
  `la próxima semana`, `el próximo día`, `el próximo mes`, `el próximo año`, and the past `la semana pasada` and `el año pasado`), so `la semana que viene compro pan` binds
  `pan`, not `semana`, and `la semana que viene compré pan` is the core's `conj.tense`.
- **The book.** The conjugation tables gain a fourth column, the simple future (`ui.bookColumnFuture`, "future"), after the future (ir a): time runs left to right and the two
  futures stand in the order the lessons teach them. It shows once a lesson teaches a `fut` form of the verb or the learner says one, as the others do, and its counts come from
  the word record like the present's and the past's. Its forms come from the lexicon (the Wiktionary import: `compraré`, `comprarás`, `comprará`, `iré`, `buscaré`, `hará`,
  `tendré`, `trabajará`, `pescará`); the core's regular paradigm builds no simple future, so a verb the import lacks has no `fut` cell. A page too narrow for four columns stacks
  them in blocks (X08).

Before session 9, the fourth column shows for a form the learner says (what the learner says is never hidden):

```bash
# the table of comprar with its four columns: session 8's lessons done, two lines said to the guide, the book open on the verb
DISPLAY=:0 dotnet run --project src/Vocaterra.Game -- --seed 42 --mute --no-autosave --skip-to-session 8 --say "mañana compraré pan" --say "compro pan" --leave \
  --book-verb comprar --screenshot /tmp/v16-book.png --frames 30
# the smallest window at the largest text: one column a block, the future the fourth block (--book-detail scrolls the right page to it)
DISPLAY=:0 dotnet run --project src/Vocaterra.Game -- --seed 42 --mute --no-autosave --size 800x600 --text-scale 150 --skip-to-session 8 --say "mañana compraré pan" \
  --say "compro pan" --leave --book-verb comprar --book-detail 30 --screenshot /tmp/v16-book-small.png --frames 30
```

## The village: sessions 4 to 10 (village-plan phases A and B, D-game-22)

The plan is [docs/game/village-plan.md](village-plan.md): phase A (V01 to V07, V10 to V12, sessions 4 to 6, `a1`) and phase B (V08, V13 to V18, sessions 7
to 10, `a2`). Each lesson uses its verbs in the present, the preterite and the near future, in phase A around an order the learner carries out (the plan, the
doing, the report). Phase B, in a line a lesson:

- **7, "¿Cómo es?"** (León, then the stall and the river, 20 steps): adjectives after their noun and `gustar` in the present and the past; the water order.
- **8, "Ayer en el pueblo"** (the mayor, then Domingo and Mar, 18 steps): the preterite in every person and `tener que`; no order.
- **9, "Mañana en el pueblo"** (Luz, then Domingo and Mar, 14 steps): the simple future against `ir a`; no order.
- **10, "El mercado"** (Luz, then León and the stall, 22 steps): 11 to 20, a total, `más … que`, `poder` and selling; no order. The series ends here.

**The follow-ups** (village-plan V22, V25, V23a, V20, V21 and V21b, on `feature/village-followups`, 2026-11-01 and 02; the core's M65 to M70 beside them). Free
talk takes the lessons' lines: an NPC understands the statements its lessons taught, and a phrase of a lesson that has begun counts as a use at any NPC (V20).
Each NPC answers in its own voice (`¡Qué bien!`, `Sí, es verdad.`, `Está bien.`, in ten pools; the shared feedback lines are in each NPC's voice, V21b).
The stall and the market answer what was said: `quiero madera` at the stall gets «No tengo eso. Tengo agua y pan.» and no bottle, a request for bread gets the
bread, and León answers `¿Cuánto es todo?` in free talk with the unit price (V21, V21b). A verb typed without the accent of its tense (`ayer compre pan`) is understood, and a note under the reply names the accented
form in the correction colour («compré», con tilde: es pasado), in free talk as in a lesson (M70, V21b). The Lessons page opens at the `next:` lesson (V21b). The
name plates show only for the NPC the learner faces and the beacon's NPC, drawn in the world (V22). A load keeps its day, and a sleep is the only thing that
moves it. Two counters: the day (lessons, objectives, the HUD, the book) and the sitting (the spacing rule, the review deck and the session log) (V25).

**The futures.** `Voy a comprar pan.` (from session 3) is a plan already made; `Mañana compraré pan.` (session 9 on) is a promise or a prediction. Either is
credited at the other's step with the step's note ("The simple future at a step" above), and the book's tables show both, the near future before the simple one.
**The market** (session 10) has no order: the learner sells (`offer_item`, the host's `buy`: Luz and Domingo buy wood, León fruit, a coin a piece) and buys
(the host's `sell`: bread from Luz at two coins, apples from León at one), and asks the total of León's table (`¿Cuánto es todo?`). "Selling" below has the rules.

**Counts** (measured from `content/game-v1` at V24, 2026-11-02; after phase B in brackets): 10 lessons, 229 steps (6 `a1` and 4 `a2`; the same); 155 phrase
rows, 74 said, 80 heard and 1 both (the same); 22 catalogue nouns (22); 20 verbs in the lessons' tables (20); 30 intents (29: `ask_how` came with V21) and 70
prompts (70); speech lines in two files each, in `speech/<speaker>/` and `speech/cards/` since V28 (541 lines in 1 082 files at V28; the count of the day is the "To hear" line of [speech-checklist.md](speech-checklist.md)); 87 check items, 43 heard and 44 said (the same). The
battery by play session: 31 items in sessions 1 to 3 (the pilot's), then 39, 47, 55, 63, 71, 79 and 87 in sessions 4 to 10 (eight a lesson; the same).


- **The people.** Seven NPCs for the lessons (the innkeeper Rosa, `Posadera`, joined the roster after them in Y06 with no lesson: she offers the inn's free room, `pf_dora`, provisional), in the order of `game/npcs.json`: the guide Luna, the shopkeeper (`Tendero`), the mayor Tomás (`Alcalde` since Y11: the mayor, who gives the stake and sells the plot from day 2), the fisher Mar (`Pescador`),
  the baker Luz (`Panadera`), the smith Domingo (`Herrero`) and the farmer León (`Granjero`). An NPC is data alone (`game/npcs/<id>.json`, schema 2, V01: its
  prompts by state, its opening, its voice, its key words; `content/README.md`, "Adding an NPC"). The four new voices are provisional (D-game-22 (d): the
  fisher `em_santa` at 0.9, the baker `if_sara`, the smith `im_nicola`, the farmer `pm_santa`; `docs/game/speech-checklist.md`; the voice trial is in git history).
- **Directions** (V02). The fisher and the mayor point the beacon at the place the learner names (`¿Dónde está la panadería?`: the scene's labels, then a
  catalogue noun; any other word is "No sé dónde está."); every answer logs `place_asked` and the arrival at the arrow logs `beacon_reached`.
- **Coins, apples and the axe** (V03, V05): `moneda`, `manzana` and `hacha` are items with their icons and held sprites; the axe fells a trunk in a quarter of
  the time. An **order** is an objective shown and counted from its play session, delivered by walking up with the goods: the panel opens, the goods go, the
  NPC thanks and pays, and `order_delivered` is logged. `fruit-for-mar` (session 4: three fruits for two coins), `oven-wood` (session 5: five wood for four
  coins) and `axe-handle` (session 6: two wood and two coins for the axe). The baker sells bread at two coins a loaf (`Quiero dos panes, por favor.` buys
  two, and any number said as many, with no cap since V19; with too few coins nothing changes hands and she says `Necesitas más monedas.`, with no room in the bag
  `Tu bolsa está llena.`, and asked for none, `quiero cero panes`, she asks how many), and the stall says its price. `quiero cero panes` still credits the
  phrase `quiero-dos-panes` though nothing changes hands: the Spanish was right and practised the pattern (V20, handover 9.3 D (f)).
- **El pueblo** (session 4, after `ayer-y-manana`, the fisher at the bridge, 24 steps): `¿Dónde está…?`, `¿Está lejos?`, `¿Hay un pozo…?`, and the walk itself in
  three times (`Voy a la panadería.`, `Voy a comprar pan.`, back at the bridge `Sí, fui a la panadería.`): the arrow to the bakery and the smithy, the
  mayor at the signpost, then back to the fisher, who asks for fruit (`fruit-for-mar`).
- **Números y pan** (session 5, after `el-pueblo`, the baker then the stall, 23 steps): the numbers to ten, plurals, `¿Cuánto cuesta?`, `Quiero dos panes, por
  favor.`, and the oven order in three times (`Voy a buscar madera.`, `Tengo cuatro monedas.`, `Compré dos panes.`: the regular `-ar` preterite).
- **Gente del pueblo** (session 6, after `numeros-y-pan`, the mayor, the smith and the farmer, 28 steps): `¿Cómo te llamas?`, `¿Qué haces?`, `Es el herrero.`,
  `Vivo en el campamento.`, and the smith in the third person in three times (`Domingo trabaja en la herrería.`, `Va a hacer un hacha.`, `Domingo hizo un
  hacha.`) around the axe order.
- **¿Cómo es?** (session 7, after `gente-del-pueblo`, the farmer then the stall on the way to the river and back, 20 steps; the first `a2` lesson, phase B):
  `La manzana es roja.`, `Es grande.` (an adjective after its noun, agreeing with it), `Sí, me gusta el pan.`, `Sí, me gustan las manzanas.`, `Quiero tres
  manzanas rojas.` (one coin an apple: with no coins the farmer says `Necesitas más monedas.`), and the water order in three times (`Voy a buscar agua.`, the walk
  to the river, `Sí, fui al río.`) with `gustar` in the past (`Sí, me gustó el pan de Luz.`). The order gives three apples for a bottle of water; it names its
  lesson, so a learner who carries the bottle filled in session 1 says the plan and goes to the river before the farmer takes it.
- **Ayer en el pueblo** (session 8, after `como-es`, the mayor, the smith and the fisher, 18 steps, `a2`; V14): the preterite in every person and `tener que`
  (`state_obligation`). The mayor tells the day before and the learner retells it in the third person (`Luz hizo pan.`, `Mar pescó en el río.`) and the
  first plural (`Fuimos al río.`, true: session 7's walk ended on Mar's bank); at the smithy the third plural (`Ellos comieron pan.`) and `Tengo que ir al
  río.`; at the river Mar's sale retold (`Luz compró pescado.`). No order and no sale: a learner arrives with no coins, three apples, two loaves and the axe,
  and leaves with them. The listener's name is taken out of a line before the core reads it, at its start, after any greeting or at its end (`Luz, quiero
  pan`, `buenos días Luz, quiero pan` since V19; `Vocative.cs`).
- **Mañana en el pueblo** (session 9, after `ayer-en-el-pueblo`, the baker, the smith and the fisher, 14 steps, `a2`; V17): the simple future, the second way to say
  tomorrow after `voy a`, with an explain step on when each is used (a plan the learner already has, `Voy a comprar pan.`; a promise or a prediction, `Mañana compraré
  pan.`): `Mañana compraré pan.` to Luz (her `Mañana tendré pan fresco.`), `Buscaré madera para Luz.` and `Iré al río.` to Domingo (who says Mar `pescará`), then the
  walk to the river, where Mar tells the day of tomorrow (`Mañana Luz hará pan. Domingo trabajará en la herrería. Y yo pescaré en el río.`) and the learner retells
  `Luz hará pan.`. No order and no sale. Every answer step is `tense: fut`, so `mañana voy a comprar pan` is credited with the step's note. The baker's open
  prompt takes a plan since V17 (`mañana voy a comprar pan`, answered `¡Muy bien!`); the fisher's does not, since his directions take `busco` with any noun.
- **El mercado** (session 10, after `manana-en-el-pueblo`, the baker, the farmer and the stall, 22 steps, `a2`; V15, the last lesson): market day. Luz counts
  to twenty (`Tienes veinte panes.`) and buys the learner's wood (`Quiero vender madera.`, the trees, then `Vendo madera.`: a coin a piece); León shows his fifteen
  apples (`¿Cuánto es todo?`, `Quince manzanas, quince monedas.`, `Es muy caro.`, `La manzana es más barata que el pan.`, `¿Puedo pagar con fruta?`: coins only,
  but he buys fruit; `Mañana venderé fruta.`, a `fut` step) and sells three apples for the wood's coins; the stall hears the report (`Compré tres manzanas.`).
  A learner arrives with no coins and leaves with none, six apples, two loaves and the axe. No order: the sale and the purchase are the session's exchange.
  Afterwards the Lessons page says every lesson is done.
- **Selling** (V15): `vendo madera`, `quiero vender madera` (and `tengo madera para usted`) are the intent `offer_item`, which the host answers with `buy`
  (`content/README.md`, "What a host event does"): Luz and Domingo buy wood, León fruit, a coin a piece, every piece the bag holds (or the number said, with no
  cap), as often as the learner brings some. None in the bag: `No tienes madera.`; another item, or a thing that is no item (`vendo piedra`, V19): `No, gracias.
  Solo compro madera.`; none offered (`vendo cero bloques de madera`): `¿Cuántos bloques de madera me vendes?`; no room in the bag for the coins: `Tu bolsa está
  llena.`. A purchase is answered alike (`quiero casa` at the bakery: `Solo vendo pan.`). In every miss nothing changes hands and the NPC says no success line
  (`NpcEffect.ExchangeMiss`, asked on the NPC's worker and again of the bag itself). A sale is the present only: `vendí madera` and `venderé madera` are
  statements (`state_action`) and sell nothing. A greeting before another request is answered as the request (`hola, quiero dos panes` buys the bread;
  `Greeting.cs`, as `Vocative.cs` takes the listener's name out): the core reads one intent per line, so the game reads the line and then its rest. The typed and
  spoken paths and the host's `--transcript` read a line in one place, `LineReading.cs` (V19).
- **Runs.** `--session 4 --lesson-run el-pueblo`, `--session 5 --lesson-run numeros-y-pan` and `--session 6 --lesson-run gente-del-pueblo` run them with typed
  answers, `--skip-to-session 7 --lesson-run como-es` the farmer's, `--skip-to-session 8 --lesson-run ayer-en-el-pueblo` the mayor's, and `--skip-to-session 9
  --lesson-run manana-en-el-pueblo` and `--skip-to-session 10 --lesson-run el-mercado` the baker's. The scripted runs r18 (the bakery purchase), r19 (asking the
  way), r22 (the market: wood sold, bread bought, the total) and r23 (the future in free talk and the book's future column) cover them
  (`docs/game/scripted-runs.md`). To play a village lesson by hand, `--skip-to-session n` (4 to 10) starts at it with the sessions before counted as done ("The
  next session: sleep at the fire" below; r21); from `--skip-to-session 7` a sleep at the fire after each lesson plays 7 to 10 in one sitting (V09).

```bash
# session 5: five trunks from the orchard, the oven order delivered at the baker (four coins), two loaves bought (r18 of the scripted runs);
# the inventory at the end holds the book and two loaves
dotnet run --project src/Vocaterra.Game -- --seed 42 --mute --session 5 --teleport 309,216 --interact 311,38,214 --interact 311,39,214 --interact 311,40,214 \
  --interact 311,38,218 --interact 311,39,218 --talk baker --shot /tmp/v09-paid.png --say "quiero dos panes, por favor" --leave --inventory \
  --screenshot /tmp/v09-bakery.png --frames 30
# session 1: the fisher asked the way to the bakery, the arrow, the walk to its door (beacon_reached), the bakery and the baker (r19)
dotnet run --project src/Vocaterra.Game -- --seed 42 --mute --teleport 236,206 --talk fisher --say "¿dónde está la panadería?" --shot /tmp/v09-arrow.png \
  --walk-to 282,206 --walk-to 282,212 --look 0,4 --screenshot /tmp/v09-bakery-door.png --frames 60
# session 4: the fisher's lesson with typed answers, from the mountain ledge
dotnet run --project src/Vocaterra.Game -- --seed 42 --mute --session 4 --lesson-run el-pueblo --screenshot /tmp/v10-el-pueblo.png --frames 30
```

**The learner's route through phase B** (V09, played on 2026-11-01): from `--skip-to-session 7`, each lesson with typed answers, free talk with each of its
NPCs, then a sleep at the fire. Each session opens on its lesson: the objective names it and its NPC (`Session 8: go to the square and talk to the mayor to
start the lesson “Ayer en el pueblo”`), the beacon points at the NPC and the morning toast shows; the Lessons page names the NPC under the lesson (`next: talk
to Aldeano` in session 8, `BookPagesTests`), far down its 192 lines. The four lessons ran to their ends (como-es 18 steps done, ayer-en-el-pueblo 17,
manana-en-el-pueblo 13, el-mercado 20; the rest were reviews with nothing due, and in the market the wood and the apples, which a scripted run cannot fetch:
the beacon's tree is out of `--interact`'s reach, where a learner cuts any trunk). After session 10 the objective says every lesson is done and the Lessons
page that the series ends. Of phase B's 27 said lines, 18 are understood in free talk by the NPC who taught them (all of León's; Domingo's `Ellos comieron
pan.` and futures; Luz's `Mañana compraré pan.` and the sale) and 9 are not, since the open prompt does not take the intent (`Es grande.` and `Compré tres
manzanas.` at the stall, the mayor's three, `Tengo que ir al río.` at Domingo, `Luz compró pescado.` and `Luz hará pan.` at Mar, `Tienes veinte panes.` at
Luz); the route tried 15 of them, each as the prompts predict. One bug was found and fixed: a skipped game left the shopkeeper as if never met, so in session
7 his key words stood alone again and his next visit handed over a second bottle as a fail-forward, logging a use of `pedir-agua` the learner never made
(`SessionSkip`, `SessionSkipTests`). The rest is in the list below.

**The learner's route through sessions 4 to 10** (V24, 2026-11-02, from a new world, typed answers). The route ran in four runs, since a run stops at 18 000
ticks (the open points below): sessions 4 to 7 and 7 to 9 by a sleep at the fire each time, session 10 from `--skip-to-session 10`. Each lesson ran with
`--lesson-run`, and free talk once with each of the lesson's NPCs: a line the lesson taught and one it did not.

- **At each session's start** the objective names the lesson and its NPC, and the beacon points at that NPC. Session 4: «walk down the road to the bridge and
  talk to Mar, the fisher, to start the lesson “El pueblo”», the beacon 126 blocks off. Session 9: «go to the bakery and talk to Luz the baker to start the
  lesson “Mañana en el pueblo”», and the Lessons page opens at `next: talk to Luz` (lines 158 to 186 of 192). Every sleep moved the session (4 to 5 to 6 to
  7 to 8 to 9 to 10).
- **The lessons** ran to their ends: el-pueblo 22 steps done and 2 skipped, numeros-y-pan 19 and 4, gente-del-pueblo 25 and 3, como-es 18 and 2,
  ayer-en-el-pueblo 17 and 1, manana-en-el-pueblo 13 and 1, el-mercado 18 and 4. A skipped step is one with nothing to walk to (the bag held the wood, the
  apples or the bread already, V23a) or one the scripted walk could not reach (a tree out of `--interact`'s reach).
- **Free talk, taught lines:** 11 of 11 were understood by the NPC who taught them (`Voy a la panadería.`, `Tengo cuatro monedas.`, `Es el herrero.`,
  `Vivo en el campamento.`, `La manzana es roja.`, `Luz hizo pan.`, `Ellos comieron pan.`, `Mañana compraré pan.`, `Luz hará pan.`, `Tienes veinte panes.`,
  `¿Cuánto es todo?`).
- **Free talk, untaught lines:** 6 of 11 were understood and 5 were not. `Hoy hace sol.` is understood at the mayor, the smith and the fisher, `Hace calor.`
  at Luz and `Hoy compro fruta.` at Luz; `Me gusta el río.` gets «No te entendí» at the mayor and at the smith, `Tengo un hacha.` at León (twice),
  `Tengo dos manzanas.` at Mar. A true sentence of a kind the NPC takes is understood whether or not it was taught; the rest is not.
- **Free talk, the weather question (E07):** «¿Qué tiempo hace?» (`ask_weather`) is answered by every NPC with the weather the world has, not V29's fixed
  «Hoy hace sol.»: «Hoy hace sol.» in sunny weather by day, «Hace buen tiempo.» on a clear night, «Hoy está nublado.» and «Hoy llueve.» (the line follows the
  weather kind's `say` key, `game/weather.json`; the pool is the NPC's `<npc>_<key>`). The learner's own statement (`hace sol`, `llueve`) is answered as V29 made
  it (echoed or «¡Sí!»), whatever the weather: the NPC does not yet agree or disagree.
- **What a learner would find wrong or stuck:** nothing blocks the route. Two things are not right. A request the stall or Luz cannot fill is refused
  correctly (`Quiero dos manzanas.` at Luz: «Solo vendo pan.»), but the book logs it as a use of `quiero-dos-panes` (the noun `manzana`); and an untaught line
  gets «No te entendí» and then «¿Cómo?» at the same NPC, two replies for one line. No game
  change was made in this milestone: none of these had a one-line fix that a test would pin.

The open points after the follow-ups (V24, 2026-11-02) are in [village-plan.md](village-plan.md) section 5.

## The next session: sleep at the fire (V12c)

A play session used to advance only on a quit and a `--load`, which nothing in the game said. Now the player sleeps in a bed at the inn or at a lit fire (Luna's, since Y08), and the next session begins
in the same run.

- **Where.** The closing card of session 1 (the ending, S17) offers it: `Enter: sleep until morning and start session 2`, over its `Esc: keep looking around`. And
  a bed with a room, or a lit fire (Luna's, `firering`; the mountain's ring is gone since Y08), offers it whenever the session's work is done, the same moment the objective says to sleep (or that every
  lesson is done): standing within five blocks of it, the HUD's hint under the crosshair says `E: sleep until morning (session 3)` and **E** sleeps (E keeps
  talking to an NPC under the crosshair and opening the workbench first). On waking in a session whose lesson is left the fire offers nothing, so no sleep skips it. An open panel, a screen,
  a check, a recording or a lesson step that waits comes first: no prompt then. Every lesson starts by itself, so a lesson begun in the run stays engaged when its
  panel closes and holds the sleep back until it is done. A playtest plays one session per run (its post-check follows the ending) and offers no sleep.
- **A sleep is exactly a load** (`SaveGame.Sleep`). The game captures its own save and restores it into the running session as the next play session: what a save
  does not keep is cleared first (the review question, the second tries, the warm-up, which the new session offers again, the panel's support, the buttons' English
  counts, the word cards not yet shown), every part of the save is put back as a load puts it back, the session number goes up by one (which lifts the spacing gaps of
  D-game-6), and `BeginPlaySession` names the new session's lesson and points the beacon at its NPC. The stored time does not move, as a load adds none ("Time
  rule" above). A lesson under way stays at its step, not engaged, and takes up again when the learner talks to its NPC, as after a load. `SleepTests` holds the
  invariant: the save written after a sleep equals the save written after a save and a load of the same state (no field differs), and so does what the player
  meets next (the objective, the beacon, the lesson, the warm-up). Since V12c the guide's greeting on the way back reads her saved offer flag, so after a load or a
  sleep she does not greet the player again for an offer made.
- **The session log and the autosave do what a quit and a load into the same folder do.** The log writes the old session's `session_end` and the new session's
  `session_start` (no mic check, no check battery; a `slept` world event is the new session's first, `session 1 to 2`), and the `session_end` counts only its own
  session's events. The autosave writes the session as it ends (`autosave: ... written at sleep`, with no toast), so a load of the autosave starts the session the
  sleep starts; then its policy starts again from the sleep's tick, as a load's run starts it. The folder and the files stay the run's. The console says
  `sleep: ...: session 1 ends at the inn, session 2 begins (tick, stored time, world digest)` (`at the inn` for the inn's bed, `at the fire` for Luna's fire, `at your camp` for the camp's bedroll or ring) and a toast says `Good morning: session 2 begins`.
- **What the objective says next.** Once the session's work is done (session 1: its ending; from session 2: no lesson under way and every unlocked lesson done), the
  line says `Session complete: go to bed to start session 2`, and when the work ends away from the fire (a lesson completed in the village) the beacon
  goes to the bed. When no later session has a lesson (after session 10, the last) it says `Every lesson so far is done: practise any of them again in the book (J), or
  talk to the people of the village`; the fire still lets the player sleep, which lifts the spacing gaps. From session 2, while a lesson is under way or left, it
  says `Next: talk to the mayor for the lesson “Personas”`. These lines come after a lesson's own line, a replay, a review and a new lesson, and over an order,
  as the new lesson's line does, except that an open order keeps its own line rather than `Every lesson so far is done`.
- **`--sleep`** is a script step: it closes the panels and sleeps as the player's E at a sleep place would, at the place the player stands at or, away from every place,
  wherever the player stands (a script needs no walk; the console says `wherever the player stood` and no last place is recorded); refused with a console line at the inn's bed before the room is given, when a
  lesson step waits or the run is a playtest. The scripted run r20-sleep reaches session 1's ending the short way (the camp, the shopkeeper's bottle on a second visit, the river by
  `--teleport`, Rosa's room, the walk to the bed), shows the card, sleeps, and shows session 2's objective, the beacon on the mayor (no prompt: Personas is left) and the book's Lessons page;
  r40-inn plays the same day as a player does (the walk to the river and the inn on foot), r30 sleeps at Luna's fire instead.

**`--skip-to-session <n>`** (a test aid, `SessionSkip`): a new game starts as play session n (from 2 to the last session that has a lesson, 10) where a learner
who played sessions 1 to n-1 and did everything would stand, built from the data alone (the lessons' `session` and `after`, the objectives, the orders and the NPCs'
host events), so a later session needs no code. Every lesson of an earlier session is completed in its own session (its steps recorded as skipped: the learner
took none); session 1's ending is reached (the camp's steps counted, lodging given at the inn, as Rosa's grant raises it (Y07: the bed is usable), and the camp's bottle of water in the bag: the
shopkeeper gave it, the river filled it, and nothing in the game empties it, V13; and the shopkeeper counts it as given and his key words as taught, so a
later visit is not a first one, V09); each earlier order is delivered by the NPC's own `<npc>.delivered` thanks (what
the bag lacks of its goods brought, the coins it asks for paid from the bag, since only an NPC gives coins, its reward paid); and each earlier lesson's purchases are
made (a `do` step waiting for an NPC that sells, as many as the lesson's request names: the two loaves of `numeros-y-pan`). So the coins and the items follow
village-plan 3.4: none at session 4, two coins at 5, two coins and two loaves at 6 (the axe order's two coins), no coins, two loaves and the axe at 7 (the farmer's
apples are the water order's). What the world gives (wood, fruit) is not carried over: the next lesson and order point at it. No
practice is faked: no turn is taken and the word and phrase records stay a new game's. The objective and the beacon then name session n's lesson and its NPC, as
after a load. The console says `session: skipped to play session 4 (sessions 1 to 3 counted as done; test aid)`, the session log has the same line (the world event
`session_skipped`) and `skipped_to` on its `session_start`, and the save carries `skippedTo` (left out of every other save), so no log or save made with it passes
for a learner's. It refuses `--load`, `--session` and `--playtest`.

```bash
# the short way to session 1's ending, the card's sleep, session 2's objective and beacon, the Lessons page (r20-sleep)
dotnet run --project src/Vocaterra.Game -- --seed 42 --mute --walk-to 172,187 --interact 170,43,189 --interact 169,43,185 --walk-to 173,183 --interact 171,43,181 \
  --walk-to 155,187 --interact 153,42,186 --interact 153,43,186 --interact 153,44,186 --interact 153,45,186 --interact 153,41,189 --walk-to 177,185 --craft antorcha \
  --walk-to 174,185 --place antorcha@175,44,187 --teleport 283,211 --talk shopkeeper --wait 3 --leave --talk shopkeeper --leave --teleport 234,222 --interact 233,34,222 \
  --teleport 153,109 --look 330,-12 --place antorcha@153,74,105 --wait 1 --shot /tmp/v12c-ending.png --sleep --look 129,-20 --wait 2 --shot /tmp/v12c-session2.png \
  --book-page lessons --screenshot /tmp/v12c-lessons.png --frames 30
# session 4 at once: the fisher's lesson named and pointed at, the earlier sessions counted as done (r21-skip)
dotnet run --project src/Vocaterra.Game -- --seed 42 --mute --skip-to-session 4 --wait 1 --shot /tmp/v12c-skip.png --book-page lessons --screenshot /tmp/v12c-skip-book.png --frames 30
```

## Day two offers land (Y09 to Y12)

From play session 2 the tracker shows a second checklist, **Mi terreno** (`objectives/my-land.json`: `estaca`, `terreno`, `campamento`, `fuego`). It is a checklist, not a lesson: it never holds sleep back and does not end a session, and no lesson step waits for it. The mayor, Tomás, the mayor of `game/npcs.json`, runs it with his own agent states:

- **The stake.** While the player holds no stake and owns no plot he opens a talk with the offer of the stake (`offer_stake`, the state `offering_stake`; «sí» gives it, `mayor.give_stake`), and a request answers the same (`Quiero una estaca, por favor.`). At the purchase he keeps the stake (Y15), and once the land is owned he gives no second one.
  The stake (`estaca`) is used with the right click on the ground: it marks the pending plot round that column, an outline in amber (broken rail) with `Plot 10 × 10 · price 10 coins`; in the village, on a road or at Luna's camp it is refused with a line saying why
  (`land.json`'s protected regions; `Protected, Village` on the console).
- **The plot.** Once a plot is marked he offers it (`offer_plot`, `offering_plot`: «El terreno cuesta diez monedas. ¿Lo quieres?»); `Quiero un terreno, por favor.` or «sí» buys it. With fewer than ten coins the miss is `cant_pay`
  («Necesitas diez monedas. Vende madera a Luz.», nothing changes and the pending plot stays); with enough, the coins go out, the camp kit (`equipo`) comes in and `plot_bought` is raised in one step (`mayor.buy_plot`). The owned plot shows its outline in white with a green flag at each corner (`Your land`).
  Coins come from the village's orders and the market (the smith buys wood) or, for a run, `--give moneda`.
- **The camp.** The kit's right click on the owned ground sets up a camp (`campamento`), a torch on its ring lights the fire (`fuego`), and a night at the bedroll or the lit ring ends the session "at your camp". Holding the gather button on the camp packs it back into the kit.

There is no lesson for any of it: the words (`estaca`, `terreno`, `campamento`, `fuego`, `equipo`) are word cards shown the first time the item or the step arrives, and the mayor's lines are data (`agents/mayor.json`, pools `villager_land_*`). One plot and one camp per player (settlement-plan).

## Lesson 4, «En la tienda» (Z07, D-game-38 phase 2)

`en-la-tienda` (the shopkeeper Pablo, `after: tengo-y-necesito`, session 2, level a1) is the first village lesson of the rebuilt series;
its steps and metrics are in [the curriculum plan](curriculum-plan.md) 3.7 ("Lesson 4 as built"). The `do` step `s4-ask` waits for
`item_given` at the shopkeeper; «Quiero comprar pan», «Quiero pan, por favor» and «Necesito pan» all read `request_item {pan}`. The
same-day replay is covered by `GiftRequired`: the loaf is given while the step waits and not counted twice; outside the lesson a second
loaf is refused («Hoy no tengo más pan.»). The stall's free-talk prompt `shopkeeper.need` does not allow `deny` (it made «no quiero comprar
pan» unknown). The book's order is now `first-words`, `first-class`, `tengo-y-necesito`, `en-la-tienda`, `el-pueblo`, `numeros-y-pan`,
`gente-del-pueblo`, `personas`, `como-es`, `ayer-y-manana` (kept until Z12 folds it and Z14 deletes it), `ayer-en-el-pueblo`,
`manana-en-el-pueblo`, `el-mercado`, `en-la-panaderia`; `requiredLessons` gains `en-la-tienda`.

## Lesson 5, «El pueblo» (Z08, D-game-38 phase 2)

`el-pueblo` (the fisher Mar, `after: en-la-tienda`, session 4, level a1) replaces the old 24-step walk with 12 steps at Mar's bridge; its
steps and metrics are in [the curriculum plan](curriculum-plan.md) 3.7 ("Lesson 5 as built"). The fisher's order `fruit-for-mar` is given
inside the lesson (`lesson: el-pueblo`, `lessonStep: r4-order`): when the order is already taken or delivered, advancing into `r4-order`
skips it (outcome Skipped, «order known»; `GuideSession.OrderOfStepKnown`, overridden in `VoxelSession`); a resume or a load does not skip.
An objective with a `lessonStep` no longer needs a delivery `do` step. `r6-where` sets the beacon to the bakery. Known: when the order was
delivered before the lesson, `r5-thanks` («¡Gracias! Hay fruta en el campamento de Luna.») still plays.

## Lesson 6, «Números y pan» (Z09, D-game-38 phase 2)

`numeros-y-pan` (the baker Luz, `after: el-pueblo`, session 5, level a1) replaces the old 23-step lesson with 16 steps at the bakery; its
steps and metrics are in [the curriculum plan](curriculum-plan.md) 3.7 ("Lesson 6 as built"). The oven order `oven-wood` is given inside
the lesson (`lessonStep: b7-order`) as Z08's fruit order is: skipped when advancing if already taken or delivered, not on resume or load;
a «no» there leaves the order as it was and the class asks again. The step waiting for the wood is not done while the bag holds fewer than
five. `b6-help` carries `lemma: poder` and `b8-plan` `lemma: ir`, and each refuses the other's verb. The `poder buscar` grammar in
`intents.json` takes «sí» but no article, so «puedo buscar el río» still reads as `ask_directions` (core `SpineReadingsTests`). Known: at
`b4-two`, «Quiero dos panes» with fewer than four coins draws Luz's «Necesitas más monedas.» before `b5-coins` asks about the coins; Luz's
bake offer «¿Quieres hacer pan?» shows before the class's first line (older than Z09).

## Lesson 7, «Gente del pueblo» (Z10, D-game-38 phase 2)

`gente-del-pueblo` (the mayor, then Domingo; `after: numeros-y-pan`, session 5, level a1) replaces the old 28-step lesson with 17
steps; its steps and metrics are in [the curriculum plan](curriculum-plan.md) 3.7 ("Lesson 7 as built"). The axe order `axe-handle` is
given inside the lesson (`lessonStep: g5-order`, session 5) with Z08's cases; Domingo may still offer it in free talk before the class
(the class is offered at the mayor), and then `g5-order` is skipped. `g3-what` expects the third person (`person`), so «quiero madera»
or «Domingo quieres madera» there is retried.

**`holdShop` (Z10).** An `answer` step flag: the learner's line is the step's answer, not a purchase, so the shop's miss answers
(«Necesitas más monedas.») are not said. Set on lesson 6's `b4-two` and lesson 7's `g5-want`. It is opt-in because `como-es` `c3-want` and
`el-mercado` `k2-sell` teach the miss answer.

**Since Z10b:** a step with `holdShop` makes no sale or purchase from the line and says no shop answer; the line is only the step's
answer (the held NPC's Sell and Buy events are dropped in `NpcService`). Lesson 7's build steps are `g1-name`, `g3-what`, `g4-nice` and
`g5-plan`; `g4-name` and `g5-want` show their Spanish (met for the first time). No `build: true` step of any lesson may print its Spanish
answer in its English cue (`LessonBookTests`). Inside `b7-order` and `g5-order` the order is given when the step begins, and a «no» there
retries the step with the order kept; only a «no» to the NPC's free-talk offer puts the order off. Checks now grade the negation (read
from the check's phrase, as `negationRetry`) and an optional `lemma` per item (16 items), with the code shared with the lesson runner
(`AnswerReadings`); person and tense are not checked yet.

**The class before an offer (Z10).** An NPC at whom a class is offered does not make its bake offer at that talk; the class's first line
comes first and the offer comes back in a later talk. Nor is it made while a replay of that NPC's class owns the talk (Z10b).

**`session` is read by more than the Lessons page:** `SessionSkip` (`--skip-to-session`), the runner's order and `LessonWait`, and
`CheckBank.AskedIn` (the check battery's pilot sessions). Moving `el-pueblo` to session 3 put its 7 items into the pilot battery (32 to
39 items).

## Lessons 8 and 9, «Personas» and «¿Cómo es?» (Z11, D-game-38 phase 2)

`personas` (the mayor, then Pablo; session 6, level a1, 13 steps) teaches the nosotros forms of the spine («Queremos», «Tenemos»,
«Necesitamos», `person` checked) and «¿Hay pan?» at the stall; `como-es` (León; session 7, level a2, 15 steps) teaches «me gusta» with a
noun and «mucho», and adjectives («rojas y grandes»). Their steps and metrics are in [the curriculum plan](curriculum-plan.md) 3.7
("Lessons 8 and 9 as built"). Lesson 9 gives the `water-for-plants` order inside the lesson (`lessonStep: c4-plan`).

**`meeting` (Z11).** A step flag, `first` or `again`: the step runs only on a first meeting with its NPC, or only after one, so a lesson
can open with «¿Cómo te llamas?» for a stranger and «¿Qué tal?» for a friend (`como-es` `c1`).

**Z11b (2026-12-07).** `como-es` no longer has its own «thanks» step: `c5-thanks` (a model step that said «¡Gracias! Toma tres manzanas.» again after the delivery) is gone, so the delivery's reply is the only one; the lesson is 14 steps. The Lessons page's «meet León first» is true and kept: the class opens on the first talk with León (that talk marks him met), as `el-pueblo` opens on Mar's. Lesson 6's review `b1-how` asks `voy-a-comprar-pan` on time at session 4: it was credited at El pueblo's `r10-plan` in session 3, and the sitting change makes it due with no gap.

**Lesson 10 `ayer` (Z12, 2026-12-07).** The villager, a2, session 8, 11 steps (7 said); five new items ayer, compré, comí, fui, tuve; the past said in the first person, each answer with `person: 1sg` and `tense: pret`; «tuve» is said in «tuve que ir» (the owner, 2026-12-07) and «quería», «tenía» are heard only. A present without a time word is a lesson miss with the tense retry; with «ayer» the core flags `conj.tense` (a slip) and the step goes on. The step's tense check reads the first verb only. A lesson id may be an ordinary Spanish word: `NoLessonIdsInSourceTests` exempts «ayer» in the Spanish pack.

**Lessons 11 and 12 (Z13, 2026-12-07).** «Ayer en el pueblo» (`ayer-en-el-pueblo`, villager, smith, fisher, session 9): the village's yesterday in the third person and «nosotros» (hizo, fue, fuimos, comieron, compró), each fact heard from an NPC before the learner retells it with another person; checks `person` and `tense: pret`. «Mañana en el pueblo» (`manana-en-el-pueblo`, baker, smith, fisher, session 10): the one-word future (compraré, buscaré, iré, haré) next to «voy a»; each answer `person: 1sg, tense: fut`; «voy a» and a present with a time word are credited with the `futureNote`. (Lesson 10 counts 8 new items by `LessonMetrics`, not five; the owner allowed them.)

**Lesson 13 and the book's end (Z14, 2026-12-07).** «El mercado» (`el-mercado`, the baker, the farmer and the shopkeeper, session 11,
19 steps, 5 new items: quince, veinte, vender, caro, barato): counts to 15 and 20 («Tienes quince panes»), a real sale of wood («Quiero
vender madera»), a real purchase of an apple after «Es barato», and «¿Cuánto cuesta?» / «Es caro» at Pablo's coat; the recap greets the
player by name. `--skip-to-session 11 --lesson-run el-mercado` runs it (about 7 to 9 minutes). `ayer-y-manana` is deleted;
`requiredLessons` lists lessons 1 to 13 and the pass opens after them; `en-la-panaderia` (the bakery class) is optional. Lesson 10
`ayer` gained `y2-more` («Compré agua.», 12 steps).

## The person retry in a two-clause line (Z07b)

Since core M105 flags a second-person verb beside a first-person clause as `conj.person`, `LessonRunner.WrongPerson` counts such an error
as a person miss at a 1sg step when the line holds no pronoun, and shows the step's `personRetry` (lesson 4 `s3-buy`, lesson 5
`r2-seek`); a flagged pronoun line («yo quieres …») stays the core's slip.

Z07c: a step with `person` judges the person of every finite verb itself, so the outcome does not depend on the core flagging
`conj.person` (M105 did; M107 stops). All finite verbs must have the step's person; the first that differs is the "said" person and the
step shows `personRetry`. Not judged: a verb in a clause the player typed with a closing `?` when another verb stands outside a question (a
line that is only a question is judged whole; the game reads the marks from the raw line, and a spoken line has none); a line the core
owns (any other `conj.*`, or a `conj.person` that is not a second-person verb with no pronoun before it at a 1sg step: «yo quieres», «él
trabajo», «te llama»); and at a step whose own phrase has a verb of another person, one verb of the wanted person is enough (only
`gente-del-pueblo` `g6-works`, whose variant «trabaja en la herrería» reads as a 2sg imperative).

## The player's name and build steps (Z02, D-game-38)

A `repeat` or `answer` step may carry `"build": true` (schema; a load error on other step types). While a build repeat step waits, the
strip shows its English text and none of the phrase's Spanish, and the support card stays down; H shows the Spanish, and so does a turn
that did not work. Grading, retries, fail-forward and review spacing are unchanged; an answer step still shows its NPC line. Because the
card stays down, a build step's phrase use counts as unaided unless help is pressed. `{player}` in a locale string (lesson text,
translation, help, retry, recap, objective) is the player's name. A phrase's Spanish in `phrases.json` may carry it too (`Me llamo
{player}.`): the sheet holds it filled for the world's player (`GameData.ForPlayer`), the strip, book and summary show it filled, such a
phrase is never recorded (`NamesPlayer`), and the core never sees the placeholder, since grading uses what the player said. The validator
accepts `{player}` in any locale string. Lesson turns go through `Greeting.Rest` as NPC turns do, so a step whose phrase joins a greeting
and a name («Hola, me llamo {player}.», intent `ask_name`) credits `hola me llamo ana` and gives a bare `hola` the retry.

**The name to the recognizer (Z02b).** At a prompt that allows `ask_name`, a spoken turn gives the recognizer «me llamo {player}» and «soy
{player}» as host phrases (`SpokenUtteranceEvaluator.HostPhrasesFor`, passed by `NpcService`, and again for the vocative-removed second read),
so a name the model knows is heard; a name it does not know comes back as `[unk]`, which leaves `me llamo`, still `ask_name`. Typed turns and
prompts that do not allow `ask_name` pass none. The name is the one the session was made under (`Locale.Player`).

**Negation (Z02c).** A repeat or answer step credits a line only when the core reads its negation as the phrase's own reading does, at the
step's prompt: the same negated clause (`Verdict.Negated`), and, when the phrase has a clause list (`Verdict.ClauseNegation`), the same
list. So «Tengo agua» does not answer «No tengo agua», and «tengo madera y tengo agua» does not answer «Tengo madera, pero no tengo agua».
The phrase's reading is made once by the typed evaluator and kept per phrase and prompt (`LessonRunner.NegationOf`). Not compared: phrases
whose intent is `confirm`, `deny` or `dont_know` (answer particles), and phrases with no intent. A mismatch is a miss with the step's
`negationRetry` line (`lesson.<id>.<step>.negationRetry` in `content/locale`), else its retry line. Free talk credits the same match, so a
line with the other negation is not a use of the phrase.

## The recycling check (Z05, D-game-38)

`LessonMetrics` (Vocaterra.Game.Core, beside the lesson book) measures each lesson in `game/lessons.json` order: steps; speaking steps
(`repeat`, `answer`, `review`) and their share; the player's lines (the Spanish of `repeat` and `answer` phrases and of `review`
candidates); new items (word types of those lines not said in an earlier lesson, lower-cased, punctuation and `{player}` dropped, with
twelve fixed chunks counted as one item each: `me llamo`, `qué tal`, `por favor`, `otra vez`, `más despacio`, `no sé`, `de nada`, `mucho
gusto`, `hasta luego`, `buenos días`, `voy a`, `tengo que`); the reuse share (the player's word tokens said in an earlier lesson); spine
verb tokens (forms of querer, tener, necesitar, poder, ir) and the number of different verbs; the longest English text in words; and
build steps (the steps with `build: true`, live since Z02b). The host's `--validate-content` prints the table, one row a lesson.
`LessonBudgetTests` holds every lesson named in its `RewrittenLessons` list to the curriculum plan's 3.2 budget for its place: lesson 1
(12 to 16 steps, at most 6 new items, at least 40% speaking, at least 1 build step); lessons 2 and 3 (12 to 18 steps, at most 6 new
items, at least 55% speaking, at least 40% reuse, at least 3 spine verbs, at least 3 build steps); lesson 4 on (12 to 20 steps, at most 5
new items, at least 60% speaking, at least 60% reuse, at least 5 spine verbs of 3 different verbs, at least 4 build steps); every English
text at most 45 words. Each content milestone of the Z series adds its lesson's id to that list. The list is empty until Z03, so today's
twelve lessons are reported, not held: all of them would break several budgets (25 steps in `first-words`, a 92-word text in
`ayer-y-manana`).

## The session summary and the second try (X04, R01 and R02)

**The summary card.** When the session is complete (S17's closing card), the card shows **This session** under the closing line, in English: the lessons
completed or begun (with the steps done), the new nouns the learner's own lines used for the first time, the phrases said correctly without help, the verb
forms used (tense and person), up to two phrases to practise next time (a phrase said "no sé" first, then a slip, then a phrase whose help is still on), and
a line on how to replay a lesson (press J for the book, choose a finished lesson, Practise again). The card stays up for 45 seconds (it was 12) or until Esc,
and it fits at 1280 x 720 and 800 x 600. `SessionSummary` (engine-free, `Vocaterra.Game`) builds it from the learner's record and the run's events. It counts
things done only: no score, no CEFR label, no count of failures (D-game-10). The lines are written to `session.jsonl` as a `session_summary` line. The card is
not drawn when a session ends early (F6, F10, quit): that is left for later.

**The second try.** A phrase the learner says "no sé" to (typed, spoken, the button, or a lesson step's phrase; "ayuda" is help, not "no sé") waits in
`RetryQueue` for the next talk with its NPC. At that talk, when no lesson holds the conversation and no review is open, the guide asks it once more as her
review (the same request line and answer rules as a due phrase), with the English note *Let's try that one again: …*. The answer is logged as a world event
`second_try_answered`, detail `recovered` (the same phrase, said correctly, with or without the card) or `not_yet`. Why these rules:

- **A talk, not the next step.** A review opened between two lesson steps would take the next step's prompt (the core evaluates the answer on the review's
  prompt). So the retry waits for a talk, and never interrupts a lesson's own turn.
- **Once per session, two waiting at most** (repetition fatigue, R02). A second "no sé" on the retry does not bring it back.
- **Never in a check.** A check is graded and changes nothing else; a check's "no sé" queues nothing.
- **No credit before the gap.** The retry's use is counted like any review answer, so the spacing gap (D-game-6) still decides any credit.
- **Not saved.** A loaded game is a new sitting, and the queue belongs to the session it came from.

Not done (R02 as written in the backlog): the retry is not asked one rung lower on the support ladder, and a "miss" at a phrase is not queued (only "no sé").

```bash
# S17's route with a "no sé" at the mayor's first talk, then a second talk: the mayor asks the river question again with the English note (the
# console prints second_try_asked and second_try_answered); the closing card, with its summary, is in the last PNG (--size 800x600 for the small window)
dotnet run --project src/Vocaterra.Game -- --seed 42 --mute --session-dir /tmp/x04/session --lesson-run first-words --shot /tmp/x04/lesson.png \
  --talk guide --wav content/game-v1/speech/guide/phrase.hola.wav \
  --walk-to 172,187 --interact 170,43,189 --interact 169,43,185 --walk-to 173,183 --interact 171,43,181 --walk-to 155,187 --interact 153,42,186 --interact 153,43,186 --interact 153,44,186 --interact 153,45,186 --interact 153,41,189 --walk-to 177,185 --craft antorcha --walk-to 174,185 --place antorcha@175,44,187 \
  --talk shopkeeper --say "quiero agua, por favor" --shot /tmp/x04/stall.png --say "sí, por favor" \
  --talk mayor --say "no sé" --shot /tmp/x04/no-se.png --leave \
  --talk mayor --say "¿dónde está el río?" --shot /tmp/x04/second-try.png \
  --walk-to 234,222 --interact 233,34,222 --look 180,-14 --shot /tmp/x04/river.png \
  --talk guide --say "sí, por favor" --walk-to 153,109 --look 330,-12 --place antorcha@153,74,105 --wait 1 \
  --screenshot /tmp/x04/summary-card.png --frames 90
```
