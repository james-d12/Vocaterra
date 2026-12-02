# M107: the core stops flagging correct Spanish, and the fuzz suite passes again

You are implementing M107 for the Vocaterra repository (C#, .NET 10). The language core is the engine Vocaterra.Nlp, the Spanish pack
Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects; the game is Vocaterra.Game.Core, Vocaterra.Game, Vocaterra.Host and
tools/Vocaterra.SpeechRender. This milestone's work is in the core.
Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/m107`, already on branch `M107-fuzz-after-m105` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `M107: `. Do not push your branch. Never push
or merge `feature/lessons` or `main`. When you finish, leave the worktree on your branch, clean. A game agent (Z07c) is moving the
lesson's person check into the game at the same time; keep out of game files.

## Why

CI on PR #89 (run 46935331030, `gh run view 46935331030 --log-failed`) failed 6 of the 142 fuzz tests (`tests/Vocaterra.Nlp.Fuzzing.Tests`,
which the merge gate does not run; CI does). The owner approved this fix (2026-12-02). Three causes:

1. **M105 flags correct Spanish** (`CorrectSentenceFuzzTests` O3, `CoordinatedSubjectFuzzTests`, `RecastLoopFuzzTests` O5,
   `MutationTagFuzzTests` O4): «no necesito comprar las veintidós prácticas pero no tienes cantidad», «les cargo un bailarín y nos archivas
   unas penas», «… pero no tienes los nueve oxígenos» are grammatical (an unstated «tú»), yet `SpanishClausePerson`
   (`src/Vocaterra.Nlp.Es/Analysis`, through `IAnalysisRules.ClausePersonErrors`) gives `conj.person`. No rule on the line alone can tell
   a slip from a real «tú», so **remove the clause-person error** (the game's lesson step checks the person itself, Z07c). Keep
   `NormalizedText.Questions` and `TokenizedWord.EndsQuestion` (the game may read them). Turn `ClausePersonTests` and
   `ClausePersonLinesTests` into tests that these lines are **not** flagged (and that a pronoun subject «yo quieres …» still is, as before
   M105). `docs/nlp/api.md` and `docs/nlp/changing-the-core.md` say what changed and why.
2. **The decision fuzz's reference rules do not know `negated`** (`DecisionFuzzTests` O11, seed `bHmvHeokjB51`): M106 added
   `AgentCondition.Negated`; the oracle's documented-rules model must match it (first match wins, `negated` absent matches either). Fix the
   reference model, not the machine, unless the machine is wrong; say which.
3. **`$.negated` differs between the pipeline and the stages called by hand** (`PipelineFuzzTests` O14, seed `2Lndju2Lj-B4`: «no sabe por
   favor» at `lesson-wellbeing`, agent `innkeeper`, state `meeting`). Find which side is wrong (the pipeline's verdict assembly or the
   fuzz's by-hand composition, M103 or M106) and fix it at the source with a regression [Fact].

## Read first

CLAUDE.md; `docs/nlp/implementation-plan.md` §3, §4, §6 and the rows M103 to M107; `docs/nlp/changing-the-core.md`; `docs/nlp/api.md`;
`.claude/briefs/m105-report.md` and `.claude/briefs/m106-report.md`; the six failing tests and their oracles. **Never weaken a fuzz
oracle**; a seed that fails is replayed with `CsCheck_Seed=<seed>`.

## What to build

The three fixes above, each with a regression test in the owning module (a [Fact] from each failing seed's input). Then run the whole fuzz
suite: `scripts/limited.sh dotnet test tests/Vocaterra.Nlp.Fuzzing.Tests -c Release -m:2` (all 142 pass), and say how long it took. If the
identity baseline moves (it should return toward its pre-M105 state for the clause-person lines), re-record it in its own commit and say why.

Resources (the machine has crashed from overload): run every dotnet restore, build, test, format and run, every scripts/content.sh call,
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
full (16,263 passed at feature/lessons `e993e9a7`, plus yours); scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes clean;
scripts/limited.sh scripts/content.sh validate passes; bash scripts/license-scan.sh --offline PASSED. Do not commit bin/, obj/ or artifacts/.
Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_01F9jKDcpKNUVTvRmAqwVv6Q

Report, one page: branch, commit SHAs, worktree path, `git diff --stat feature/lessons...HEAD`; what was built; test counts; the CLI lines
before and after (line, prompt, intent, errors, negated); bugs found and fixed (where, symptom, fix, test); known-not-fixed with
reasoning; files touched outside the core; the text for `docs/nlp/api.md` if you did not edit it, and for the findings log.
