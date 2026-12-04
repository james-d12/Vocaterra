You are implementing CL03, the core milestone M106, "defaults for dialogue, answers and prompts", for the Vocaterra repository (C#, .NET
10). The language core is the engine Vocaterra.Nlp, the Spanish pack Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects;
the game is Vocaterra.Game.Core, Vocaterra.Game (MonoGame), Vocaterra.Host and tools/Vocaterra.SpeechRender. This milestone's work is in
the core.

Where to work: the worktree /home/james/Dev/Vocaterra/.claude/worktrees/cl03, already on your branch `CL03-answer-defaults` (cut from
`feature/content-layers` at `6261d7a1`). Commit after each item that builds and passes its tests, with the prefix `CL03 (M106): `. Do not
push your branch: it stays local and the gate merges it from there. Never push or merge `feature/content-layers` or `main`. When you
finish, leave the worktree on your branch, clean.

Resources (the machine has crashed from overload): run every dotnet restore, build, test, format and run, and every scripts/content.sh
call, through scripts/limited.sh (for example `scripts/limited.sh dotnet build Vocaterra.sln -warnaserror -m:4`; tests with `-m:2`).
scripts/test.sh and scripts/content-loop.sh call it themselves: run them directly. Never start two heavy commands at once (no `&`, no
background builds, no parallel test runs). Waiting: run a long command with the Bash tool's `run_in_background: true`, end your turn and
wait for its notification; never poll with `sleep` or `pgrep` loops, never `nohup ... &` (a hook refuses them). While iterating run
`scripts/test.sh fast` plus the test classes you touch (`scripts/test.sh project <test project> --filter ...`); merge
`feature/content-layers` into your branch before your one full run, then run `scripts/test.sh full` once and report only after it has
finished. Exit 137 or 143 means a memory cap killed it (other agents and sessions build at the same time; limited.sh queues you): run it
again when the machine is quieter, lower the parallelism, never work around the cap.

Environment: prefix every command inline with PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1 (the sandbox may reject
a bare `export`, and it refuses a command line containing the words `eval` or `hash`: for `scripts/content.sh hash`,
`scripts/rehash-bundle.sh` or a CLI `eval` run, write a small wrapper script outside the repository, for example in /tmp, and run that).
Model-gated tests need VOCATERRA_MODELS_DIR=$HOME/.local/share/vocaterra/models.

General rules: never create or edit anything under .github/workflows/; do not edit either implementation-plan.md, either decisions.md, or
the shared notes README.md, docs/game/running.md and docs/game/architecture.md (give their text in your report); no System.Random and no
clock in the evaluation path; a regression check is a C# test, never a script with text baselines. Do not commit bin/, obj/ or artifacts/.
Two other agents work on other CL milestones in their own worktrees at the same time (CL03 the core's dialogue and answer defaults, CL05
the authoring CLI, CL06 housekeeping); stay inside your own milestone.

Read first: CLAUDE.md; docs/nlp/implementation-plan.md §3, §4 and §6, the row M106 in §5 and the superseded M27b and M27c notes in §10.3
and §10.4 (their ideas are yours to reuse); docs/game/content-layers-plan.md sections 3 (rules 2 and 3), 4 (rows CL03, CL08 and CL10),
4.2 (CL03's guard) and 4.3 ("CL03, a default that would draw" and "CL10, composition"); docs/research/2026-12-02-content-structure.md
section 2 (the duplication figures); docs/nlp/changing-the-core.md; docs/nlp/api.md (content parts and the new `AgentShorthand` section,
which CL02 added: follow its style and its `include` syntax); then src/Vocaterra.Nlp/Content/ (ContentPaths, ContentLoader,
ContentValidator, AgentShorthand*.cs), the dialogue, answer-set, prompt and intent models and their `FromJson`, and
tests/Vocaterra.Nlp.Fuzzing.Tests/ContentSchemaFuzzTests.cs with `Oracles/KnownTolerances.cs`. Read sections, never whole long files.

Why (measured on content/game-v1): `lineId` is always `<poolId>.<n>` (497 of 497 lines); a pool's `poolId` always equals its key (413 of
413); every agent action's `variantPoolId` equals its `dialogueIntent` (793 of 793); 67 of 68 answer sets copy the same «ayuda» and «no
sé» answers, and every answer repeats the same dialect list; all 86 prompts allow `ask_help` and `dont_know`, have an empty
`slotGrammarIds` and the difficulty "Beginner". Intents, prompts and dialogue are one file each, which the layout of CL10 to CL12 must
split by NPC and lesson. This milestone adds defaults and includes that load to exactly the same objects; CL08 (later, not you) rewrites
the files with them.

