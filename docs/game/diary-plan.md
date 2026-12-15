# The diary: the DY series

Status: **done** (2026-12-15; DY01–DY05 complete on `feature/diary`). The owner's answers are D-game-43 (`decisions.md`). Branch `feature/diary`, worktree
`.claude/worktrees/diary`, cut from `main` (`6a0fee99`) on 2026-12-12. Series ids DY01 to DY09 and core numbers M141 to M142 are
reserved for it.

## 1. The request

The owner, 2026-12-12: "The Journal is a feature that allows the player to record (spoken / written) their thoughts, remember the
activities they did during the day, or to just record anything of note. The idea is this will give the player more options to use
spanish in the game. It also allows practicing of past, present and future tenses. E.g. Ayer, Comiste las verduras. There is one issue
i guess, is that we already have a 'Jorunal' so it could be another section perhaps."

After a first sketch, the owner chose (2026-12-12):

1. **A diary, separate from the book.** The existing "journal" (the book, **J**, `book.md`) stays the learner's reference. The new
   feature is *el diario*: its own item, which is also a noun the player learns.
2. **Usable at any time,** not only at bedtime.
3. **Never required.** No objective, lesson, unlock or progress waits on it, and skipping it costs nothing.
4. **The truth check is a gentle nudge.** The game knows what the player did. When an entry does not match the day (for example «Comí las
   verduras» after a day of bread), the diary answers «¿Las verduras? Comiste pan.». It never fails the player.
5. **The first version has guided questions only.** The questions come from the day's events. Sentence frames and free entries are left
   for later (section 6).
6. **The present perfect first.** «Hoy he comido pan» is how Spain talks about today, so the core learns `haber` + participle (M141)
   before the diary's questions ship.
7. **A small game reward,** beyond the feedback and the «¡Lo hiciste!» moment for a kept plan.

## 2. What it builds on

| Exists | Where | What the diary takes from it |
| --- | --- | --- |
| The book, its panel and its pages | `book.md`, `Language/Book/`, `UI/Book/BookLayer.cs` | The drawing style, the page model (`BookLine`), scrolling and the speaker buttons |
| The book item | `ItemId.Book`, given by `VoxelSession` at a new game | The pattern for a second item that opens a screen from the hotbar |
| World events with a noun | `WorldEvent.cs`, `activities-plan.md` 4.7: `meal_eaten`, `item_crafted`, `crop_harvested`, `order_taken`, `procedure_done`, … | What the player did, with what |
| Sleeping ends the day | `WorldEvent.Slept` (V12c): the play session ends and the next begins | A diary "day" is a play session: *hoy* is this session, *ayer* the one before |
| Tense checks | Core `conj.tense` (`api.md`, M49): a past marker with a present verb expects the preterite; a future marker with a past verb expects `ir a` + infinitive | Feedback on «Ayer como pan» and «Mañana fui», as at any prompt |
| Words in the verdict | `result.Words`: lemma, tense, person | The truth check compares the lemma, the tense and the noun with the day's log; no new core output |
| The learner's record | `LearnerRecord`, `InputEntry`, the book's **What I said** | Diary answers are entries like any other, so the book's Verbs and Nouns pages count them |
| Constrained recognition | Vosk with the prompt's grammar; the free fallback (M80) | Guided questions are prompts, so speech works as it does at an NPC; typing works too |

**Not there yet:** the game does not keep what happened per day. Events fire and are forgotten, and the save holds only the learner's
history. DY01 adds the day log.

## 3. The design

### 3.1 The item and opening it

- `ItemId.Diary`, given at a new game beside the book. It is used from the hotbar with the right button, like the book, and also opens
  with a key of its own (DY01 picks a free key, `KeyBindings` and the controls page).
- It opens at any time, anywhere, except during a lesson step or a conversation (the screen focus rules, `InputFocus`).
- **The bedtime offer.** Sleeping at your fire shows one line before the night: "Write in your diary? (Enter / Esc)". Esc, or doing
  nothing, sleeps as before. A setting, *Offer the diary at bedtime*, on by default, turns the offer off. This is the only time the game
  mentions the diary on its own.
