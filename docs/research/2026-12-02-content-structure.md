# Content structure: a review of `content/` and a plan in layers

Research report, 2026-12-02, written on `feature/content-layers` from `main` at `f2e4ad8a` (after PR #88). It answers the owner's request in
section 1. No code or content was changed and no `dotnet` command was run. The facts come from reading the content, the loaders and the
scripts with `grep` and `sed`, and from small Python counts over the JSON. The plan it led to is the living
[content-layers plan](../game/content-layers-plan.md) (the CL series), and the owner's choices are D-game-41 in
[the game's decisions](../game/decisions.md).

## 1. The request and the owner's answers

> Ok I need you to do a comprehensive review of the @content/ folder and identify anywhere we can improve in how we are separating
> content. This includes reducing duplication, e.g. duplicated dialogue options across npcs. Inconsistent naming, e.g
> @content/game-v1/agents/ but they should really be called npcs. Also perhaps a clearer separation between game content, and language
> content. like the @content/game-v1/cefr/ @content/game-v1/evaluation/ etc. Additionally, the game content is currenty for the target
> language of spanish. But ideally we want both the target language (language we are learning), and the lagnuage the game is in (locale)
> to be modular so we can slot in new languages. E.g. I want English Locale, so I can learn German, instead of Spanish. For example. This
> way the content is more modular, easy to add to. Finally, look at any supporting tools we could have to make managing the content
> easier, especiially around dialogue, lessons, etc. Look at @docs/research/2026-11-04-vocaterra-studio-plan.md as an old plan, with
> some ideas.

Terms used below:
- **L2**, the target language: the language the player learns (Spanish today).
- **L1**, the support language: the language of the interface and of the explanations (English today). The interface strings are
  the **locale**.
- A **course**: everything needed to learn one L2.

Asked four questions on 2026-12-02, the owner chose:

1. **Layout: by layer.**
   - `content/game/` holds the ids, numbers and rules;
   - `content/languages/<l2>/` holds a course;
   - `content/locales/<l1>/` holds the interface.

   Inside each layer, every NPC and every lesson gets its own folder.
2. **Tools:** an authoring CLI first, and the Studio after it, both on the same library.
3. **German: pluggable only.** The layout is proven with a toy course and a pseudo-locale. Adding German is a separate decision for
   later.
4. **Scope:** this review and its plan are written up and the milestones registered. Nothing in the content or code changes until the
   owner picks a milestone.

## 2. What is in `content/` today

| Path | What it holds | Read by | Size |
| --- | --- | --- | --- |
| `game-v1/intents/`, `prompts/`, `dialogue/`, `answer-sets/`, `agents/`, `feedback/`, `evaluation/`, `effects/` | The core's conversation formats | The core's `ContentLoader` (`src/Vocaterra.Nlp/Content/ContentPaths.cs`): fixed single files, plus answer sets and agents found by file name | 8 agents, 413 dialogue pools with 497 lines, 86 prompts, 68 answer sets |
| `game-v1/lexicon/`, `cefr/` | The Wiktionary import (`seed.json`), the game's word additions, and the CEFR lists | The core; the Spanish pack embeds `lexicon/seed.json` (`src/Vocaterra.Nlp.Es/Vocaterra.Nlp.Es.csproj:30`) | 4.7 MB |
| `game-v1/game/` | The game's 28 files and 4 folders: NPCs, lessons, objectives, items, recipes, nouns, words, phrases, checks, host events, the world, the scene ... | About 23 loaders in `Vocaterra.Game.Core`, each with its own path constant, gathered by `GameData` | 57 files |
| `game-v1/speech/` | Pre-rendered NPC lines | The game, the speech renderer | 1,758 WAVs, 165 MB |
| `game-v1/provenance.json`, `manifest.json`, `ATTRIBUTION.md` | Where each file came from; the hash of every file | ContentBuilder, the save | 1,906 provenance items |
| `locale/en/` | English: the interface, and the explanations of the Spanish | `LocaleBundle`, found next to the bundle (`DirectoryBeside`); outside the hash | 11 files, 3,251 strings |
| `PHRASES.md`, `speech-index.json`, `grammar/`, `schema/` | The phrase sheet (the "source of truth"), the speech index, the grammar cache, the game's schemas | People, the speech renderer, the grammar check, editors | 166 KB, 733 KB |
| `README.md` | The authoring manual | People | 692 lines, 104 KB |

Two facts shape every option below:
- **The bundle hash.** It covers each file's path and digest, plus the manifest's `language` when one is given. So even a `git mv`
  that leaves the bytes untouched changes the hash.
- **Loading a save from another bundle.** A non-strict load migrates the save by id (X01, `docs/game/saves.md`). A strict or
  playtest load refuses it (`src/Vocaterra.Game.Core/Save/SaveGame.cs:143`).

## 3. Duplication

**The agents (`agents/*.json`).**
- **Size:** 8 agents, 29 states, 757 transitions.
- **Copies inside one agent:** 270 transitions repeat one already in another state of the same agent.
- **Copies across agents:** with the NPC's prefix taken out, 60 transition patterns appear in three or more agents, and 11 in all
  eight (thanks, wellbeing, the weather, not understood, ...).
- **Rules that force the copies:** the transitions are tried in declaration order, so a shared one cannot simply be hoisted. Three
  validator rules also require a transition in every state:
  - `<npc>.delivered` in every state (`src/Vocaterra.Game.Core/Content/GameDataValidator.cs:836`);
  - `order_ready` in every state but `teaching`;
  - the order-offer checks.

  A state that lacks one is refused, so authors copy them.

**The dialogue (`dialogue/dialogue.json`).**
- **Repeated texts:** 38 texts recur across 164 lines. «De nada.», «¡Sí!», «Sí, hace {weather}.» and «Hoy hace sol.» each appear
  eight times.
- **Repeated pool names:** 35 pool names recur under three or more NPC prefixes (`<npc>_thank`, `_bye`, `_sun`, ...).
  - In 13 of them, every NPC's copy is word for word the same: `_thank`, `_yes`, `_sun`, `_cloudy`, `_rain`, `_weather`, `_fair`
    and `_nice` in all seven village NPCs, and `_true`, `_ok`, `_receive`, `_no_room` and `_unknown_place` in the NPCs that have them.
  - In 11 more, two or more copies are the same (for example `_bye` and `_well` in six of seven).
- **Fields that only restate something else:**
  - A line's `lineId` is always `<pool>.<n>` (497 of 497).
  - A pool's `poolId` always equals its key (413 of 413).
  - An action's `dialogueIntent` always equals its `variantPoolId` (793 of 793, the fallbacks' included).
  - The counts in each agent's `variantPools` always equal the dialogue's pool sizes (256 of 256).
- **Why the duplicate counts matter:** the core picks a line with `rng.NextInt(poolSize)`
  (`src/Vocaterra.Nlp/Decision/ConversationAgents/AgentStateMachine.cs:112`). A count that drifts from its pool therefore changes the
  line the player hears.

**The answer sets (`answer-sets/*.json`).**
- **Size:** 68 sets with 362 answers.
- **Copied answers:** 67 sets copy the same «ayuda» and «no sé» answers, and all 362 answers repeat the same list of dialects.
- **Overlap with the phrases:** 64 sets serve exactly one prompt, so a set is in effect a part of its prompt. Of the 562 answer forms
  in the lessons, 272 are already the phrase's text or one of its variants.

**The prompts (`prompts/prompts.json`).** All 86 prompts:
- allow `ask_help` and `dont_know`;
- have an empty `slotGrammarIds`;
- have the difficulty "Beginner".

The 62 lesson prompts are kept far from their lessons.

**The phrases** are kept in three places:
- `PHRASES.md`, which the manual calls the source of truth;
- `game/phrases.json`;
- `locale/en/phrases.json`.

**Provenance.**
- 1,758 of its 1,906 items list the WAVs one by one, repeating `speech-index.json`.
- No item has ever recorded an approval.

**Prose in hashed data.** About 36,000 characters of design history sit in the `about` fields of 31 hashed files. So editing prose
changes the bundle hash. `effects/effects.json` is empty, and it is required only because the loader names it.

## 4. Naming

- **Agents and NPCs.** The same eight characters are `agents/` (the core's word) and `game/npcs/` (the game's word). Each has two files
  with the same stem in two folders.
- **Four separators in one NPC's names.**
  - `baker.greet` is a host event.
  - `baker_greet` is a dialogue pool.
  - `baker-open` is a prompt.
  - `guide.lesson.baker.*` are the lesson lines. They are named after the guide so that they pass the lint's
    `--host-pools 'guide.*'`, and the speech renderer has to work out their speaker from the middle of the name
    (`src/Vocaterra.Game.Core/Language/Speech/SpeechLines.cs:21`).
- **Prefixes that drift.**
  - The shopkeeper's pools are `shop_*` but its prompts are `stall-*`.
  - The villager's prompts are `mayor-*`.
  - The innkeeper's are `inn-*`.
- **Ids in two languages.** Items have English ids (`wood`), but several files join on Spanish lemmas:
  - recipes (`"station": "mesa"`, `"output": "antorcha"`, ingredients `madera`);
  - objectives (`"noun": "madera"`);
  - lessons (`"point": "tienda"`);
  - host events (`asked`);
  - actions and procedures.
- **Folder and key style.** `game-v1/game/` puts a `game/` folder inside the game's bundle. The key style is mixed: `generated_by` in
  10 files against `generatedBy`, and PascalCase keys in `speech-index.json`.

## 5. The game and the language are mixed

**Spanish inside the game's own files.**
- The NPC files mix neutral fields (figure, focus, patience) with Spanish ones: `label` («Tendero»), `name`, and 64 `slotReplies`
  values.
- The scene's place labels, the equipment slots' nouns, the action verbs, the procedure rows, the objective titles, `words.json` and
  `nouns.json` are Spanish too.
- So these files cannot serve a second course as they stand.

**Reference data mixed with the game's additions.**
- `cefr/a1.txt` is the reference list followed by a block of the game's "world words".
- The lexicon is the import plus the game's, the world's and a supplement's entries.
- `evaluation/evaluation-config.json` weights Spanish error tags (`ser_estar`, `pron.silent_h`) next to the language-free ones.

**The locale is mostly about Spanish.**
- **Interface text, 842 strings:** `ui` 711, `controls` 46, `keys` 50, `tips` 11, `feedback` 24. At least six of the `ui` strings quote
  Spanish.
- **Explanations of the Spanish, 2,409 strings**, keyed by Spanish ids:
  - `lines` 628;
  - `lessons` 885;
  - `phrases` 552;
  - `checks` 236;
  - `noun.<lemma>` 70 and `verb.<lemma>` 38, keyed by Spanish lemmas.

  A second course would need all 2,409 again, and they would collide with the Spanish ones.
- English's list of glyphs carries ¿, ¡ and ñ only because these strings quote Spanish.

## 6. What is fixed to one language and one locale

- **Paths.** `content/game-v1` is written into:
  - `GameBundle.RelativeDirectory` (`src/Vocaterra.Game.Core/Session/GameBundle.cs:9`);
  - `HostOptions.DefaultContentDirectory`;
  - 7 scripts (`content.sh`, `content-loop.sh`, `rehash-bundle.sh`, `merge-gate.sh`, `playtest-build.sh`, `prerender-speech.sh`,
    `compare-runs.py`);
  - 96 test files.

  The locale is found next to the bundle. Only the game has `--locale`; the host has none.
- **One directory per load.** The core reads exactly one directory, with no layering and no defaults:
  - **Fixed single files:** `intents/intents.json`, `prompts/prompts.json`, `dialogue/dialogue.json`, the feedback policy, the
    evaluation config and `effects/effects.json`.
  - **Found by globbing:** the lexicon, the answer sets, the agents and the CEFR lists.
  - **Host files:** everything else in the manifest.
- **One language per bundle.** That rule (ADR 0011) is right and stays. The manifest's `language` is optional and means `es` when it
  is absent; `supportLanguage` is not in the hash.
- **Code shaped for Spanish.**
  - `LessonBook` holds the tenses per level (`pres`, `pret`, `ir-a`, `fut`, `tener-que`) and the ceiling `A2`
    (`src/Vocaterra.Game.Core/Language/Lessons/LessonBook.cs:109`, `:211`, `:220`).
  - The address-pronoun roles (data since T02, in `words.json`) assume a tú and usted split.
  - Names such as `SpanishLine` (`NeedsHud`), `SpanishOf` (`SessionSummary`) and `SpanishRows` (`LessonLayer`,
    `LessonStripLayout`).

  The game reaches the Spanish pack only through `GameLanguages` (T01), so the code side is already narrow.

## 7. What authoring costs today

**Adding an NPC** touches about twelve places in nine or more files:
- the agent, the NPC file and its index;
- the dialogue pools and the prompts;
- one answer set per constrained prompt;
- the host events, the scene placement and the figure;
- the locale lines;
- provenance;
- the speech.

The manual's "Adding an NPC" section lists them by hand.

**Adding a lesson** touches:
- its own file and the lesson index;
- `prompts.json`, and one answer set per answer step;
- dialogue pools;
- two locale files;
- the phrase in three places;
- the checks, provenance and speech.

**The manual**, `content/README.md`, has grown to 104 KB, much of it the history of the milestones that added each rule.

**There is no tool.** The authoring CLI (C10, `docs/game/content-plan.md` section 3.8) was specified and never built. The Studio
(ST01 to ST08) was never accepted.

## 8. What exists to build on

- **Done in `main`:**
  - T01, T02 and T02b: the pack is chosen in one place (`GameLanguages`), the Spanish words left the code for `words.json`, and the
    typing map is data.
  - The speech renderer already records a pool shared by several agents once in each NPC's voice (`SpeechLines.SharedPools`).
- **Closed but readable at the stale ref `origin/feature/german`** (PR #51 was closed unmerged on 2026-11-30):
  - T03, neutral world ids (`ff7f0fc9`);
  - T04, save profiles per language and a speech table (`0a15bee4`);
  - T05a, the design that splits the world from the language (`14a41c40:docs/game/world-bundle.md`).

  All three can be redone from those commits instead of designed again.
- **Planned in the core but never built:** M27b (layering) and M27c (format shorthand), core plan section 10, from 2026-10-21.
- **A toy language pack:** the core's `Xx` pack (`tests/Vocaterra.Nlp.Fuzzing.Tests/Languages/Xx/`) is a working, Spanish-free pack
  for tests. It can carry a toy course.
- **No checklist marks yet:** none of the 1,758 speech files has an owner mark. Lines can be renamed now without losing anything; once
  the owner starts marking, a rename has to carry the marks.

## 9. Options and the reasoning

### 9.1 How the core reads a tree in layers

Three ways were weighed.

**(a) Layering as M27b planned it:** a base bundle, an overlay, and `replaces` and `removes` lists.
- M27b answers another question: variants of the same content, such as a standard set plus a blacksmith.
- Here one body of content is split across folders, and every file still has exactly one home.
- Overlays would add override rules that nobody needs, so this way was not taken.

**(b) A build step** that copies the layered sources into a generated `game-v1/`.
- It leaves two copies of everything, a generated tree that can go stale, and errors that name the wrong file.

**(c) A seam in the core** (chosen): `IBundleSource`, with a layout file that maps each virtual path the core knows
(`agents/baker.json`) to a physical file (`game/npcs/baker/behaviour.json`).
- **List kinds** (intents, dialogue pools, prompts) may be put together from several physical files by id.
- **Additive:** the plain directory stays a source of its own, so nothing else changes.
- **Virtual paths in the manifest:** the manifest keeps the virtual paths, so a move that leaves the bytes untouched also leaves the
  hash untouched. That proves the move changed nothing, and keeps a playtest's strict saves loading.
- **Errors name the physical file.**
- **One bundle, one language:** the core still sees one bundle with one language, so ADR 0011 holds. The seam needs an ADR of its own
  (the next free number, 0013).

### 9.2 Removing duplication: format first, content second

These are two kinds of change, and they are kept in separate milestones.

**Format shorthand** loads to the same objects as the long form, so it changes nothing the player sees:
- defaults for the restated fields;
- a positional `include` of a behaviour module, with an `{npc}` parameter, expanded where it stands;
- `anyState` as sugar for that include;
- shared answer includes.

Its proof is mechanical: for all eight agents, the expanded shorthand must deep-equal today's `AgentDefinition`. The include has to
be positional, because transitions are tried in order: a hoisted `anyState` would change which transition matches first.

**Content de-duplication** changes behaviour, for example one shared `smalltalk.thank` pool in place of seven copies. The change is
declared, for three reasons:
- a pool's size feeds the draw;
- the speech of a shared pool is recorded once per voice;
- the end-to-end goldens move.

So it gets its own milestone, its goldens are re-recorded in their own commit, and each NPC can override a shared pool with its own.

### 9.3 What the game layer may hold

- **The game layer holds no word the learner reads.** It holds ids, numbers, enums and the shape of each NPC's behaviour, and a
  guard test enforces it.
- **Ids the game layer uses are neutral.** Recipes, objectives, lessons and host events join on `wood`, not `madera` (T03 redone).
  The course's `nouns.json` maps ids to lemmas, and the NLP boundary maps lemmas back to ids (slots, `slotReplies`).
- **Ids used only inside a course may stay in its language:** phrase ids, the lessons' own ids.
- **Prompts are split by prompt id:** their structure (the intents allowed, the answer set) is game layer, and their text is course
  layer. Prompt text is not made a line id, because that would put a second, line-shaped thing in the place of a prompt.
- **The completeness check runs both ways:** the course covers every id the game layer names, and the support text covers every line
  of the course.

### 9.4 The locale and the support text

The 842 interface strings and the 2,409 explanations have different keys and different owners, so they go to different places:
- **The interface** goes to `locales/<l1>/`.
- **The explanations** go into the course they explain, as `languages/<l2>/support/<l1>/`. "English for a learner of German" is then
  `languages/de/support/en/`, with no clash with the Spanish course's English.

Both stay outside the hash, as the locale is today.

### 9.5 The tools

**The library first.** The Studio plan's library idea is kept: it loads the content, holds the reference graph and runs the real
loaders' checks. It comes first because both front-ends need it.

**The read-only CLI comes next.** It answers most of the owner's dialogue and lesson questions without writing a file:
- `check --watch`;
- `refs <id>`;
- `graph <npc>`, a Mermaid diagram of an NPC's states;
- `talk <npc>`, a REPL that plays an NPC through `NpcService` without starting the game;
- `lesson <id>`, a lesson printed as a readable script.

**The writing commands follow:** `new`, `rename` (carrying every reference, gloss and recording), `coverage`, and the strings'
export and import as PO, XLIFF or CSV.

**`fmt` replaces the byte-preserving writer.** That writer was the Studio plan's biggest risk. A canonical `fmt`, with `fmt --check`
in the gate, keeps the files in one layout, so a tool may simply rewrite a file. `game/scene.json` is left out, because it carries
comments.

**The Studio** is planned again on the same library once the CLI's writing commands exist. Its v1 scope from 2026-11-04 still
stands: lessons, objectives, orders, NPCs, voices, dialogue and English text.

### 9.6 Proving it is pluggable without German

**A toy course.** `languages/xx/`, on the core's `Xx` pack, must pass the full gate:
- the completeness check;
- a scripted run through one NPC and one lesson;
- the Spanish transcripts unchanged.

**A pseudo-locale.** `locales/qps/` has every interface string bracketed and lengthened, and it shows hard-coded English in a
screenshot tour. Spanish shown with the pseudo-locale proves that the L1 is free of the L2.

Adding German itself stays a decision for the owner.

### 9.7 Working beside the lessons branch

`feature/lessons` (the Z series) rewrites much of the content: Z06d gave every NPC the same small-talk set, and Z07 to Z10 are lessons
in progress.

- **What can run now:** the milestones that move no content — the core shorthand, the seam, the schemas, the locator and the
  read-only CLI.
- **What waits:** the rewrites wait until the Z series is in `main`.
- **How each rewrite is done:** each rewrite is a re-runnable migration command, never a hand edit. A late branch replays it on its
  own tip.

## 10. Recommendation: the CL series

Eighteen milestones in six phases. The ids, dependencies, sizes, models and guards are kept in the
[content-layers plan](../game/content-layers-plan.md), which is the living version. The core's four milestones are M120 to M123 in
[the core plan](../nlp/implementation-plan.md), and they replace M27b and M27c.

| Phase | Milestones | What it gives | Moves content |
| --- | --- | --- | --- |
| A, now | CL01 locator; CL02 agent shorthand (M120); CL03 defaults and several files per kind (M121); CL04 core schemas; CL05 library and read-only CLI; CL06 housekeeping (M122) | Shorter files possible; the dialogue and lesson tools; the prose out of the hash | No (CL06 a little) |
| B, after the Z series | CL07 agents to modules; CL08 defaults applied; CL09 shared small talk and one naming convention | The duplication gone; one name per thing | Yes, by migration |
| C | CL10 the seam and the layout file (M123, ADR 0013); CL11 the game reads through it; CL12 the move to `game/`, `languages/es/`, `locales/en/`, `support/en/` | The layers, with the hash unchanged | Moved, bytes unchanged |
| D | CL13 neutral world ids; CL14 per-NPC and per-lesson folders, the game and course split, the guard, the completeness checks | The game layer free of Spanish | Yes |
| E | CL15 `--language` and `--locale`, save profiles, the toy course and the pseudo-locale; CL16 Spanish-shaped code to course data | Pluggable, proved | Yes |
| F | CL17 the CLI's writing commands; CL18 the Studio | Authoring by people | No |

## 11. Questions left for the owner

- **`PHRASES.md`:** generate it from the data (recommended, CL06), or keep it hand-written?
- **Renaming in CL09:** rename the NPC id `villager` to `mayor`, and drop the shopkeeper's `shop` and `stall` prefixes for its id?
- **NPC names and labels per course:** they are in the course layer, with the same names by default (recommended). Or should they be
  fixed in the game layer?
- **The generated speech and the hash:** should the generated speech stay inside the course's hash (CL06)?

## 12. Sources

- **The content:** `content/` on `main` at `f2e4ad8a`: the bundle, `locale/en/`, `PHRASES.md`, `speech-index.json` and the manual.
- **The code:**
  - the core's loader: `src/Vocaterra.Nlp/Content/ContentPaths.cs`, `ContentLoader.cs` and `ContentManifest.cs`;
  - the agent machine: `src/Vocaterra.Nlp/Decision/ConversationAgents/AgentStateMachine.cs`;
  - the game's loaders and validator: `src/Vocaterra.Game.Core/Content/`;
  - `src/Vocaterra.Game.Core/Language/Speech/SpeechLines.cs`, `Save/SaveGame.cs` and `Session/GameLanguages.cs`.
- **Earlier reports:** [Vocaterra Studio plan](2026-11-04-vocaterra-studio-plan.md) and
  [German in the game](2026-11-04-german-in-the-game.md), both 2026-11-04.
- **Earlier plans and decisions:**
  - [content plan](../game/content-plan.md) sections 3.8 (C10) and 4;
  - [core plan](../nlp/implementation-plan.md) section 10 (M27b, M27c);
  - ADR 0011 and ADR 0012 in `docs/nlp/adr/`.
- **Earlier work at stale refs:** `origin/feature/german` at `ff7f0fc9` (T03) and `0a15bee4` (T04); `14a41c40:docs/game/world-bundle.md`
  (T05a).
