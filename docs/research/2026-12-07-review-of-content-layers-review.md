# A check of the outside review of the content-layers plans

Research report, 2026-12-07, written on `feature/content-layers` at `391d5118` (after CLm3, CL07, CL08 and core M125), with CL09's
worktree (`.claude/worktrees/cl09`, branch `CL09-names` at `40c2a0cd`) read but not touched. Read-only: no code, content or plan was
changed and no `dotnet` command was run. The facts come from reading the plan, ADR 0013 and 0011, the research report of 2026-12-02,
the findings logs, the code and the content, with small Python counts over the JSON.

**The question.** The owner received an adversarial review of the CL plans from another AI agent (Gemini; kept verbatim in
`.claude/briefs/gemini-review-2026-12-07.md`). For each of its points: is it right, and is it worth putting in the plan?

## Answer

About a third of the review is right and useful, a third is right but already handled (it was written before CL07, CL08, M125 and
CL09's design), and a third misreads the design or overstates a cost. Nothing in it should stop CL09 or change the PR #91 cut.

**Changes recommended, in priority order:**

1. **Before CL12: decide where a course's layout, manifest and support text live** (1.1, 4.3). The core already allows a layout file
   anywhere with its own content root and manifest place (`LayoutSource.Open(layoutFile, contentRoot)`, `LayoutSource.cs:51,70`); only the
   game's locator (`GameContentPaths.cs:31-38,122-125`, `GameContentRoot.cs:69-75`) and the plan's text assume one `content/layout.json` and
   one locale bundle. Amend plan section 2 and ADR 0013 section 3 now (text only, S): one `languages/<l2>/layout.json` and
   `languages/<l2>/manifest.json` per course, resolved against `content/`; the interface strings (`locales/`) and each course's support text
   (`languages/<l2>/support/`) as separate bundles. CL12 then writes the files at their final places; the `--language` choice in the
   locator and the locale split in code stay in CL15.
2. **Move CL20 ahead of CL12** (2.2, 4.2), depending on CL09 instead of CL12. Before the layout exists the recordings leave the bundle
   simply by moving out of `content/game-v1/speech/` to `content/speech/` (beside `speech-index.json`, which is already there); CL12 then
   moves them with the index. CL12 shrinks from about 1,907 manifest entries to about 149, every verified load stops holding about 182 MB
   of WAVs (`ContentLoader.cs:100-114`, the OOM in `docs/nlp/findings.md` M110), and CL20 must in any case replace the two
   `PhysicalFolder("speech/")` calls (`WorldStart.cs:169`, `SpeechRender/Program.cs:116`), which fall back to the wrong folder once speech
   is not in the bundle (2.1). Size unchanged (M). It goes on the next branch, after PR #91.
3. **Correct the plan's drift now** (3.8, 1.4, 1.2 last bullet; orchestrator, S): the status line (`content-layers-plan.md:7-9`, "Nothing is
   built"), "four milestones (M120 to M123)" (line 11; now M120 to M125), rule 3's "resolves to the NPC's own pool ... otherwise to the
   shared pool" (lines 75-76; the owner chose explicit pool references), and `focus` listed in both layers (lines 42 and 49; it maps
   prompts to phrase ids, so it is course data).
