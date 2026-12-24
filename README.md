# Proiect_Gamedev – Team 6

A **top-down 2.5D** survival game made in Unity for the course *Introducere în Programarea Jocurilor pe Calculator* (FMI, University of Bucharest, 2026–2027).

> Working title from the team form: "Don't Starve". We will replace it with our own name.

## Game idea

You are alone on a wild map and you have to gather resources to survive.

- **Genre:** survival, top-down 2.5D (tilted top-down camera)
- **Core mechanics:** explore the map, gather wood, stone and berries, manage hunger, craft campfires and a spear, and survive 5 nights against the monsters.
- **Planned next:** more recipes, character models and animations.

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
| Left Shift | sprint |
| Left click (RT on gamepad) | attack |
| F (A / Cross on gamepad) | gather the nearby resource |
| R (X / Square on gamepad) | eat a berry (+25 hunger) |
| C (Y / Triangle on gamepad) | craft a campfire (3 Wood, 2 Stone) or refuel nearby (1 Wood) |
| V (D-pad up on gamepad) | craft a spear (2 Wood, 2 Stone) |
| Tab (Select / View on gamepad) | open / close the inventory (the game keeps running) |
| 1–6 | use the item from the quick bar (eats berries) |
| Mouse, on the inventory slots | drag = move, drag outside = drop on the ground, right click = eat |
| Q / E (LB / RB on gamepad) | rotate the camera by 45° |
| Mouse wheel | zoom (3 levels) |
| Esc (Start on gamepad) | pause / resume (Settings, Restart, Main Menu, Quit) |

Each press of **F** takes one unit from the resource. When the resource is empty, it disappears from the map. Hunger drains over time (faster while sprinting, slower near a lit campfire); reaching 0% ends the run. Monsters come at night, one more every night; they stay out of the campfire light, except the big ones that show up from night 3. Surviving 5 nights wins the run.

## Architecture

Unity 6 project (URP) with the Input System and uGUI + TextMeshPro packages.

```
Assets/
  _Scenes/
    MainMenu.unity            main menu (Play, Settings, Quit), first scene in the build
    Game.unity                main scene
  _Scripts/
    World/      ResourceType, ResourceNode, ItemPickup, WorldGenerator, DayNightCycle, Campfire
    Enemies/    Monster, MonsterSpawner
    Player/     PlayerMovement, PlayerInventory, ItemData, PlayerItemActions, PlayerGatherer, PlayerHunger, PlayerHealth, PlayerAttack, SlashEffect, CampfireCrafter, SpearCrafter
    Camera/     CameraFollow
    UI/         MainMenuController, SettingsPanel, HUDController, InventoryUI, InventorySlotUI, SurvivalHUD, StatBarUI, HealthBarUI, HungerBarUI, StaminaBarUI, CraftingUI, CraftCardUI, NightsUI, DamageOverlayUI, DayClockUI, FadeOut, PauseMenuController
    Audio/      AudioManager
    Systems/    SurvivalSystemsBootstrap, InventoryBootstrap, SurvivalGoal, GameSettings
  _Prefabs/World/             Tree (+ variant Tree_Pine), Rock (+ variant Rock_Big), BerryBush
  _Prefabs/Resources/         prefabs loaded from code (SettingsPanel, InventoryUI, SurvivalHUD, ItemPickup, Monster + variant Monster_Big, Spear, Slash)
  _Data/Resources/Items/      one ItemData asset per item (name, icon, stack size)
  _Sprites/                   item and HUD icons
  _Input/                     PlayerControls.inputactions + the C# class generated from it
  _Materials/  _Audio/        materials, music and sound effects
  Settings/                   URP settings
Rapoarte_Sprint/              sprint reports
```

