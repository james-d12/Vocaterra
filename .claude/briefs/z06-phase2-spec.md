# Z06: phase 2 specified, the village lessons re-cut round the spine (a draft for the owner)

You are drafting the specification of phase 2 of the Z series for the Vocaterra repository (C#, .NET 10): the village lessons, lessons 4
to 13, rebuilt round the spine the first three lessons now teach. This is **design work, not implementation**: you change no content, code,
test or document of the repository. Your one output is the draft file named below, which the orchestrator will take to the owner; the owner
approves or changes it lesson by lesson before any lesson is built.

## Where to read

The checkout `/home/james/Dev/Vocaterra/.claude/worktrees/lessons` (branch `feature/lessons`, clean). Read files there; do not change git
state (no checkout, merge, stash, reset, add, commit). The only file you create is
`/home/james/Dev/Vocaterra/.claude/worktrees/lessons/.claude/briefs/z06-phase2-draft.md`. You may build the core's CLI to your scratchpad to
try lines (below); nothing else heavy.

## Why

The owner found the lessons did not teach core Spanish or build on each other, and asked for lessons "inspired by someone like Paul
Nobel's series. Where repition of useful verbs / phrases, nouns, etc, that build up and are repeated throughout" (D-game-38,
`docs/game/decisions.md`). Phase 1 rebuilt Luna's three lessons: the player now says hola, me llamo {player}, bien gracias, ¿qué tal?,
otra vez por favor, adiós; ¿qué es esto?, es madera / es agua / es una fruta, no sé, sí, no, quiero; tengo, tienes, y, pero, necesito,
más despacio, gracias. The owner then reviewed those lessons and found steps that felt unnatural; the review they accepted is
`.claude/briefs/z04b-review.md` — **read it: its lessons are design rules for you** (below).

## Read first (the sections named, not whole long files)

- `docs/game/curriculum-plan.md`: section 2 (the review of the twelve old lessons: what each taught, what was wrong), sections 3.1 to 3.3
  (the principles, the budgets, the spine), 3.4 to 3.6 with the Z04 and Z04b notes (what the first three lessons now are), **3.7 (the
  proposed phase 2 order: your starting point, open to change)**, 3.8 and 3.9.
- `.claude/briefs/z04b-review.md` (all).
- `docs/game/lessons.md`: the step types and flags (`model`, `listen`, `repeat`, `answer`, `build`, `review`, `do`, `explain`, `recap`,
  `holdEnglish`, `negationRetry`, `personRetry`), how a class is offered (`after`, teachers, `requiredLessons`).
