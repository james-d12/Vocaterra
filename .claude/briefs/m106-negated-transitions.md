# M106: negation an agent can answer

You are implementing M106 for the Vocaterra repository (C#, .NET 10). The language core is the engine Vocaterra.Nlp, the Spanish pack
Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects; the game is Vocaterra.Game.Core, Vocaterra.Game, Vocaterra.Host and
tools/Vocaterra.SpeechRender. This milestone's work is in the core.
Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/m106`, already on branch `M106-negated-transitions` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `M106: `. Do not push your branch. Never push
or merge `feature/lessons` or `main`. When you finish, leave the worktree on your branch, clean. Another core agent (M105, the person of
each clause, in `Language/Analysis` and the Spanish agreement checker) works at the same time: keep out of its files.

## Why

The verdict says whether a line is negated (`Verdict.Negated`, M103), but an NPC's conversation agent cannot act on it: a transition's
condition (`AgentDefinition.cs` line 41, matched in `AgentStateMachine.cs` line 140) names only the intent and `communicated`. So «no
quiero comprar pan» at the stall or the mayor reads `state_action {pan}` and the NPC answers «¡Qué bien!». Z07 also found that «no quiero
pan» reads `unknown` at `stall-need` (while «quiero pan» and «no quiero comprar pan» read), and that allowing `deny` on `stall-need` made
«no quiero comprar pan» `unknown`, so Z07 removed `deny` there and «no, gracias» now reads `thank` («De nada.»). The owner asked for the
gaps to be fixed (2026-12-02). The game milestone Z07b waits on this one to give every NPC a reply to a negated line.

## Read first (the sections named, not whole long files)

CLAUDE.md; `docs/nlp/implementation-plan.md` §3, §4, §6 and the rows M103, M104, M106; `docs/nlp/changing-the-core.md`; `docs/nlp/api.md`
(the agent definition and the verdict); `docs/nlp/adr/0009-core-and-game-boundary.md`; `src/Vocaterra.Nlp/Decision/ConversationAgents/`
(all three files); how the bundle's agents are read, validated and linted (search `Communicated` and `transitions` under
`src/Vocaterra.Nlp/Content/`, `LintReachability.cs`) and the agent JSON schema if there is one (search `content/schema` and the core's
embedded schemas); `content/game-v1/agents/shopkeeper.json` (the `stall-need` free-talk states) and `prompts/prompts.json` `stall-need`
(read only); how the intent is resolved when two intents fit (the resolver's tie rule, `resolvedBy`).

## What to build

1. **`negated` on a transition's condition:** an optional `negated` (true or false) beside `intent` and `communicated`; absent matches
   either; matched against `Verdict.Negated`; first match in the listed order wins, as today. The bundle reader, the schema, the content
   validator (a `negated` on a host-event transition is an error) and the reachability lint (a `negated: true` transition after a plain one
   for the same intent in the same state is unreachable: a warning). Tests in the owning module: the state machine picks the negated
   transition for «no quiero comprar pan» and the plain one for «quiero comprar pan»; the reader, validator and lint cases. Existing
   bundles behave exactly as before (the identity baseline and the end-to-end goldens do not move for this item).
2. **The negated readings at the stall:** find why «no quiero pan» is `unknown` at `stall-need` and why `deny` beside `state_want` /
   `state_action` / `request_item` there made «no quiero comprar pan» `unknown`. Fix at the source (the resolver, or the bundle's
   `intents.json` readings as M104 did) so that, with `deny` allowed on a prompt, a bare «no», «no, gracias» read `deny` and a negated
   clause with a verb («no quiero pan», «no quiero comprar pan», «no necesito pan», «no tengo monedas») reads its verb's intent with
   `Negated` true. Test it with a test prompt that allows `deny` with the others (do not edit the game's prompts or agents: Z07b puts
   `deny` back on `stall-need`). Check that «no» answers at the lesson prompts (`lesson-yesno` and the `negationRetry` steps) still read as
   before.
3. **Docs:** `docs/nlp/api.md` (the condition's new field) and ADR 0009's record if a public type changed; the core plan's text is the
   orchestrator's.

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
