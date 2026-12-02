# Z01 (core M102): the opening's Spanish

You are implementing Z01, the core milestone M102 "the opening's Spanish", for the Vocaterra repository (C#, .NET 10). The language core
is the engine Vocaterra.Nlp, the Spanish pack Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects; the game is
Vocaterra.Game.Core (the engine-free logic), Vocaterra.Game (MonoGame), Vocaterra.Host and tools/Vocaterra.SpeechRender. This
milestone's work is in the core.

Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/z01`, already on branch `Z01-opening-spanish` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `Z01: `. Do not push your branch: it stays
local and the gate merges it from there. Never push or merge `feature/lessons` or `main`. When you finish, leave the worktree on your
branch, clean, and remove any extra worktree you made.

Resources (the machine has crashed from overload): run every dotnet restore, build, test, format and run, and every scripts/content.sh
call through scripts/limited.sh (for example `scripts/limited.sh dotnet build Vocaterra.sln -warnaserror -m:4`; tests with `-m:2`).
scripts/test.sh and scripts/content-loop.sh call it themselves: run them directly. Never start two heavy commands at once (no `&`, no
background builds, no parallel test runs). **Waiting**: run a long command with the Bash tool's `run_in_background: true`, end your turn
and wait for its notification; never poll with `sleep`, `until grep ...; do sleep` or `pgrep -f` loops, and never start a run with
`nohup ... &`. While iterating run `scripts/test.sh fast` plus the test classes you touch (`scripts/test.sh project <test project>` with
a `--filter`); **merge `feature/lessons` into your branch before your one full run**, then run `scripts/test.sh full` once and report only
after it has finished. Exit 137 means the cap killed it: lower the parallelism, do not work around the cap.
Environment: prefix every command inline with PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1 (the sandbox may
reject a bare `export`, and it refuses a command line containing the words `eval` or `hash`: for a CLI `eval` run or
`scripts/content.sh hash` use a wrapper script outside the repository, for example in your scratchpad). Model-gated tests need
VOCATERRA_MODELS_DIR=$HOME/.local/share/vocaterra/models.

Read first: CLAUDE.md; docs/nlp/implementation-plan.md §3, §4, §6 and the M102 row; docs/game/curriculum-plan.md sections 2.3, 3.3 and
3.4 (why the game needs this, and the lines its first lesson will use); docs/nlp/changing-the-core.md; docs/nlp/api.md; then the code and
data the readings come from: `content/game-v1/intents/intents.json` (the intents `name_object`, `ask_what`, `greet`, `state_like`,
`ask_name`, `ask_wellbeing`: their slot grammars, keyword rules and examples), `src/Vocaterra.Nlp/Language/Intent/`,
`src/Vocaterra.Nlp/Language/SlotGrammar/`, `src/Vocaterra.Nlp/Language/Analysis/NameFallback.cs` (the name reading of M70 and M78),
`src/Vocaterra.Nlp/Pipeline/UtterancePipeline.cs` (about line 300, where a constrained turn's grammar is built from its answer set) and
`src/Vocaterra.Nlp/Asr/GrammarBuilder.cs`. Read the sections named, never whole long files.

## What the CLI gives today (`eval --content content/game-v1`, 2026-11-30)

- `es madera`, `es agua`: unknown at `guide-review` and `guide-open`; `es la madera` and `es una fruta` read as `name_object`.
- `esto es madera`: read as `ask_what` (the question) at `guide-review`: wrong, it is a statement.
- `no es agua`, `no es madera`: unknown (at `lesson-yesno` it reads as `deny`, which is right there).
- `mucho gusto`: `state_like` at `farmer-open` (wrong); `encantado`: unknown.
- `soy james`: unknown. `me llamo james`, `me llamo siobhan` and a bare `me llamo`: `ask_name`, right (M70).
- `y tú` alone: unknown; `bien gracias y tú`: `ask_wellbeing`, right.

## What to build

1. **Naming without an article, and in the negative.** `es madera`, `es agua`, `esto es madera`, `eso es agua` read as `name_object`
   with the object slot (a mass noun takes no article in Spanish, so this is correct Spanish, correctness 1). `esto es madera` must not
   read as `ask_what`; `¿qué es esto?`, `qué es eso` and `cómo se llama esto` stay `ask_what`. `no es agua` and `no es madera` read as
   `name_object` with the negation carried the way `no tengo pan` carries it today (find how `state_have` does it and follow that); at a
   prompt that allows `deny` and not `name_object` (`lesson-yesno`) the reading stays `deny`. A wrong article is still graded as today
   (`es un agua`, `es el fruta`).
2. **«Mucho gusto» and «encantado».** `mucho gusto`, `encantado`, `encantada`, `mucho gusto luna` and `encantada de conocerte` (if the
   lexicon has it; leave it out if not, and say so) read as a greeting. Use `greet` unless you find a reason it is wrong (for example a
   test or a game rule that treats every `greet` as an opening); if so, propose a new intent in your report instead of adding it. `me
   gusta el pan`, `me gustan las manzanas` and `me gustó el pan` stay `state_like`. Gender: `encantado` said by anyone is accepted (the
   learner's gender is unknown to the core); do not flag `encantado` against `encantada`.
3. **«Soy» with a name.** `soy james`, `yo soy ana`, `soy siobhan` (a name nobody knows) read like `me llamo <name>`: `ask_name` with
   the name slot. `soy el herrero`, `soy el granjero`, `soy de …` keep whatever they read as today (check them first and keep a test
   that pins it). A name is never graded as a verb (M29d).
4. **«¿Y tú?» alone.** At a prompt that allows `ask_wellbeing`, `y tú` and `¿y tú?` read as `ask_wellbeing`. Elsewhere leave it as
   it is.
5. **Host phrases for the recognizer.** A turn may carry extra phrases that a constrained recognition adds to its answer set's grammar
   (the game will pass «me llamo <player>» and «soy <player>», with the player's chosen name). Add it to the turn request the host already
   builds (find the request type the game passes to the pipeline; extend it rather than adding a parallel path), merged before
   `GrammarBuilder.BuildList`, normalised like the rest and ignored in Open mode. Deterministic: the same request gives the same grammar.
   Test it with the scripted recognizer (assert the grammar it was given). Document it in docs/nlp/api.md. If the CLI's `eval` can take
   it cheaply (`--host-phrase <text>`, repeatable), add that too.
6. **Tests.** A regression test for each reading above in the owning module (intents, analysis, pipeline), including the lines that
   must not change. Run the end-to-end goldens; re-record them only if a reading improved, and say which.

Before reporting, run the CLI on natural, correct lines at the NPCs' prompts, not only these: greetings (`hola`, `buenos días`, `hola
luna`), names (`me llamo ana`, `¿cómo te llamas?`, `me llamo domingo`), `quiero agua por favor`, `no tengo pan`, `¿dónde está la
panadería?`, `tengo que ir al río`, `me gusta el pan`, `es grande`, `la manzana es roja`; list any that changed.

## Rules

A core milestone edits only the Vocaterra.Nlp projects, their tests, tests/golden and docs/nlp/, and content/game-v1 only where the
readings live (`intents/`, `lexicon/`, `prompts/` if a prompt must allow a reading, never the game's lessons, NPCs or dialogue). After a
content edit run `scripts/rehash-bundle.sh` from a wrapper script, then the whole suite. Fix bugs at the source with a regression test in
the owning module; never weaken a fuzz oracle. A regression check is a C# test, never a script with text baselines. Never create or
edit anything under .github/workflows/; do not edit either implementation-plan.md or either decisions.md, or docs/README.md,
docs/game/running.md and docs/game/architecture.md (the orchestrator does: give the text for them in your report). No System.Random and
no clock in the evaluation path.

## Gate (from the repository root)

`scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings); `scripts/test.sh full` (about 14,400 passed
on `main`); `scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh scripts/content.sh
validate` passes; `bash scripts/license-scan.sh --offline` PASSED. Do not commit bin/, obj/ or artifacts/.

Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_01F9jKDfob4CetWsAfjxrM23

## Report, one page

Branch, commit SHAs, worktree path, `git diff --stat` against `feature/lessons`; a table of every line above with its reading before
and after; the host-phrase API as a short code sample; test counts from `test.sh full`; goldens re-recorded or not, and why; bugs found
and fixed (where, symptom, fix, test); known-not-fixed with reasoning; the text for docs/nlp/api.md if you did not write it there; the
lines of the natural-lines run that changed; anything left undone and why. Leave out object pronouns (`lo quiero`), `¿cómo se dice…?`
and `no es posible`: phase 2 schedules them.