- All interface text is English (D-game-13). The questions, the answers and the diary's replies are Spanish.

### 3.2 A diary day

A **day** is the village day, `GuideSession.Day`, which only a sleep moves (a load continues the same day). The day log keeps, per day, the events the diary asks about:

- the event's kind and its noun, with a count (`meal_eaten pan ×2`);
- the NPCs the player spoke with (from the existing dialogue events);
- the lessons completed.

As built (DY01), the tracked kinds are one table, `DiaryKinds.All`: `meal_eaten`, `water_drunk`, `item_crafted`, `bush_planted`,
`procedure_done`, `order_accepted`, `order_delivered`, `talk_opened` (the noun is the NPC id) and `lesson_completed`. The game has no
`crop_*` or fishing event yet, so plans can only use these kinds. The log keeps today and yesterday in full. Older days keep only their diary entries (3.6). The log is part of the save, so the save
version goes up. Old saves are not migrated (the game is unreleased).

### 3.3 The questions

A page of the diary is a short guided conversation with yourself, three to five questions chosen from the day's log. Each question is a
**prompt in the content bundle** (`diary.*`, owner `diary` under the CL09 naming), with its answer sets, so the core evaluates it like any
prompt.

| Tense | Example question | Asked when | A good answer |
| --- | --- | --- | --- |
| Today, preterite | «¿Qué comiste hoy?» | a `meal_eaten` today | «Hoy comí pan.» (an answer in the perfect, «Hoy he comido pan», is also accepted) |
| Today, preterite | «¿Con quién hablaste hoy?» | a conversation today | «Hablé con Luna.» |
| Yesterday, preterite | «¿Qué hiciste ayer?» | there was a yesterday with events | «Ayer cociné pescado.» |
| Yesterday, preterite | «Ayer dijiste: "Mañana voy a pescar". ¿Pescaste?» | a plan was made yesterday (3.5) | «Sí, pesqué.» / «No, no pesqué.» |
| Tomorrow, `ir a` | «¿Qué vas a hacer mañana?» | always last | «Mañana voy a plantar trigo.» |
| Now, present | «¿Cómo estás?» | when the log is thin (a first day) | «Estoy cansado.» |

The rules:

- The question uses **tú** («¿Qué comiste?»), and the player answers with **yo** («Comí…»). Hearing one person and answering in the other
  is part of the practice.
- Only events the player knows the words for are asked about. A noun the player has not met is not asked about. The questions stay at the
  player's level (the A2 ceiling and the per-lesson levels, D-game-22). Which tenses can be asked follows the lessons completed: the
  preterite after `ayer-y-manana`. **The diary asks only in the preterite** (owner, 2026-12-12), «hoy» included. It never asks in the perfect,
  but it accepts and grades an answer given in the perfect (M141).
- A day with nothing to ask about (a fresh game) gets the present-tense questions only.
- Each answer can be spoken or typed. Speech uses the prompt's constrained grammar, built from the nouns and verbs the question allows.

### 3.4 The replies: grammar first, then the day

Each answer gets the core's verdict and feedback as at any prompt (a tense slip gets its `conj.tense` recast). Then comes **the truth
check**, which belongs to the game:

- The game reads `result.Words` (verb lemma, tense, person, the nouns) and compares them with the day's log.
- **True:** a warm reply in Spanish («¡Qué rico!» / «¡Muy bien!»).
- **Not what happened:** a gentle aside that names what did happen («¿Las verduras? Comiste pan.»). It is never marked as wrong, takes
  nothing away and does not repeat the question. The core's grammar verdict stands as it is.
- **Not something the log knows** (an event kind the diary does not track): no truth check, just the grammar.
- The replies are dialogue lines in the bundle (`diary.reply.*`) with recordings, like NPC lines.

### 3.5 Plans: from mañana to ayer

- An answer to «¿Qué vas a hacer mañana?» whose verb maps to a trackable activity becomes a **plan**. The verbs to activities map is game
  data, `game/diary.json`: `comer` → `meal_eaten`, `beber` → `water_drunk`, `plantar` → `bush_planted`, `hablar con X` → `talk_opened`
  with X, `cocinar` → `procedure_done` of a cooking procedure, and so on.