- The lessons as they are today, in `content/game-v1/game/lessons/` (their English in `content/locale/en/lessons.json`): `personas`,
  `ayer-y-manana`, `el-pueblo`, `numeros-y-pan`, `gente-del-pueblo`, `como-es`, `ayer-en-el-pueblo`, `manana-en-el-pueblo`, `el-mercado`,
  `en-la-panaderia` (each one's `after`, teacher, `level` and steps; skim, do not copy them out).
- What the player does in the village, so each lesson fits the game: `docs/game/village-plan.md` (the NPCs, places, the orders and what the
  player buys, makes and is asked for; search it), `content/game-v1/game/npcs.json` (or wherever the NPCs are; their opening events and
  prompts), `content/game-v1/game/objectives/`.
- The core's reach: `content/game-v1/intents/intents.json` (the intents and their patterns: what the core can read), the prompts used by
  lessons, and the core gaps listed in `docs/handovers/done/2026-11-30-1957-lessons.md` ("Core gaps found by Z03 and Z04").

## Design rules (from D-game-38, the plan and the owner's review)

1. **The spine is said again with something added** in every lesson: quiero, tengo, necesito, (later puedo, voy a, tengo que), with no, y,
   pero, por favor, gracias; new verbs arrive as infinitives that slot into it (quiero comprar, necesito ir). The player builds sentences
   from English (build steps), not only repeats.
2. **Budgets from lesson 4 (plan 3.2):** at most 5 new items a lesson (count every new word or chunk the player must say or understand,
   as Z05's `LessonMetrics` counts: each noun and particle too), at least 60 percent of what the player says reused from earlier lessons,
   at least 40 percent speaking steps, about 15 to 20 steps (5 to 8 minutes). Say where a lesson cannot meet them and why.
3. **Natural, never mechanical** (the owner's review): no step that exists only to trigger a feature (a line said only so the player
   asks «otra vez», a name asked by someone who knows it, an echo of a line just said); no meta lines about learning or about Spanish; a
   conversation opens and closes as a real one would; retrieval happens for a reason inside the exchange (a question, a need, a new
   person). Facts stay consistent across lessons (who has what, where things are). If something is "shown" or "pointed at", the English
   says what it is (nothing is drawn in an NPC's hands).
4. **Nothing asked before it is taught;** nothing taught and never used again; each lesson's last steps use what it taught together.
5. **Fits the game:** each lesson's teacher, place and Spanish match what the player does there (buying in the shop, the baker's oven
   order, the fisher's directions...). The lessons keep their NPCs and places; ids are kept where the content still fits (plan 3.7).
6. **Level:** A1 lessons first; the past and the future (A2) late, as 3.7 proposes; each line short.
7. **The core reads it:** every line the player must say is read by the core at its prompt with the right intent, or the draft names the
   core gap and proposes a core milestone (the core plan's M-numbers continue after M103) or a nearest line that works. Never assume.

## What to draft

1. **The order of lessons 4 to 13** (and the optional bakery lesson): a table like 3.7's — number, id (kept or new), teacher and place,
   the new items (at most 5, named), the spine in use, the level, what the player does in the game around it. Start from 3.7; change it
   where the rules above or the game's tasks say so, and give the reason for each change. Say what happens to `ayer-y-manana` and any
   lesson folded or dropped, and what the pass's `requiredLessons` list becomes.
2. **Lessons 4, 5 and 6 in full**, ready to brief, in the style of the plan's 3.5 and 3.6: each step (id, type, who says what in Spanish,
   what the player says, the English the player sees in short), the phrases (new rows and reused ones), the prompts and the intents they
   need, the lines the NPC needs (new and reused), the warm-up from earlier lessons, the recap, and the metrics you count (steps, speaking
   share, new items, reuse share, build steps).
3. **Lessons 7 to 13 in outline:** for each, a paragraph: the situation, the new items, the spine sentences the player builds, how it
   opens and closes, the core risks.
4. **"Every first meeting asks your name"** (plan 3.7): what it would take per NPC (Z04b found that Rosa, the innkeeper, opens on her room
   offer with no `ask_name` transition, so it is not one line), which NPCs it is worth doing for in phase 2, and whether it belongs inside
   the lessons (a lesson's first step) or in each NPC's free talk.
5. **The core gaps** the drafted lessons hit, each with the CLI evidence and a proposed fix (a core milestone, or a different line).
6. **The milestones:** the Z07 onward rows (one lesson each, or two small ones together), with sizes and order, and any game or core
   milestone they depend on.
7. **Questions for the owner:** at most five, each with your recommendation, where the choice is genuinely theirs (for example the order
   of the past and the future, whether to keep the optional bakery lesson, whether the name question goes into every NPC).

## Trying lines on the core

Build the CLI once to your scratchpad and run it on each line the player would say, at the prompt you propose:
`PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1 scripts/limited.sh dotnet build tools/Vocaterra.Nlp.Cli -c Release -m:4 -o <scratchpad>/cli`
then `<scratchpad>/cli/Vocaterra.Nlp.Cli eval --transcript "quiero comprar pan" --prompt shop-open --content content/game-v1` (use the
prompts the lessons and NPCs use; list them from the content). Run commands one at a time; heavy output to a log in your scratchpad; print
at most 30 lines at once. The sandbox refuses a command line containing the words `eval` or `hash`: put such a command in a small
wrapper script in your scratchpad and run the script (a loop over a file of lines is the efficient way).

## Output

`.claude/briefs/z06-phase2-draft.md`: sections 1 to 7 above, in that order, with a five-line summary at the top. Plain, specific, every
Spanish line quoted; about four to six pages. Use they/them for the owner. Your final message: the summary, the table of lessons 4 to 13,
the core gaps and the owner questions (the orchestrator reads the file for the rest).
