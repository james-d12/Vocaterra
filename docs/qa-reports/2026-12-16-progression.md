# QA report for progression, 2026-12-16

Branch `feature/first-journey`, commit `f85ade42`. Ten scripted Release runs on seed 42 covered ON01–07's opening. Evidence is under `/tmp/vocaterra-qa/on-*`. No CLI evaluations.

## Bugs

Run these commands from the checkout with this Bash helper.

```bash
journey_qa() {
  local W
  W=$(mktemp -d /tmp/vocaterra-qa/on-repeat.XXXXXX)
  PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" DOTNET_NOLOGO=1 \
    DISPLAY=:0 VOCATERRA_MODELS_DIR="$HOME/.local/share/vocaterra/models" \
    scripts/limited.sh timeout 180 src/Vocaterra.Game/bin/Release/net10.0/Vocaterra.Game \
    --world valley --quality low --far-view off --no-autosave --session-dir "$W/session" \
    --saves-dir "$W/saves" --seed 42 --sound-log "$W/sounds.log" --frames 10 --screenshot "$W/shot.png" "$@"
}
```

### QA-2026-12-16-progression-1 (major, game)

- Run `journey_qa --talk guide --lesson-next --lesson-next --speak "Hola."`.
- Step 3 asks for “Hola.” The recognizer heard “hola”, the game accepted it and advanced, yet chat said “Expected: «Mucho gusto.»”.
- Both `on-voicecheck/hello.png` and `on-voice/hello.png` show this at 1280×720 with normal and 150% text. Both game logs record 89% recognition confidence and 100% understanding. See `HeardLine.For` in `SpeechRules.cs` and `PhraseSheet.Expected`. The greeting in a later lesson shares this prompt.

### QA-2026-12-16-progression-2 (minor, game)

- Run `journey_qa`.
- The first beacon should name the forest clearing. It reads “forest.clearing 74 blocks”. See `on-journey/start.png` and `on-compact/start.png`. The site in `content/game-v1/game/scene.json` has no label and `Scene.LabelOf` returns its ID.

### QA-2026-12-16-progression-3 (cosmetic, game)

- Run `journey_qa --size 800x600 --text-scale 150 --teleport 190,180 --give fruta --give fruta --give fruta --walk-to 189,181 --talk guide --lesson-skip --leave --talk guide --shot /tmp/vocaterra-qa/on-first-hello.png`.
- The objective notification should leave the greeting readable. “Done: frutas 3/3” briefly overlaps “¡Hola!” in the speech bubble. The chat remains legible.
- See `on-early/thank.png` after harvesting and `on-overlap/hello.png` with supplied fruit. It clears within two seconds in `on-overlap/again.png`. See `UI/Hud/ToastLayer.cs`.

## Observations

- All ten runs exited 0. In `on-journey`, the seed 42 route from `scripts/scripted-runs.sh` gathered five wood and three fruit. The handover was outstanding until the return to Luna. Her thanks appeared in chat with the translation and in the bubble. Mar greeted her, Luna settled at her cottage, Rosa granted a free room, and sleep began session 2. A strict reload restored the same world digest and four completed journal objectives.
- Getting a room first left the delivery outstanding. In a separate run with supplied items, skipping all 15 steps still required the handover. A strict reload on the west bank preserved progress. Mar greeted Luna once. Rosa accepted “No, gracias.” and granted the room on a return visit after “Quiero una habitación, por favor.” Sleep again began session 2.
- Typed greetings and names advanced the lesson. Synthesized “Me llamo Sam”, “Bien, gracias” and “Qué tal” received matching feedback. At 800×600 with 150% text the journal abbreviates “Nouns”, “What I said” and two filter labels. The selected entry and practice controls were legible.

## Not covered

Scripted speech used synthesized input and silent output. Live microphone quality, audible voice identity, real keyboard and mouse interaction, independent navigation by a new learner, other seeds and later camping were outside this focused pass.

## Retest

All three findings were fixed in 5e64e124. Repeating the synthesized greeting gave 89% recognition and 100% understanding, and the panel displayed “Heard: «hola» · Expected: «Hola.»”. At 800×600 with 150% text the beacon reads “Forest clearing 74 blocks”. The fruit notification stays above the conversation and the greeting remains readable. The redundant overhead bubble is suppressed when it cannot fit.

The integrated build also repeated the route in `r40-inn` from [the scripted runs](../../scripts/scripted-runs.sh). After the handover and bridge greeting, the morning save had one hearing each of `vamos-al-pueblo` and `hola-luna`. A separate `r42-camp` check with needs enabled started in session two with a supplied plot, camp kit, torch and fruit. Placing the torch completed the fire step, sleep began session three, and planting consumed the berry. A forced death returned the player to camp and left a chest at the death site. Both runs exited 0.
