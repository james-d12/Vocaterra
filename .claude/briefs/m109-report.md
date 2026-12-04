# M109 report (2026-12-04), saved by the orchestrator from the agent's hand-back

- Branch `M109-gustamos-tense`, fix `a5ee8376` (the agent's merge `be278422` of a local `feature/lessons` that still held the undone Z11
  merge was dropped by the orchestrator: the branch was reset to `a5ee8376`). 2 files, +37, tests only.
- Cause: the fuzz generator, not the analyzer. `MutationGen.PostverbalSubject` (ConjPerson for estar and experiencer verbs after a
  dative pronoun, «me gustó el martillo») did not reject a form that also reads as another tense; «gustamos» is present and preterite
  1pl, so no single correction exists. The analyzer says `gusta` without a time word and `gustó` after «ayer» (CLI), as it should.
  The main ConjPerson path and `PreverbalSubject` already had the guard.
- Fix: the guard also skips a form with a reading of another tense. Oracle O4 unchanged.
- Test: `NarrowedMutationGuardTests.M109_ThePostverbalPersonMutationNeverBuildsAFormOfAnotherTense` (14 experiencer verbs, present
  and preterite; fails without the guard).
- Seed `61TTfeS9PpZ1` passes; the whole fuzz suite passed three times with fresh seeds (144 tests; 186 s, 137 s, 117 s).
- Full suite (on the Z11-including merge) 16,557 passed; build, format, validate, licence scan clean.
