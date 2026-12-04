# Z07b: NPCs answer «no», and the person retry in two-clause lines

You are implementing Z07b for the Vocaterra repository (C#, .NET 10). The language core is the engine Vocaterra.Nlp, the Spanish pack
Vocaterra.Nlp.Es and the Vocaterra.Nlp.* projects; the game is Vocaterra.Game.Core (the engine-free logic), Vocaterra.Game (MonoGame),
Vocaterra.Host and tools/Vocaterra.SpeechRender. This is a content milestone of the game (agents, dialogue, prompts, speech, lesson
tests); it takes the core as it is.

Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/z07b`, already on branch `Z07b-negation-replies` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `Z07b: `. Do not push your branch; never push
or merge `feature/lessons` or `main`. When you finish, leave the worktree on your branch, clean.

## Why

The owner asked for Z07's gaps to be fixed (2026-12-02: "yes fix the gaps"). Two core milestones have landed on `feature/lessons`:

- **M106** (`.claude/briefs/m106-report.md`): a transition's condition may name `"negated": true|false` (matched against
  `Verdict.Negated`, first match wins; a `negated: true` transition after a plain one for the same intent is the lint warning
  `reach.transition`); «no quiero pan», «no necesito pan», «no quiero comprar pan» now read `request_item {pan}` with `negated` true at
  `stall-need` and `baker-open`; with `deny` allowed on a prompt, a bare «no» and «no, gracias» read `deny`.
- **M105** (`.claude/briefs/m105-report.md`): a second-person verb beside a first-person clause carries `conj.person` («quieres comprar
  pan, pero no tengo monedas», «quiero comprar pan, pero no tienes monedas»).

**Today no agent uses `negated`, so an NPC acts on a negated request as on a plain one: at `baker-open` «no quiero pan» gets «Toma tu
pan. ¡Gracias!»** and the bread is handed over; at the stall and the mayor «no quiero comprar pan» used to get «¡Qué bien!». This must be
fixed before `feature/lessons` goes to a pull request.

## Read first (the sections named, not whole long files)

CLAUDE.md; `docs/game/implementation-plan.md` section 4 (your row Z07b); the two reports above; `docs/nlp/api.md` (the `negated`
condition, the negated readings); `docs/game/lessons.md` (`negationRetry`, `personRetry`, "Lesson 4"); `.claude/briefs/z07-report.md` and
`.claude/briefs/z08-report.md` (lessons 4 and 5 as built); `.claude/briefs/z04b-review.md` (the owner's rules for lines); the eight agents
in `content/game-v1/agents/` (their free-talk states and every transition on `request_item`, `state_want`, `state_action`,
`offer_item`, `confirm`, `deny`); `prompts/prompts.json` (`stall-need` and the NPCs' open prompts); `SmallTalkTests` (the shape of a test
over every agent); how the game reads `personRetry` (`LessonRunner`).

## What to build

1. **No NPC acts on a negated line as on a plain one.** In every state of all eight agents, each transition on `request_item`,
   `state_want` or `state_action` that gives, sells, buys, takes an order, or answers as if the player agreed («¡Qué bien!», «Toma …»)
   gets a `negated: true` twin listed before it, with a reply that fits a refusal: for example «Vale. ¿Qué necesitas, entonces?», «Está
   bien.», «Bueno. Si quieres pan, aquí estoy.» (A1, one or two short lines per NPC pool, in each NPC's voice, no host event that gives or
   takes anything). Where a plain transition only chats (no host event and a neutral reply), say whether you left it. Run the CLI on «no
   quiero pan», «no quiero comprar pan», «no necesito pan», «no quiero agua» and «no tengo monedas» at every NPC's open prompt and at
   `stall-need`, before and after; `reach.transition` warnings: none.
2. **The stall declines politely.** Put `deny` back on `stall-need` (Z07 removed it) with a transition in Pablo's free-talk states:
   «no», «no, gracias» → a short reply («Vale. ¡Hasta luego!» or «Está bien.»); check «no quiero comprar pan» there still reads
   `request_item` negated (M106) and that the class offer, «¿Algo más?» → «No, gracias.» in lesson 4 (`s4-more`) and the lesson steps that
   expect «no» still work.
3. **The person retry in two-clause lines.** Lesson 4's `s3-buy`: «quieres comprar pan, pero no tengo monedas» gives the step's
   `personRetry` again (Z07 removed that test case; restore it, and make `s3-buy.personRetry`, still in the locale, reachable). Lesson 5's
   build steps with a two-clause line (`r2-seek` «Necesito monedas, pero no tengo.»): add a `personRetry` where the step has a 1sg verb and
   a test for «necesitas monedas, pero no tengo».
   Also Mar: since Z08, `fisher-open` allows `state_want` and the fisher sends it to `answer_accepted`, so «no quiero fruta» gets
   «¡Eso es!»; give it a negated twin too.
4. **A test over every agent** (beside `SmallTalkTests`): for each NPC, each free-talk state and each of «no quiero pan», «no quiero
   comprar pan», «no necesito pan», the step raises no give, sell, buy or order host event and the reply is not the plain transition's;
   the plain lines still get their plain replies. A session-level test that the baker hands over no bread for «no quiero pan».

Rows: no new phrase rows are needed; if you add one, say why. New lines go to the dialogue, the English in `content/locale/en/`, and
speech rendered in each NPC's voice; the Spanish is checked by the Opus pass (`llm-opus (provisional)`, D-game-12 step 3) before the WAVs.

## How to work

- **The content loop** after every content edit: `scripts/content-loop.sh --grammar --speech` (directly, never under `scripts/limited.sh`,
  which it refuses with exit 3); `--record` when the goldens move; `--tier full` once before the report. Read every grammar finding.
  Re-record the identity baseline in its own commit if it moves, saying why. After `hash`/`scripts/rehash-bundle.sh`, the whole suite.
- **The CLI:** build `tools/Vocaterra.Nlp.Cli` in Release once to a scratch folder and run `dotnet <folder>/Vocaterra.Nlp.Cli.dll eval
  --transcript "<line>" --prompt <prompt> --content content/game-v1` from a wrapper script in your session scratchpad (the sandbox refuses
  a command line containing the words `eval` or `hash`). A wrong grade is a core gap: report it, never patch the core.
- **Scripted runs:** `scripts/scripted-runs.sh` before and after for the runs that touch the stall, the baker and lessons 4 and 5; say what
  moved.
- **Learner's route:** `--skip-to-session 2`, free talk with Pablo and with Luz: «no quiero pan» (no bread given, a refusal reply), then
  «quiero pan, por favor» (bread as before); one screenshot of each reply.
- **Resources:** every dotnet restore, build, test, format and run, every `scripts/content.sh` call, speech render and screenshot run
  through `scripts/limited.sh` (builds `-m:4`, tests `-m:2`); `scripts/test.sh` and `scripts/content-loop.sh` call it themselves. Never two
  heavy commands at once. Run a long command with `run_in_background: true`, end your turn and wait for its notification; never poll with
  `sleep` loops or `nohup … &`. While iterating, `scripts/test.sh fast` plus your test classes. **Merge `feature/lessons` into your branch
  before your one full run** (after a merge of content files, look for keys the auto-merge doubled: transitions, pools, English lines),
  then `scripts/test.sh full` once, and once without models (`VOCATERRA_MODELS_DIR` an empty folder); report after both finish.
- **Environment:** prefix every command with PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1.
- **Rules:** a game milestone edits only the game projects, their tests, `content/game-v1`, `content/locale`, `assets/` and `docs/game/`
  (except the files below), never a Vocaterra.Nlp project or `docs/nlp/`. Never edit `.github/workflows/`, either implementation-plan.md
  or decisions.md, `README.md`, `docs/game/running.md` or `docs/game/architecture.md` (give their text in your report). Lean context:
  never read `speech-checklist.md`, `manifest.json` or the whole of `PHRASES.md`; at most 30 lines of output printed; heavy output to logs.

## Gate (from the worktree root)

`scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings); `scripts/test.sh full` (the count at
`feature/lessons` when you merge, plus yours); `scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` clean;
`scripts/limited.sh scripts/content.sh validate` passes; the A2 lint `scripts/content.sh lint content/game-v1 --strict --level a2
--fail-on-level --host-pools 'guide.*'` clean. Do not commit bin/, obj/ or artifacts/. Commit messages end with

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_01F9jKDcpKNUVTvRmAqwVv6Q

## Report, one page

Branch, commit SHAs, worktree path, `git diff --stat feature/lessons...HEAD`; per NPC, the transitions given a negated twin and their
replies; the CLI lines before and after (line, prompt, intent, negated, the NPC's reply); the stall's `deny`; the person-retry cases;
test counts with and without models; scripted runs; the route and screenshots; core gaps found; known-not-fixed; the text for
`docs/game/lessons.md` and `docs/game/content.md`.
