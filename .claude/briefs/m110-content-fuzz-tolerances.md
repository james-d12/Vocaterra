# M110: the content fuzz's list of optional fields knows the fields added since M106

You are implementing M110 for the Vocaterra repository (C#, .NET 10). The language core is the engine Vocaterra.Nlp, the Spanish pack
Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects; the game is Vocaterra.Game.Core, Vocaterra.Game, Vocaterra.Host and
tools/Vocaterra.SpeechRender. This milestone's work is in the core's fuzz tests.
Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/m110`, already on branch `M110-content-fuzz-tolerances` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `M110: `. Do not push your branch. Never push
or merge `feature/lessons` or `main`. When you finish, leave the worktree on your branch, clean.

## Why

CI on PR #90 (2026-12-04, run 47425853426) failed one fuzz test with a random seed:
`ContentSchemaFuzzTests.MutatedBundles_AreRejectedWithContentValidationExceptions_NamingTheMutatedFile`, seed `3imj5mpVHiN4`:

    [O15] The loader accepted a RemoveProperty mutation of agents/fisher.json /states/1/transitions/21/on/negated,
    which is not a documented optional field (KnownTolerances).
    Input: {"kind":"RemoveProperty","file":"agents/fisher.json","path":["states","1","transitions","21","on","negated"],...}

Core M106 (2026-12-02) added the optional `negated` condition to an agent transition's `on` (most transitions have none; Z07b added
negated twins to the agents). The loader is right to accept a transition without it; the oracle's `KnownTolerances` list was never told.
**The work:**
1. Confirm from the schema (`content/schema/`), the loader and M106's tests that `negated` on a transition's `on` is optional by design.
   If it is, add it to `KnownTolerances` as a documented optional field, in the same form as the entries already there, with a comment
   naming M106. That documents the contract; it does not weaken the oracle, which still rejects the removal of every required field. If it
   is not optional, the loader must reject its removal: fix the loader instead and say so.
2. **Sweep for the same gap.** Since M106 the game added optional fields the fuzz may mutate: a lesson step's `holdShop` (Z10), `meeting`
   (Z11, not yet on this branch: skip it), a check item's `lemma` (Z10b), an objective's `lessonStep`, and any others you find in
   `git log --since=2026-11-28 -- content/schema`. For each field the content fuzz can reach, check whether its removal is accepted and
   whether `KnownTolerances` lists it; add only fields that are optional by the schema, each with a comment naming its milestone.
3. Replay with `CsCheck_Seed=3imj5mpVHiN4`; add a regression [Fact] that removes `negated` from a transition and expects acceptance as a
   documented tolerance (and one for each field you add). Then run `ContentSchemaFuzzTests` with a high iteration count (find how the suite
   sets CsCheck's iterations, for example `CsCheck_Iter`, and run at least ten times the default once) and the whole fuzz suite three times
   with fresh seeds (`scripts/limited.sh dotnet test tests/Vocaterra.Nlp.Fuzzing.Tests -c Release -m:2`; all pass each time), and say how
   long each took. **Never weaken a fuzz oracle**: no field is added to the list unless the schema makes it optional.

## Read first

CLAUDE.md; `docs/nlp/implementation-plan.md` §3, §4, §6 and rows M106, M108, M109; `docs/nlp/changing-the-core.md`; `docs/nlp/api.md`
(`vocab.wrong`, how an answer prompt's expected words are graded); the failing test and its oracle; `.claude/briefs/m109-report.md`.

Resources (the machine has crashed from overload; the owner, 2026-12-04: a run was killed for memory today, so check `free -h` and start a
test run only with at least 8 GB available): run every dotnet restore, build, test, format and run, every scripts/content.sh call,
speech prerender and screenshot run through scripts/limited.sh (for example `scripts/limited.sh dotnet build Vocaterra.sln -warnaserror
-m:4`; tests with `-m:2`). scripts/test.sh and scripts/content-loop.sh call it themselves: run them directly. Never start two heavy
commands at once (no `&`, no background builds, no parallel test runs). Other agents build on this machine at the same time: a wait for
a limited.sh slot is normal. **Waiting:** run a long command with the Bash tool's `run_in_background: true`, end your turn and wait for its
notification; never poll with `sleep`, `until grep ...; do sleep` or `pgrep -f` loops, and never start a run with `nohup ... &`. While
iterating run `scripts/test.sh fast` plus the test classes you touch (`scripts/test.sh project <test project>` with a `--filter`);
**merge `feature/lessons` into your branch before your one full run**, then run `scripts/test.sh full` once and report only after it has
finished. Exit 137 means the cap killed it: lower the parallelism, do not work around the cap.
Environment: prefix every command inline with PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1 (the sandbox may
reject a bare `export`, and it refuses a command line containing the words `eval` or `hash`: for a CLI `eval` run use a wrapper script
in your session scratchpad, outside the repository). The CLI: build `tools/Vocaterra.Nlp.Cli` once in Release to a scratch folder and run
`dotnet <folder>/Vocaterra.Nlp.Cli.dll eval --transcript "<line>" --prompt <prompt> --content content/game-v1`.

Rules: a core milestone edits only the Vocaterra.Nlp projects, their tests, tests/golden and docs/nlp/ (and content/game-v1 only where
the core's readings or tests need it: the bundle's `intents.json`, its schema; never the game's lessons, agents' lines or dialogue), fixes
bugs at the source with a regression test in the owning module and never weakens a fuzz oracle. A regression check is a C# test, never a
script with text baselines. If you edit content/game-v1, run `scripts/rehash-bundle.sh` and then the whole suite, and re-record the
identity baseline (`tests/Vocaterra.Nlp.Golden.Tests`, `VOCATERRA_RECORD_GOLDEN=1`) in its own commit if it moved; say why each entry
moved. Never create or edit anything under .github/workflows/; do not edit either implementation-plan.md or either decisions.md, or
README.md, docs/game/running.md and docs/game/architecture.md (give the text in your report). No System.Random and no clock in the
evaluation path. Before reporting, run the CLI on a few natural, correct lines at the NPCs' prompts (names, greetings, `usted`/`ustedes`,
«me llamo …», «bien, gracias», «quiero agua, por favor») and confirm none is newly flagged or newly misread.

Gate (from the worktree root): scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4 (0 warnings); scripts/test.sh
full (16,442 passed at feature/lessons `d462b179`, plus yours); scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes clean;
scripts/limited.sh scripts/content.sh validate passes; bash scripts/license-scan.sh --offline PASSED. Do not commit bin/, obj/ or artifacts/.
Commit messages end with
Co-Authored-By: Claude Haiku 5.5 <noreply@anthropic.com>

Report, one page: branch, commit SHAs, worktree path, `git diff --stat feature/lessons...HEAD`; what was built; test counts; the CLI lines
before and after (line, prompt, intent, errors, negated); bugs found and fixed (where, symptom, fix, test); known-not-fixed with
reasoning; files touched outside the core; the text for `docs/nlp/api.md` if you did not edit it, and for the findings log.
