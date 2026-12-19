# Vocaterra shared instructions

These rules apply to Codex, Claude Code and Gemini CLI. Keep common rules here.
`CLAUDE.md` and `GEMINI.md` import this file. Keep tool-specific instructions in their own files.

## Working in the repository

- Work on a feature branch. Never push to or merge into `main`. The owner merges pull requests.
- Check `git status -sb` before editing. Preserve other people's changes and stage only the intended files.
- Use the SDK pinned in `global.json`. Run heavy commands through `scripts/limited.sh` from the repository root.
  This includes restore, build, format, run, content tools and screenshots. Use `-m:4` for builds and `-m:2` for tests.
  The test and merge scripts already apply the limits.
- Follow [the code guidelines](docs/process/code-guidelines.md). Keep MonoGame code in `Vocaterra.Game`,
  game logic in `Vocaterra.Game.Core` and game-specific content out of the language engine.

## Before sending changes for review

1. For code changes, build with `scripts/limited.sh dotnet build Vocaterra.sln -c Release -warnaserror -m:4`.
   Run the affected tests with `scripts/test.sh project <project-name>`. Add a regression test for a behaviour fix.
2. For content edits, follow [the content guide](content/README.md). Rehash each changed bundle, validate it
   and run the affected tests. For game-v1 use `scripts/rehash-bundle.sh` and run `scripts/test.sh full`.
3. Review the final diff and run `git diff --cached --check` before committing. Keep the existing merge gate
   for integration work. A passing build, test run or Git whitespace check does not verify C# formatting.
4. For every authorized push, including updates to an open PR, use `scripts/push.sh <feature-branch>`.
   It runs the solution-wide [CI formatting check](.github/workflows/ci.yml) before pushing. If handing
   off code without pushing, run the same check after the last edit on the restored solution.

   ```bash
   scripts/limited.sh dotnet format Vocaterra.sln --verify-no-changes --no-restore
   ```

   If formatting fails, fix only the affected files, review the diff, and verify the entire solution again.
   Do not bypass a failed check. Repeat verification after further edits or conflict resolution.
5. When a PR is open, check CI on the new commit. Report failed, skipped or pending checks accurately.
   Distinguish local verification from the GitHub result.
