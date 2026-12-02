You are implementing CL04, JSON schemas for the core's content formats, for the Vocaterra repository (C#, .NET 10). The language core is
the engine Vocaterra.Nlp, the Spanish pack Vocaterra.Nlp.Es and the Vocaterra.Nlp.* test and tool projects; the game is
Vocaterra.Game.Core, Vocaterra.Game (MonoGame), Vocaterra.Host and tools/Vocaterra.SpeechRender. This milestone adds schema files under
content/schema and a test in the game's content tests; it changes no code path and no content file.

Where to work: the worktree /home/james/Dev/Vocaterra/.claude/worktrees/cl04, already on your branch `CL04-core-schemas` (cut from
`feature/content-layers` at `ae2cc3a4`). Commit after each item that builds and passes its tests, with the prefix `CL04: `. Do not push
your branch: it stays local and the gate merges it from there. Never push or merge `feature/content-layers` or `main`. When you finish,
leave the worktree on your branch, clean.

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
One other agent works on another CL milestone in its own worktree at the same time (CL04 the JSON schemas of the core's formats, CL10
the core's bundle-source seam); stay inside your own milestone.

Read first: CLAUDE.md; docs/game/content-layers-plan.md sections 2, 3 and 4 (row CL04) and 4.2 (CL04's guard); content/README.md, only
the part on schemas (grep `schema`); content/schema/ (two or three of the game's schemas, to copy their style and draft version);
tests/Vocaterra.Game.Core.Tests/Content/ContentSchemaTests.cs (how the game's files are checked with NJsonSchema: copy its approach);
docs/nlp/api.md, the sections on the content formats, "The agent shorthand" (CL02, M105) and "The catalog shorthand" (CL03, M106);
docs/nlp/changing-the-core.md, the table of content kinds; then the core's readers for the shapes, read only where a field's type is
unclear (src/Vocaterra.Nlp/Content/, AgentShorthand*.cs, DialogueShorthand, AnswerSetShorthand, PromptShorthand, the models' FromJson).
Read sections, never whole long files; never read `manifest.json` or the lexicon files whole (sample a few entries with `head`).

Why: the game's own files have schemas (C01) and editors complete and check them; the core's files (agents, behaviour modules, intents,
prompts, dialogue, answer sets and shared answer lists, feedback, evaluation config, effects, the lexicon and its supplements, cefr
lists if JSON, provenance, the manifest) have none, so a writer learns their shape from the loader's errors. The CLI (CL05, CL17) and the
Studio (CL18) will also use them.

Deliverables:
1. **One schema per core format**, under `content/schema/core/` (for example `agent.schema.json`, `behaviour.schema.json`,
   `intents.schema.json`, `prompts.schema.json`, `dialogue.schema.json`, `answer-set.schema.json`, `shared-answers.schema.json`, ...: list
   the kinds from ContentPaths and the loader, and cover every JSON kind the core reads in content/game-v1). Each accepts both the long
   form and the shorthand forms of CL02 and CL03 (includes, `anyState`, bare string actions, optional `variantPools`, optional `lineId` and
   `poolId`, `variantPoolId: null`, shared answer includes, set-level `dialects`, the prompts' `{ defaults, prompts }` form and
   `"defaults": false`), with a `description` on each property taken from the docs. Be as strict as the loader: `additionalProperties:
   false` where the loader refuses unknown keys, open where it ignores them (say which in the description). Use the draft the game's
   schemas use.
2. **The mapping, by glob** (no `$schema` key is added to the core's files: they are hashed and the core does not read such a key):
   `content/schema/core/mappings.json`, a list of `{ "glob": "content/game-v1/agents/**/*.json", "schema": "agent.schema.json" }` entries;
   the test reads it, so the mapping is the one that is checked. `.vscode/` is ignored by git, so `content/schema/README.md` (new, or a
   section in an existing README) shows how to use the mapping in VS Code (`json.schemas`) and JetBrains, with the snippet.
3. **The guard:** a C# test beside `ContentSchemaTests` (same package, NJsonSchema) that validates every core JSON file of the bundle
   against the schema its glob maps it to, fails for a core file no glob maps (list the exceptions, with reasons, if a kind cannot have a
   schema, for example a very large lexicon file that is checked on a sample), and checks each shorthand form on small fixture documents
   (valid and invalid ones), so a schema that accepted anything would fail. Mark it `[Trait(TestSpeed.Trait, TestSpeed.Slow)]` if it takes
   more than a few seconds alone.
4. **Docs:** update content/README.md's schema part with a pointer to content/schema/core/. Do not edit docs/nlp/ (the core's docs);
   give the orchestrator, in your report, a sentence for docs/nlp/changing-the-core.md saying that the schemas exist and must follow a
   format change.

Rules: edit only content/schema (new files and the README), content/README.md (the schema pointer), tests/Vocaterra.Game.Core.Tests and,
if a fixture helps, its TestSupport. No file under content/game-v1 changes, no src/ file changes, no docs/nlp/ edit. If a core file
cannot be described without changing it, stop that part and report it.

Gate (from the worktree root): `scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings);
`scripts/test.sh full` (15,471 passed at the last gate; report your count and the new tests); `scripts/limited.sh dotnet format
Vocaterra.sln --verify-no-changes` clean; `scripts/limited.sh scripts/content.sh validate` passes. `git status` shows nothing under
content/game-v1.

Commit messages end with
Co-Authored-By: Claude Haiku 5.5 <noreply@anthropic.com>

Report, one page: branch, commit SHA, worktree path; the schemas (kind, file, strictness) and the mapping; the guard and its exceptions;
test counts; anything the schemas found in today's files (a field the docs do not mention, a type that differs from the docs); files
touched outside the milestone's area; the sentence for docs/nlp/changing-the-core.md; anything left undone and why.
