# Z10 report (2026-12-04), saved by the orchestrator from the agent's hand-back and its addendum

- Branch `Z10-gente-del-pueblo`, HEAD `36e6c0cf`, 21 commits on `feature/lessons` `0f196828`; 109 files, +2161 -1969.
- Full suite with models 16,415 passed (base 16,351); without models 0 failed. Format, validate, A2 lint clean; save format 14.
- Lesson 7 `gente-del-pueblo`: 17 steps, session 5, a1, 11 said (65%), 5 build steps (g1-name, g3-what, g4-name, g5-want, g5-plan);
  the villager (g1-name «Me llamo {player}», g1-today review, «Es el herrero», «Domingo quiere madera»), then Domingo (walk, «¿Cómo te
  llamas?», «Mucho gusto», «Quiero el hacha, por favor», g5-order «Sí, por favor» with `axe-handle` `lessonStep: g5-order`, «Voy a buscar
  madera», wood and delivery, «Gracias», «Adiós», recap). 6 new items (cómo te llamas, Domingo, el, hacha, herrero, quiere): the owner
  allowed six (D-game-38). Coins: with none, g5-back names Mar's fruit order as the way to two coins; tested with 2 and 0.
  `person` cases tested; order cases fresh / taken / delivered / put off / resumed tested. `g6-works` and the past retelling gone; no
  said line reads as a 2sg imperative.
- Lesson 6 `b4-two`: cause, `request_item` at the NPC's own prompt raised a Sell whose miss answer played. Fix: opt-in answer-step flag
  `holdShop` (on `b4-two` and `g5-want`); a blanket rule would break `FarmLessonTests` c3-want and `MarketLessonTests` k2-sell, which
  teach the miss answer. Tests with 0, 2, 3 coins.
- Bake offer: no bake offer while `Lessons.ClassOfferedAt(npc)` is set; tested. Domingo may still offer the axe order in free talk before
  lesson 7 (offered at the villager); then g5-order is skipped (tested).
- Sessions: el-pueblo 3, numeros-y-pan 4, gente-del-pueblo 5, and fruit-for-mar 3, oven-wood 4, axe-handle 5. `session` is read by
  `SessionSkip`, `LessonRunner`/`LessonWait` and `CheckBank.AskedIn` too: el-pueblo joins the pilot battery (32 -> 39 items).
- Rows: 11 removed (soy-el-herrero, que-va-a-hacer-domingo, va-a-hacer-un-hacha, donde-vives, vivo-en-el-campamento, quieres-un-hacha,
  trabaja-en-la-herreria, vive-en-la-casa, que-hizo-domingo, hizo-un-hacha, ayer-trabajo-mucho); 3 added (domingo-quiere-madera,
  quiero-el-hacha-por-favor, necesito-dos-bloques); sheet 203 -> 195; check bank 101 -> 98.
- The `(domingo)?` request_item grammar was reverted at the orchestrator's request (c09cbd38, baseline 36e6c0cf: 18 entries back).
  Core gap: a named third-person subject at an open prompt («Domingo quiere madera» at `villager-open`) reads unknown; pinned in
  `TaughtInFreeTalkTests.CoreGaps`.
- Known not fixed: the core does not flag «domingo quieres madera» (the lesson's person check does); «es herrero» reads unknown (hint and
  retry); the Lessons page says "meet León first" for `como-es`, wrong now that lesson 7 drops León (Z11); stale session text in `como-es`
  and `ayer-en-el-pueblo` (Z14).
- Routes A-coins, B-nocoins, C-lesson6, D-book exit 0; lesson 7 about 9 minutes.
