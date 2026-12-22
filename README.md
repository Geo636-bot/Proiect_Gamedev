# Proiect_Gamedev – Team 6

A **top-down 2.5D** survival game made in Unity for the course *Introducere în Programarea Jocurilor pe Calculator* (FMI, University of Bucharest, 2026–2027).

> Working title from the team form: "Don't Starve". We will replace it with our own name.

## Game idea

You are alone on a wild map and you have to gather resources to survive.

- **Genre:** survival, top-down 2.5D (tilted top-down camera)
- **Core mechanics:** explore the map, gather wood, stone and berries, manage hunger, survive the day/night cycle, and craft campfires.
- **Planned next:** monsters at night, expanded crafting, additional audio feedback.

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
| F (A / Cross on gamepad) | gather the nearby resource |
| R (X / Square on gamepad) | eat a berry (+25 hunger) |
| C (Y / Triangle on gamepad) | craft a campfire (3 Wood, 2 Stone) or refuel nearby (1 Wood) |
| Tab (Select / View on gamepad) | open / close the inventory (the game keeps running) |
| 1–6 | use the item from the quick bar (eats berries) |
| Mouse, on the inventory slots | drag = move, drag outside = drop on the ground, right click = eat |
| Q / E (LB / RB on gamepad) | rotate the camera by 45° |
| Mouse wheel | zoom (3 levels) |
| Esc (Start on gamepad) | pause / resume (Settings, Restart, Main Menu, Quit) |

Each press of **F** takes one unit from the resource. When the resource is empty, it disappears from the map. Hunger drains over time (faster while sprinting, slower near a lit campfire); reaching 0% ends the run.

## Architecture

Unity 6 project (URP) with the Input System and uGUI + TextMeshPro packages.