4. **Before CL13 and CL14 (not blocking CL12): an inventory of the game layer's words and course ids, and rule 2 amended** (1.2, 4.4).
   The game layer names Spanish lesson ids (`world.json:46` `pass.requiredLessons`; four objectives' `lesson` and `lessonStep`), Spanish
   verbs and phrase rows (`actions.json:5-12`, `procedures/pan.json`), Spanish words (`needs.json` `detail`, `equipment.json:8-13`) and
   English interface text (`world-options.json`, which the 2026-12-02 review missed). Rule 2 ("ids used only inside a course may stay in
   its language") is contradicted wherever the game layer names a lesson. Proposal: the pass list into `course.json`, the objective link
   inverted (the lesson step names the objective), a neutral action kind in the game with the verbs per course, the rest per the table
   below. Written into CL13's and CL14's rows before their briefs.
5. **Owner decision before CL15 (not urgent): how big the toy course is** (1.3 trap 1). Rule 6 makes `languages/xx` cover all 8 NPCs,
   98 prompts, 35 intents, 80 answer sets and 482 pools.
6. **Small notes for later briefs:** CL15's pseudo-locale must cover each course's support text too (3.5); language as a property of a
   world in Q01's folders, not `saves/<language>/` (3.6); CL17's `fmt` exclusions (3.8); a lint for an object action whose
   `dialogueIntent` names no pool (2.3); `hash` reporting the paths it adds or drops (3.7); `lexicon-report --layout` or a note in CL12.

**CL09 (running):** no change of scope. Its design already answers the review's 1.4: explicit pool references (no fallback), a lesson
pool's speaker in the lesson's `speakers` table (game data, no core change), and NPC copies of a shared pool recorded only for the NPCs
whose agents name it. Two small checks are worth asking for at its gate (see "Missed by the review").

**The PR #91 cut:** keep it (after CL09 and CLm4). The review's "merge Phase A now" is the plan already; what is left (CL12 onward)
goes to a new branch, starting with CL20 if item 2 is accepted.

**Not recommended:** splitting `villager` → `mayor` out of CL09 (2.4; CL09 already has it in separate commits), a core fallback for
shared pools (1.4.1), dropping the layout source or the hash guard (2.1), a core change for prompt-member overrides (1.3 trap 2).

## Point by point

### 1.1 One layout and one locale bundle for many languages

- **Verdict: partly correct.** The game's code is single-course: `GameContentPaths.Open` looks for one `content/layout.json`
  (`GameContentPaths.cs:122-125`) and `GameContentRoot.OpenLocale` for one `locale-layout.json` (`GameContentRoot.cs:69-75`); the
  locale bundle is one manifest holding interface and support files (`content/locale/manifest.json`: `ui`, `controls`, `keys`, `tips`,
  `feedback` beside `lessons`, `lines`, `phrases`, `checks`, `nouns`, `verbs`). The placeholder rule is as stated (ADR 0013 section 2: same
  names on both sides), so one layout cannot take `{l2}`. But the core is not the problem: `LayoutSource.Open(layoutFile, contentRoot)`
  takes a layout file anywhere and the file names its manifest's place (ADR 0013 section 2, `LayoutSource.cs:51,70`), so a layout per
  course already works. The research report (9.4) already put support text under each course to avoid the clash; the plan's CL12 row
  still says one locale layout.
- **Worth including: yes**, as a placement decision before CL12 (summary item 1), not as code now.

### 1.2 The game layer still holds language

- **`pass.requiredLessons` (`world.json:46`): correct.** 14 Spanish lesson ids, read by `PassData.cs:42`. **Include:** into `course.json`
  (CL14), since a German course has other lessons.
- **Objectives name a lesson and a step: correct** (`oven-wood.json:12-13`, `fruit-for-mar`, `water-for-plants`, `axe-handle`; checked by
  `GameDataValidator.cs:868-875`). **Include:** invert it (the course's lesson step names the objective id); CL14.
- **Actions and procedures: correct.** `actions.json:5-12` holds Spanish fixture nouns and verbs (`poner`, `echar`, `mezclar`, `sacar`,
  `abrir`); `procedures/pan.json` holds `do` verbs and phrase `row`s. CL13 says only "actions and procedures by id". **Include:** CL13's row
  says the game keeps a neutral action kind per (item, fixture) pair (put, pour, mix, take out, open) and the course maps kinds to verbs;
  the step's `row` and the chunk rows go to the course (CL14).
- **`world-options.json`: correct and missed by the 2026-12-02 review** (section 5 does not list it): English `label`, `hint` and
  `labels` (lines 8-64). **Include:** to `locales/<l1>/` by option id (CL14).
- **`needs.json` `detail`: correct** (`hambre`, `sed`, `sueño`, `salud`). Not in the research's list either. **Include:** course (CL14).
- **`equipment.json`: correct, partly covered.** Research section 5 names "the equipment slots' nouns", but no milestone row does.
  **Include:** course (CL14).
- **`focus` in both layers: correct** (plan lines 42 and 49; `baker.json:8-18` maps prompts to phrase ids). **Include:** fix line 42 now.
- **Rule 2's premise: correct.** Lesson ids are named by the game layer today. **Include:** amend rule 2 to "the game layer names no
  course id; links run from the course to the game", with the inventory in CL14's row.

### 1.3 Behaviour and prompt structure in the game layer

- **Trap 1 (toy course versus rule 6): correct.** Completeness both ways means `languages/xx` must define every pool, prompt, intent and
  answer set the 8 agents and prompts name (counted today: 482 pools, 98 prompts, 35 intents, 80 answer sets and 9 shared lists). **Owner decision:**
  (a) the toy course is generated (a stub per id, as the fuzz suite's `XxBundle.cs` builds a bundle in code) and regenerated when Spanish
  grows, keeping rule 6 strict; or (b) a course declares the NPCs and lessons it offers, completeness checks only those, and the game
  leaves the others silent. (a) is the cheaper proof; (b) is what a real German course with its own curriculum may need.
- **Trap 2 (overlays cannot override): correct as a description, wrong as a blocker.** `PromptShorthand` refuses a member given in both
  files and defaults in an overlay (`PromptShorthand.cs:109-110,163-165`), by design (ADR 0013 section 5). Nothing stops CL14 from putting
  `mode` and `difficulty` in the course half; only the split of members is a choice. **Include:** one line in CL14's notes on which members
  each half owns; no core change.

### 1.4 CL09's shared small talk

- **1 (no fallback in `AgentShorthand`): correct about the code** (literal `{name}` substitution, `AgentShorthand.cs:192-205`; unused
  `with` keys refused, M124 finding), **stale for CL09**: the owner's convention and CL09's brief use explicit pool references, no
  fallback. **Include:** reword rule 3 (summary item 3). No core milestone (and M125 is taken).
- **2 (shared pools recorded for every NPC): correct for the code the review read** (`SpeechLines.cs:130-141` on the branch), **stale
  for CL09**, which records copies only for the NPCs whose agents name the pool (`PoolUsers`, `BaseSpeaker` in CL09's `SpeechLines.cs`).
- **3 (no speaker field in the core): correct, not needed.** CL09 puts a lesson pool's speaker in the lesson file's `speakers` table
  (`NpcRoster.LessonSpeakers` in CL09), game data, no core change.

### 2.1 Keeping the hash unchanged in CL12

- **Verdict: mostly wrong.** The layout source's main job is to let the core read a layered tree without changing its formats (the
  alternative was a build step, rejected in research 9.1); hash invariance is the guard that the 1,900-file move lost nothing, and it
  costs nothing more. The cost is sunk (CL10, CL11, CL21 done). The error-rewriting regex (`ContentLoader.cs:168-191`) is built only when
  a load fails, so its size does not matter. Old virtual paths do persist; the core's (`agents/`, `dialogue/`) are its format, and the
  game's host-file virtual paths could be renamed later in a declared change. **Correct:** `PhysicalFolder("speech/")`
  (`GameContentRoot.cs:47-59`) falls back to `content/speech/` once speech is not in the bundle. **Include:** in CL20's row (summary item 2).

### 2.2 CL20 too late

- **Verdict: correct.** Every verified load copies the host files, WAVs included (`ContentLoader.cs:100-114`); M110's long fuzz run hit an
  OOM (`docs/nlp/findings.md:180-181`). The claim that CL09 rewrites 1,758 provenance entries is now moot (it does it by tool, today).
  **Include: yes**, CL20 before CL12 (summary item 2). "Right after Phase A" is too early only because CL09 renames the files.

### 2.3 The `variantPoolId` default depends on the dialogue

- **Verdict: correct in principle, no case today.** `AgentShorthand.cs:208-229` adds the pool only when one exists; after CL07 the agents
  and modules hold 561 bare actions, 167 object actions without `variantPoolId` (every one names an existing pool) and 47 explicit ones.
  The CLm1b break was in the fuzz harness. **Include (small):** a check (game validator or authoring `check`, CL14) that an object action
  whose `dialogueIntent` names no pool writes `"variantPoolId": null`, so a pool added later cannot add a draw unseen.

### 2.4 CL09 overstuffed

- **Verdict: stale.** The plan put the rename in the same migration on purpose (each name renamed once, section 4.3). CL09 is running
  with separate commits: the tool, the code renames, the content, the goldens (its brief; commits `6cf50a2f`, `40c2a0cd`). Splitting now
  costs a second rename. **Delimiter point: partly correct.** Line ids now have up to four levels (`small_talk.weather.1.mucho-frio.baker`
  in CL09); collisions are caught by `SpeechLines`' duplicate-id check, and the owner's convention is the rule. See "Missed" for a small
  disjointness check. **Include:** no change.

### 2.5 Replayable migrations and the long branch

- **Rule 7 does not fit code: wrong.** Rule 7 covers content rewrites only (plan line 88: "every content rewrite"); C# changes merge as
  code. CL09 follows it (`content migrate names`).
- **Merge Phase A now: stale.** PR #91 leaves draft after CL09 and CLm4; the history (three main merges, two renumbers, the `negated`
  merge miss) is accurate, and the reserved block M120 to M139 already stops the renumbering.
- **CL05's goldens on live content: correct** (re-recorded in CLm1, and with CL07, CL09, CL12; `docs/game/findings.md:204`). **Include:
  optional, S**: goldens on a small fixture bundle plus one clean-exit smoke run on the live content. Low priority.

### Section 3

1. **CL08's guard impossible: stale.** CL08 dropped the pair from 50 of 98 prompts and left the others as written; the guard held
   (`docs/game/findings.md:343-350`). No change.
2. **CL19 before CL12 is double work: partly correct, small.** The generated sheet and the notes file would be written at `content/`
   and moved by CL12's command; paths are in one place (`GameContentPaths`). **Include: optional**, run CL19 after CL12.
3. **The Spanish pack embeds a game file: correct, already known** (`Vocaterra.Nlp.Es.csproj:31`; the German report 3.2 lists it). CL11
   reduced it to one property that CL12 changes. **Include: no** in this series; it belongs to a German pack's own milestones.
4. **Two English sources for nouns: partly correct.** Plan line 61 ("item words by neutral id" in the locale) and the support text's
   `noun.<lemma>` glosses (`content/locale/en/nouns.json`) are different things, but the plan does not say which the interface shows, and
   lemmas and items are not 1:1 (`roast-apple` makes `manzana`, `recipes.json`). **Include:** one line in CL14: the course's `nouns.json`
   maps item ids to lemmas, `support/<l1>/` glosses lemmas, and `locales/<l1>/` holds item names only if the interface shows L1 names.
5. **The pseudo-locale misses the support text: correct.** `LocaleText` falls back to `en` (`LocaleBundle.cs:115`). **Include:** CL15's
   note: `strings pseudo` writes `locales/qps/` and every course's `support/qps/`.
6. **Language profiles against Q01's worlds: partly correct.** The plan already says "fitted to Q01's world folders" (CL15 row), but
   "save profiles per language" reads as folders. **Include:** CL15's row: the course (language and bundle hash) is a property of a world,
   shown and filtered in the Load list; no `saves/<language>/`.
7. **`hash` writes whatever a wrong layout gives: partly correct, low risk.** A non-optional mapping that matches nothing is refused
   (ADR 0013 section 2); only an `optional` one can drop files silently, and CL12's guard is a byte-identical manifest. **Include (small,
   later):** `hash` prints the paths it adds and drops against the old manifest.
8. **Doc drift: correct** (status line, M120 to M123). The 2026-12-02 research report is a record and stays. CL17's `fmt` must exclude
   `manifest.json`, `provenance.json`, `speech-index.json` and generated files. **Include:** summary item 3 and CL17's note.

### Section 4

1. **Land Phase A: stale**, planned as the PR #91 cut.
2. **CL20 first: yes**, after CL09 (summary item 2).
3. **Per-course layout and split locale before CL12: yes for the placement, no for the code** (summary item 1).
4. **What the game layer owns: yes**, before CL13 and CL14 (summary item 4); the toy course's size is an owner decision (1.3).
5. **De-risk CL09: stale** (1.4, 2.4).
6. **Narrow CL17 and CL18: owner decision.** Question: keep `strings export` and `import` (PO, XLIFF, CSV) in CL17, or defer them until a
   translator or second course exists? Options: keep (CL17 stays L) or defer (CL17 nearer M, a later row for the formats). CL18 is only a
   re-plan and costs little; keep it.

## Missed by the review

- **CL09, owners must be disjoint.** `NpcEntry.OwnsPool` matches `<npc id>.` as a prefix, and a lesson's `speakers` table maps lesson
  pools; a lesson id or module owner equal to an NPC id, or a `speakers` key that does not start with its lesson id, would give the wrong
  voice without an error (a later lesson's table also overwrites an earlier one's entry silently). Ask CL09's gate for a validator check:
  NPC ids, lesson ids and module owners disjoint; each `speakers` key starts with its lesson id and appears once.
- **CL09, the base voice of a shared pool.** When the guide does not say a shared pool, its base recording is in the voice of "the first
  NPC in the index's order" (CL09's `BaseSpeaker`), so adding or reordering NPCs changes which file is the base and asks for a new
  recording. Acceptable; record it in CL09's finding so CL20's freshness test is not a surprise.
- **CL12's brief:** the folders CL07 to CL09 added (`behaviours/` to the game layer; `answer-sets/shared/` and the `small_talk.*` pools to
  the course) are not named in CL12's note (plan section 4.3), and `lexicon-report` still takes no `--layout` (M123's "not done").
