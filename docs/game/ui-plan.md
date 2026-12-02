# The interface: one UI system and the survival HUD (proposal)

The owner, 2026-12-02, with the board `design/sources/ui-design-board-v1.png` ("Survival HUD: Normal and Minimal", v1.0): "Review this
image that shows how the UI could be overhauled. I need you to review the current UI, and in a new git worktree from main, propose how
to unify the API to a more centralised UI." Branch `feature/ui-overhaul` (cut from `main` at `f2e4ad8a`), worktree
`.claude/worktrees/ui-overhaul`, commit prefix `F<nn>:`. **Status: decided** on 2026-12-02
([D-game-41](decisions.md#d-game-41-one-ui-system-and-the-survival-hud-decided-2026-12-02)): both the centralisation and the HUD, the
board's Normal HUD with armour shown, no Minimal mode for now; the owner's answers are in section 7, the statuses in
[the game plan](implementation-plan.md) section 4.20. The series letter is **F** (front-end; A, D, F, O and P were the letters no
milestone had used, and O reads as a zero).

## 1. The board

| Part | What it asks |
| --- | --- |
| Normal HUD (default) | Above the hotbar: an armour row (marked "future") over a row of ten hearts on the left; a sleep moon and a thermometer in the middle over a stamina bar with a bolt; a row of hunger icons over a row of thirst drops on the right. |
| Minimal HUD | Three short bars at the bottom left (health, thirst, stamina), each with its icon; no hotbar in the mock-up. **Not built for now** (owner, 2026-12-02). |
| HUD indicators | Seven: armour, health, hunger, thirst, sleep, stamina (short-term), temperature (cold, normal, hot). |
| Example states | Healthy, hungry, tired, cold and hot, each in both modes: one icon or bar changes and a one-line warning heads the cell. |
| HUD settings | Display mode (Normal or Minimal); show stamina only when active; show survival warnings; show the temperature icon. The display mode waits with Minimal mode. |
| Temperature icon | Five states: cold (blue), cool (light blue), normal (grey), warm (orange), hot (red), with the risk of each. |

What the board does not show and the game has: the objective tracker, tips, toasts, the lesson strip, the dialogue panel and bubble, the
breath meter, the plot line, the sleep prompt, the beacon, the crosshair, the panels (inventory, crafting, book, station, menu) and the
checks. The proposal keeps all of them; the board only moves and restyles the survival cluster.

## 2. What exists (survey of 2026-12-02, at `f2e4ad8a`)

Paths are under `src/Vocaterra.Game` (Game) and `src/Vocaterra.Game.Core` (Core). The UI is about 11,900 lines in 95 files under
`Game/UI/`, 14 feature folders.

**The pattern per screen is sound and worth keeping.** A screen has an engine-free model and keys in Core (`InventoryScreen` and
`InventoryPanel : IScreen`), an engine-free layout in Game that turns a canvas size into `PixelBox`es (`InventoryLayout`, tested in
`tests/Vocaterra.Game.Tests/UI/`), and a layer that only draws (`InventoryLayer : IFrameLayer`). The canvas (`UiCanvas`, `UiScale`,
`UiTransform`, X08) already gives every layout plain pixels at 100, 125 and 150 percent, and `UiPalette` already holds a WCAG contrast
test over the colours it lists.

**What is not centralised** is everything between the screens: who draws when, who takes the keys, what pauses play, what hides what,
the colours and the hit tests. Adding one panel today touches all of these places:

| # | Place | What it holds | Evidence |
| --- | --- | --- | --- |
| 1 | `UI/Common/LayerStack.cs` | The draw order: 31 layers in a hand-written list, plus the playtest hint and the loading screen. | `LayerStack.Build` |
| 2 | `VoxelGame.cs:543` | The input order: nine `IScreen`s, written twice (the input order and the report's name order differ for the mic check). | `new ScreenStack([...], [...])` |
| 3 | `VoxelGame.cs:719` | The pause flags: one `PlayPause` bit per screen, set by hand from each screen's `IsOpen`. | `pauses \|= _bookScreen.IsOpen ? PlayPause.Book : ...` |
| 4 | `UI/Common/FrameView.cs` | What a layer can read: 47 settable members, one or more per screen (`Inventory`, `Crafting`, `Creative`, `Station`, `Menu`, `Check`, `MicCheck`, `Report`, `Book`...). Every new screen adds one. | 47 `{ get; init/set }` |
| 5 | Each layer's `Draw` | Its visibility, written as tests on other screens. `RecipePanelLayer` hides under six of them by name; `NeedsHudLayer` hides under the check and the mic check; `EndingLayer` under the check; `PlotHudLayer` and the talk hints under the dialogue. A new screen must be added to every HUD layer that should hide under it. | `RecipePanelLayer.cs:38`, `NeedsHudLayer.cs:42` |
| 6 | Hit tests | Three ways for a Core screen to learn what is under the pointer: an interface the layout answers (`IMenuMetrics`, `ITitleMetrics`), a `Func<int, int, THit>` that `VoxelGame` builds by making the layout a second time (`StationHitAt`, the inventory's), or the layer writing back during `Draw` (`BookModel.SetRightButtons`). The draw and the hit test each build the layout, so they can drift. | `VoxelGame.cs:1062`, `BookModel.cs:157` |
| 7 | Placement between HUD parts | Ad hoc calls between layers: the breath meter asks `NeedsHudLayer.PlaceFor` where the needs block is; the tip box reads `DebugOverlayBottom`; the conversation reads `LessonStripBox`. Each pair is its own handshake on `FrameView`. | `BreathHudLayer.cs:27` |
| 8 | Colours | 93 `new Color(...)` in 22 UI files; the gold accent `(255, 214, 64)` alone is written out 10 times in 9 files, the panel surface `(18, 18, 34, 250)` repeats `UiPalette.ScreenBack` by value, and the dim backdrop `(6, 6, 14, 150)` repeats per panel. Shared colours live on whichever layer had them first (`DialoguePanel.EnglishColor`, read 29 times, including by the needs HUD). The contrast test sees only the colours `UiPalette` lists. | `grep "new Color(" src/Vocaterra.Game/UI` |
| 9 | Type sizes | `FontProvider.NativeSize` (16) and its multiples, plus per-layer constants (`PhraseSize`, `LargeSize`, `TitleSize`, `InstructionSize`, `NativeSize - (step * 2)`). | `grep "Fonts.Get("` |
| 10 | Panel chrome | Each panel draws its own backdrop, surface, 2 px gold border, title and divider by hand (`InventoryLayer`, `CraftingLayer`, `CreativeLayer`, `StationLayer`, `MicCheckLayer`, `CheckLayer`). `DrawHelpers` has the primitives (`Fill`, `Border`, `RoundedPanel`, `Text`, `Badge`, `WearBar`) but no widget above them. | the layers' first ten lines |

The title screen draws through `TitleDrawer` (a static class, not a layer) and the menu through `MenuPainter`, which the title's settings
reuse: the one place where two surfaces already share a painter.

**The survival HUD today** (`NeedsHudLayer`, `NeedsHudLayout`, Core's `NeedsHud`, N05, I06): a thin health bar; a thin stamina bar only
while stamina is below its maximum; one icon each for hunger (a loaf), thirst (a drop) and sleep (a moon), each with four notches for its
stage; a snowflake with notches while the feeling is cold; a stage line (the Spanish over the English) above the hotbar for four seconds
when a stage gets worse; the view effects (dim edges, blink, red edges) from the same model. The armour stat exists (`StatKeys.Armour`,
I03a) but the HUD does not show it. The temperature has six bands in `game/temperature.json` (very-hot, hot, warm, cool, cold, very-cold),
and the code names no band (I06). The hotbar has ten slots (`Inventory.HotbarSize`), the board nine.

## 3. The proposal: one UI system

Five pieces, each replacing one or more rows of the table in section 2. None needs the Core project to learn about drawing: the
registry's facts about a screen (its pause flag, its band) are plain values, and everything that measures or paints stays in Game.

### 3.1 A surface registry (rows 1, 2, 3 and 5)

One table of **surfaces**, each declared once:

```csharp
// Game/UI/Common/UiSurface.cs (sketch)
public sealed record UiSurface(
    string Id,                  // "inventory": the report's name and the scripts' name
    UiBand Band,                // World, Hud, Panel, Modal, System: the draw order between bands
    IFrameLayer Layer,          // draws
    IScreen? Screen = null,     // takes the keys while open (null for a HUD part)
    PlayPause Pause = PlayPause.None,
    UiHide HiddenUnder = UiHide.None); // which bands, when one of their surfaces is open, hide this one
```

`UiRegistry.Build(...)` returns the surfaces in order, and from that one list come the draw order (by band, then by place in the list),
the input order (the open surface with a screen in the highest band takes the keys, then the later in the list), the report's name of
what is open (the one case where it differs, a playtest's mic check over its pre-check, becomes a `ReportName` override on the mic check's
row instead of a second list), the frame's `PlayPause` (the OR of the open surfaces' flags) and the visibility
rule. A HUD part says `HiddenUnder = UiHide.Panel | UiHide.Modal` instead of naming six screens; the recipe panel's guard and the needs
HUD's guard become data, and a new panel hides them without anyone editing them. `LayerStack`, the two `ScreenStack` lists and the hand
`PlayPause` block in `VoxelGame` go. A test pins that every `IScreen` is in the registry, that no two surfaces share an id, and that
every `PlayPause` bit belongs to one surface.

Bands, bottom to top: **World** (the labels drawn in the 3D pass, the crosshair, the beacon arrow, the view effects, the fade),
**Hud** (the survival cluster, the hotbar, the objective, tips, toasts, the lesson strip, the plot line, prompts), **Panel** (dialogue,
book, inventory, crafting, craft-anything, station), **Modal** (menu, checks, mic check, death screen, ending card), **System** (report,
playtest hint, loading).

### 3.2 HUD regions (row 7)

The HUD gets **anchored regions** that stack what claims them, laid out once per frame by a `HudLayout` that owns the whole HUD:
bottom-centre (the hotbar, and above it the survival cluster, then the stage line), bottom-left (free; a Minimal mode would use it),
top-right (the objective, then toasts), top-left (debug, then tips), centre (the crosshair and the prompts). A part asks for
a size in a region and gets a box; the breath meter claims a row in the survival cluster instead of calling `NeedsHudLayer.PlaceFor`, the
tips stand under the debug overlay because both are in the top-left region, and `DebugOverlayBottom` and the other placement handshakes
leave `FrameView`. The regions are engine-free and tested like the layouts are now: no two boxes overlap at the 533 × 400 canvas
(`UiScale.MinWidth`, `MinHeight`) with every part shown.

### 3.3 A theme (rows 8 and 9)

`UiPalette` becomes `UiTheme`, the only source of colour and size in `Game/UI`:

- **Surfaces:** backdrop, panel, card, HUD, hotbar, paper (the ones `UiPalette` has, each named once).
- **Text roles:** body, muted, Spanish, English (now `DialoguePanel.EnglishColor`), player, guide, hint, accent (the gold), warning, error.
- **Status:** good, slip, miss (the book's marks), and the meters' fills: health, stamina, hunger, thirst, sleep, cold, hot.
- **Type ramp:** caption, body, heading, title, as sizes in canvas pixels (16, 16, 24, 32 today), replacing the per-layer size constants.

The contrast test reads every text-on-surface pair the theme can form, not a hand list. A test like `DenseGridMembersAllowListTests`
bans `new Color(` under `Game/UI` with an allow-list that starts at today's 93 and only shrinks; each milestone that ports a layer removes
its entries. The option of a second theme (high contrast, or a light one) comes for free but is not proposed.

### 3.4 Widgets (row 10)

A small set of painters over `DrawHelpers`, each a static method taking the theme, a box and plain values, each with an engine-free
layout half where it measures: **Panel** (backdrop, surface, border, title, divider, close hint), **Meter** (the bar with its fill, cut
and warn; the needs HUD, the breath meter, the wear bar and the settings slider share it), **IconRow** (n icons, each full, half or empty:
the board's hearts and drops), **Slot** (an item cell with icon, count badge, wear bar, hover and selection: the hotbar, the bag, the
crafting grid, the station's held page), **Button**, **Tabs** (the settings tab bar already measures labels, Q06), **TextBlock** (wrapped
Spanish over English, the pattern of the stage line, the lesson strip and the cards). The panels are ported one at a time; a ported
panel's look does not change unless a milestone says so.

### 3.5 One hit-test path and a smaller frame view (rows 4 and 6)

Each frame gets an **arrange** step before input: every open surface lays itself out for the canvas and keeps the result for the frame.
The Core screen asks for what is under the pointer through one interface, `IPointerMap<THit>` (`THit? At(int x, int y)`), which the kept
layout answers; the draw reads the same layout. `IMenuMetrics`, `ITitleMetrics`, the `Func<int, int, THit>` arguments and
`BookModel.SetRightButtons` become that one interface, and the layout is built once a frame instead of twice.

`FrameView` splits into a small shared **`UiFrame`** (canvas size, mouse, tick, fonts, theme, pixel, icons, locale) and the surface's own
model, which the surface's layer takes in its constructor from the registry (the inventory layer holds the `InventoryScreen`; it no longer
reaches for `view.Inventory`). The members that exist only for one layer leave the shared view as their layers are ported; the frame's
facts that several read (the session, the simulation, the camera) stay.

## 4. The survival HUD on that system

The board's Normal HUD is the first thing built on the new pieces, and it is where they prove themselves. Minimal mode is not built
(owner, 2026-12-02); nothing below closes the door on it, since a Minimal layout would be one more claim on the bottom-left region.

- **The model (Core).** `NeedsHud` grows into a `SurvivalHud` read-out: health, armour, hunger, thirst (each 0 to 1 and its stage), sleep
  (its level and stage), stamina (value, maximum and whether it is in use), the temperature state, and the warnings. Engine-free, tested in
  `Vocaterra.Game.Core.Tests`.
- **The cluster** stands in the bottom-centre region above the hotbar, in the board's arrangement:

  | Left | Middle | Right |
  | --- | --- | --- |
  | armour row (ten shields) over the health row (ten hearts) | the sleep moon and the thermometer over the stamina bar with its bolt | the hunger row (ten loaves) over the thirst row (ten drops) |

- **Rows of ten (Q2).** Health, hunger and thirst run 0 to 100, so each icon is 10 points and a half icon 5; an icon is full, half or
  empty (the IconRow widget). The four stage notches under the hunger and thirst icons go: the row shows the level, and a row whose drive is
  at a warning stage pulses as the health bar does now (at most 1.2 swings a second, the view effects' rule). Health keeps its pulse and its
  red frame at a low stage.
- **Armour (Q5).** The armour row reads the stat sheet's `armour` sum. Each shield is 2 points, so the full row is 20, the point where
  `ArmourDamageModifier` reaches its 80 percent cap; the full set of today's items (helmet 2, cuirass 5, greaves 3, boots 2, shield 3) fills
  7½ shields. The row is hidden while the player's armour is 0, so a player without armour sees what they see now.
- **Sleep** has no row on the board, so it stays one icon, the moon, keeping its four stage notches (today's look); at a warning stage it
  takes the board's ring.
- **Stamina** is the existing bar with a bolt before it. With "Show stamina only when active" on (the default, today's behaviour) it shows
  while stamina is below its maximum; off, it always shows.
- **The temperature icon (Q4)** replaces the snowflake: a thermometer in five states. The state is data: each band row in
  `game/temperature.json` gets an `icon` field, so the code still names no band (I06). The board describes each state by its effect, and so
  do the bands, so the mapping follows the effect, not the band's name:

  | Band (`id`) | Its effect | Icon |
  | --- | --- | --- |
  | `very-cold` | chill 2 | `cold` (dark blue): risk, slower stamina, damage |
  | `cold` | chill 1 | `cool` (light blue): minor impact |
  | `cool`, `warm` | none | `normal` (grey): no penalty |
  | `hot` | heat 1 | `warm` (orange): minor thirst drain |
  | `very-hot` | heat 2 | `hot` (red): risk, thirst, damage |

  The validator requires the field on every band and one of the five values. With "Show temperature icon" on (the default) the
  thermometer always shows; off, it shows only while the state is not `normal`, so turning it off never hides a danger.
- **Warnings** are today's stage line (Spanish over English) and the cold's and the heat's lines, restyled with the board's marks (an
  exclamation for a drive, a snowflake for the cold, a flame for the heat) and placed by the region. Every warning stays bilingual: the
  line is part of the learning, not only a status. With "Show survival warnings" off the lines are not shown; the icons still change.
- **Settings** on the Interface tab, rows of `PlayerSettings` (one table: range, default, settings file, command-line flag):
  `staminaWhenActive` (on), `survivalWarnings` (on), `temperatureIcon` (on). The display mode row waits for Minimal mode.
- **The icons** are the game's own CC0 pixel art (D-game-5): the existing loaf, drop and moon (`NeedIcons`) and new heart, shield, bolt
  and thermometer icons drawn in the same style, each with its full, half and empty forms where a row uses it.
- **The example states become screenshot tests.** The board's five Normal cells (healthy, hungry, tired, cold, hot), plus armour on and
  off, become a scripted screenshot set using `--set-need` and a held temperature, at 800 × 600 and 1920 × 1080, so a QA run or a gate can
  compare the HUD against the board.

The board calls itself "Minecraft-style", and rows of hearts and drumsticks over a nine-slot hotbar are that game's signature look. The
plan keeps the genre's idea (rows of icons over the hotbar) with the game's own icons (a loaf, not a drumstick), its ten-slot hotbar and
its bilingual warning line, so it does not reproduce another game's HUD.

## 5. Milestones

Sizes follow the owner's model rule (Haiku 5.5 small; Sonnet 5.5 medium effort for medium, high for large or design-heavy). Each milestone
leaves the game looking as it did unless its row says otherwise, so a screenshot comparison catches a regression. The statuses are kept in
[the game plan](implementation-plan.md) section 4.20.

| Id | Work | Depends on | Size |
| --- | --- | --- | --- |
| F00 | The owner's answers (section 7); D-game-41; the board committed as a design source. | none | owner (done 2026-12-02) |
| F01 | `UiTheme`: the surfaces, text roles, status colours and type ramp; the contrast test over every pair; the `new Color(` allow-list test at today's count. No layer changes yet. | none | M |
| F02 | The surface registry: `UiSurface`, `UiBand`, `UiRegistry`; `LayerStack`, the two `ScreenStack` lists and the hand `PlayPause` block replaced; the visibility guards that name other screens become `HiddenUnder`. Tests: every screen registered, ids unique, pause bits owned once, draw and input order pinned against today's. | none | L |
| F03 | HUD regions: one HUD layout owns the anchors; the needs block, the breath meter, the tips, the objective, toasts, the plot line and the prompts claim boxes; the placement handshakes leave `FrameView`. Overlap test at the smallest canvas. | F02 | L |
| F04 | Widgets: Panel, Meter, IconRow, Slot, Button, TextBlock (Tabs from the menu); port the inventory and crafting panels onto them; their allow-list entries go. | F01 | L |
| F05 | One hit-test path: the arrange step and `IPointerMap<THit>`; the menu, title, inventory, station and book move to it; the duplicate layout builds in `VoxelGame` go. | F02 | M |
| F06 | The survival HUD model (`SurvivalHud`): the rows' levels, armour from the stat sheet, sleep, stamina, the warnings; the band `icon` field in `temperature.json`, its schema and validator, and the hash. Engine-free; no visible change. | none | M |
| F07 | The Normal HUD: the cluster drawn with the theme and IconRow and Meter in the bottom-centre region; the new icons; the thermometer replaces the snowflake; the warning marks; the three settings rows and their flags; the screenshot set. Visible change: the board's Normal HUD. | F01, F03, F04, F06 | L |
| F08 | Port the remaining panels and HUD parts (book, station, creative, dialogue, checks, menu, title, report) to the theme and widgets; the allow-list reaches zero. | F04, F05 | L, may split |
| F09 | `FrameView` reduced to `UiFrame`; surface models through the registry. Docs: `architecture.md`'s UI section rewritten, `code-guidelines.md` gets the UI rules (no raw colour, register every surface, layouts engine-free). | F08 | M |

F01, F02 and F06 touch different files and can run at once; F03 and F05 follow F02, F04 follows F01, and F07 brings the four together.
Minimal mode, if the owner asks for it later, is one more milestone after F07: the display mode row and a bottom-left layout of Meters.

## 6. What does not change

- Core stays engine-free and draws nothing; `ArchitectureRulesTests` and the layering rules hold. The registry's Core-facing facts
  (`IScreen`, `PlayPause`) are Core types already.
- The canvas and the interface scale (X08), the fonts and the font setting, and the minimum canvas of 533 × 400.
- The layouts stay engine-free and unit-tested; the widgets add layouts, they do not replace them.
- The words: every HUD line comes from the locale, Spanish with the English beneath.
- No new package: the widgets are built on `SpriteBatch` and FontStashSharp as the layers are now. A retained-mode UI library (Myra,
  Gum, ImGui.NET) was considered and is not proposed: the game's layouts are already testable without a running engine, which a
  library's widget tree would lose, and the screens are few and custom.

## 7. The owner's answers (2026-12-02)

| # | Question | Answer |
| --- | --- | --- |
| Q1 | Take the centralisation (F01 to F05, F08, F09) as well as the HUD, or the HUD alone? | "do both". |
| Q2 | Normal mode's icons: rows of ten (the board) or the current bars with stage notches? | "do whatever u recommend": rows of ten for armour, health, hunger and thirst; sleep keeps its one moon with notches (section 4). |
| Q3 | Minimal mode's meters? | "lets ignore minimal mode for now": not built. |
| Q4 | The six temperature bands onto the board's five icons? | "do what you think is best": by effect, as the table in section 4 sets out. |
| Q5 | Show armour now or keep it "future"? | "Yes show armor": the armour row, hidden at 0. |
| Q6 | Minimal mode: keep the hotbar? | "minimal mode is not needed for this". |
| Q7 | Series letter and branch. | "that is fine": F, on `feature/ui-overhaul`. |
