# Content in layers: the CL series

A plan written on 2026-12-02 at the owner's request, from a review of `content/` on `main` at `f2e4ad8a`. The review, its numbers and
the reasons for each choice are in [the research report](../research/2026-12-02-content-structure.md). This document is the living
plan: the target layout, the rules, the milestones and their progress.

**Status (2026-12-02):** registered (D-game-41), with CL19 and CL20 added the same day from the owner's answers (section 5). Nothing
is built. The owner picks the first milestone; until then no content or code
changes.
- **Branch:** `feature/content-layers`, cut from `main` at `f2e4ad8a` (worktree `.claude/worktrees/content-layers`).
- **Commit prefix:** `CL<nn>:`. The core's four milestones also carry their core id, for example `CL02 (M120):`.
- **Not `main`:** as with every feature branch, nothing is pushed to `main`; the owner merges by pull request.

## 1. The goal

**What the owner asked for:**
- content that is easy to add to;
- no copies, such as the same dialogue in every NPC;
- one name for one thing (`agents/` against `npcs/`);
- the game kept apart from the language;
- the language learnt (L2) and the language of the game (L1) both pluggable: "I want English Locale, so I can learn German, instead of
  Spanish";
- tools for managing dialogue and lessons.

**The owner's choices (2026-12-02, D-game-41):**
- the layout is by layer;
- an authoring CLI comes first and the Studio after, on one library;
- the series makes the languages pluggable and proves it without German;
- this plan is registered first, and nothing is built until the owner picks a milestone.

**What it is not:**
- It does not add German. A German course is a separate decision (the German report's decisions 1 and 4 to 7 stay open).
- It does not touch C09.
- It does not make a menu choice for the language. The flags and the settings file come first.

## 2. The target layout

```
content/
  game/                     ids, numbers and rules only: no word the learner reads
    npcs/index.json
    npcs/<id>/npc.json        figure, focus, patience: no text
    npcs/<id>/behaviour.json  the agent: states and transitions, including shared modules
    npcs/<id>/prompts.json    each prompt's structure: allowed intents, answer set, slots
    behaviours/<module>.json  shared transitions: smalltalk, weather, orders, hand-over, trade, directions
    objectives/ items/ world/ events/ scene.json tips.json ...
  languages/<l2>/           a course: everything for learning that language
    course.json               language, pack, levels and their tenses, ceiling, default voices
    npcs/<id>/npc.json        label, name, voice, focus words, slot values
    npcs/<id>/lines.json      the NPC's own dialogue pools
    npcs/<id>/prompts.json    each prompt's text
    lessons/index.json
    lessons/<id>/{lesson.json, prompts.json, answers.json, lines.json}
    lines/                    shared pools (small talk, weather, feedback)
    intents/ answers/ phrases.json words.json nouns.json places.json checks.json
    phrase-notes.json         learner errors, situations, review marks: outside the hash (CL19; working name)
    PHRASES.md                the phrase sheet, generated from the data (CL19)
    reference/{lexicon/, cefr/, evaluation.json, feedback.json}
    speech/ speech-index.json grammar/   generated, outside the hash (the speech since CL20)
    support/<l1>/             the explanations of this course in that L1 (outside the hash)
  locales/<l1>/             interface strings: ui, controls, keys, tips, feedback; item words by neutral id
  schema/                   the game's schemas and the core's
  layout.json               virtual path to physical file, for the core (CL10)
```

## 3. The rules

1. **The game layer holds no word the learner reads.** It holds only ids, numbers, enums and the shape of the behaviour; a guard test
   enforces it (CL14).
2. **Neutral ids in the game layer.** Ids the game layer uses are language-neutral: `wood`, not `madera` (CL13). Ids used only
   inside a course, such as phrase and lesson ids, may stay in that course's language.
3. **Every fact once.**
   - **Shared transitions:** a state lists `{ "include": "smalltalk" }` where those transitions belong. The include is expanded in
     place, because transitions are tried in order.
   - **Shared lines:** a module's line resolves to the NPC's own pool when it has one, and otherwise to the shared pool, which is
     recorded in each NPC's voice.
   - **Defaults:** line ids, pool ids, `variantPoolId` and the pool counts are filled in by the loader.
   - **Shared answers:** «ayuda» and «no sé» are written once and included by each answer set.
4. **The core sees one bundle with one language** (ADR 0011).
   - **The layout file:** `layout.json` maps the core's virtual paths (`agents/baker.json`) to physical files
     (`game/npcs/baker/behaviour.json`).
   - **The manifest:** it keeps the virtual paths, so a move that leaves the bytes untouched also leaves the hash untouched.
   - **Errors:** they name the physical file.
5. **The hash covers what the core and the game's logic read.** Recordings, review notes and generated views (`PHRASES.md`, the speech
   checklist) sit beside the bundle with checks of their own, and generated files say so (CL19, CL20).