| Script | What it does |
|---|---|
| `WorldGenerator` | Spawner: at start it scatters trees, rocks and bushes at random (with a minimum distance between them and a free area around the player). The objects become children of the `ResourceSpawner` object. |
| `ResourceNode` | A resource on the map (type, name, amount). Each gather takes one unit and plays a small visual effect. |
| `DayNightCycle` | Advances the in-game clock (`90s` per day) across Dawn, Day, Dusk and Night, updating directional light and ambient colors and firing day/phase events. |
| `Campfire` | Lit campfire placed in the world; burns fuel over time, halves hunger drain nearby and keeps monsters away. The safe area gets smaller as the fuel runs out. |
| `Monster` | Chases the player, stops for a moment and jumps. Walks around obstacles and the campfire light, leaves at dawn. |
| `MonsterSpawner` | Spawns the monsters of each night at a distance from the player. |
| `SurvivalGoal` | Counts the survived nights, saves the best one and ends the run (won or lost). |
| `PlayerMovement` | Reads the input (Input System) in `Update` and moves the `Rigidbody` in `FixedUpdate`, relative to the camera. |
| `PlayerGatherer` | 10 times per second it looks for the closest resource (`OverlapSphere` + the `Resource` tag + `TryGetComponent`) and gathers it when F is pressed. |
| `PlayerInventory` | Inventory with 12 slots (the first 6 are the quick bar), 20 items in a slot. Reports changes through C# events. When it is full, the resource stays on the map. |
| `ItemData` | ScriptableObject with the data of an item: name, description, icon, stack size. |
| `PlayerItemActions` | Uses the items (keys 1–6 or right click) and drops them on the ground. |
| `ItemPickup` | Items dropped on the ground; a trigger picks them up when the player walks over them. |
| `PlayerHunger` | Drains hunger over time (1.5× while sprinting, 0.5× near a lit campfire), lets the player eat berries with R, and triggers `Starved` at 0%. |
| `PlayerHealth` | Health, damage and slow regeneration when the player is not hungry. |
| `PlayerAttack` | Attack in an arc in front of the player, stronger and longer with a spear. |
| `CampfireCrafter` | Crafts and places a `Campfire` in front of the player (3 Wood + 2 Stone) or refuels a nearby one (1 Wood) with C. |
| `SpearCrafter` | Crafts the spear (2 Wood + 2 Stone) with V. |
| `CameraFollow` | Top-down camera that follows the player smoothly (exponential smoothing, as in lecture 4), with 3 zoom levels and rotation in 45° steps. |
| `HUDController` | Shows the resources and the possible action near a resource (`[F] Chop` / `Break` / `Gather`). It updates only on events, not every frame. |
| `InventoryUI` / `InventorySlotUI` | The quick bar and the inventory panel (Tab): drag & drop, tooltip, right click to eat. |
| `HungerBarUI` | Hunger bar, with the `R` key next to it when there is something to eat. |
| `SurvivalHUD` | One prefab with the bars, the recipes, the night dots and the red screen edges. |
| `CraftingUI` | The campfire and spear cards: icon, key and cost. |
| `DayClockUI` | Top-center HUD badge showing the current day and time of day. |
| `MainMenuController` | Main menu: Play loads `Game`, Settings opens the settings panel, Quit closes the game. Works with mouse, keyboard and gamepad. |
| `SettingsPanel` | Settings screen shared by the main menu and the pause menu (one prefab): volume, music, effects and fullscreen. |
| `GameSettings` | Keeps the volume settings between runs (`PlayerPrefs`). |
| `PauseMenuController` | Handles Esc pause/resume, Settings, restart, Main Menu, quit, and the screen at the end of a run. |
| `AudioManager` | Music, day/night ambience and all the sound effects. Listens to the events of the other scripts. |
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

**Next:** more crafting recipes, character models and animations.

### Extra stuff from George (gameplay)

small things i did this week, didnt touch the hunger/day-night/campfire stuff since that's already done:

- **berry bushes grow back** – before, once you ate all the bushes you just starved, now an empty bush keeps standing (berries disappear) and after **150 sec** they come back. trees and rocks still get destroyed like before. it's the `regrowTime` field on `ResourceNode` (0 = no regrow), only set on the BerryBush prefab for now
- **stamina for sprint** – sprinting (Shift) uses stamina now, ~4 sec of full sprint. it comes back after you stop for 1 sec. if you go to 0 you're "exhausted" and can't sprint until it's back to 30%. it's all in `PlayerMovement` (inspector values)
- **stamina bar** – small blue bar under the hunger bar, it only shows up when stamina isn't full. it's part of the `SurvivalHUD` prefab
- **hold F to gather** (was E before the camera rotation) – you don't have to spam F anymore, holding it keeps gathering every 0.5 sec (pressing still works like before)

Sprint reports go in [`Rapoarte_Sprint/`](Rapoarte_Sprint/).

## Feedback

Open an [Issue](https://github.com/Geo636-bot/Proiect_Gamedev/issues) on this repository or message the Team Leader (Dîlgeanu Sergiu) on Teams.

## Credits

- Background music "The Unwinding Key": Andrei Prodan
- Gathering, fighting and monster sounds: "80 CC0 creature SFX", "80 CC0 RPG SFX", "100 CC0 SFX" and "100 CC0 SFX #2" by rubberduck (OpenGameArt, CC0)
- Font: Liberation Sans (TextMeshPro, OFL license)