- The next day, the first time the player does it: a toast, «¡Lo hiciste! Pescaste.», and the **small reward** (3.7). The plan is kept.
- The next diary page asks about it in the preterite («¿Pescaste?»), so the same idea comes back in the future and then in the past.
- A plan not kept expires quietly at the next sleep. No reproach, nothing lost.
- At most one plan is active, so the diary never becomes a to-do list.

### 3.6 Reading old entries

The diary's second tab, **Entries**, lists the past days, newest first. Each shows the question, the player's answer as they gave it, the
corrected version when the core recast it, and the diary's reply. The questions and replies have speaker buttons (the book's
`BookRecordings`). The player's own audio is not stored, only text. Entries are kept for the life of the save, with a cap set in DY05.

### 3.7 The reward

The reward is small and only for a **kept plan**. Writing an entry earns nothing in the world, so the diary stays something you choose to
do, not a chore. The reward is a row of `game/diary.json`, not code. The reward is a small stamina top-up (`NeedMeter.Stamina`) and a toast
(owner, 2026-12-12). The amount must be too small to make the diary worth farming.

The book's word progress counts diary answers as it counts every other line (they are `InputEntry` rows), but that is not a separate
reward.

## 4. The core and the game

Checked against ADR 0009. The core sees prompts, answer sets and utterances. It knows nothing of diaries, days, plans or rewards.

- **The game:** the item, the day log and its save, the screen, choosing the questions, the truth check, plans, the reward, the bedtime
  offer and the setting. Its content goes in `content/game-v1` (`diary.*` prompts and lines, `game/diary.json`).
- **Core M141, the present perfect** (before DY03, owner 2026-12-12):
  - the lexicon gets `haber`'s present forms and the past participles of its verbs;
  - the parser reads `haber` + participle as one verb in the present perfect, with its person from `haber`;
  - `result.Words` reports the tense;
  - `conj.tense`: `hoy`, `esta mañana`, `esta semana` and `todavía no` with a perfect are correct, and a preterite with `hoy` stays
    correct (it is normal in the Americas and is not to be marked wrong);
  - `ayer` with a perfect expects the preterite (`ayer he comido` → `comí`);
  - a misformed perfect is recast (`he comí` → `he comido`, `ha comido` for `yo` → `he`, `he abrido` → `he abierto`);
  - the fuzz suite and the A2 linter know the form;
  - `api.md` is updated, and lesson content stays untouched.

  Size M/L, Sonnet 5.5 at high effort (new grammar in the core).
- **Core M142, reserved.** Kept for a need DY03 may find, most likely letting an answer set accept any noun the player has met in a slot
  («He comido ___»), if the existing slot machinery cannot. It is not planned until DY03 shows it is needed.

## 5. Milestones

Branch `feature/diary`, commit prefix `DY<nn>:`. Sizes follow the owner's model rule (2026-11-06).

