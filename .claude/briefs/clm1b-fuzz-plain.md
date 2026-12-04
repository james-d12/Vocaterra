You are doing CLm1b for the Vocaterra repository (C#, .NET 10): fix CI's fuzz suite on `feature/content-layers`. Read `CLAUDE.md` first.

Where to work: the worktree /home/james/Dev/Vocaterra/.claude/worktrees/clm1b, on your branch `CLm1b-fuzz-plain` (cut from
`feature/content-layers`). Commit with the prefix `CLm1b: `. Never push; never merge `feature/content-layers` or `main`. Leave the
worktree on your branch, clean. Another agent (CL21) works in another worktree at the same time; it does not touch the fuzz suite.

Resources: every dotnet restore, build, test, format and run through scripts/limited.sh (builds `-m:4`, tests `-m:2`); scripts/test.sh
calls it itself. One heavy command at a time; for a long one use the Bash tool's `run_in_background: true` and wait for its notification,
never poll with sleep or pgrep loops. Prefix dotnet with `PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1`.

The failure (CI run 47340229366, the first on PR #91): two tests of `tests/Vocaterra.Nlp.Fuzzing.Tests/PipelineFuzzTests.cs`,
`Pipeline_NeverThrows_IsDeterministic_AgreesWithTheStagesByHand_AndReplaysClean` (seed `66FnNCjuBkt5`) and
`ChangingOneRecordedOutput_MakesTheReplayerNameThatPath` (seed `fI9t_HQUAFt5`), fail because the fuzz bundle is invalid:
"agents/<every npc>.json: state 'idle' uses undefined variant pool 'fuzz_plain'", then "prompt 'baker-offer' references unknown agent
'baker'". Reproduce with `-e CsCheck_Seed=<seed>` or `CsCheck_Seed=<seed>` in the environment and a `--filter` on the test.

The likely cause (confirm it before fixing): `tests/Vocaterra.Nlp.Fuzzing.Tests/Oracles/PipelineHarness.cs` (around lines 240 to 260)
adds a pool `fuzz_plain` to the dialogue and an action `{"dialogueIntent":"fuzz_plain"}` meant to have no variant pool. Since CL03 (core
M110, `docs/nlp/implementation-plan.md` row M110; `src/Vocaterra.Nlp/Content/`), an action's `variantPoolId` defaults to its
`dialogueIntent` when the dialogue has a pool of that name, and an explicit `"variantPoolId": null` says none. The harness adds only
`fuzz_said` to the agent's `variantPools`, so the defaulted `fuzz_plain` is undefined. Keep the test's intent (an action with no variant
pool): write `"variantPoolId": null` on that action. Do not change the loader, the content or any oracle, and do not weaken a test. If the
cause is something else, or the loader's behaviour looks wrong rather than the harness, stop and say so in the report.

Check: both tests with their seeds, then the whole fuzz suite once (`scripts/limited.sh dotnet test tests/Vocaterra.Nlp.Fuzzing.Tests
-c Release -m:2`, in the background; it takes about 10 minutes), the Release build with `-warnaserror`, and `dotnet format
Vocaterra.sln --verify-no-changes`. Say whether this failure also happens on the branch before CLm1's merge (`git checkout c20ae634~3`
is not needed: read whether `PipelineHarness` or M110's defaulting changed in the merge, `git log -p 371b74fd^1..371b74fd^2 --` on those
files).

Report, half a page: the cause, the fix, whether it predates the merge, the fuzz suite's count.

Commit messages end with
Co-Authored-By: Claude Haiku 5.5 <noreply@anthropic.com>
