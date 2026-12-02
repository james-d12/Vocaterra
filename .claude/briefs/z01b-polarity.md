# Z01b (core M103): negation in the verdict

You are implementing Z01b, the core milestone M103 "negation in the verdict", for the Vocaterra repository (C#, .NET 10). The language
core is the engine Vocaterra.Nlp, the Spanish pack Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects; the game is
Vocaterra.Game.Core (the engine-free logic), Vocaterra.Game (MonoGame), Vocaterra.Host and tools/Vocaterra.SpeechRender. This
milestone's work is in the core.

Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/z01b`, already on branch `Z01b-polarity` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `Z01b: `. Do not push your branch: it stays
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

Read first: CLAUDE.md; docs/nlp/implementation-plan.md §3, §4, §6 and the rows M102 and M103; docs/nlp/findings.md, the M102 entry (how
Z01 left negation: `no` ignored); docs/game/curriculum-plan.md sections 3.1 (principles 1, 2 and 7) and 3.6 (the lines lesson 3 will use);
docs/nlp/changing-the-core.md; docs/nlp/api.md (the verdict's fields, and the M102 host-phrase section as an example of a documented
addition); then the verdict type and where it is assembled (`src/Vocaterra.Nlp/Evaluation/VerdictAssembler.cs` and the verdict record it
fills), the analysis that reads the tokens before the verb (`src/Vocaterra.Nlp/Language/Analysis/`), and how the CLI prints a verdict
(`tools/Vocaterra.Nlp.Cli/Program.cs`). Read the sections named, never whole long files.

## Why

The game's lessons are being rebuilt round a few sentences said again and again with something added each time, negation among them:
«No tengo agua», «Tengo madera, pero no tengo agua», «No quiero pan», «No es agua». Today the core reads `no tengo pan` as `state_have`
with the `no` ignored, so a lesson cannot tell «Tengo agua» from «No tengo agua». The game must not parse Spanish itself (the core and
game boundary, ADR 0009): the core says whether a line is negated, and the game compares that with the phrase it expects (a game
milestone after this one).

## What to build

1. **A negation field on the verdict.** The verdict (and the analysis it comes from) says whether the line's main clause is negated:
   `no` (or `nunca`, `tampoco`) before its finite verb, with any clitics between (`no me gusta el pan`, `no te llamas`), or before the
   predicate of `es` (`no es agua`). Name and shape it as the verdict's other fields are (for example `negated: true`, absent or false
   otherwise); the JSON the CLI prints carries it. Deterministic, no clock, no randomness.
2. **The lines, each pinned by a test** at the prompts where the intent is allowed:
   - negated: `no tengo pan`, `no quiero agua`, `no necesito madera`, `no es agua`, `no me gusta el pan`, `no puedo ir`, `no voy a comprar
     pan`, `no tengo que ir`, `no, no tengo agua` (spoken: `no no tengo agua`), `tengo madera pero no tengo agua` (the clause after
     `pero` is negated: decide and document how a line with two clauses reports it; the lesson needs to know that the second clause is
     negated and the first is not, so a per-clause or "contains a negated clause" reading are both acceptable if documented);
   - not negated: `tengo pan`, `quiero agua`, `es agua`, `me gusta el pan`, `no sé` (a fixed `dont_know` phrase: report it as it is,
     not as a negated `saber`, unless the existing reading already says otherwise), `no gracias` and a bare `no` (answer particles,
     `deny`): say what they report and keep it consistent;
   - **ambiguous in speech:** `no tengo madera` and «No, tengo madera» are one transcript. Read the spoken line as negated (the usual
     reading without a pause) and document it. For **typed** input, where the comma survives, read «No, tengo madera.» (a comma or full
     stop after a leading `no`) as an answer particle followed by an affirmative clause, if the typed path keeps punctuation long enough
     to see it; if it does not, say so and leave it.
3. **Nothing else moves.** Intents, slots, correctness and errors of every existing line stay as they are; the end-to-end goldens do not
   move except for the new field (re-record them in a commit of their own if they carry the verdict's JSON, and say so).
4. **Docs.** A section in docs/nlp/api.md for the field, with the ambiguity rule.

Before reporting, run the CLI on natural, correct lines at the NPCs' prompts, not only these (greetings, names, `quiero agua por favor`,
`¿dónde está la panadería?`, `me gusta el pan`, `la manzana es roja`, `voy a comprar pan`), and list any reading that changed.

## Rules

A core milestone edits only the Vocaterra.Nlp projects, their tests, tests/golden and docs/nlp/, and content/game-v1 only where the
readings live (`intents/`, `lexicon/`), never the game's lessons, NPCs or dialogue. After a content edit run `scripts/rehash-bundle.sh`
from a wrapper script, then the whole suite. Fix bugs at the source with a regression test in the owning module; never weaken a fuzz
oracle. A regression check is a C# test, never a script with text baselines. Never create or edit anything under .github/workflows/; do
not edit either implementation-plan.md or either decisions.md, or docs/README.md, docs/game/running.md and docs/game/architecture.md (the
orchestrator does: give the text for them in your report). No System.Random and no clock in the evaluation path.

## Gate (from the repository root)

`scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings); `scripts/test.sh full` (about 14,650 passed
on `feature/lessons`); `scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh scripts/content.sh
validate` passes; `bash scripts/license-scan.sh --offline` PASSED. Do not commit bin/, obj/ or artifacts/.

Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_01F9jKDfob4CetWsAfjxrM23

## Report, one page

Branch, commit SHAs, worktree path, `git diff --stat` against `feature/lessons`; the field's name, type and JSON with an example; a table
of every line above and what it reports; how two-clause lines report; whether typed punctuation is used; test counts from `test.sh full`;
goldens re-recorded or not, and why; bugs found and fixed; known-not-fixed with reasoning; the lines of the natural-lines run that
changed; the text for docs/nlp/implementation-plan.md (M103's status) and docs/nlp/findings.md for the orchestrator to paste; anything
left undone and why.
