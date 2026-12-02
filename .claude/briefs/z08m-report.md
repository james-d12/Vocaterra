# Z08m report (the agent's, 2026-12-02; saved by the orchestrator; partial)

Branch `Z08m-merge-main`, worktree `.claude/worktrees/z08m`, clean. `013397ca` the merge of `origin/main` (PRs #87, #88); `2e08b073` the
locale manifest regenerated and `save-v14.json`'s stateDigest set to the merged world's (9d9ecd21… → 6e0a215f…; 9 save tests failed on the
old value; G04's generator and `ComputeSaveDigest`).

Conflicts: `SaveDocument.cs`, `SaveGame.cs` keep `PlayerName`, `LeafDecay`, `GeneratorVersion`; version 14 current and oldest; main's
generator check and `ComputeSaveDigest`. `save-v13.json` removed (deleted here, edited on main); `save-v13-generator5.json` →
`save-v14-generator5.json` (version 14, `playerName` "Sam"); `SaveFixture.cs` takes main's `Read(name, generatorVersion)`;
`GeneratorMigrationTests` read the v14 fixtures. `GameDataTests` nouns 76 (flor, helecho, junco), phrases 210, checks 102, lessons 14.
`cefr/a1.txt` union. `locale/en/lessons.json` lessons' text with main's workbench key («press C») in `h14-camp`. `manifest.json` (both) and
`speech-checklist.md` regenerated. No other document conflicted. No duplicate JSON keys (array entries such as transitions not compared).

Bundle hash `953c0a51…bad56`; content loop `--grammar --speech` passed, 0 of 1954 speech files to render; baseline and goldens unmoved.

Checks: build 0 warnings; full (models) 16,250 passed, 1 failed (`GuideTurnTests.TheCursorTileIsNamedWhenTheGuideIsAskedWhatThisIs`,
OutOfMemoryException; passed alone); full without models 16,200 passed, 60 skipped; format clean; validate passes; A2 gate clean; licence
scan PASSED.

Not done: the runs in the game (lesson 1 from the title, sessions 2 and 4, save and load), screenshots, the lesson places under G04's land,
the scripted runs before and after.
