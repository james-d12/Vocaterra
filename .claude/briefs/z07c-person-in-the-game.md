# Z07c: the lesson checks the person of every verb itself

You are implementing Z07c for the Vocaterra repository (C#, .NET 10). The language core is the engine Vocaterra.Nlp, the Spanish pack
Vocaterra.Nlp.Es and the Vocaterra.Nlp.* projects; the game is Vocaterra.Game.Core (the engine-free logic), Vocaterra.Game (MonoGame),
Vocaterra.Host and tools/Vocaterra.SpeechRender. This milestone's work is in the game (`Vocaterra.Game.Core` and its tests); it takes the
core as it is.

Where to work: the worktree `/home/james/Dev/Vocaterra/.claude/worktrees/z07c`, already on branch `Z07c-person-in-the-game` cut from
`feature/lessons`. Commit after each item that builds and passes its tests, with the prefix `Z07c: `. Do not push your branch; never push
or merge `feature/lessons` or `main`. When you finish, leave the worktree on your branch, clean.

## Why

CI's fuzz suite (it runs only in CI) found that core M105 flags correct Spanish as `conj.person`: a second-person verb with an unstated
«tú» beside a first-person clause («les cargo un bailarín y nos archivas unas penas», «necesito comprar pan, pero no tienes monedas» are
grammatical). The owner approved (2026-12-02) moving the check into the game: the lesson step, which knows the expected line is all
first person, judges the person of every verb itself; then core M107 removes M105's error. This milestone must work both **before** M107
(the core still flags those lines `conj.person`) and **after** it (the core flags nothing).

Today `LessonRunner.WrongPerson` (`src/Vocaterra.Game.Core/Language/Lessons/LessonRunner.cs`, line ~1219) returns a person miss when the
core flagged `conj.person` and the line has no pronoun (Z07b), returns null on any other `conj.*` error, and otherwise passes when **any**
finite verb has the wanted person. So without the core's flag, «quieres comprar pan, pero no tengo monedas» would pass a 1sg step.

## Read first

CLAUDE.md; `docs/game/lessons.md` ("The person retry in a two-clause line", `personRetry`, `person`, `lemma`); `.claude/briefs/z07b-report.md`
item 3; `LessonRunner.cs` (`WrongPerson`, `FiniteVerbs`, `WrongLemma`, how a step's `person` is read); the lesson tests that cover
`personRetry` (search `personRetry` and `PersonRetry` under `tests/Vocaterra.Game.Core.Tests`); `GuideWord` (what the game knows of each
word: `Pos`, `Person`, `Number`, `Mood`, `Lemma`, and whether it carries a question mark; core M105 added `TokenizedWord.EndsQuestion` and
`NormalizedText.Questions`, see `docs/nlp/api.md`).

## What to build

1. **Every finite verb has the step's person.** At a step with `person`, a line whose finite verbs are not all of that person is a person
   miss and shows the step's `personRetry`; the reported "said" person is the first verb that differs. Exceptions, each with a test: a verb
   in a clause the player typed as a question (if the game can see the `?`; say what it can see), and a step whose own phrase has verbs of
   another person (then today's rule: one verb of the wanted person is enough; find whether any shipped step's phrase mixes persons and
   list them). Keep `yo quieres …` the core's slip as today (a pronoun subject the core flags stays the core's error, not the step's retry).
2. **Independent of the core's flag.** The rule must give the same outcome whether or not the core flags the line `conj.person`: remove
   Z07b's special case keyed on `conj.person`, and make the `conj.*` early return not hide a person miss the step can see. Test with the
   lesson lines both as the core reads them today and with the `conj.person` error removed from the turn (build the `GuideTurn` by hand).
3. **Cases:** lesson 4 `s3-buy` («quieres comprar pan, pero no tengo monedas», «quiero comprar pan, pero no tienes monedas» → retry; the
   correct line credited), lesson 5 `r2-seek` («necesitas monedas, pero no tengo», «necesito monedas, pero no tienes» → retry), and every
   shipped 1sg step's own phrase and variants still credited (a test over all lessons: each phrase and variant at its step passes the
   person rule).

No content change is expected; if one is needed, run `scripts/content-loop.sh --grammar --speech` and say why.

## Resources, environment and gate

Run every dotnet restore, build, test and format through `scripts/limited.sh` (builds `-m:4`, tests `-m:2`); `scripts/test.sh` calls it
itself. Never two heavy commands at once; other agents build on this machine. Run a long command with `run_in_background: true`, end your
turn and wait; never poll with `sleep` loops or `nohup … &`. Prefix every command with PATH="$HOME/.dotnet:$PATH"
DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1. While iterating, `scripts/test.sh fast` plus your test classes; **merge `feature/lessons`
into your branch before your one full run**, then `scripts/test.sh full`. A game milestone never edits a Vocaterra.Nlp project or
`docs/nlp/`; never edit `.github/workflows/`, either plan or decision register, `README.md`, `docs/game/running.md`,
`docs/game/architecture.md` or `docs/game/lessons.md` (give the text in your report).

Gate: `scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4` (0 warnings); `scripts/test.sh full` (16,263 passed at
`feature/lessons` `e993e9a7`, plus yours); `scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes` clean. Commit messages end
with

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_01F9jKDcpKNUVTvRmAqwVv6Q

Report, half a page: branch, commits, `git diff --stat feature/lessons...HEAD`; the rule as built and its exceptions; the steps whose phrase
mixes persons; the cases; test counts; the text for `docs/game/lessons.md`.
