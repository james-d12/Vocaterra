# M110 report (content fuzz tolerances)

Branch `M110-content-fuzz-tolerances` (local), worktree `.claude/worktrees/m110`. Commits `db5f47a3` (fix), `60894fa1` (merge of
feature/lessons at `05b42680`, a handover only). Diff against feature/lessons: 2 files, +35, tests only (`KnownTolerances.cs` +6,
`ContentSchemaFuzzTests.cs` +29).

## Built

- Confirmed from the loader that an agent transition's `on/negated` is optional (`AgentCondition.Negated` is `bool?`; absent matches
  either line). Added to `KnownTolerances` as Optional, citing M106. Required fields are still rejected.
- Sweep: a temporary test removed each distinct schema path once (3,267 candidates) over the loader-owned bundle JSON (not `game/` or
  `speech/`, which the host owns and the fuzz does not mutate). Two undocumented accepted removals: agents' `on/negated` (all 8 agents)
  and an intent's `inherentNegation` (M103, default false). Both added as Optional; the temporary test deleted.
- holdShop, the lesson-step meeting flag, a check's lemma and an objective's lessonStep live in `game/` (host-owned): nothing to add.
- Regression: `ContentSchemaFuzzTests.OptionalFieldRemovals`, three cases (fisher `states/1/transitions/21/on/negated` from the CI seed,
  farmer `states/0/transitions/28/on/negated`, `intents/8/inherentNegation`).

## Checks

- ContentSchemaFuzzTests: 12 passed (3 new).
- CI seed `3imj5mpVHiN4` at 10x (`VOCATERRA_FUZZ_ITERATIONS_CONTENT=5000`): the first run hit an OutOfMemoryException in the loader's
  `File.ReadAllBytes` (DanglingReference `agents/guide.json /states/1/transitions/23/on/intent`, 10 min); that mutation alone rejects
  correctly 20 of 20 times; the repeated 10x run passed (14 min). A resource failure of the long four-thread run (182 MB of speech
  bytes kept per verified load; peak 1.7 GB, no cap hit). Not fixed; flagged.
- Whole fuzz suite, three runs with fresh seeds: 147 passed each (125 s, 132 s, 128 s).
- `scripts/test.sh full`: 16,442 passed, 0 failed, 9 skipped. Release build `-warnaserror` clean; format clean; licence scan 30 of 30.
- CLI lines (engine unchanged): «me llamo Ana» villager-open ask_name; «buenos días» baker-open greet; «¿cómo está usted?» farmer-open
  ask_wellbeing; «¿cómo están ustedes?» inn-meet ask_wellbeing (confidence 0.8, Fuzzy); «bien, gracias» guide-open state_wellbeing;
  «quiero agua, por favor» baker-offer request_item agua; «no quiero pan» baker-offer request_item pan, negated.

## Findings text (proposed)

M110 (2026-12-04): the content fuzz's KnownTolerances list lacked two optional fields the loader accepts without them: agents'
transition on/negated (M106) and an intent's inherentNegation (M103). Both added as Optional. A sweep of every schema path in the
loader-owned bundle files found no other undocumented removal. The 10x content run once hit an OutOfMemoryException inside the
loader's File.ReadAllBytes; the same mutation alone rejects correctly 20 of 20 times and the repeated run passed, so it is a resource
failure of the long four-thread run, not a loader defect.
