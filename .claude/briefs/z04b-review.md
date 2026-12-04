# Review: lessons 1 to 3 (first-words, first-class, tengo-y-necesito), `feature/lessons` at HEAD `07325f0b`

## Verdict

1. The spine and the short lines are right. The odd moments come from steps that exist to trigger a mechanic (a line to say «Otra vez» to, a name to rebuild, a long line to slow down), not from the conversation.
2. Lesson 1: replace `h10-long` with the camp task said at normal speed, so «Otra vez, por favor» asks for information the player needs. Cut `h14-introduce` and end on the goodbye, with the controls text after it.
3. Lesson 2 repeats the same problem: Luna asks the player's name again (`q0-name`). Its «¿Qué es esto?» run is 8 steps on two nouns.
4. Lesson 3 contradicts itself: Luna says «Tengo agua.» (`t1-have`), then 10 steps later «No, no tengo agua.» (`t4-long`). Its build sentence also comes after she has already said where the water is.
5. The name should come back when a new person asks it (the innkeeper on day 1, the villager in `personas`), not when Luna asks again.

## Lesson 1: «Hola» (`first-words`, 16 steps)

| Step | Type | What happens | Issue |
| --- | --- | --- | --- |
| h1-welcome | explain | Luna introduced; Enter, H, K | Fine ("K skips a step" at minute 0 invites skipping; minor) |
| h2-hello / h3-say-hello | model / repeat | «¡Hola!» → «Hola» | Good |
| h4-her-name / h5-your-name | model / answer | «Me llamo Luna.» → «¿Cómo te llamas?» → «Me llamo {player}.» | Good, natural |
| h6-nice | model | «¡Mucho gusto!» | Player stays silent (allowed: heard only) |
| h7-how / h8-ask-how / h9-fine | answer / repeat build / model | «¿Qué tal?» → «Bien, gracias» → player «¿Qué tal?» → «Muy bien, gracias.» | Good. A real speaker says «¿Y tú?»; accept it too |
| **h10-long** | model | «Aquí todos hablamos español, y tú también vas a hablar español.» | **Meta line about learning; `vas a` + infinitive, `hablamos`, `todos`, `también`: 12 words, 5 unknown forms** |
| h11-again | repeat | «Otra vez, por favor» | The reason for it is the problem line above |
| h12-task | listen | «Necesitas madera y frutas.» → pick the meaning | The camp list also has water and the torch; the decoy "You need water and bread" is half true |
| **h13-camp** | explain | Controls (mouse, E, workbench, fire ring), "The village has water." | Instructions read mid-conversation, then two more Spanish turns before the player can act |
| **h14-introduce** | repeat build | «Hola, me llamo {player}.» to Luna | **Re-introducing yourself to someone you met 9 steps ago (owner point 2)** |
| h15-bye | answer | «¡Hasta luego!» → «Adiós» | Good: the right ending |
| h16-recap | recap | | Fine |

**Issues, most important first**
1. `h10-long` is a line about the game's premise, too long and above the level. A beginner cannot parse it. The English "Did you catch it?" says outright that they are not meant to. It is the only line in the lesson with no use.
2. `h14-introduce` makes the end a loop: say your name to Luna again, then goodbye. Paul Noble recycling means saying it again *with something added*, and to someone with a reason to hear it. Luna has no reason.
3. `h13-camp` sits between the task and the goodbye. The player reads the controls, then has two more speaking turns, then plays, by which time the controls are forgotten.
4. The Spanish task and the checklist disagree. Luna's task covers 2 of the 4 checklist items (`objectives/camp.json`: madera 5, fruta 3, antorcha, agua). Water arrives only as an English afterthought, and a decoy option names water.
5. Check: if the support ladder shows the English under a `model` line straight away (`translation` is required for every line step), then there is nothing to catch in `h10`. The `h12` quiz is answered before it is asked. The line to ask again should show its English only after the listen step.

**Proposals (15 steps, 6 speaking = 40%, 8 new items unchanged, 1 build step `h8`)**
- **`h10-long` → `h10-task`** (model): Luna says the camp task at normal speed. Recommended new line: **«Necesitas madera, frutas y agua.»** ("You need wood, fruit and water."). It is a little longer, so asking again is natural. It matches the checklist, and every word is A1. Zero-cost fallback: reuse `guide.lesson.task.1` «Necesitas madera y frutas.» as is. English text: "{npc:guide} tells you what the camp needs. She speaks fast. Did you catch it?" Do not show the translation until after `h12`.
- **`h11-again`** stays; its text ends "She will say it again." The reason is now real: you were told a job and missed it.
- **`h12-task`** (listen, same line, now its third play, which suits a beginner): "What does the camp need?" Options: "Wood, fruit and water." / "Bread and coins." / "Stones and bread." No decoy should name anything on the list.
- **Cut `h14-introduce`.** New order: `h13-bye` («¡Hasta luego!» → «Adiós»), then `h14-camp` (the controls, as the last thing before play; "...set it on the fire ring. Water is in the village."), then `h15-recap`.
- Optional, if the speaking share must sit above the 40% floor: after `h12`, a repeat step "Thank her: Gracias." (no new item; prompt `lesson-thanks`), heard «De nada.» is the existing `guide.lesson.welcome.1`. That gives 16 steps, 7 speaking.
- `h8-ask-how`: accept «¿Y tú?» and «Bien, gracias, ¿y tú?» as variants of `que-tal`. *Engine risk:* the core reads a lone «¿y tú?» since Z01, but whether it reads it as `ask_wellbeing` is unverified.

