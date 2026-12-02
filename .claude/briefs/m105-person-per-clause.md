# M105: the person of each clause

You are implementing M105 for the Vocaterra repository (C#, .NET 10). The language core is the engine Vocaterra.Nlp, the Spanish pack
Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects; the game is Vocaterra.Game.Core, Vocaterra.Game, Vocaterra.Host and
tools/Vocaterra.SpeechRender. This milestone's work is in the core.
Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/m105`, already on branch `M105-person-per-clause` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `M105: `. Do not push your branch. Never push
or merge `feature/lessons` or `main`. When you finish, leave the worktree on your branch, clean.

## Why

The game's lesson 4 (Z07) has the player say «Quiero comprar pan, pero no tengo monedas.» at step `s3-buy`, with a `personRetry` for a
line in the wrong person. Z07 found that «quieres comprar pan, pero no tengo monedas» and «quiero comprar pan, pero no tienes monedas» are
credited with no `conj.person` error, while a one-clause «yo quieres agua» is graded `conj.person`. The owner asked for the gap to be fixed
(2026-12-02). The game milestone Z07b waits on this one to restore `s3-buy`'s person-retry test.

## Read first (the sections named, not whole long files)

CLAUDE.md; `docs/nlp/implementation-plan.md` §3, §4, §6 and the rows M103, M104, M105; `docs/nlp/changing-the-core.md`; `docs/nlp/api.md`
(the verdict, `Verdict.Negated`, `ClauseNegation`); how M103 splits a line into clauses (`src/Vocaterra.Nlp/Language/Analysis/
LinguisticAnalyzer.cs` round line 261, `IAnalysisRules.NegatedClauses`, `.claude/briefs/z01b-polarity.md`); how `conj.person` is decided
today (`src/Vocaterra.Nlp.Es/Analysis/SpanishAgreementChecker*.cs`, `ErrorTags`) and how a game lesson reads it (search
`personRetry` in `src/Vocaterra.Game.Core/Language/Lessons/LessonRunner.cs`, read only).

## What to build

1. **Find why** the person check misses the second clause, or the first clause when a second follows (`pero`, `y`, a comma), and with
   which prompts and intents (`state_want` at `lesson-*` prompts, `request_item` at `stall-need`; the step's prompt is the lesson's, see
   `content/game-v1/game/lessons/en-la-tienda.json` `s3-buy`). Say what you found.
2. **Fix it at the source:** each clause's finite verb is checked against its own subject (explicit or the speaker's default) as a
   one-clause line is, so «quieres comprar pan, pero no tengo monedas», «quiero comprar pan, pero no tienes monedas», «yo quieres pan y
   tengo agua» carry `conj.person`, and the correct «quiero comprar pan, pero no tengo monedas», «tengo agua y quiero pan», «¿tienes
   agua? quiero pan» do not. A second clause addressed to the listener («quiero pan, ¿y tú?», «tengo pan, ¿tienes agua?») is correct.
3. **Tests** in the owning module (the analyzer's and the Spanish pack's tests): the lines above and their one-clause controls; that
   `Verdict.Negated` and the intent do not change for these lines. If the identity baseline moves, re-record it in its own commit.
4. **Docs:** `docs/nlp/api.md` if a public type changes; a line in `docs/nlp/changing-the-core.md` or the analyzer's docs if the clause
   rule is worth knowing.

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
full (15,864 passed at feature/lessons `551836ac`, plus yours); scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes clean;
scripts/limited.sh scripts/content.sh validate passes; bash scripts/license-scan.sh --offline PASSED. Do not commit bin/, obj/ or artifacts/.
Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_01F9jKDcpKNUVTvRmAqwVv6Q

Report, one page: branch, commit SHAs, worktree path, `git diff --stat feature/lessons...HEAD`; what was built; test counts; the CLI lines
before and after (line, prompt, intent, errors, negated); bugs found and fixed (where, symptom, fix, test); known-not-fixed with
reasoning; files touched outside the core; the text for `docs/nlp/api.md` if you did not edit it, and for the findings log.