```
Assets/
  _Scenes/
    MainMenu.unity            main menu (Play, Settings, Quit), first scene in the build
    Game.unity                main scene
  _Scripts/
    World/      ResourceType, ResourceNode, ItemPickup, WorldGenerator, DayNightCycle, Campfire
    Player/     PlayerMovement, PlayerInventory, ItemData, PlayerItemActions, PlayerGatherer, PlayerHunger, CampfireCrafter
    Camera/     CameraFollow
    UI/         MainMenuController, SettingsPanel, HUDController, InventoryUI, InventorySlotUI, HungerBarUI, DayClockUI, PauseMenuController
    Audio/      AudioManager
    Systems/    SurvivalSystemsBootstrap, InventoryBootstrap
  _Prefabs/World/             Tree (+ variant Tree_Pine), Rock (+ variant Rock_Big), BerryBush
  _Prefabs/Resources/         prefabs loaded from code (SettingsPanel, InventoryUI, ItemPickup)
  _Data/Resources/Items/      one ItemData asset per resource (name, icon, stack size)
  _Sprites/Items/             item icons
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
| `Campfire` | Lit campfire placed in the world; burns fuel over time, illuminates the night, and halves hunger drain for nearby players. |
| `PlayerMovement` | Reads the input (Input System) in `Update` and moves the `Rigidbody` in `FixedUpdate`, relative to the camera. |
| `PlayerGatherer` | 10 times per second it looks for the closest resource (`OverlapSphere` + the `Resource` tag + `TryGetComponent`) and gathers it when F is pressed. |
| `PlayerInventory` | Inventory with 12 slots (the first 6 are the quick bar), 20 items in a slot. Reports changes through C# events. When it is full, the resource stays on the map. |
| `ItemData` | ScriptableObject with the data of an item: name, description, icon, stack size. |
| `PlayerItemActions` | Uses the items (keys 1–6 or right click) and drops them on the ground. |
| `ItemPickup` | Items dropped on the ground; a trigger picks them up when the player walks over them. |
| `PlayerHunger` | Drains hunger over time (1.5× while sprinting, 0.5× near a lit campfire), lets the player eat berries with R, and triggers `Starved` at 0%. |
| `CampfireCrafter` | Crafts and places a `Campfire` in front of the player (3 Wood + 2 Stone) or refuels a nearby one (1 Wood) with C. |
| `CameraFollow` | Top-down camera that follows the player smoothly (exponential smoothing, as in lecture 4), with 3 zoom levels and rotation in 45° steps. |
| `HUDController` | Shows the resources and the possible action near a resource (`[F] Chop` / `Break` / `Gather`). It updates only on events, not every frame. |
| `InventoryUI` / `InventorySlotUI` | The quick bar and the inventory panel (Tab): drag & drop, tooltip, right click to eat. |
| `HungerBarUI` | Displays the player's hunger percentage, color-coded bar, low-hunger pulse, and `[R] Eat Berry` hint. |
| `DayClockUI` | Top-center HUD badge showing the current day, phase, and time of day. |
| `MainMenuController` | Main menu: Play loads `Game`, Settings opens the settings panel, Quit closes the game. Works with mouse, keyboard and gamepad. |
| `SettingsPanel` | Settings screen shared by the main menu and the pause menu (one prefab, so the audio settings only have to be added in one place). For now it only has a Back button. |
| `PauseMenuController` | Handles Esc pause/resume, master volume slider, Settings, restart, Main Menu, quit, and the starvation Game Over screen (Try Again, Main Menu, Quit). |
| `AudioManager` | Looping background music and sound effects when gathering (`PlayOneShot`, with a slightly different pitch each time). |
| `SurvivalSystemsBootstrap` | Automatically wires Sprint 3 survival components into gameplay scenes on load without modifying `Game.unity`. |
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
| Hunger system, eating berries (`F`), and hunger HUD bar | ✅ |
| Day/night cycle lighting and day/phase clock HUD | ✅ |
| Campfire crafting (`C`), refueling, night light, and warmth bonus | ✅ |
| Pause menu (Esc) with volume slider and starvation Game Over screen | ✅ |
| Moved Windows executable distribution to GitHub Releases | ✅ |
| Night monsters | 🔄 |

**Next:** night monsters, additional crafting recipes, and dedicated eat/campfire sound effects.

### Extra stuff from George (gameplay)

small things i did this week, didnt touch the hunger/day-night/campfire stuff since that's already done:

- **berry bushes grow back** – before, once you ate all the bushes you just starved, now an empty bush keeps standing (berries disappear) and after **60 sec** they come back. trees and rocks still get destroyed like before. it's the `regrowTime` field on `ResourceNode` (0 = no regrow), only set on the BerryBush prefab for now
- **stamina for sprint** – sprinting (Shift) uses stamina now, ~4 sec of full sprint. it comes back after you stop for 1 sec. if you go to 0 you're "exhausted" and can't sprint until it's back to 30%. it's all in `PlayerMovement` (inspector values)
- **stamina bar** – small blue bar under the campfire panel, it only shows up when stamina isn't full. it's added at runtime by `StaminaBootstrap` (same trick as `SurvivalSystemsBootstrap` so we don't all edit Game.unity)
- **hold F to gather** (was E before the camera rotation) – you don't have to spam F anymore, holding it keeps gathering every 0.5 sec (pressing still works like before)

known thing: `PlayerHunger` still checks Shift directly, so hunger drains faster while holding Shift even when you're exhausted. could use `PlayerMovement.IsSprinting` instead, will fix later (or Sergiu if you're in there lol)

Sprint reports go in [`Rapoarte_Sprint/`](Rapoarte_Sprint/).

## Feedback

Open an [Issue](https://github.com/Geo636-bot/Proiect_Gamedev/issues) on this repository or message the Team Leader (Dîlgeanu Sergiu) on Teams.

## Credits

- Background music "The Unwinding Key": Andrei Prodan
- Sound effects: procedurally generated (placeholders)
- Font: Liberation Sans (TextMeshPro, OFL license)
