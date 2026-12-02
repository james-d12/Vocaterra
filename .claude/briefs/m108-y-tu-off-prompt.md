# M108: «y tú» at a prompt that does not take it gets no wrong-word error

You are implementing M108 for the Vocaterra repository (C#, .NET 10). The language core is the engine Vocaterra.Nlp, the Spanish pack
Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects; the game is Vocaterra.Game.Core, Vocaterra.Game, Vocaterra.Host and
tools/Vocaterra.SpeechRender. This milestone's work is in the core.
Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/m108`, already on branch `M108-y-tu-off-prompt` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `M108: `. Do not push your branch. Never push
or merge `feature/lessons` or `main`. When you finish, leave the worktree on your branch, clean. A game agent (Z09, lesson 6) works at the
same time in content and game files; keep out of them.

## Why

CI on PR #89 (run 46955961356, `gh run view 46955961356 --log`) failed one fuzz test after M107 fixed the first six:
`CorrectSentenceFuzzTests.CorrectSentences_AnalyzeClean_MatchTheirGrammar_AndYieldTheirSlots`, seed `chQrXCoqiBH1`:

    (catalog [y (tú|usted)] seed=0, TextNoise { CaseMode = 1, ... Nfd = True ... })
    [O3] A correct sentence graded at lesson-what, which takes none of its intents [ask_wellbeing], got errors it does not contain:
    vocab.wrong@2+2 expected 'esto' actual 'tú' (intent unknown, off the prompt ask_wellbeing).
    Input: "pattern=[y (tú|usted)] text="y tú" normalized="y tú" noisy="Y TÚ" seed=0"

The grammar `[y (tú|usted)]` on `ask_wellbeing` came with M104 (`docs/nlp/implementation-plan.md` row M104). At `lesson-what` (an answer
prompt whose expected word is «esto»), the off-prompt «y tú» is graded `vocab.wrong` (a wrong-word error against the prompt's expected
answer) although the sentence is correct and simply off the prompt. The oracle (O3, the off-prompt branch `CheckAtAPromptThatDoesNotTakeIt`)
says an off-prompt correct sentence gets no error it does not contain. Find why `vocab.wrong` fires here (a two-word line whose second word
is aligned with the expected answer?), and fix it at the source so a correct off-prompt line is not given a wrong-word error, while a real
wrong word at that prompt («¿qué es eso?» if «esto» is expected, or whatever the existing `vocab.wrong` tests pin) still is. **Never weaken
the fuzz oracle.** Replay with `CsCheck_Seed=chQrXCoqiBH1`; add a regression [Fact] from the input in the owning module; then run the
whole fuzz suite (`scripts/limited.sh dotnet test tests/Vocaterra.Nlp.Fuzzing.Tests -c Release -m:2`, all pass) and say how long it took.
Also run the CI-shaped check of the other off-prompt lines M104 and M102 added (`y usted`, `mucho gusto`, `encantado`, `me llamo …`,
`soy …`) at every `lesson-*` prompt with an expected answer word, and report any other wrong-word error on a correct line.

## Read first

CLAUDE.md; `docs/nlp/implementation-plan.md` §3, §4, §6 and rows M102, M104, M107; `docs/nlp/changing-the-core.md`; `docs/nlp/api.md`
(`vocab.wrong`, how an answer prompt's expected words are graded); the failing test and its oracle; `.claude/briefs/m107-report.md`.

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
full (16,278 passed at feature/lessons `111704b1`, plus yours); scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes clean;
scripts/limited.sh scripts/content.sh validate passes; bash scripts/license-scan.sh --offline PASSED. Do not commit bin/, obj/ or artifacts/.
Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_01F9jKDcpKNUVTvRmAqwVv6Q

Report, one page: branch, commit SHAs, worktree path, `git diff --stat feature/lessons...HEAD`; what was built; test counts; the CLI lines
before and after (line, prompt, intent, errors, negated); bugs found and fixed (where, symptom, fix, test); known-not-fixed with
reasoning; files touched outside the core; the text for `docs/nlp/api.md` if you did not edit it, and for the findings log.