What to build (all additive: today's files stay valid and load unchanged; verify the figures above yourself before relying on them):
1. **Dialogue defaults.** A line may leave out `lineId` (default `<poolId>.<n>`, n counted from 1 in file order: check today's numbering);
   a pool may leave out `poolId` (default: its key). A given value is kept as it is, since line ids may be referenced elsewhere (the
   speech files, the locale, the checklist); report any that differ from the default.
2. **The action default.** In the long-form action object, `variantPoolId` may be left out: it defaults to the `dialogueIntent` only when
   a dialogue pool of that id exists, and `"variantPoolId": null` means none. An action that names no pool must keep none, because a new
   pool adds a draw and moves every later variant. Check how this fits CL02's bare-string action and derived `variantPools` (the derived
   pools must come out the same).
3. **Answer sets.** Dialects may be written once per set (inherited by each answer, an answer may still override); shared answer lists
   live in their own files (choose a folder the loader owns, for example `answer-sets/shared/`) and an answer set includes them by name,
   positionally, with the same `{ "include": "<id>" }` form CL02 uses. Errors (a `ContentValidationException` naming the file): an unknown
   list, a cycle, a duplicate answer after expansion if today's loader refuses one.
4. **Prompt defaults, declared by the content.** The core is game-agnostic: intent ids such as `ask_help` must not be written in core code.
   A prompts file may carry a `defaults` object (for example allowed intents added to every prompt, `slotGrammarIds`, the difficulty); a
   prompt's own values win; say exactly how lists combine (added, or replaced) and give a way to opt out per prompt. Today's file needs no
   change.
5. **Several files per kind** for intents, prompts and dialogue (and answer sets if they are not already one file each): every `*.json`
   under the kind's folder is read, in ordinal path order, entries in file order; a duplicate id across files is refused, naming both
   files. Wherever order matters (first-match intent rules, prompt order, anything a test or the evaluation depends on), document it and
   prove today's single files keep their order.
6. **Converters for CL08**, in the core's public API next to `AgentShorthand` (documented in docs/nlp/api.md): long form to short form for
   dialogue (drop defaulted ids), answer sets (lift common dialects, replace a run equal to a given shared list by an include) and prompts
   (given a `defaults` object, drop the values it supplies). Like CL02's converter they never invent shared lists or defaults; choosing
   them is CL08's work.

Rules: a core milestone edits only the Vocaterra.Nlp projects, their tests, tests/golden and docs/nlp/; it does not edit content/ (the
proof uses today's files as they are; shorthand examples live in test fixtures, for example through tests/Shared/TempBundle.cs). Fix bugs
at the source with a regression test in the owning module; never weaken a fuzz oracle: the fields that become optional go into
`KnownTolerances` with their reason, nothing else. Check that the game reads these catalogs only through the loaded bundle (grep
Vocaterra.Game.Core and Vocaterra.Host for raw reads of dialogue, answer-set or prompt JSON; `PhraseSheetTests`, `GameDataValidator` and
the speech renderer are the likely places) and report any raw reader, since CL08 would break it.

Deliverables:
1. The defaults and includes above in the loader, with a test for each form and each refusal.
2. The converters, with tests.
3. **The proof** (the milestone's guard, a C# test over the real bundle, read-only): the dialogue, answer-set, prompt and intent catalogs
   loaded today equal, as canonical JSON, those loaded after `Convert` and the loader's expansion, (a) with nothing shared and (b) with
   the «ayuda»/«no sé» answers as a shared list and the prompts' common values as `defaults`, both built in the test, so the include and
   defaults paths run on real data. Also: the real files split into several files per kind (in a temporary copy) load to the same catalogs.
4. The bundle loads unchanged: the same content hash, identical catalogs, the goldens unchanged.
5. Docs in docs/nlp/ (changing-the-core.md's rows for these kinds, api.md).
6. A findings entry for docs/nlp/findings.md in your report.

Gate (from the worktree root): `scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings);
`scripts/test.sh full` (15,385 passed at the last gate; report your count and the new tests); the fuzz schema test on purpose:
`scripts/test.sh project tests/Vocaterra.Nlp.Fuzzing.Tests --filter "Category=Fuzz&FullyQualifiedName~ContentSchemaFuzzTests"` passes;
`scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh scripts/content.sh validate` passes;
`bash scripts/license-scan.sh --offline` PASSED. Before reporting, run the core CLI (through a wrapper script, since the command line
holds `eval`) on a few natural, correct lines at the NPCs' prompts, for example
`dotnet run --project tools/Vocaterra.Nlp.Cli -- eval --transcript "quiero dos panes, por favor" --prompt baker-open --content content/game-v1`,
plus a greeting, «ayuda», «no sé», a name and `usted`, and record the output before (on the base commit) and after. `git status` shows
nothing under content/.

Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>

Report, one page: branch, commit SHA, worktree path; the formats as built (one example of each); the converters' API; the proof's result
(lines, answers and prompt fields saved in the test's conversion); test counts; the fuzz test's result; any raw readers found; bugs found
and fixed (where, symptom, fix, test); known-not-fixed with reasoning; files touched outside the core; the findings entry; anything left
undone and why.
