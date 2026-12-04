# Z11 report (2026-12-04), saved by the orchestrator from the agent's hand-back

- Branch `Z11-personas-como-es`, HEAD `29ee1b78`; 196 files, +3724 -2825; merged `feature/lessons` after Z10b. Full suite 16,557 passed
  with models, 16,505 without. Identity baseline re-recorded (33 lines; lesson lines added and removed). Save format 14.
- Lesson 8 `personas` (a1, session 6), 13 steps: the villager «¿Qué queremos?» / «Queremos pan y agua», «Tenemos fruta», «Necesitamos
  monedas» (1pl `person`), «Tengo que comprar pan» (build), walk to the stall, Pablo «¿Qué tal?» / «Bien, gracias», «¿Hay pan?»
  (`holdShop`), «Sí, hay pan. Cuesta dos monedas.», a review, «No, gracias», «Adiós», recap. 9 said (69%), 5 new, reuse 80%, 4 build.
- Lesson 9 `como-es` (a2, session 7), 15 steps: León «¿Cómo te llamas?» (new flag `meeting: first`) or «¿Qué tal?» (`meeting: again`),
  a review, «Son rojas y grandes.», «Me gusta la manzana», «Me gusta mucho», «La manzana es grande» (build), «Quiero una manzana roja,
  por favor» (`holdShop`), «Una manzana cuesta una moneda.», «Voy a buscar agua» (gives `water-for-plants`, `lessonStep: c4-plan`), the
  river, the delivery in Spanish, «¡Gracias! Toma tres manzanas.», review, recap. 9 said (60%), 5 new, reuse 80%, 4 build. The past
  («fui al río») is gone.
- `me gusta` added to `LessonMetrics.Chunks` (one item) to keep como-es at five new items. New prompts lesson-we-have, lesson-must-buy,
  lesson-hay-pan, lesson-like, lesson-like-much, lesson-apple-want. Rows 195 -> 188; checks 95 (one `lemma`).
- Core gaps pinned in `TaughtInFreeTalkTests.CoreGaps`: wrong person at open prompts scores 1 («Quiero pan y agua», «Tienes que comprar
  pan», «Vas a buscar agua»); negated lines read as the positive intent there; «Me gusta mucha», «Me gustan mucho» score 1.
- Known: «¡Gracias! Toma tres manzanas.» is said twice at c5-thanks; `--skip-to-session 7` gives a full bottle (the river fill not
  exercised); c1-name not reachable with `--skip-to-session` (tests only).
- Routes for lessons 8 and 9 ran to the end; about 6-8 and 8-10 minutes.
