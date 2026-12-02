You are implementing CL02, the core milestone M105, "the agent shorthand", for the Vocaterra repository (C#, .NET 10). The language core
is the engine Vocaterra.Nlp, the Spanish pack Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects; the game is
Vocaterra.Game.Core (the engine-free logic), Vocaterra.Game (MonoGame), Vocaterra.Host and tools/Vocaterra.SpeechRender. This milestone's
work is in the core.

Where to work: the worktree /home/james/Dev/Vocaterra/.claude/worktrees/cl02, already on your branch `CL02-agent-shorthand` (cut from
`feature/content-layers` at `ae05186a`). Commit after each item that builds and passes its tests, with the prefix `CL02 (M105): `. Do not
push your branch: it stays local and the gate merges it from there. Never push or merge `feature/content-layers` or `main`. When you
finish, leave the worktree on your branch, clean.

Resources (the machine has crashed from overload): run every dotnet restore, build, test, format and run, and every scripts/content.sh
call, through scripts/limited.sh (for example `scripts/limited.sh dotnet build Vocaterra.sln -warnaserror -m:4`; tests with `-m:2`).
scripts/test.sh and scripts/content-loop.sh call it themselves: run them directly. Never start two heavy commands at once (no `&`, no
background builds, no parallel test runs). Waiting: run a long command with the Bash tool's `run_in_background: true`, end your turn and
wait for its notification; never poll with `sleep` or `pgrep` loops, never `nohup ... &`. While iterating run `scripts/test.sh fast` plus
the test classes you touch (`scripts/test.sh project <test project> --filter ...`); merge `feature/content-layers` into your branch before
your one full run, then run `scripts/test.sh full` once and report only after it has finished. Exit 137 means the cap killed it: lower the
parallelism, do not work around the cap. Another agent (CL01) builds in another worktree at the same time; limited.sh queues you.

Environment: prefix every command inline with PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1 (the sandbox may reject
a bare `export`, and it refuses a command line containing the words `eval` or `hash`: for a CLI `eval` run use a wrapper script outside
the repository). Model-gated tests need VOCATERRA_MODELS_DIR=$HOME/.local/share/vocaterra/models.

Read first: CLAUDE.md; docs/nlp/implementation-plan.md §3, §4 and §6 and the row M105 in §5; docs/game/content-layers-plan.md sections 3
(rule 3), 4 (the rows CL02 and CL07), 4.2 (CL02's guard) and 4.3 ("CL02, modules and order"); docs/nlp/changing-the-core.md;
docs/nlp/api.md (the content and agent parts); docs/nlp/adr/0009-core-and-game-boundary.md and 0012; then
src/Vocaterra.Nlp/Decision/ConversationAgents/ (AgentDefinition.cs, AgentStateMachine.cs: `FromJson`, the variant draw at line ~112),
src/Vocaterra.Nlp/Content/ContentPaths.cs, ContentLoader.cs (line ~220, the agents folder) and ContentValidator.cs (line ~246, the
variant pools), and tests/Vocaterra.Nlp.Fuzzing.Tests/ContentSchemaFuzzTests.cs with its `KnownTolerances`. Read sections, never whole
long files.

Why: the 8 agents in content/game-v1/agents hold 757 transitions; 270 repeat one already in another state of the same agent, and 11
patterns appear in all eight (thanks, wellbeing, weather, not understood). Every action's `dialogueIntent` equals its `variantPoolId`
(793 of 793), and every agent's `variantPools` count equals the dialogue pool's size (256 of 256). The game's validator requires some
transitions in every state (`<npc>.delivered`; `order_ready` in every state but `teaching`), which forces the copies. This milestone adds
a shorthand that loads to exactly the same objects; CL07 (later, not you) rewrites the agents with it.

The shorthand (all additive: today's long form stays valid and loads unchanged):
1. **Modules and a positional include.** A new core folder `behaviours/` (add it to ContentPaths; the agent glob reads `agents/` at any
   depth, so modules cannot live there) holds transition modules: `{ "moduleId": "<id>", "transitions": [ ... ] }`, the id equal to the
   file's stem like agents. In a state's `transitions` list (and in a module's), an element may be `{ "include": "<moduleId>",
   "with": { "<name>": "<value>" } }`; it expands, in place and in order, to the module's transitions with every `{name}` in their string
   values replaced. `npc` defaults to the agent's id (the shopkeeper's pools are `shop_*`, so it needs `"with": { "npc": "shop" }`).
   Errors (a `ContentValidationException` naming the file and the state): an unknown module, a placeholder with no value, a `with` key the
   module never uses, an include cycle. Transitions are first-match in declaration order, so expansion must be positional.
2. **`anyState`.** An agent may have `"anyState": { "start": [ ... ], "end": [ ... ], "except": [ "<stateId>", ... ] }`: the `start`
   elements (transitions or includes) go before every state's own transitions and the `end` elements after them, except in the listed
   states. It is sugar for the same includes written in each state. Fallbacks stay per state.
3. **A bare pool id as an action.** An action may be a string `"baker_thank"`, meaning `{ "dialogueIntent": "baker_thank",
   "variantPoolId": "baker_thank" }`.
4. **`variantPools` derived.** An agent may leave out `variantPools`; the loader derives them from the dialogue pools its actions name
   (count = the dialogue pool's number of variants), in a stable order. When `variantPools` is given, each count must equal the dialogue
   pool's size, or the bundle is refused. The draw `rng.NextInt(poolSize)` must see exactly the sizes it sees today.
5. **A converter**, long form to shorthand, in the core's public API (documented in docs/nlp/api.md) so the game's authoring CLI can call it
   in CL07: given an agent and a set of modules, it writes actions as bare pool ids where allowed, leaves out `variantPools` when they are
   derivable, and replaces each run of a state's transitions that equals a module's expansion (with its `npc` value) by an include. It does
   not invent modules; choosing them is CL07's work.

Rules: a core milestone edits only the Vocaterra.Nlp projects, their tests, tests/golden and docs/nlp/; it does not edit content/ (no
content file changes in this milestone: the proof uses today's files as they are, and shorthand examples live in test fixtures, for
example through tests/Shared/TempBundle.cs). Expansion is pure and deterministic: no clock, no System.Random. Fix bugs at the source with a
regression test in the owning module; never weaken a fuzz oracle: the fields that become optional (`variantPools`, and any other) go into
`KnownTolerances` with their reason, nothing else. A regression check is a C# test, never a script with text baselines. Check that the game
reads agents only through the loaded `AgentDefinition` (grep Vocaterra.Game.Core for raw agent JSON); its every-state rules must see the
expanded definition. Do not edit either implementation-plan.md, either decisions.md, or the shared notes README.md, docs/game/running.md and
docs/game/architecture.md (give their text in your report). Never create or edit anything under .github/workflows/.

Deliverables:
1. The shorthand above in the loader, with an error test for each refusal and a test for each form (include with and without `with`,
   nested include, `anyState` start, end and except, bare action, derived and checked `variantPools`).
2. The converter, with tests.
3. **The proof** (the milestone's guard, a C# test over the real bundle, read-only): for each of the 8 agents of content/game-v1,
   `Expand(Convert(agent, modules))` deep-equals the `AgentDefinition` loaded today, compared as canonical JSON (the core has
   `CanonicalJson`) or with a structural comparer, (a) with no modules and (b) with at least one module built in the test from transitions
   that several agents share (for example the weather or thanks transitions), so the include path is exercised on real data.
4. The bundle loads unchanged: the same content hash and identical catalogs; the goldens unchanged.
5. Docs in docs/nlp/: the format (changing-the-core.md's agent row and wherever the agent JSON is described) and docs/nlp/api.md.
6. A findings entry for docs/nlp/findings.md in your report (the orchestrator records it).

Gate (from the worktree root): `scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings);
`scripts/test.sh full` (about 14,600 passed at the last gate; report your count and the new tests); the fuzz schema test on purpose:
`scripts/test.sh project tests/Vocaterra.Nlp.Fuzzing.Tests --filter "Category=Fuzz&FullyQualifiedName~ContentSchemaFuzzTests"` passes;
`scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh scripts/content.sh validate` passes;
`bash scripts/license-scan.sh --offline` PASSED. Before reporting, run the core CLI (through a wrapper script, since the command line holds
`eval`) on a few natural, correct lines at the NPCs' prompts, for example
`dotnet run --project tools/Vocaterra.Nlp.Cli -- eval --transcript "yo quiero dos espadas" --prompt villager-open --content content/game-v1`,
plus greetings, a name, `usted`/`ustedes`, and say the output is as before. `git status` shows nothing under content/. Do not commit bin/,
obj/ or artifacts/.

Commit messages end with
Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>

Report, one page: branch, commit SHA, worktree path; the format as built (one example of each form); the converter's API; the proof's
result per agent (transitions before and after conversion with the test module); test counts; the fuzz test's result; bugs found and fixed
(where, symptom, fix, test); known-not-fixed with reasoning; files touched outside the core; the findings entry; anything left undone and
why.