- **Rule 6 and new NPCs.** With completeness both ways, every game-layer addition (a ninth NPC) fails every course until each covers it;
  that is the rule's intent, but the CL17 `new npc` command should write the course stubs too.

## Sources

- The review: `.claude/briefs/gemini-review-2026-12-07.md`.
- Plans and decisions: `docs/game/content-layers-plan.md`, `docs/nlp/adr/0013-bundle-source-and-layout.md`, ADR 0011,
  `docs/research/2026-12-02-content-structure.md`, D-game-41 in `docs/game/decisions.md`, `docs/game/findings.md` (CL entries),
  `docs/nlp/findings.md` (M110, M120 to M125), `.claude/briefs/cl09-names.md`.
- Code: `src/Vocaterra.Game.Core/Content/{GameContentPaths,GameContentRoot,LocaleBundle}.cs`,
  `src/Vocaterra.Nlp/Content/{LayoutSource,ContentLoader,AgentShorthand,PromptShorthand}.cs`,
  `src/Vocaterra.Game.Core/Language/Speech/SpeechLines.cs` (the branch's and CL09's), CL09's `NpcRoster.cs`,
  `src/Vocaterra.Nlp.Es/Vocaterra.Nlp.Es.csproj`.
- Content: `content/game-v1/game/{world,world-options,needs,equipment,actions}.json`, `game/objectives/`, `game/procedures/pan.json`,
  `game/npcs/baker.json`, `dialogue/dialogue.json`, `agents/`, `behaviours/`, `content/locale/`.