## Lesson 2: «¿Qué es esto?» (`first-class`, 18 steps)

| Step | Type | What happens | Issue |
| --- | --- | --- | --- |
| q0-how | answer | «¿Qué tal?» → «Bien, gracias» | Good warm-up |
| **q0-name** | answer | «¿Cómo te llamas?» → «Me llamo {player}» ("She asks your name again") | **Luna knows it; same unnaturalness as h14** |
| q1-ask | repeat | Log: player «¿Qué es esto?» | Good. Check that a log is actually shown (I found no held-prop code) |
| q1-wood / **q1-say-wood** | model / repeat | «Es madera.» → player echoes «Es madera» | The echo is the weakest step; `q2-name-wood` does the same with a reason |
| q1-ask-again / q1-water | repeat build / model | Bottle: «¿Qué es esto?» → «Es agua.» | Fine |
| q2-name-wood / q2-name-water | answer build | «Mira. ¿Qué es esto?» → «Es madera»; «A ver, ¿qué es esto?» → «Es agua» | Good role swap. With the steps above, «madera» is said 3 times in 6 steps |
| q3-dont-know / q3-fruit | answer / model | «¿Qué es esto? Mira bien.» → «No sé» → «Es una fruta.» | The best exchange in the series: a real reason to say it |
| q4-yes / q4-no | answer | «¿Es agua?» → «Sí»; «¿Es madera?» (fruit) → «No» | Fine as a class. **`q4-yes.help` brings back "si without it means if", which the plan (2.1) removed** |
| q5-want-water / q5-want-wood / q5-no-thanks / q6-what | answer (3 build) | «Sí, quiero agua» / «Sí, quiero madera, por favor» / «No, gracias» / «Quiero agua, por favor» | Good build-up. Water is asked for twice and never given (minor) |
| q7-recap | recap | | |

**Issues, most important first:** (1) `q0-name`; (2) the «¿Qué es esto?» block is 8 of 18 steps on two nouns and feels like a drill; (3) the si/if note; (4) the props: «esto» needs a visible thing, so if nothing is drawn, the English strip carries the whole scene.

**Proposals (18 steps, 13 speaking = 72%, 6 build steps)**
- **`q0-name` → `q0-ask`** (repeat build, phrase `que-tal`, prompt `lesson-wellbeing`): "Ask her how she is, as you did last time." Then **`q0-fine`** (model, existing `guide.lesson.fine.1` «Muy bien, gracias.»). The warm-up replays lesson 1's exchange with the player taking both roles. It keeps the reuse share above 30%: «qué tal» replaces «me llamo» as reused words. `q0-how.help` may offer «Muy bien, gracias» (her words from lesson 1 in the player's mouth; already a variant).
- **Cut `q1-say-wood`**, so `q2-name-wood` is the first time the player says it. Make `q2-name-wood` a plain answer (Spanish shown, not build).
- `q4-yes.help`: "Say: Sí (SEE). It means yes."
- Check, game side: Luna visibly holds up the log, the bottle and the fruit, or a nearby object is highlighted.

## Lesson 3: «Tengo y necesito» (`tengo-y-necesito`, 18 steps)

