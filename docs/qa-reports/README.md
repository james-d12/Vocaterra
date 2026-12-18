# QA reports

Bug reports from QA passes and code reviews. A report is a record: written once, never overwritten, and its bugs are tracked in the
triage table below. Confirmed bugs also go into the findings logs ([game plan section 5](../game/implementation-plan.md),
[core §5b](../nlp/implementation-plan.md)) and are fixed as milestones.

- **QA passes** by the QA agent ([`.claude/agents/qa.md`](../../.claude/agents/qa.md)) test one area of the game (ui, language, speech,
  world, progression, save, content, or all) and write `<yyyy-mm-dd>-<area>.md`, with `-2`, `-3` for another run of the same area on
  the same day.
- **Reviews** of a branch or pull request by the orchestrator write `<yyyy-mm-dd>-review-<branch>.md`.
- **Bug ids** are `QA-<report>-<n>`, where `<report>` is the report's file name without `.md` (`QA-2026-11-05-ui-1`), so an id is
  unique across reports. The reports of 2026-11-01 predate this and use `QA-<area>-<n>` (unique so far) and, in the review, `R<n>`.
- **The triage table** is the orchestrator's: it adds one row per bug when it reads a report, and sets the status when a milestone
  fixes it. Status is `open`, `fixed` (with the milestone), `parked`, `not a bug` or `won't fix`.

## Triage

