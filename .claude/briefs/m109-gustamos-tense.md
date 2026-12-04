# M109: «gustamos» is present and preterite; the fuzz suite's ConjPerson case for a past «gustar»

You are implementing M109 for the Vocaterra repository (C#, .NET 10). The language core is the engine Vocaterra.Nlp, the Spanish pack
Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects; the game is Vocaterra.Game.Core, Vocaterra.Game, Vocaterra.Host and
tools/Vocaterra.SpeechRender. This milestone's work is in the core.
Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/m109`, already on branch `M109-gustamos-tense` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `M109: `. Do not push your branch. Never push
or merge `feature/lessons` or `main`. When you finish, leave the worktree on your branch, clean. A game agent may work at the same time in
content and game files; keep out of them.

## Why

CI on PR #90 (2026-12-04, the run of 18:06 UTC on `7f65c394`, code identical to a green run) failed one fuzz test:
`MutationTagFuzzTests.OneMutation_YieldsExactlyTheNamedTag_WithTheOriginalFormAsCorrection`, seed `61TTfeS9PpZ1`:

    (MutationCase { Kind = ConjPerson, Seed = 116342807339814179 }, TextNoise { all 0 })
    [O4] The analyzer's errors differ from the mutation's: missing [conj.person@3+8 expected 'gustó' actual 'gustamos']
    extra [conj.person@3+8 expected 'gusta' actual 'gustamos'].
    pattern=[(ayer|hoy)? (sí|no)? me [VERB:gustar] (mucho)? [ART] [NOUN:item] (de (luz|domingo|mar|león))? (ayer|hoy)?]
    text="me gustó el martillo de león hoy" => mutated="me gustamos el martillo de león hoy"

«gustamos» is both the present and the preterite 1pl of an -ar verb, so a ConjPerson mutation of a preterite «gustó» into «gustamos»
yields a form whose tense is ambiguous; the analyzer corrects it to the present «gusta», the oracle expects the original «gustó». The
fuzz draws random seeds, so this latent case surfaced only now. Find which side is wrong and fix it at the source: either the mutation
generator must not produce a ConjPerson form that is also another tense's form of the same verb (a tense-ambiguous mutation does not name
one correction: say why that is not weakening the oracle, which still checks every unambiguous mutation), or the analyzer should keep the
tense the sentence's other evidence gives (a time word such as «ayer»; «hoy» allows both) and propose the preterite when the form is
preterite-compatible and the sentence says so. Prefer the analyzer fix if a real learner line («ayer nos gustamos el pan» style errors,
«ayer me gustamos el pan») would be corrected wrongly today; check with the CLI. **Never weaken the fuzz oracle.** Replay with
`CsCheck_Seed=61TTfeS9PpZ1`; add a regression [Fact] from the input in the owning module; sweep the other -ar verbs and their 1pl forms
(the preterite/present homographs: «compramos», «buscamos», «trabajamos», «necesitamos», «pescamos» …) with ConjPerson from each
preterite form in the bundle's grammars, and fix the whole class, not one verb. Then run the whole fuzz suite three times with fresh
random seeds (`scripts/limited.sh dotnet test tests/Vocaterra.Nlp.Fuzzing.Tests -c Release -m:2`, all pass each time) and say how long
each took.

## Read first

CLAUDE.md; `docs/nlp/implementation-plan.md` §3, §4, §6 and rows M104, M107, M108; `docs/nlp/changing-the-core.md`; `docs/nlp/api.md`
(`vocab.wrong`, how an answer prompt's expected words are graded); the failing test and its oracle; `.claude/briefs/m108-report.md`.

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
full (16,442 passed at feature/lessons `80defe34`, plus yours); scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes clean;
scripts/limited.sh scripts/content.sh validate passes; bash scripts/license-scan.sh --offline PASSED. Do not commit bin/, obj/ or artifacts/.
Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>

Report, one page: branch, commit SHAs, worktree path, `git diff --stat feature/lessons...HEAD`; what was built; test counts; the CLI lines
before and after (line, prompt, intent, errors, negated); bugs found and fixed (where, symptom, fix, test); known-not-fixed with
reasoning; files touched outside the core; the text for `docs/nlp/api.md` if you did not edit it, and for the findings log.
