# The first journey and village life

The ON series follows the December playtest. [D-game-44](decisions.md#d-game-44-the-first-journey-and-village-life)
records the design decisions. [Implementation plan §4.23](implementation-plan.md#423-the-first-journey-and-village-life)
tracks delivery and dependencies. This document describes proposed changes to the prototype.

**The first session should let a beginner make a friend, use a little Spanish and find a place to sleep.**
Give each new mechanic a purpose, a chance to try it and some time to settle before introducing another.
Keep the walk quiet enough to enjoy the world. Let players hear familiar Spanish again without stopping for a test.

## The player's first journey

| Stage | What happens | What the player learns |
| --- | --- | --- |
| Una nueva amiga | Descend from the mountain, meet Luna gathering supplies, help her and hand them over. | Greet someone, exchange names, recognise *madera* and *fruta*. |
| El camino al pueblo | Walk with Luna to the river, meet Mar in passing and reach Luna's cottage. | Hear a familiar greeting and connect *el río*, *el puente* and *el pueblo* to visible landmarks. |
| A place to sleep | Luna points out the inn. Ask Rosa for a room and sleep there. | Reuse greetings and make a polite request. Keep the first night free. |
| Later visits | Shop for food, learn a useful recipe at a workbench, then eventually set up a home and camp outdoors. | Reuse wants, quantities and prices, then learn words for tools, materials and shelter as they become useful. |

Only helping Luna is the new mandatory introductory task. The later rows describe pacing, not additional compulsory
classes. Keep exploration open, preserve assisted and typed responses and allow the player to skip lesson exercises.
The story waits for the handover. Skipping an exercise must neither complete the handover nor leave it unreachable.

### A conversation that introduces one thing at a time

Let Luna wave and say «¡Hola!». Give the player time to answer. Let her introduce herself with «Me llamo Luna»,
then ask the player's name. Put the controls beside the current action. The introductory paragraph explaining how
to learn, how to skip and what to collect can go.

When Luna needs help, start with «Necesito madera y fruta. ¿Me ayudas?». Show the quantities in the objective.
When the player returns, reuse one familiar word in the exchange. On the bridge, Mar can greet Luna with
«¡Hola, Luna! ¿Qué tal?». Leave his directions lesson and fruit order for a later visit.

### Route and lesson order

Use the mountain ledge as the viewpoint. Shorten the trail to the clearing around (176, 186).
Follow the forest road to the west landing (226, 205), cross to Mar on the east bank (238, 205)
and stop at the cottage on the woodland approach. The inn is on the south side of the road into
the square. Keep both meadow plots and the eastern pass accessible. These are map coordinates (x, z).
Use named places in navigation so that the cottage and its marker can move together during playtesting.

| Encounter | First action and language | Familiar language | Where it comes back |
| --- | --- | --- | --- |
| Luna in the clearing | Answer a wave with *hola*, then exchange names with *me llamo*. | Repeat the greeting in the name exchange. | Mar greets Luna. Rosa asks the player's name. |
| Supplies | Recognise *madera* and *fruta* while gathering. | Hear one of the nouns when giving the items to Luna. | Mar asks for fruit on a later visit. Wood goes into recipes. |
| River and bridge | Hear *el río*, *el puente* and *el pueblo* as they come into view. | Recognise *hola* as Mar greets Luna. | Ask for directions in *El pueblo*. |
| Rosa | Ask for *una habitación* using *quiero* and *por favor*. | Greet Rosa and introduce yourself. | Ask the shopkeeper for bread or water. |
| Stall and workbench | Buy supplies, then use a recipe that makes something useful. | Ask politely and recognise the material names. | Make a torch when setting up a home. |
| Player camp | Place a torch on the ring to light *el fuego*. | Reuse *madera* and the workbench action. | Rest or cook at the lit fire. |

Keep the [curriculum](curriculum-plan.md)
as a record of the earlier lesson. The handover is the story requirement under D-game-44.
A player who skips every speaking exercise can still meet Luna, deliver the goods and find Rosa.

## ON01 · Fix distracting feedback first

- **Phrase audio.** In [Mar's focus list](../../content/game-v1/game/npcs/fisher.json) the bakery precedes the smithy.
  [ReplayCue](../../src/Vocaterra.Game.Core/Language/Phrases/PhraseSupport.cs) picks the first eligible suggestion.
  [SpeechLines](../../src/Vocaterra.Game.Core/Language/Speech/SpeechLines.cs) generates generic model phrases in Luna's
  voice. Separate replaying the last NPC line from hearing a chosen suggestion. Resolve the selected phrase, speaker
  and speed together. Provide missing recordings for the combinations each NPC offers. Never substitute another
  phrase or silently switch speakers. Keep the text available if audio is missing.
- **Grass.** Both grass blocks already map to *la hierba* in [nouns](../../content/game-v1/game/nouns.json).
  Teach the noun on the first deliberate clearing even when nothing enters the bag. Audit other plants that drop
  nothing. Avoid duplicate discoveries from removal and pickup, or credit for decorative changes.
- **Sound and UI.** Give paths a softer footstep and keep loose gravel distinct. Remove automatic first-time tips.
  Retain controls, requested help and contextual actions. Give the journal wider margins, reduce its dark overlay
  and draw the turning sheet with the same tan paper as the resting page. Keep the lighter shade on the edge.

**Check.** Enumerate every NPC suggestion against the speech index, including normal and slow playback. Select
«¿Dónde está la herrería?» second, then alternate it with «¿Dónde está la panadería?». Listen for the right words
and Mar's voice each time. Clear grass twice, walk from path to gravel and turn the journal both ways over a bright scene.

## ON02 · One way to practise

| Place | Player intent | Behaviour |
| --- | --- | --- |
| Conversation | Use Spanish with someone | Bring back a familiar phrase when it fits the exchange. Keep a lesson recap short and inside the conversation. |
| Journal | Find something and practise it now | Start optional practice from a phrase, a correction or a favourite. Return to the same entry afterwards. |
| Diary tab | Describe what happened | Keep guided questions grounded in the day's events, the entries and the optional bedtime offer. Skipping has no progression cost. |

Reuse the existing [phrase progress](../../src/Vocaterra.Game.Core/Language/Phrases/PhraseProgress.cs) and
[review scheduling](../../src/Vocaterra.Game.Core/Language/Phrases/ReviewDeck.cs). Remove the separate warm-up
offer at Luna and the trip triggered by **Review now**. Decouple a practice prompt from opening a live NPC turn.
Practising an order must never spend coins, transfer items or advance a quest. A replay or a favourite earns no
speaking credit. Keep assisted and independent attempts distinct and respect the existing spacing rules.

**Check.** Practise away from Luna, close and reopen the book, then use the phrase in an appropriate conversation.
Verify one learning history, no duplicate credit and no pending warm-up, daily reminder or new objective.

## ON03 · One conversation panel

Move Continue, the current lesson instruction and progress into chat while talking. Preserve directions for
out-of-chat tasks. Keep the latest exchange readable at the chosen text size, expand for long lines and let the
player scroll back. Rewrite wordy introductions and remove repeated control instructions.

Fold *Puedes decir* into a collapsible list. Let the NPC finish speaking. Each suggestion has its own meaning,
normal and slow audio, favourite and practice actions. Do not play the list on arrival. Preserve fading help and
keep answers hidden during unaided recall. Make encountered phrases easy to find in the journal.

**Check.** At 1280 × 720 and a larger viewport, try enlarged text, long translations, typing, speech, help,
history and lesson continuation. No clipped controls, obscured input or competing lesson strip. Check keyboard
and mouse access with the suggestions folded and expanded.

## ON04 · A journal players can find their way around

- Add **Objectives** over existing objective state. Show active and completed tasks, steps, quantities, relevant
  person and destination. Pin one task to the HUD. Keep counts and navigation consistent across both views.
- Share search across nouns, verbs, phrases and **What I said**. Support Spanish and English where available,
  including conjugated forms. Accept missing accents in searches and retain correct spelling in results.
- Group **What I said** by session and conversation. Filter by speaker, lesson or mistakes. Show the original,
  outcome, available correction and a way to try again. Distinguish diary answers from NPC dialogue.
- Put encountered phrases first. Offer favourites and filters for speaker and familiarity. Keep the existing
  Diary tab in the same book. Test additional tabs against the smaller spread before committing to their layout.

**Check.** Find *panadería* using `panaderia`, revisit Mar's exchange, practise a saved phrase, pin a different
objective and finish it. Check empty states, long histories, restored selection and current-version save/load.

## ON05 · Expand the village and grow wild fruit

Lay out a physically larger village around a walkable centre. Reserve the route from the bridge to Luna's cottage,
the inn and the square before detailing buildings. Keep access to player plots, the river and the mountain pass.
Give each resident an identifiable home, accessible entrance and bed. A home can share a building with its trade.

| Resident | Proposed home and recognisable details |
| --- | --- |
| Luna | Cottage on the woodland edge with maps, books, herbs and an outdoor table |
| Mar | Riverside house with nets, crates and a path to his fishing spot |
| Luz | Living quarters above the bakery, flour sacks, oven and bread baskets |
| Domingo | House beside the forge, work surfaces and materials |
| León | Farmhouse by the fields with tools, produce and a fenced garden |
| Rosa | Private quarters at the inn, separate from the guest beds |
| Shopkeeper | Home near the market, with a storeroom and goods at the stall |
| Mayor | House by the square with a desk, maps and a meeting space |

Vary roofs, gardens, street edges and shop signs. Keep sightlines, paths and interactions clear. Use sparse
chimney smoke, gently moving foliage or hanging signs and warm evening windows. Localise quiet river, bird and
workshop sounds. Vary them with time and distance, leave stretches of silence and lower them during speech.
Avoid looping crowd dialogue. Check pronunciation at the stall with weather and nearby activities audible.

Generate deterministic clusters of harvestable berry bushes in suitable woodland and meadow terrain. Keep paths,
doors, plots and buildings clear. Guarantee reachable wood and fruit near the encounter on every seed. Retain
regrowth and player planting. Update Mar's later order so players can find fruit beyond the opening area.

**Check.** Walk every front door to its workplace, reach the inn bed and both plots, and verify lesson destinations
and directions after moving landmarks. Compare day and night across several seeds. Harvest, unload, reload and
revisit a wild patch after regrowth. Check frame time and audio balance in the busiest view.

## ON06 · Replace the camp and walk with Luna

Ship the new opening and removal of the old camp together. Keep the mountain vista, shorten the winding descent
and let shortcuts work. Use a forest clearing with a visible Luna. Remove her ring, shelter, bench, storage and
fixed bushes. Keep player-built camps available.

1. **Meet and help.** Start with five wood and three fruit. Count eligible inventory gathered early. Eating or
   spending an item updates the outstanding amount. Give players a way to replace missing supplies even before
   their first sleep. Require meeting Luna and a single successful handover before she leaves.
2. **Travel together.** Have Luna physically walk an authored route. Wait at landmarks, resume when the player
   returns and recover from blocked paths. Support taking a shortcut, arriving in town early and rejoining.
   No timer, escort failure or requirement to keep her in view. Point the player to her current meeting place.
3. **Settle in.** Finish at Luna's cottage, make her findable there for later conversations and direct the player
   to Rosa. Save the journey stage and Luna's position or last safe waypoint. Never duplicate her or the handover.

### Integration checks for the opening

- [Objective.Hold](../../src/Vocaterra.Game.Core/Session/Objective.cs) already reads the bag until a checklist completes.
  Keep the delivery outstanding while the bag is full. Recheck both stacks when accepting the handover,
  remove them together and preserve the completed counts. The catalogue maps *fruta* to berries and
  *manzana* to apples. Test a bag containing both.
- [ObjectiveSpec.EndsSession](../../src/Vocaterra.Game.Core/Session/ObjectiveBook.cs) excludes ordinary orders.
  Test both orders of events, getting a room first and helping Luna first. Neither an early visit to Rosa
  nor a collapse should mark Luna's delivery complete. A prior room grant must survive the walk.
- [SleepPlaces](../../src/Vocaterra.Game.Core/Session/SleepPlaces.cs) serves both sleeping and recovery.
  Verify the forest recovery point never offers a bed. When the guide ring disappears, ensure the forge
  cannot complete the player's fire objective.
- [Session skipping](../../src/Vocaterra.Game.Core/Session/VoxelSession.Skip.cs) used the water step to simulate
  the shopkeeper's bottle. Check that the farmer's later order can still be filled after a skip and in normal play.
- Test exhaustion of the whole nearby patch before the first sleep. Nightly regrowth alone cannot solve that case.
  Check that gathering replacement supplies still works with needs disabled.

### Camp dependencies to replace together

| Area | Work |
| --- | --- |
| [Session](../../content/game-v1/game/session.json) and [objectives](../../content/game-v1/game/objectives/) | Replace the starting beacon, camp checklist, automatic guide completion from gathering, inn trigger and restore rules. Update scripted skips and first-night completion. |
| [Needs](../../content/game-v1/game/needs.json) and [land](../../content/game-v1/game/land.json) | Remove the old sleep point, death target and camp protection. Provide a safe recovery location before lodging. Preserve player-camp fire detection and planting without a guide ring. |
| [Scene](../../content/game-v1/game/scene.json) and [lessons](../../content/game-v1/game/lessons/) | Repoint navigation, teaching locations, prompts, recordings and checks. Replace references to the log by the fire, the water checklist and Mar's directions to camp. |
| [Saves](saves.md) | Prototype saves may break unless compatibility is explicitly requested. Detect incompatible files cleanly. Verify saves made by the same version at each stage. |

**Check.** Try gathering before meeting Luna, consuming fruit, taking a shortcut and walking away mid-journey.
Reload before and after handover, at the bridge and at the cottage. Test death or collapse before lodging,
declining and returning to Rosa, sleeping, and finally lighting a player-owned camp. Repeat with needs disabled.

## ON07 · Pace the rest of the game

Review the [curriculum](curriculum-plan.md) against the journey before writing new lines. For each encounter,
name the new action, new Spanish, familiar language reused and the next opportunity to use it. Split overloaded
steps. Introduce crafting later with a useful recipe. When camping becomes relevant, make **Light the fire**
the objective and show the action at a valid ring with a torch. Test both crafting and actually lighting it.

**Playtest choices.** Start by offering bottle filling at the river without blocking the walk. Use the player's needs
settings from the start. Keep recovery near the forest encounter until lodging is available. Check that a slow reader
can reach the inn comfortably. Adjust these choices, quantities and distances from playtests.

## Separate work after the opening

- **ON08 · NPC daily life.** Start with idle and work animations. Then give residents predictable routes between
  work, home and bed. Test Mar at the river and Luz at the bakery first. Pause for conversations, move markers
  with people and handle blocked routes, closed services, sleep and reloads. The village can ship before this.
- **ON09 · Future companionship.** Explore inviting Luna on free journeys and asking about nearby objects.
  Revisit after the scripted walk and routines have been tested. No general follower simulation is needed for ON06.

## First-session playtest

Give a new player no spoken directions. Observe where they hesitate, miss an action or lose Luna. Can they
explain what Luna needs, find supplies, recognise a phrase on the walk and reach the inn? Can they later find
that phrase, hear the right voice and practise from the journal without a trip back? Repeat with typed input,
voice and enlarged text. Record the specific points of confusion before adding more instructions.