| Bug | Report | Severity, owner | Summary | Status |
| --- | --- | --- | --- | --- |
| QA-language-1 | [2026-11-01-language](2026-11-01-language.md) | major, core and game | The CLI and the host give different verdicts | not a bug: the host takes out greetings and the listener's name first (V19) |
| QA-language-2 | [2026-11-01-language](2026-11-01-language.md) | major, core | A correct learner name is rejected | fixed (M70) |
| QA-language-3 | [2026-11-01-language](2026-11-01-language.md) | major, core | A plural subject with a singular `costar` is praised | fixed (M66) |
| QA-language-4 | [2026-11-01-language](2026-11-01-language.md) | major, core | A wrong `gustar` form is praised | fixed (M70) |
| QA-language-5 | [2026-11-01-language](2026-11-01-language.md) | major, core | A wrong tense against a past question passes | parked (M67b): at a lesson step the game already makes it a miss with a tense retry |
| QA-language-6 | [2026-11-01-language](2026-11-01-language.md) | major, core and game | Ungrammatical recasts built from the wrong word | fixed (M70) |
| QA-language-7 | [2026-11-01-language](2026-11-01-language.md) | major, core | A dropped `ñ` is a false alarm | fixed (M70) |
| QA-language-8 | [2026-11-01-language](2026-11-01-language.md) | major, core | `cuanto son todo?` gets the wrong intent and praise | fixed (V20) |
| QA-language-9 | [2026-11-01-language](2026-11-01-language.md) | major, core | An unknown wrong form is praised; two contradictory replies | fixed (M70 the grading, V21 the replies) |
| QA-language-10 | [2026-11-01-language](2026-11-01-language.md) | minor, core | A wrong person or number passes | `cuántos cuestan todo` fixed (M69); `sí fue al río` parked with QA-language-5 (M67b) |
| QA-progression-1 | [2026-11-01-progression](2026-11-01-progression.md) | major, game | A load moves the session on | fixed (V25) |
| QA-progression-2 | [2026-11-01-progression](2026-11-01-progression.md) | major, game | A load moves the session on (a skipped session) | fixed (V25) |
| QA-progression-3 | [2026-11-01-progression](2026-11-01-progression.md) | minor, game | Contradictory exchange lines | fixed (V21) |
| QA-progression-4 | [2026-11-01-progression](2026-11-01-progression.md) | minor, game | Contradictory exchange lines (the held order) | fixed (V21) |
| R1 | [2026-11-01-review-feature-village](2026-11-01-review-feature-village.md) | must fix, core | Correct Spanish with a coordinated subject is marked wrong | fixed (M64, V19) |
| R2 | [2026-11-01-review-feature-village](2026-11-01-review-feature-village.md) | must fix, docs | ADR 0009 misses the branch's public surface | fixed (M64) |
| R3 | [2026-11-01-review-feature-village](2026-11-01-review-feature-village.md) | must fix, CI | PR #20's checks could not be read | open at the review: the owner reports CI |
| R4 | [2026-11-01-review-feature-village](2026-11-01-review-feature-village.md) | should fix, game | The listener's name after a greeting other than `hola` | fixed (V19) |
| R5, R6 | [2026-11-01-review-feature-village](2026-11-01-review-feature-village.md) | should fix, core | An amount before a singular `ser`; `es cerca del mediodía` | fixed (M64) |
| R7 to R10 | [2026-11-01-review-feature-village](2026-11-01-review-feature-village.md) | should fix, game | The market's misses: no item, full bag, the cap of 5, zero | fixed (V19) |
| QA-2026-11-06-ui-1 | [2026-11-06-ui](2026-11-06-ui.md) | major, game | The expanded dialogue panel cuts the oldest lines with no hint (only the newest rows that fit) | fixed (U02b) |
| QA-2026-11-06-ui-2 | [2026-11-06-ui](2026-11-06-ui.md) | major, game | At 800x600 and 150 % text the collapsed panel shows only the coaching line, not the learner's line or the reply | fixed (U02b) |
| QA-2026-11-06-ui-3 | [2026-11-06-ui](2026-11-06-ui.md) | major, game (core unverified) | A turn not understood shows the English "Good. The shopkeeper understood you." | partly: «gracias» is an off-prompt line the NPC took (`OffPromptIntent`, never `Communicated`), so "Good… understood" overstates it; fixed (U02b): the English is the off-prompt wording |
| QA-2026-11-06-ui-4 | [2026-11-06-ui](2026-11-06-ui.md) | minor, game | A typed turn not understood gets the off-prompt coaching line ("The NPC understood, but…") | not a bug: the turn is off the prompt and the NPC took it («Te entiendo…»); U02's coaching is right and stays |
| QA-2026-11-06-ui-5 | [2026-11-06-ui](2026-11-06-ui.md) | minor, game | At 800x600 and 150 % text the lesson heading is cut before the step total and kind | fixed (U02b) |
| QA-2026-11-12-progression-1 | [2026-11-12-progression](2026-11-12-progression.md) | minor, game | Every NPC's fail-forward (and some transfers) is credited to `pedir-agua` | fixed (Y14) |
| QA-2026-11-12-progression-2 | [2026-11-12-progression](2026-11-12-progression.md) | minor, game | After a death beside the inn's bed or at the camp the sleep prompt covers the wake card's second line | fixed (Y14) |
| QA-2026-11-12-progression-3 | [2026-11-12-progression](2026-11-12-progression.md) | minor, game | The scripted walker gives up at a tree on the one-leg walk from the inn to Luna's camp | open (open items, not this series) |
| QA-2026-11-19-ui-1 | [2026-11-19-ui](2026-11-19-ui.md) | major, game | The crafting panel runs off the window once repair rows are added; no scroll | fixed (I10b) |
| QA-2026-11-19-ui-2 | [2026-11-19-ui](2026-11-19-ui.md) | minor, game | The stats line has no `light` chip (lantern, amulet) | fixed (I10b) |
| QA-2026-11-19-ui-3 | [2026-11-19-ui](2026-11-19-ui.md) | minor, game | `--equip` of an unwearable item leaves nothing in the bag, against its help text | fixed (I10b) |
| QA-2026-11-19-ui-4 | [2026-11-19-ui](2026-11-19-ui.md) | minor, game | Cut bag labels read alike (madera and manzana as «ma...») at medium sizes | fixed (I10b) |
| QA-2026-11-19-ui-5 | [2026-11-19-ui](2026-11-19-ui.md) | cosmetic, game | The `give:` console line prints numeric ids for data-only items | fixed (I10b) |
| QA-2026-11-19-save-1 | [2026-11-19-save](2026-11-19-save.md) | minor, game | A save naming an unknown worn item (or a slot with no count) is refused as "damaged" instead of loading the slot empty as saves.md says | fixed (I10b) |
| QA-2026-11-19-progression-1 | [2026-11-19-progression](2026-11-19-progression.md) | major, game | The stall's fail-forward counts sales: the fourth purchase in a visit also gives a water bottle and offers bread | fixed (I10b) |
| QA-2026-11-19-progression-2 | [2026-11-19-progression](2026-11-19-progression.md) | major, game | Domingo offers the session-6 axe order on day one (`OrderToOfferAt` ignores the session; from main's issue #54 change) | open (the owner: a fix on main, open items) |
| QA-2026-11-19-progression-3 | [2026-11-19-progression](2026-11-19-progression.md) | major, game | A coat put on over the shirt lands in the cosmetic layer (no stats), so it gives no warmth | fixed (I10b) |
| QA-2026-11-19-progression-4 | [2026-11-19-progression](2026-11-19-progression.md) | major, game data | A rainy night with the starting clothes is cool, not cold; the beach at noon is not hot | fixed (I10b) |
| QA-2026-11-19-progression-5 | [2026-11-19-progression](2026-11-19-progression.md) | minor, docs | scripted-runs.md says the torch spends three wood; the recipe spends two | fixed (I10a) |
| QA-2026-11-12-progression-4 | [2026-11-12-progression](2026-11-12-progression.md) | minor, game | After the purchase, «sí» to the mayor's class offer starts the class while its verdict reads `unknown, not understood` | fixed (Y14) |
| QA-2026-11-12-progression-5 | [2026-11-12-progression](2026-11-12-progression.md) | minor, scripts and docs | `r30-no-classes` never takes Luz's oven order (a task since #54); its row is stale | fixed (Y14) |
| QA-2026-11-16-world-1 | [2026-11-16-world](2026-11-16-world.md) | minor, game | A `--shot` right after `--teleport` shows the view from before the teleport (the orchestrator's reading of `w13/still-a.png`: the camera is still at the start, so the scripted steps go on while B07's hold keeps the body); on the live path a far teleport shows only sky for 3.5 s and the whole world after about 20 s (a respawn far from the camp would do the same) | fixed (B07b) |
| QA-2026-11-16-world-2 | [2026-11-16-world](2026-11-16-world.md) | minor, game | `--teleport` onto a pool stands the body on its bed, under water | fixed (B07b) |
| QA-2026-11-28-ui-1 | [2026-11-28-ui](2026-11-28-ui.md) | minor, game | The title's first highlighted row differs between identical runs (likely the start pointer's hover) | fixed (Q04) |
| QA-2026-11-28-ui-2 | [2026-11-28-ui](2026-11-28-ui.md) | minor, game | The Load row's terrain summary is cut at 800 x 600 and 150 percent, and the rest cannot be read | fixed (Q04) |
| QA-2026-11-28-ui-3 | [2026-11-28-ui](2026-11-28-ui.md) | minor, game | A broken save's message shows the JSON parser's text to the player | fixed (Q04) |
| QA-2026-11-30-world-1 | [2026-11-30-world](2026-11-30-world.md) | blocker, game | A save with any block the player placed hangs on load before the first frame | fixed (K11) |
| QA-2026-11-30-world-2 | [2026-11-30-world](2026-11-30-world.md) | minor, game | The walk planner treats an open door or gate as a solid cell and routes round it | fixed (K12) |
| QA-2026-11-30-ui-1 | [2026-11-30-ui](2026-11-30-ui.md) | major, game | A refused oak placement (out of reach, occupied, no neighbour, no room) or door toggle says nothing on screen; only the console logs it | fixed (K13) |
| QA-2026-11-30-ui-2 | [2026-11-30-ui](2026-11-30-ui.md) | minor, game | Oak item names cut to three letters in the bag at 800 x 600 and 150 percent (`tro...`, `tra...`, `por...`), so trapdoor and gate read alike | fixed (K14) |
| QA-2026-11-30-ui-3 | [2026-11-30-ui](2026-11-30-ui.md) | minor, game | The inventory's doll row labels, two headers and the footer's sort and trash keys are dropped at 800 x 600 and 150 percent | fixed (K14) |
| QA-2026-12-17-language-1 | [2026-12-17-language](2026-12-17-language.md) | major, game | Repeating an invitation loses the answer | fixed (lesson pacing) |
| QA-2026-12-17-language-2 | [2026-12-17-language](2026-12-17-language.md) | major, game | Interrupted conversations resume on the wrong line | fixed (lesson pacing) |
| QA-2026-12-17-language-3 | [2026-12-17-language](2026-12-17-language.md) | major, game | A different item earns credit for the target word | fixed (lesson pacing) |
| QA-2026-12-17-language-4 | [2026-12-17-language](2026-12-17-language.md) | major, game | A purchase during a pause costs four coins without advancing | fixed (lesson pacing) |
| QA-2026-12-17-language-5 | [2026-12-17-language](2026-12-17-language.md) | major, game | Incorrect shop requests can change the player's inventory | fixed (lesson pacing) |
| QA-2026-12-17-language-6 | [2026-12-17-language](2026-12-17-language.md) | major, game | Two spoken replies in El pueblo lost words | fixed (lesson pacing) |
| QA-2026-12-17-language-7 | [2026-12-17-language](2026-12-17-language.md) | minor, game | Vosk can hear “Sí” as “sé” | open, full reply offered |

## Layout of a QA pass report

```markdown
# QA report: <area>, <yyyy-mm-dd>

Branch `<branch>`, commit `<short sha>`. Covered: <runs, inputs and CLI evaluations>.

## Bugs

### QA-<report>-1 (<crash | blocker | major | minor | cosmetic>, <core | game>)
- Reproduce: `<the shortest command that shows it>`
- Expected: <...>
- Actual: <...>
- Evidence: <file path or log line>; likely file: <path, if known>

## Observations
- <things that are not bugs but would trouble a learner>

## Not covered
- <what was meant to be tested and was not, and why>
```