| ID | What | Depends on | Size | Model | Status |
| --- | --- | --- | --- | --- | --- |
| DY01 | The day log (3.2: events per play session, today and yesterday kept, saved; save version bump) and the diary item (3.1: `ItemId.Diary` at a new game, the hotbar use, its key, an empty two-page screen drawn as the book is) | | M | Sonnet 5.5, medium | done 2026-12-12 (merge `ff2a8842`): `Game.Core/Diary` (`DayLog`, `DiaryKinds.All`), save version 15, `ItemId.Diary` = 37, key **U** (to confirm), `UI/Diary/DiaryLayer.cs` on a shared `BookSpread`, `--diary` |
| DY02 | Core M141: the present perfect (section 4) | | M/L | Sonnet 5.5, high | done 2026-12-12 (merge `e86109ae`): `haber` + participle read as one verb (`Tense` `perf` on the auxiliary, `VerbForm` `part` on the participle), `conj.tense` / `conj.person` / `conj.irregular` recasts, fuzz oracle O3p; identity baseline re-recorded for one input |
| DY03 | The guided questions (3.3) and the replies with the truth check (3.4): `diary.*` prompts, answer sets, lines and recordings; choosing questions from the log and the player's level; typed and spoken answers; entries kept | DY01, DY02 | L | Sonnet 5.5, high | done 2026-12-15 (`DY03-questions` merged into `feature/diary`): `DiaryQuestions`, `DiaryTruthCheck`, `DiaryJournal`, `InputPlace.Diary`, `LearnerWords` perf deduplication, `tensePerf` label, `DiaryScreen` & `DiaryLayer` typing/speaking UI |
| DY04 | Plans (3.5) and the reward (3.7): `game/diary.json` (verbs to activities, the reward row), the plan kept on the next day, the toast, the preterite follow-up question | DY03 | M | Sonnet 5.5, medium | done 2026-12-15 (`feature/diary`): `game/diary.json` + schema, `DiaryData`, `DiaryPlanTracker`, `PlayerNeeds.AddStamina`, kept-plan toast & reward, preterite follow-up question, quiet expiry |
| DY05 | The Entries tab (3.6), the bedtime offer and its setting (3.1), the entry cap, the scripted-run flags (`--diary`, `--diary-answer`), docs (`book.md` gains a pointer, `running.md`) | DY03 | M | Sonnet 5.5, medium | done 2026-12-15 (`feature/diary`): Today/Entries tabs with speaker buttons, 100-entry cap, `BedtimeOfferScreen` & `SettingId.DiaryAtBedtime`, `--diary-answer` & `--diary-entries`, docs |

DY01 and DY02 have no shared code and can run at the same time. DY04 and DY05 can also run in parallel once DY03 has merged. Both edit
`content/game-v1`, so the second to merge re-runs the content loop. DY06 to DY09 are kept for fixes and the later ideas in section 6.

**Done when:** a scripted run plays a day (eat, craft, talk to Luna), sleeps, accepts the bedtime offer, answers the questions by text
with one true answer, one untrue answer and one tense slip, makes a plan, keeps it the next day and sees the toast and the reward, then
opens the Entries tab. The screenshots and the event log show each step.

**Notes for DY03 from DY01 and DY02.**
- `result.Words` gives both tokens of a perfect the participle's lemma (`comer` twice). Count verb uses on the token that has a `Tense`.
- `SessionSummary` prints an unknown tense id as it is (`perf`), so DY03 adds a UI string. `LessonRunner`'s wrong-tense checks treat
  `perf` as no known tense.
- At `mayor.open`, perfect lines that match no intent («he hablado con Luna», «¿has visto el río?») get the off-prompt intent
  `ask_availability`. The diary's own prompts must not inherit that; check it when DY03 writes them.

## 6. Later, not planned

- **Sentence frames:** «Hoy…», «Ayer…», «Mañana voy a…» with an open object. The time marker is fixed, so the tense check always works.
- **Free entries:** anything at all, with grammar feedback only and unknown words kept without a verdict. Typing first, because free
  speech recognition is the weak spot (`el río es grande` was heard as `es gracias`, `api.md` M80).
- **Third person:** what the NPCs did («Luna horneó pan»), from their schedules.
- **The imperfect:** «Cuando era niño…» style entries, when the lessons reach it.
- **An NPC reads it:** Luna, the teacher, comments on an entry now and then.

## 7. Tests and gates

- Engine-free logic in `Vocaterra.Game.Core` (the day log, choosing questions, the truth check, plans), with unit tests. The drawing goes in
  `Vocaterra.Game/UI/Diary`.
- The content gate as for every bundle edit: `scripts/content.sh lint … --strict --level a2`, validate and rehash, plus the host's
  `--validate-content`.
- M141 adds goldens and fuzz cases for the perfect. The core suite runs on `content/game-v1` (R02), so DY03's content is checked by it
  too.
- The merge gate, `--scope auto` per milestone and `--pr` before the pull request.

## 8. Open points

None. The owner settled all three on 2026-12-12 (D-game-43):
1. **The reward:** a small stamina top-up for a kept plan.
2. **The key:** **U**.
3. **The perfect:** the diary asks only in the preterite, so no new lesson is needed. Answers in the perfect are still accepted.
