# Proiect_Gamedev – Team 6

A **top-down 2.5D** survival game made in Unity for the course *Introducere în Programarea Jocurilor pe Calculator* (FMI, University of Bucharest, 2026–2027).

> Working title from the team form: "Don't Starve". We will replace it with our own name.

## Game idea

You are alone at a big fire in a large forest. During the day you go out to find what you need, at dusk the darkness rolls in from all sides and only the fire keeps it away.

- **Genre:** survival, top-down 2.5D (tilted top-down camera)
- **Core mechanics:** explore four regions during the day, be back at the great fire before it gets dark, gather resources, loot monster dens, manage hunger, craft tools and food, build a base around the fire, parry the monsters, and beat a boss every five nights. The nights never end, they only get harder.
- **Planned next:** character models.

## Team

| Member | GitHub | Role |
|---|---|---|
| Dîlgeanu Sergiu Nicolae | [v33sergiulica](https://github.com/v33sergiulica) | Team Leader |
| Luca George-Iulian | [Geo636-bot](https://github.com/Geo636-bot) | Gameplay / systems programmer |
| Voiculet Iulian-Alexandru | [Iulihix](https://github.com/Iulihix) | Level & game designer |
| Urda Teodor-Vladimir | [UrdaTeodor](https://github.com/UrdaTeodor) | UI / UX designer |
| Prodan Adrian-Andrei | [Andrehix](https://github.com/Andrehix) | Sound designer |

## How to run the game

**Ready-made build (Windows 10/11, no Unity needed):** download the latest `.zip` from [GitHub Releases](https://github.com/Geo636-bot/Proiect_Gamedev/releases), unzip it, and run `ProiectGamedev.exe`.

**From Unity:**

1. Install editor **6000.6.8f1** (Unity 6.6) from Unity Hub, with the Windows Build Support module.
2. Clone the repo: `git clone https://github.com/Geo636-bot/Proiect_Gamedev.git`
3. Unity Hub → **Add** → **Add project from disk** → pick the cloned folder.
4. Open the scene `Assets/_Scenes/MainMenu.unity` and press **Play** (you can also open `Game.unity` to skip the menu).

No credentials or external services are needed.

## Controls

| Key | Action |
|---|---|
| WASD / arrow keys (left stick on gamepad) | move |
| Left Shift (left stick press on gamepad) | sprint |
| Left click (RT on gamepad) | swing: the weapon at monsters, the axe at trees, the pickaxe at rocks and iron; throws a stone at a monster that is too far away or behind a wall |
| Right click (LT on gamepad) | parry with the shield, right after the glint |
| F (A / Cross on gamepad) | pick berries and mushrooms, take the drop of a boss, or throw 1 Wood into the great fire (hold to repeat) |
| R (X / Square on gamepad) | eat: raw berries (+25 hunger), cooked berries (+40 hunger, +25 health) or mushrooms (+10 hunger, +20 health); the food that heals comes first when the player is hurt |
| C (D-pad up on gamepad) | open / close crafting, then a number or a click makes the item (Y / Triangle makes the first one that can be paid) |
| B (D-pad down on gamepad) | open / close building: number or wheel (D-pad left / right) = piece, hold left mouse (RT) = draw a line, hold right mouse (LT) = take back, right click on empty ground = close |
| Tab (Select / View on gamepad) | open / close the bag (the game keeps running) |
| 1–8 | choose in the open crafting or building row; without one, 1–6 eat from the quick bar |
| Space (B / Circle on gamepad) | dash, only with the Shadow Boots |
| Mouse, on the inventory slots | drag = move, drag outside = drop on the ground, right click = eat |
| Q / E (LB / RB on gamepad) | hold to turn the camera |
| Mouse wheel | zoom (3 levels) |
| Esc (Start on gamepad) | close the bag, crafting or building, then pause / resume (Settings, Restart, Main Menu, Quit) |

| Made with C | Cost |
|---|---|
| Spear → claw spear → iron spear | 4 Wood, 4 Stone → spear, 20 Claws → claw spear, 25 Old Iron |
| Shield (needed to parry) | 8 Wood |
| Axe | 5 Wood, 6 Stone |
| Pickaxe | 6 Wood, 8 Stone |
| Torch | 6 Wood, 8 Mushrooms |
| Armor | 20 Old Iron, 20 Claws |
| Sharp edge (after the armor, again and again) | 15 Old Iron |
| Cooked berries (next to the fire) | 2 Berries |

| Built with B | Cost |
|---|---|
| Wooden wall | 2 Wood |
| Stone wall (also over a wooden one) | 3 Stone |
| Gate (also into a wall) | 4 Wood |
| Spikes | 3 Claws |

Every click is one swing. It uses stamina and the player walks slower until it is over, so somebody who chops until he is tired cannot run away. With the right tool a swing is quicker and gives two units instead of one (one for iron). Berries and mushrooms are picked with **F**, all at once. Chopping and mining is loud: after a few hits the monsters of a den nearby come out (a red ring shows that they have heard it). Pine trees need an axe, big rocks, old iron and iron ore need a pickaxe. Trees and rocks disappear when they are empty and some of them are back every morning, berry bushes, mushrooms and iron ore grow back one at a time.

The map is 360 m wide. Around the fire there are only trees, small rocks and berries. The rest is further out: a pine forest (north), a rocky field with iron ore (east), glowing mushrooms (west) and old ruins with some iron (south). Dens are piles of iron with monsters in them, they come out during the day when somebody gets close. The big lairs with horns around them, one at the end of every trail, belong to the elite monsters: these attack three times in a row and drop a Beast Core (more health and damage). While the fire is not on the screen, an arrow shows the way back to it. Tools and weapons are always in use, they have their own places next to the quick bar.

The great fire is the heart of the base. It uses up its fuel (faster at night), ten Wood fill it completely, and monsters bite more out of it. At dusk the darkness rolls in from the end of the map, a bit slower than the player walks, and stops around the fire. When the fire gets low at night the darkness comes closer, when it is out it covers everything. Being in the dark hurts, less with a torch. Once per night the fire saves the player from death, but it almost burns out for it. It grows after every night and holds back more of the darkness.

Hunger drains over time (faster while sprinting, slower near the fire). Below 30% the stomach growls, at 0% health drains until the player eats something. Health comes back only next to the fire and when the player is not hungry.

Walls stand on a grid and connect to the walls, trees and rocks next to them. Drawing over a damaged piece repairs it. Pieces that are whole give everything back, damaged ones less. The gate opens only for the player, but while it is open everybody can use it.

Monsters come out of the dark every night, more and stronger ones every time, later from up to four sides. Most of them want the great fire, the others take what is closer. They walk around walls to an opening, and bite through the weakest place when there is none. Exploding and big ones come from night 2, from night 3 on some attack twice in a row. Once a monster rears back only a parry stops its attack. A parried monster is stunned and takes triple damage, an exploding one flies back at the others. With a torch every hit also sets them on fire. Killed monsters drop claws. The last kill of a night brings the sunrise.

A boss comes every five nights. It jumps, charges and calls other monsters. Normal hits hardly hurt it, but three parries throw it down, and so does a charge into a big rock, a ruin or a stone wall. It does not leave at dawn. It drops two powers and the player can take one with F: the Titan Hammer, the Ember Heart (parries explode), the Shadow Boots (dash) or the Guardian (the fire shoots), later Beast Cores (more health and damage).

The run ends when the player dies. The best number of nights is saved.

The game saves every morning, every evening and when the player leaves during the day. **Continue** in the main menu goes on from there. At night nothing is saved: who leaves then comes back to the evening before. The end of a run deletes the saved game.

## Architecture

Unity 6 project (URP) with the Input System and uGUI + TextMeshPro packages.

```
Assets/
  _Scenes/
    MainMenu.unity            main menu (Play, Settings, Quit), first scene in the build
    Game.unity                main scene
  _Scripts/
    World/      ResourceType, ResourceNode, ItemPickup, WorldGenerator, AreaData, Darkness, GreatFire, DayNightCycle, Campfire, FlameEffect, Den, NoiseRing, BossLoot, ImpactEffect, BurstEffect, LeavesFade
    Base/       BaseGrid, PathField, PieceData, Structure, WallPiece, GatePiece, SpikesPiece, StructureShapes, BuildLine, BuildPreview
    Enemies/    Monster, Exploder, Boss, MonsterPaths, MonsterSpawner
    Player/     PlayerMovement, PlayerModes, PlayerInventory, ItemData, PlayerItemActions, PlayerGatherer, PlayerHunger, PlayerHealth, PlayerAttack, ThrownThing, PlayerParry, PlayerGear, BossPowers, PlayerVisual, SlashEffect, Torch, PlayerCrafting, RecipeData, BaseBuilder
    Camera/     CameraFollow
    UI/         MainMenuController, MenuBackdrop, SettingsPanel, DisplaySettingsUI, SoundSettingsUI, OptionRowUI, FpsCounter, HUDController, InventoryUI, InventorySlotUI, SurvivalHUD, StatBarUI, HealthBarUI, HungerBarUI, StaminaBarUI, FireBarUI, CraftingUI, CraftCardUI, CraftCostUI, BuildBarUI, BuildCardUI, GearUI, GearSlotUI, ModeButtonUI, NightsUI, BossBarUI, HungerAlertUI, DamageOverlayUI, FireArrowUI, TargetRing, GainPopup, DamageNumber, ParryHintUI, DayClockUI, FadeOut, PauseMenuController
    Audio/      AudioManager
    Systems/    SurvivalSystemsBootstrap, InventoryBootstrap, SurvivalGoal, GameSettings, VideoSettings, SavedOption, GameFeel, RunSave, RunSaver
  _Prefabs/World/             Tree (+ variant Tree_Pine), Rock (+ variant Rock_Big), BerryBush, Mushroom, Relic (old iron), Iron_Ore, Den, Lair_Pines / Rocks / Mushrooms / Ruins, Ruin_Column, Ruin_Fallen, Ruin_Floor
  _Prefabs/Base/              Wall_Wood, Wall_Stone, Gate, Spikes
  _Prefabs/Meshes/            meshes of the prefabs, every object in one piece
  _Prefabs/Resources/         prefabs loaded from code (SettingsPanel, PauseMenu, FpsCounter, InventoryUI, SurvivalHUD, GreatFire, Darkness, ItemPickup, BossLoot, ThrownStone, ThrownLog, FireBall, Monster + variants Monster_Big and Monster_Elite, Exploder, Boss, the weapons and gear of the player, Slash, Impact, Flame, Burst)
  _Data/Resources/Items/      one ItemData asset per item (name, icon, stack size)
  _Data/Resources/Recipes/    one RecipeData asset per recipe (cost, when it shows up)
  _Data/Resources/Pieces/     one PieceData asset per piece of the base (price, health, prefab)
  _Data/Resources/Areas/      one AreaData asset per region (direction, distance, what grows there)
  _Sprites/                   item and HUD icons
  _Textures/  _Shaders/       painted ground, shaders of the darkness and the building preview
  _Input/                     PlayerControls.inputactions + the C# class generated from it
  _Materials/  _Audio/        materials, music and sound effects
  _Fonts/                     font of all menus and the HUD
  Settings/                   URP settings
Rapoarte_Sprint/              sprint reports
```

| Script | What it does |
|---|---|
| `WorldGenerator` | Spawner: at start it scatters everything at random over the regions, in groups with open ground between them (with a minimum distance and a free space around the fire). Every morning some of the used up things grow back. The objects become children of the `ResourceSpawner` object. |
| `AreaData` | ScriptableObject with one region of the map: direction, distance, what grows there. |
| `Den` | A pile of iron with monsters in it, also the lairs of the elites. Hears chopping and mining nearby. They come out during the day when the player gets close and give up when he is far away. |
| `Darkness` | Fog at the end of the map during the day (drawn by the `Darkness` shader), it stops the player. At dusk it turns black and rolls in up to the great fire, closer when the fire is low, and hurts the player. |
| `GreatFire` | The heart of the base: grows after every night, gets bitten by monsters and saves the player once per night. |
| `ResourceNode` | A resource on the map (type, name, amount). Each gather takes one unit. Trees fall, rocks sink in, berries grow back. |
| `DayNightCycle` | Advances the in-game clock (160 seconds of day, 40 seconds of dusk, longer nights for bigger crowds) across Dawn, Day, Dusk and Night, updating directional light and ambient colors and firing day/phase events. The day number changes at dawn, the sun comes up early when all monsters are dead. |
| `Campfire` | A burning fire: uses up its fuel over time, gives light and warmth, gets smaller and sputters before it goes out. |
| `BaseGrid` | The ground around the fire as 61x61 cells of 1.5 m: what is built there and what is in the way. |
| `PathField` / `MonsterPaths` | The ways to the fire and to the player (Dijkstra over the grid), shared by all monsters. A wall counts as a longer way. |
| `Structure` | Something built on a cell, with health, damage and repair. `WallPiece`, `GatePiece` and `SpikesPiece` are made from it. |
| `StructureShapes` | Makes the wall meshes, one for every way a wall can be connected and damaged. |
| `Monster` | Wants the great fire or the player, whatever is easier to reach. Walks around walls or bites through them, rears back and jumps, burns up at dawn. |
| `Exploder` | A `Monster` that explodes at the first thing in its way. A parry throws it back at the others. |
| `Boss` | Comes every five nights (a `Monster` with its own attacks): jump, charge and a roar that calls others. Three parries or a charge into something hard throw it down. |
| `MonsterSpawner` | Sends the monsters of each night in three waves, more and stronger ones every time, and the bosses. |
| `SurvivalGoal` | Counts the survived nights, saves the best number and ends the run when the player is dead. |
| `GameFeel` | Short freeze, slow motion, camera shake, sparks, damage numbers and gamepad rumble when something is hit or parried. |
| `RunSave` / `RunSaver` | The saved run as one file (`run.json` in the data folder of the game): map, base, bag, player, fire and time. |
| `PlayerMovement` | Reads the input (Input System) in `Update` and moves the `Rigidbody` in `FixedUpdate`, relative to the camera. |
| `PlayerGatherer` | 10 times per second it looks for the closest resource (`OverlapSphere` + the `Resource` tag + `TryGetComponent`) F picks berries and mushrooms, a click swings the right tool at the rest. Next to the great fire F throws a log into it. |
| `PlayerInventory` | Inventory with 12 slots (the first 6 are the quick bar), 99 materials or 30 food in a slot. Tools are kept apart. Reports changes through C# events. When it is full, the resource stays on the map. |
| `ItemData` | ScriptableObject with the data of an item: name, description, icon, stack size, food values. |
| `PlayerItemActions` | Uses the items (keys 1–6 or right click) and drops them on the ground. |
| `ItemPickup` | Items dropped on the ground; a trigger picks them up when the player walks over them. Claws fly to the player. |
| `PlayerHunger` | Drains hunger over time (1.5× while sprinting, 0.5× near the fire), lets the player eat with R, growls when it is low and takes health at 0%. |
| `PlayerHealth` | Health and damage, comes back next to the fire when the player is not hungry. |
| `PlayerAttack` | Every left click: the closest monster first, then the tree or rock in reach (`PlayerGatherer`). Attack in an arc in front of the player, stronger and longer with every better weapon. Throws stones over walls (`ThrownThing`). |
| `PlayerParry` | Raises the shield. Just before a hit it is a parry: no damage, the monster is stunned and takes triple damage. |
| `PlayerGear` | Shows the tools, weapons and armor from the inventory on the player. |
| `Torch` | The torch in the hand: burns when it is dark, lights up the way. |
| `PlayerVisual` | Moves only the look of the player: bobs, leans, chops, flashes when hit, falls over. |
| `PlayerModes` | Crafting, building or the bag: only one is open, it also decides who gets the number keys and the mouse. |
| `BaseBuilder` / `BuildLine` / `BuildPreview` | Build mode: the line the player draws, what it costs, and the see-through pieces that show the result (green = will be built, red = not possible, orange = comes back). |
| `BossLoot` / `BossPowers` | The two drops of a boss and what they do. |
| `PlayerCrafting` | Loads all the recipes, checks which ones are available, pays for them and gives the result. |
| `RecipeData` | ScriptableObject with the data of a recipe: cost, result, conditions. |
| `CameraFollow` | Top-down camera that follows the player smoothly (exponential smoothing, as in lecture 4), with 3 zoom levels and smooth rotation while Q or E is held. Looks from higher up while building, and shows the boss for a moment. |
| `HUDController` | Shows the possible action (`[LMB] Chop` / `Break`, `[F] Pick` / `Add wood` / `Take`, `Need axe`, `Need pickaxe`, `Need shield`, `Needs wood`). It updates only on events, not every frame. |
| `ParryHintUI` | A mouse icon over the player while something attacks him, it lights up when it is time to parry. Stays away after a few parries. |
| `InventoryUI` / `InventorySlotUI` | The quick bar and the bag (Tab): drag & drop, tooltip, right click to eat. |
| `HungerBarUI` | Hunger bar, with the `R` key next to it when there is something to eat and a fire when the player is warm. |
| `HungerAlertUI` | Food icon above the player when the stomach growls, stays while starving. |
| `TargetRing` / `GainPopup` | The ring around the thing in reach (it shows how much is left) and the "+2" that flies to the player. |
| `FireArrowUI` | Shows the way back to the great fire while it is not on the screen. |
| `BossBarUI` | Health of the boss or an elite monster, and for the boss one dot for every parry, with three of them it falls. |
| `SurvivalHUD` | One prefab with the bars, the crafting and building rows, the gear, the night dots, the boss bar and the red screen edges. |
| `GearUI` / `GearSlotUI` | The tools of the player: dark until he has them, a dot for every level, an arrow when something better can be made, name and use under the mouse. |
| `CraftingUI` / `BuildBarUI` | The rows above the quick bar: a card with number, picture and price for every recipe or piece. |
| `DayClockUI` | Top-center HUD badge showing the current day or night, the time and how much of it is over. |
| `MainMenuController` | Main menu: Continue goes on with the saved run, Play loads `Game`, Settings opens the settings panel, Quit closes the game. Works with mouse, keyboard and gamepad. |
| `MenuBackdrop` | Slow camera movement and quiet sounds behind the main menu. |
| `SettingsPanel` | Settings screen shared by the main menu and the pause menu (one prefab) with two pages: `DisplaySettingsUI` (mode, resolution, refresh rate, VSync, FPS limit) and `SoundSettingsUI` (volumes). |
| `GameSettings` | Keeps the volume settings between runs (`PlayerPrefs`). |
| `VideoSettings` | Keeps the screen options between runs and applies them. |
| `PauseMenuController` | One prefab with the pause menu (Esc) and the screen at the end of a run. Restart, Main Menu and Quit ask first. |
| `AudioManager` | Music, day/night ambience and all the sound effects. Listens to the events of the other scripts, every sound has its own audio source. |
| `SurvivalSystemsBootstrap` | Adds the survival components and the HUD prefab to gameplay scenes on load without modifying `Game.unity`. |
| `InventoryBootstrap` | Same idea, for the inventory UI. |

The scene hierarchy is grouped under separator objects: `--- CAMERA ---`, `--- ENVIRONMENT ---`, `--- PLAYER ---`, `--- UI ---`, `--- AUDIO ---`.

## Sprint 1 (weeks 5–7, Oct 29 – Nov 12)

| Goal | Owner | Status |
|---|---|---|
| Unity project + repo, `.gitignore`, folder structure, base scene (graybox: floor, walls, ruins) | Teodor | ✅ |
| Resources as prefabs (+ Prefab Variants) and the map generator | Iulian | ✅ |
| Player: movement with Input System + Rigidbody, camera with zoom, resource gathering | George | ✅ |
| HUD: collected resources, interaction hint, controls | Sergiu | ✅ |
| Background music and gather sound effects | Andrei | ✅ |
| Windows build and documentation | Sergiu | ✅ |

## Sprint 2

No separate Sprint 2 delivery was published; the planned Sprint 2 survival features were carried over and consolidated into Sprint 3.

## Sprint 3

| Goal | Status |
|---|---|
| Hunger system, eating berries (`R`), and hunger HUD bar | ✅ |
| Day/night cycle lighting and day/phase clock HUD | ✅ |
| Campfire crafting (`C`), refueling, night light, and warmth bonus | ✅ |
| Pause menu (Esc) with volume slider and starvation Game Over screen | ✅ |
| Moved Windows executable distribution to GitHub Releases | ✅ |
| Night monsters | ✅ |

**Next:** character models.

### Extra stuff from George (gameplay)

small things i did this week, didnt touch the hunger/day-night/campfire stuff since that's already done:

- **berry bushes grow back** – before, once you ate all the bushes you just starved, now an empty bush keeps standing and a new berry grows every **40 sec**. trees and rocks still get destroyed like before. it's the `regrowTime` field on `ResourceNode` (0 = no regrow), only set on the BerryBush prefab for now
- **stamina for sprint** – sprinting (Shift) uses stamina now, ~4 sec of full sprint. it comes back after you stop for 1 sec. if you go to 0 you're "exhausted" and can't sprint until it's back to 30%. it's all in `PlayerMovement` (inspector values)
- **stamina bar** – small blue bar under the hunger bar, it only shows up when stamina isn't full. it's part of the `SurvivalHUD` prefab
- **hold F to gather** (was E before the camera rotation) – you don't have to spam F anymore, holding it keeps gathering every 0.5 sec (pressing still works like before)

Sprint reports go in [`Rapoarte_Sprint/`](Rapoarte_Sprint/).

## Feedback

Open an [Issue](https://github.com/Geo636-bot/Proiect_Gamedev/issues) on this repository or message the Team Leader (Dîlgeanu Sergiu) on Teams.

## Credits

- Background music "The Unwinding Key": Andrei Prodan
- Gathering, fighting and monster sounds: "80 CC0 creature SFX", "80 CC0 RPG SFX", "100 CC0 SFX", "100 CC0 SFX #2", "75 CC0 breaking / falling / hit sfx" and "25 CC0 mud SFX" by rubberduck (OpenGameArt, CC0)
- Fire, torch and burning sounds: "Flare ignition" by qubodup (OpenGameArt, CC0), recordings 186374 (samararaine), 244926 (hnhnh), 368684 (TomLeroy), 462111 (DiArchangeli), 714265 (bruno.auzet) from Freesound (CC0)
- Mushroom, iron and stone wall sounds: recordings 340582 (mickyman5000), 360795 (dutchlady), 369981 (northern87), 594140 (Kiano.ow) from Freesound (CC0)
- Boss sounds: "Gorilla Sounds" by AntumDeluge (OpenGameArt, CC0), recordings 69570 (Bidone), 488348 (GJ55GB), 479825, 437111 and 438684 (craigsmith), 763026 (celldroid), 584891 (KrystianPawlowski), 392008 (burbujafilms), 457531 (Breviceps) from Freesound (CC0)
- Fonts: Skranji by Font Diner (Google Fonts, OFL license), Liberation Sans (TextMeshPro, OFL license)
