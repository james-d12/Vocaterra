# Z10b report (2026-12-04), saved by the orchestrator from the agent's hand-back

- Branch `Z10b-review-fixes`, HEAD `1f4340fa` (work `bf200597`); 21 files, +365 -117. Full suite 16,442 passed with models, 16,391
  without. Goldens, identity baseline, save format 14 unmoved.
1. `holdShop` sales: confirmed. Rule in `NpcService` after `AnswerMisses`: with `scene.LessonHolds`, the held NPC's Sell and Buy events
   are removed from the turn. Tests: b4-two at 0/2/3/4 coins with «dos panes», «un pan», «pan» (no sale; b12-buy still sells);
   g5-want «quiero hierro», «quiero una antorcha», «vendo madera», «tengo madera» (no trade). The four-coin workaround removed.
2. Lesson 7 build cues: confirmed. g1-name, g3-what keep `build: true` without the Spanish; g4-name, g5-want `build: false` with it;
   g4-nice («Mucho gusto») made a build step to keep the budget's four. Build steps now g1-name, g3-what, g4-nice, g5-plan. New
   all-lessons test `NoBuildStepOfAnyShippedLessonPrintsItsSpanishAnswerInItsEnglishCue` (skips confirm/deny/dont_know phrases).
3. Bake offer on a replay: confirmed; `|| Lessons.OwnsConversation(npc)` added; tested.
4. Checks: `AnswerReadings.cs` shared by `LessonRunner` and `CheckGrader`; negation read from the phrase automatically; optional `lemma`
   on check items, set on 16 items (poder 1, ir 5, querer 6, necesitar 4). Person and tense not shared (known).
5. Lesson 6 tests on session 4 (`SessionFourAtBaker`), lesson 5's on session 3; a theory that lesson 6 is offered on day 4 not 3.
   **Open (owner):** lesson 6's first review `b1-how` (lesson 5's plan) is not due when the class is taken on time at session 4, only a
   session late; the whole-class test and later helpers run lesson 6 at day 5.
6. «no» at b7-order / g5-order: confirmed; the order is given as the step begins, a «no» there retries with the order kept.