| Step | Type | What happens | Issue |
| --- | --- | --- | --- |
| t0-what / t0-want | answer build | «Mira. ¿Qué es esto?» → «Es madera»; «¿Qué quieres?» → «Quiero madera, por favor» | t0-what copies lesson 2's `q2-name-wood` exactly (same line, same answer). Principle 4 asks for "recombined, not copied" |
| **t1-have** | model | «Tengo agua.» (her bottle) | **Contradicted by t4-long** |
| t1-have-wood / t1-no-water | answer | «¿Tienes madera?» → «Sí, tengo madera»; «¿Tienes agua?» → «No tengo agua» | Good, with a clear negation note |
| **t2-chain-1** / t2-chain-2 / t2-chain-3 | repeat build | «Tengo madera.» → «… y fruta.» → «…, pero no tengo agua.» | Right Noble build, but no one asked. chain-1 repeats t1-have-wood from 2 steps earlier |
| t3-need / t3-need-wood / t3-have-wood | answer / answer build / repeat build | «¿Qué necesitas?» → «Necesito agua»; «¿Necesitas madera?» → «No, gracias» → «Tengo madera» | Good: a reason for each line |
| t4-ask / **t4-long** / t4-slower / t4-where | repeat / model / repeat / listen | Player «¿Tienes agua?» → «No, no tengo agua. Hay agua en el pueblo.» → «Más despacio, por favor» → where? | Good device (she answers the player's own question). **But she said «Tengo agua» at t1** |
| **t5-build** | repeat build | «Necesito agua, pero no tengo agua.» | **Backwards: states the problem after it is solved.** «…pero no tengo» is what a speaker says |
| t5-thanks / t6-recap | answer / recap | «Toma una fruta.» → «Gracias» | Fine |

**Issues, most important first:** (1) the water contradiction; (2) `t5-build` is out of order; (3) the chain is a drill with no question, and chain-1 is redundant; (4) the warm-up copies lesson 2.

**Proposals (17 steps, 13 speaking = 76%)**
- **`t1-have`: «Tengo agua.» → «Tengo madera.»** (new render; "She holds up her log: 'Tengo madera.' 'Tengo' means 'I have'."; translation "I have wood."). Then Luna has wood and no water, which stays true to the end. Her «¿Necesitas madera?» (t3) becomes a real offer of her wood. The camp text already says the water is in the village.
- **Cut `t2-chain-1`.** `t2-chain-2` text: "Tell her what you have: wood and fruit. 'Y' means 'and'." Better still, put Luna's question before it: an answer step with a new line «¿Qué tienes?» ("What have you got?"), prompt `lesson-have` (low risk: `state_have` is already read there).
- **Move `t5-build` to just after `t3-have-wood`.** Text: "Tell her your problem: you need water, but you don't have any." Then `t4-ask` «¿Tienes agua?» follows from it, and the lesson ends: answer, «Más despacio», where, «Toma una fruta.» → «Gracias». Problem, question, answer, thanks.
- Optional: put the main line of `necesito-agua-pero-no-tengo` as «Necesito agua, pero no tengo.» (already a variant). *Engine risk:* the Z02c clause-negation match against a clause with no object is unverified.
- Optional: change `t0-what` to the fruit, with `guide.review.ask.2` → «Es una fruta». This needs a new phrase row. The core reads «es una fruta». It adds «una» (7 → 8 items, at the limit).

## Across the three lessons

- **The name.** No lesson should have Luna ask it, or the player give it, a second time. The natural retrievals are new people:
  - Rosa at the inn at the end of day 1. Free talk, game side: her room prompt allowing `ask_name` with «¿Cómo te llamas?» before the room. The core already reads `ask_name`.
  - The villager at `personas` `p0-hello` (phase 2, Z06): «¡Hola! ¿Cómo te llamas?» → «Hola, me llamo {player}.» That is the built line `h14` wanted, said to someone who has a reason to ask. `personas p1-intro` is still a 70-word "Session 2" grammar block; Z06 will meet it.
- **The repair phrases** («Otra vez», «Más despacio») work when the long line answers something the player wants to know. Lesson 3 already does this; lesson 1 will after the change. Avoid lines written to be missed.
- **Lesson 2 is entered by «¿Quieres una clase? ¿Sí o no?»**, so the player says «Sí» before `q4-yes` teaches it. This is probably fine if the offer's English shows "Sí = yes"; worth a check.
- **Between lessons, Luna's free-talk greetings** (`guide_greet`: «¡Hola, amigo! ¿Qué buscas?», «Buenos días. ¿En qué te ayudo?»; `guide_greet_again` «Hola otra vez. ¿Qué buscas?») are far above lessons 1 to 3. A pool of lesson-level greetings («¡Hola! ¿Qué tal?») for day 1 and 2 would match.
- **Fruit is said three ways:** «frutas» in the task line and the checklist, «una fruta» in lesson 2, «fruta» in lesson 3. Fine Spanish, but say once in a note that both are right, or settle on one.
- **Closings:** lesson 1 ends on «Adiós» (after the fix), lesson 3 on «Gracias». Lesson 2 ends on a request, but its recap follows, which is acceptable.
- **Engine risks to check before building:**
  - «¿y tú?» as `ask_wellbeing`.
  - «Necesito agua, pero no tengo» against the negation match.
  - New phrase or line rows need audio rendering and the A1 lint: «Necesitas madera, frutas y agua.», «Tengo madera.», «¿Qué tienes?», optionally «Es una fruta».
  - None needs a new intent.