6. **Completeness both ways.** The course covers every id the game layer names, and each `support/<l1>/` covers every line, step,
   phrase and check of its course (CL14).
7. **A rewrite is a command, never a hand edit.** Every content rewrite in this series is a re-runnable migration command, so a
   branch that lands later replays it on its own tip.
8. **No save backward compatibility** (the owner's rule).
   - **Changed ids:** a content change of ids drops the old records at a non-strict load (X01).
   - **Changed save format:** a change of the save format raises the save version and refuses older saves, with no migration code.
   - **Fixtures:** they are re-recorded.

**Adding a language** then means:
1. a course folder (`content new course <l2>`, CL17);
2. a pack registered in `GameLanguages`;
3. `content coverage --language <l2>` run until it lists nothing.

**Adding a locale** means `locales/<l1>/` plus `support/<l1>/` in each course, checked with `content coverage --locale <l1>`.

## 4. The milestones

| ID | What | Depends on | Size | Model | Status |
| --- | --- | --- | --- | --- | --- |
| CL00 | The series registered: the review, this plan, D-game-41, the core rows M120 to M123, the index rows, the handover | none | S | orchestrator | done 2026-12-02 |
| CL01 | One content locator: the content root resolved in one place (`VOCATERRA_CONTENT_DIR`, else the repository's `content/`), used by the tests and the scripts; the game's host-file paths in one table. No file moves | none | S | Haiku 5.5 | done 2026-12-02 (merge `8baac6ec`; Haiku 5.5, high effort) |
| CL02 | Core (M120): the agent shorthand: a positional `include` of a module from `behaviours/` with an `{npc}` parameter, `anyState` as sugar for an include in every state, an action as a bare pool id, `variantPools` derived from the dialogue (an explicit count must agree); the converter CL07 uses | none | M | Sonnet 5.5, high | done 2026-12-02 (merge `60aa1a10`; Sonnet 5.5, high effort; core M120) |
| CL03 | Core (M121): defaults (`lineId` `<pool>.<n>`, `poolId` its key, `variantPoolId` the `dialogueIntent`, with an explicit `null` for none); dialects once per answer set; shared answer lists included by name; prompt defaults; several files per kind for intents, prompts and dialogue | none | M | Sonnet 5.5, medium | done 2026-12-02 (merge `eb66df64`; Sonnet 5.5, medium; core M121) |
| CL04 | JSON schemas for the core's formats, the shorthand included, mapped to editors by glob (no `$schema` key is added to the core's files) | none | S | Haiku 5.5 | done 2026-12-02 (merge `1e8dbd38`; Haiku 5.5) |
| CL05 | The authoring library (`tools/Vocaterra.Authoring`) and a read-only CLI: `check --watch`, `refs <id>`, `graph <npc>`, `talk <npc>`, `lesson <id>` | CL01 | M | Sonnet 5.5, medium | done 2026-12-02 (merge `8a9283a2`; Sonnet 5.5, medium) |
| CL06 | Housekeeping: the design prose moved out of hashed data; `effects.json` optional (core: M122); one key style | none | S | Haiku 5.5 | done 2026-12-02 (merge `97b999ed`; Haiku 5.5; core M122; stopped and resumed by the owner) |
| CL07 | The agents migrated to behaviour modules by `content migrate agents` | CL02, the Z series in `main` | M | Sonnet 5.5, medium | done 2026-12-07 (merge `f525ce88` with core M125, 17,178 passed) |
| CL08 | Dialogue, answer sets and prompts migrated to CL03's defaults by `content migrate defaults` | CL03, the Z series in `main` | S | Haiku 5.5 | done 2026-12-07 (merge `ffd28d69`, 17,151 passed) |
| CL09 | Shared small talk with a per-NPC override; one naming convention; the NPC `villager` renamed `mayor` (owner, 2026-12-02); the speech files and glosses renamed, with no new recording | CL07, CL08 | L | Sonnet 5.5, high | in progress (2026-12-07; names `<owner>.<name>`, D-game-41; brief `.claude/briefs/cl09-names.md`) |
| CL10 | Core (M123): an `IBundleSource` seam with a directory source (today) and a layout source (`layout.json`); ContentBuilder takes the layout; ADR 0013 | CL03 | M | Sonnet 5.5, high | done 2026-12-02 (merge `028955aa`; Sonnet 5.5, high; core M123, ADR 0013) |
| CL11 | The game, host, speech renderer and scripts read through the source; the content root replaces "the bundle directory"; the locale found through the root; the Spanish pack's embedded seed path in one MSBuild property | CL01, CL10 | M | Sonnet 5.5, medium | done 2026-12-02 (merge `81d2cd91`; Sonnet 5.5, medium) |
| CL12 | The move to `game/`, `languages/es/`, `locales/en/` and `languages/es/support/en/` by `content migrate layout`, with every byte unchanged; scripts, CI, agent definitions, `CLAUDE.md` and documents updated; a README per layer | CL09, CL11 | M | Sonnet 5.5, medium | proposed |
| CL13 | Neutral world ids (T03 redone from `ff7f0fc9`): recipes, stations, objectives, lesson points, host events, actions and procedures by id; the course's `nouns.json` maps ids to lemmas, and lemmas map back to ids at the NLP boundary (slots, `slotReplies`) | CL12 | L | Sonnet 5.5, high | proposed |
| CL14 | Per-NPC and per-lesson folders; the game and course split (the NPCs' names and labels set per course, the same in every course unless one changes them (owner, 2026-12-02); slot values and place labels to the course; `places.json`, `course.json`); the "ids only" guard; the completeness validators | CL13 | L | Sonnet 5.5, high | proposed |
| CL15 | `--language` and `--locale` in the game, the host, the CLI and the scripts; save profiles per language (T04 redone from `0a15bee4`, fitted to Q01's world folders); voices and the speech table per course; the manifest's `language` written; the content gate per course; the toy course `languages/xx` and the pseudo-locale `locales/qps` | CL14, CL20 | L | Sonnet 5.5, high | proposed |
| CL16 | Spanish-shaped code into course data: the tenses per level and the ceiling (`LessonBook`) into `course.json`; the address-pronoun roles optional; the `Spanish*` names in the game renamed | CL15 | M | Sonnet 5.5, medium | proposed |
| CL17 | The CLI's writing commands: `new npc`, `new lesson`, `new objective`, `new course`, `new locale`; `rename`; `fmt` and `fmt --check` in the gate; `coverage`; `strings export` and `strings import` (PO, XLIFF, CSV) | CL05, CL14 | L | Sonnet 5.5, high | proposed |
| CL18 | The Studio re-planned: the 2026-11-04 plan (ST01 to ST08) reworked for the library and the new layout, with `fmt` in place of its byte-preserving writer; its milestones registered then | CL17 | L | Sonnet 5.5, high | proposed |
| CL19 | The phrase sheet generated (owner, 2026-12-02; section 5.1): its four sheet-only columns (the learner error, the NPC and situation, the reviewer, the date) moved by a replayable migration into a course file outside the hash; `content phrases` writes `PHRASES.md` from the phrase data, that file and the support text, with a "generated, do not edit" header; `PhraseSheetTests` checks the committed sheet is current; the grammar check reads the learner errors from the data; D-game-10, `CLAUDE.md` and `content/README.md` amended | CL05, the Z series in `main` | M | Sonnet 5.5, medium | proposed |
| CL20 | The recordings out of the bundle's hash (owner, 2026-12-02; section 5.2): the WAVs (the noun cards included) and `speech-index.json` in `languages/es/speech/`, not mapped into the bundle, so the manifest and provenance lose their 1,758 speech entries (a declared hash change, once); the game and SpeechRender read and write there; a C# freshness test (every line and card has a recording made from its current text and its speaker's current voice; every file matches its checksum); the game logs a stale or missing recording; the index's hash in the session log and the playtest build; no rehash after a render | CL12 | M | Sonnet 5.5, medium | proposed |
| CLm1 | The core milestones renumbered M105 to M108 → M109 to M112 (now M120 to M123) (owner, 2026-12-04; `main` took M105 to M108 for the Z series), then `origin/main` (PRs #87 to #89, Z01 to Z08) merged in: conflicts resolved, CL06's prose move and key style applied to the new content, the bundle rehashed, the content loop run | CL11 | M | Sonnet 5.5, medium | done 2026-12-04 (merge `371b74fd`, 16,830 passed; brief `.claude/briefs/clm1-main-merge.md`) |
| CLm1b | CI's fuzz suite after CLm1 (run 47340229366): the harness's `fuzz_plain` action takes an explicit `"variantPoolId": null`, since CL03's default gives it an undefined pool | CLm1 | S | Haiku 5.5 | done 2026-12-04 (merge `392543d5`, 16,830 passed; fuzz suite 145/145) |
| CL21 | Core (M124): the content tool's `grammar` command takes `--layout`, as `validate` and `hash` do (found by CL11; owner, 2026-12-04) | CL10 | S | Haiku 5.5 | done 2026-12-04 (merge `dcd371a0`, 16,833 passed; core M124) |
| CLm2 | The core milestones renumbered M109 to M113 → M120 to M124, with M120 to M139 reserved (owner, 2026-12-04; `main` took M109 and M110), then `origin/main` (PR #90: Z09 to Z11) merged in, as CLm1 | CL21 | M | Sonnet 5.5, medium | done 2026-12-05 (merge `ce5aeafc`, 16,990 passed; report `.claude/briefs/clm2-report-partial.md`) |
| CLm3 | `origin/main` merged in (PRs #93 to #95: Z11 and Z11b, dev-velocity phases 1 to 4 (gate scopes, `gate-check`, the worktree pool, CI's matrix), phase 5 (`Vocaterra.World.Tests` split out, partial classes)), as CLm2; the series' code carried into main's new structure | CLm2 | M | Sonnet 5.5, medium | done 2026-12-07 (merge `a81da2a9`, gated `--pr`: 17,119 passed, fuzz 149) |

### 4.1 Order and what can run alongside the Z series

- **Can run now:**
  - **Which:** CL01 to CL06, and CL10 once CL03 is done. They move no content, so they can run beside `feature/lessons`, within the
    owner's agent limit.
  - **CL06:** it edits only prose and metadata fields, by a command that can be replayed if the Z series lands first.
  - **How they are proved:** the core's three (CL02, CL03 and CL10) each prove that they change nothing for today's files.
- **Wait for the Z series:** CL07 to CL09, CL12 to CL14, CL19 and CL20 rewrite or move content, so they wait until the Z series (Z07
  to Z10 on `feature/lessons`) is in `main`.
- **CL09 comes first among the rewrites,** before the owner starts marking the speech checklist. Today none of the 1,758 files is
  marked, so a rename loses nothing.
- **Phase by phase:**
  - A: CL01 to CL06;
  - B: CL07 to CL09 and CL19;
  - C: CL10 to CL12, then CL20;
  - D: CL13 and CL14;
  - E: CL15 and CL16;
  - F: CL17 and CL18.

  Phase F's CL17 can start once CL14 is done; CL05 is in place since Phase A.

### 4.2 Each milestone's guard

The usual checks apply to each milestone:
- `scripts/content-loop.sh` when content changes;
- `scripts/test.sh full`;
- the merge gate (`GATE_TARGET=feature/content-layers scripts/merge-gate.sh "CL<nn>:<branch>"`).

On top of them, each milestone has its own guard:

- **CL01:** the suite and the gate are unchanged. A test refuses `content/game-v1` written anywhere but the locator.
- **CL02:** each of today's 8 agents goes through the converter and back.
  - **The proof:** `Expand(Convert(agent))` deep-equals the `AgentDefinition` loaded today, for all 8.
  - **Unchanged:** today's files still load unchanged, and the game's every-state rules read the expanded definition.
- **CL03:** the catalogs loaded from today's files are identical (canonical JSON before and after).
  - **The fuzz schema test** (O15) learns the new optional fields.
  - **The goldens** are unchanged.
- **CL04:** every core file validates against its schema, tested as `ContentSchemaTests` tests the game's.
- **CL05:** golden tests of each command's output. `talk --script` replays a fixed transcript.
- **CL06:** a test refuses long prose in hashed files, and the bundle loads without `effects/effects.json`. The goldens are unchanged
  apart from the hash.
- **CL07 and CL08:** the expanded objects are identical. The commit is a rehash only.
- **CL09:** a declared change.
  - **Commits:** the goldens are re-recorded in a commit of their own.
  - **Checks:** every line has a gloss and a speech file, and the checklist is regenerated.
  - **Pool sizes:** they do not change where identical families merge, so the variant draws stay the same.
- **CL10:** a directory source and an identity layout give the same hash and the same objects.
- **CL11:** the same hash and objects. The scripted runs give the same transcripts.
- **CL12:** `manifest.json` is byte-identical, the hash is identical, the full suite and the scripted runs are unchanged, and a
  strict save of the day before loads.
- **CL13:** the scripted runs are unchanged apart from ids.
  - **Saves:** if the save format changes, the save version is raised, older saves are refused and the fixtures are re-recorded.
- **CL14:** the guard test and both completeness validators pass, and the scripted runs are unchanged.
- **CL15:** the toy course passes validation, completeness and one scripted run through an NPC and a lesson.
  - **Spanish:** its transcripts are unchanged.
  - **The pseudo-locale:** its screenshot tour shows no unbracketed English.
- **CL16:** a lesson with the toy course's own tenses runs, and Spanish is unchanged.
- **CL17:** `fmt --check` is clean in the gate.
  - **Renames:** a rename and its reverse are byte-identical, and every reference, gloss and recording follows a rename.
  - **New files:** `new ...` followed by `check` is clean.
- **CL18:** the re-plan is accepted by the owner.
- **CL19:** nothing is lost.
  - **Every cell:** each cell of today's sheet is found in the phrase data, the notes file or the support text.
  - **The sheet:** the generated sheet matches today's row for row, apart from its header.
  - **Unchanged:** the grammar check's strings file, and the bundle hash (the sheet and the notes are outside the bundle).
- **CL20:** the recordings and the index move with their bytes unchanged.
  - **The bundle:** the manifest and provenance lose exactly the speech entries; the hash changes once, as a declared change.
  - **Freshness:** the new test passes on today's recordings, and fails on a fixture whose line was edited without a new recording.
  - **The game:** a scripted run plays the same recordings, with no `voice: missing`.

### 4.3 Notes for the briefs

- **CL02, modules and order.**
  - **Where modules live:** they live in a new folder, `behaviours/`, because the agent glob reads `agents/` at any depth.
  - **Where an include goes:** an include expands where it stands. `anyState` takes a position, at the start or the end of each
    state.
  - **Reused later:** the converter that CL02's proof uses is the one CL07 runs.
- **CL03, a default that would draw.** An action that has no pool today must keep none, because a new pool would add a draw and move
  every later variant. The default therefore applies only where the action's `dialogueIntent` names a pool, and `null` opts out.
  Today all 793 actions name one.
- **CL05, one entry point.** The new verbs go through `scripts/content.sh`, which hands the core's verbs (`validate`, `lint`, ...) to
  ContentBuilder as today and the new ones to the authoring CLI.
  - **`talk`:** it uses `NpcService` with the fixed time and seed of a `--transcript` run, prints the verdict, the reply, its English
    gloss and the state change, and can fire host events (`/event baker.delivered`).
  - **`lesson`:** it prints each step, its prompt, the accepted answers, the spoken lines and the English text, as a script a person
    can review.
- **CL06, prose.** The prose goes to the manual or to the layer READMEs, outside the hash. An `about` stays at one line.
- **CL09, shared pools.**
  - **Identical families first:** the 13 families that are word for word the same in every NPC merge first. The rest keep overrides.
  - **The naming convention:** proposed in the milestone and agreed with the owner. The plan suggests `<owner>.<name>` everywhere,
    the owner being an NPC id, a lesson id or a shared module, with a lesson line's speaker in its data and not in its name.
  - **The lint:** its `--host-pools 'guide.*'` follows the new lesson prefix.
  - **`villager` becomes `mayor`** (owner, 2026-12-02; the NPC's label is «Alcalde»). It is done in the same migration as the
    convention, so that each pool, prompt, host event, gloss and recording is renamed once (`villager_greet` straight to `mayor.greet`).
    - **What it reaches:**
      - the NPC's and the agent's ids and files;
      - 191 speech files;
      - the figure (`NpcFigures`, `BlockCell.FaceVillager`) and `NpcService.VillagerAgent`;
      - 37 source files and 126 test files (counted 2026-12-02);
      - the scripted runs;
      - the living documents. The records keep the old name.
    - **Old saves:** an old save loses the villager's conversation state at a non-strict load (X01), as the owner's rule allows.
  - **The shopkeeper's prefixes:** its `shop_` and `stall-` follow the convention, so they become its id.
- **CL10, composition.** CL03's several files per kind already lets the layout map each physical file to a virtual file of its own.
  - **Composing within an object:** only one object put together from two layers, a prompt's structure and its text, needs composing
    by id. A field given twice is an error.
  - **The ADR** settles how a composed entry is hashed.
- **CL12, mixed files.** A file that still mixes the layers moves whole to its main layer (an NPC file to `game/npcs/<id>/npc.json`)
  and is split in CL14.
  - **The bundle id:** it stays `game-v1`.
  - **The core's moves:** `agents/` goes to the game layer; intents, prompts, dialogue, answer sets, the lexicon, the CEFR lists,
    evaluation and feedback go to the course.
- **CL15, the toy pieces.** The toy course uses the core's `Xx` pack (`tests/Vocaterra.Nlp.Fuzzing.Tests/Languages/Xx/`), registered
  only in tests. The pseudo-locale is generated from English (`strings pseudo`).
- **Each milestone's brief** names the files it may touch and its guard. The core's milestones follow `docs/nlp/changing-the-core.md`.

## 5. The open questions and the owner's answers

All four are answered (D-game-41's later part); none blocks Phase A.

**Answered (owner, 2026-12-02):**
- **`villager` is renamed `mayor`** in CL09. The shopkeeper's prefixes follow the convention (section 4.3).
- **NPC names and labels are set per course** (CL14). Every course uses the same names unless it changes them.

**Agreed (owner, 2026-12-02: "yes to both, add them to the milestones"): CL19 and CL20.** Both follow one principle (rule 5):
- **The hash covers what the core and the game's logic read.**
- **Everything else sits beside it, with checks of its own:** recordings, review notes and generated views.

### 5.1 `PHRASES.md`: generated from the data (CL19)

**What it is.** The phrase sheet: one row for each of the 184 phrases the learner says or hears. D-game-10 made it the hand-written
source of truth, and D-game-12 records each row's review in it.
- **Copies:**
  - **Who reads what:** the game never reads it; it reads `game/phrases.json`, the "runtime copy", and the English in
    `locale/en/phrases.json`.
  - **The test:** `PhraseSheetTests` checks row by row that the three files agree.
  - **The order of work:** the manual says to add a row to the sheet first and then to copy it into both files. All 30 commits that
    touched it were hand edits of all three.
- **Four columns exist only in the sheet:**
  - the learner error (89 rows), which the grammar check parses straight out of the Markdown
    (`src/Vocaterra.Host/GrammarStringsExtractor.cs`);
  - the NPC and situation (184 rows);
  - the reviewer, which is `llm-opus (provisional)` for 155 rows and `pending` for 29;
  - the date.

**Decided: keep the sheet as a view, and generate it.**
- **The cost today:** each fact is typed three times and held equal by a test.
- **The cost later:** a hand-written Markdown table per course, with an English column, would put the L1 into the course and repeat
  the three-way copy for every language.

**The steps:**
1. **Move the sheet-only columns.** The learner error, the situation and the review marks move into a course file outside the
   hash, because no game logic reads them. A review sign-off then does not change the bundle.
2. **Generate the sheet.** `content phrases` writes `PHRASES.md` from the phrase data, that file and the support text, with a
   "generated, do not edit" header. `PhraseSheetTests` becomes "the committed sheet is current", as the speech checklist is
   generated today.
3. **Point the grammar check at the data:** the extractor reads the learner errors from the data.
4. **Amend D-game-10:** the course's phrase data is the source of truth, and each course gets its own generated sheet.

**When:** CL19, in Phase B. The lessons series still edits the sheet by hand, so it waits for the Z series and runs as a migration
that can be replayed.

### 5.2 The generated speech: out of the bundle's hash (CL20)

**What it costs today.**
- **Size:** the recordings are 1,758 of the manifest's 1,907 entries and of provenance's 1,906 items. Each `hash` run reads their
  165 MB.
- **Re-recording moves the hash:** the hash covers the WAVs' raw bytes. So redoing a recording without changing any line (a cut-off
  found while listening, a new gain, a new voice) changes the content hash. That has three effects:
  - saves made before it go through a migration at load;
  - strict and playtest saves are refused;
  - the content hash in every verdict, replay record and report changes, though nothing the core evaluates has changed.
- **What the hash does not protect** is what matters most: that a recording says its line's current words. Nothing checks that.
  - **A text edit without a new recording** plays the old audio without a sign.
  - **The checks that exist** cover something else: the game plays nothing for a missing file
    (`src/Vocaterra.Game.Core/Language/Speech/NpcVoice.cs`), and the renderer compares inputs only to decide what to record again.

**Decided: pin the recordings with their own index, not the bundle's hash.** The index already records each file's text,
speaker, voice, speed, model and checksum.

**The steps:**
1. **Move the recordings out of the hashed set.** They and the index move to `languages/<l2>/speech/`, outside the bundle's
   manifest; with the layout file, they are simply not mapped into the bundle.
2. **Add a C# test**, run in the suite and the gate. It checks that every line and every noun card has a recording made from its
   current text and its speaker's current voice, and that every file matches its checksum. The game logs a stale or missing recording
   and plays nothing.
3. **Record the index's own hash** in the session log and the playtest build, so a playtest still knows which audio it used.

**What it changes:**
- **Saves and the hash:** re-recording no longer touches saves or the content hash.
- **Size:** the manifest and provenance shrink by about 92 percent.
- **M122:** it drops its provenance rule and keeps only the optional effects file (the core plan's row, changed 2026-12-02).

**When:** CL20, after CL12, once the lessons series has added its recordings. The hash changes there once, as a declared change.

## 6. Progress

Each milestone's status is kept in section 4's table and in [the implementation plan](implementation-plan.md) section 4.20, and its
findings go in [the findings log](findings.md). The open handover for the series is in [the handovers](../handovers/README.md).
