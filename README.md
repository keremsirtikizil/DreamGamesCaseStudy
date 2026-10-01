# Blast Game — Dream Games Software Engineering Case Study 2026

A Royal Match–style blast puzzle game made in **Unity 6000.3.10f1** with C# and the built-in render pipeline.
Clear every obstacle within the move limit by blasting cube groups and using rockets, TNTs and their combos.

## How to run

1. In Unity Hub, add the `BlastGame` folder and open it with Unity **6000.3.10f1**.
2. **MainScene** opens by itself the first time (a small editor script does this when no scene is open).
   If another scene is open, open `Assets/_Project/Scenes/MainScene.unity`.
3. Set the Game view to a **portrait 9:16** resolution (e.g. 1080×1920).
4. Press Play and tap the **Level** button.

## Progress and levels

- The game starts at **Level 1**. Every win moves the Level button on to the next level; after the last level
  (level 10) it shows **Finished** and can no longer be pressed.
- Progress is saved on the machine with PlayerPrefs, so it survives restarting Unity. It is not stored in the project,
  so a fresh copy on a new machine always starts at Level 1.
- Opening `LevelScene` and pressing Play plays the current level directly.

## Editor menus

All under the **BlastGame** menu in the menu bar. They can be used any time, but set the level **before** pressing Play,
because the Level button reads it when MainScene loads.

| Menu | What it does |
|---|---|
| **Set Last Played Level...** | Opens a small window with a **Level** slider from 1 to 11. Pick a level and press **Apply**: the Level button now opens that level. **11** (one past the last level) marks every level as finished, so the button shows **Finished**. |
| **Reset Progress** | Sets the progress back to **Level 1**. |
| **Debug → Print Current Level Board** | Logs the current level's starting board in the Console, top row first, using the level file codes (`r g b y` cubes, `hro vro t` special items, `s v` obstacles, `cb` chalice box, `.` empty). Random (`rand`) cubes show the colour they got. |
| **Debug → Validate All Levels** | Builds all 10 level files and logs `Validated 10 levels: 10 OK, 0 failed`, or the problem with any level that doesn't build. |

## What's in the game

- **MainScene:** an area background and the Level button (`Level N`, or `Finished` after the last level).
- **LevelScene:** a 6–10 × 6–10 grid, four cube colours, groups of 2+ blast, items fall straight down and new cubes
  drop in from the top. A move is spent per valid tap.
- **Special items:** a group of 4–5 merges into a random horizontal/vertical **rocket**, 6+ into a **TNT**, on the
  tapped cell. Groups that would create one show a hint.
- **Explosions:** rocket halves fly apart and hit cells one by one; TNT hits 5×5. Adjacent special items tapped together
  form a combo: **Rocket+Rocket** (+ shape), **TNT+Rocket** (3 rows + 3 columns), **TNT+TNT** (7×7).
  Special items caught in an explosion go off too.
- **Obstacles (the level goals):** **Vase** (2 hits, at most 1 per blast, falls), **Stone** (explosions only, doesn't
  fall), **Chalice Box** (2×2; the door takes 1 hit per damage source, then every hit cell or adjacent cube collects a
  chalice; 10 to collect).
- **End of a level:** win → celebration → MainScene. Lose → popup with Try Again / Close.
- **Animations:** all in code with DOTween (no Physics, no Animator):
  - cells react the moment a rocket's nose or a TNT ring reaches them, and items fall under gravity column by column;
  - rocket trail, flickering flame and stars; TNT fireball, shockwave and camera shake;
  - break rings, fragments and sparkles; vase shake on crack; chalice box and chalice wobble;
  - new rockets spin their striped middle and new TNTs twirl in, both with a shine and stars;
  - goals count down live and a check mark drops in; win stars; button squash.

## Architecture

The game is split into a **model** (plain C# rules, no Unity components), a **view** (MonoBehaviours that draw and
animate) and a small **controller** that connects them.

**One turn:**

1. `BoardInput` turns a tap into a cell → `LevelController.OnCellTapped`.
2. `TapResolver.Resolve` applies all the rules at once: blast or merge, explosions and chain reactions, gravity, refill.
   The board is final immediately, and everything that happened is returned as a `TurnResult`.
3. `LevelSession` spends the move, recounts the goals and decides win or loss.
4. `BoardView.PlayTurn` replays the `TurnResult` as one DOTween timeline. `ExplosionTimeline` says when each cell is
   reached, `FallTimeline` when each item may fall. Goals count down the moment their obstacles break.
5. When the timeline finishes, `LevelController` shows the celebration or the fail popup, or waits for the next tap.

**OOP highlights:**

- **Inheritance and polymorphism.** `Item` → `Cube`, `Obstacle` (`Vase`, `Stone`, `ChaliceBox`) and `SpecialItem`
  (`Rocket`, `Tnt`). Each item decides how it reacts to damage (`TakeHit(DamageSource)`) and whether it falls; each
  special item decides what its explosion is (`CreateExplosion`). The views mirror this: `ItemView` → `ChaliceBoxView`
  and `SpecialItemView` (`RocketView`, `TntView`), each overriding how it reacts to hits, appears or is removed.
- **Open for extension, closed for modification.**
  - New combo: subclass `ComboRule` and register it in `LevelController.CreateComboRules`.
  - New special item from a merge: subclass `SpecialItemRecipe`, create its asset and add it to the LevelController's
    recipe list.
  - New look for an item: subclass `ItemView` and add its prefab to **Board View → Special View Prefabs**.
  - Explosions are built from parts (`RocketLine`, `BlastSquare`), so new special items and combos are timed and
    animated without changing the timeline code.
- **Encapsulation.** Model state only changes through methods (`Board.Place/Remove/Move`, `Obstacle.ReduceHealth`);
  collections are exposed as `IReadOnlyList`.
- **Data-driven.** Levels are JSON files, sprites live in one `ItemSpriteCatalog` asset, recipes are assets, and every
  effect is tuned in the Inspector through small serializable settings classes (`Sparkle`, `ExpandingSprite`,
  `ShakeSettings`, `WobbleSettings`, ...).
- **No dependency-injection library.** A small static `Services` class gives access to the level repository and the
  player's progress.
- **Third-party:** DOTween (tweens), TextMesh Pro, Input System.

## Components

**Model** (`Scripts/Gameplay/Board`, `Items`, `Level`)

| Class | Responsibility |
|---|---|
| `Board` | The grid; places, removes and moves items (a 2×2 item fills four cells). |
| `BoardBuilder`, `ItemFactory` | Build a board from a level file; create items from level codes, random cubes and recipes. |
| `TapResolver` | The rules of one tap: blast or merge a cube group, or set off a special item or combo; then gravity and refill. |
| `ExplosionResolver` | Applies explosions, combos and chain reactions. |
| `GroupFinder`, `Gravity` | Flood fill for groups; vertical falls and refill. |
| `TurnResult`, `ItemMove`, `ExplosionRecord` | What happened in a turn, for the view to animate. |
| `Item`, `Cube`, `Obstacle`, `Vase`, `Stone`, `ChaliceBox`, `DamageSource` | Items and their damage rules. |
| `SpecialItem`, `Rocket`, `Tnt`, `Explosion`, `RocketLine`, `BlastSquare` | Special items and what their explosions hit. |
| `SpecialItemRecipe` (`RocketRecipe`, `TntRecipe`), `SpecialItemRules` | Which special item a group size creates, and its hint sprites. |
| `ComboRule` (3 combos), `ComboRules` | Which combo a group of special items makes, and its explosion. |
| `LevelSession`, `LevelGoals`, `Goal`, `MoveCounter` | Moves, goals, win and loss. |

**View** (`Scripts/Gameplay/Views`: `Board/`, `Items/`, `Effects/`, `UI/`, and shared helpers at the top)

| Class | Responsibility |
|---|---|
| `BoardView` | Draws the board and replays each `TurnResult` as one DOTween sequence. |
| `ExplosionTimeline`, `FallTimeline` | When each cell is reached; when each item may start to fall. |
| `ItemView` | One item on screen: hit shake, merge slide, appear pop, gravity fall, live goal progress. |
| `ChaliceBoxView` | Chalices on the shelves; box and chalices wobble on hits; collected chalices pop off. |
| `SpecialItemView`, `RocketView`, `TntView`, `StripedMiddle` | Creation effects: shine and stars; a rocket spins its striped middle, a TNT twirls in. |
| `ItemSpriteCatalog` | Every item sprite and break-particle set in one asset. |
| `BoardSortingOrders`, `SpriteFactory`, `ScreenBounds` | Shared drawing helpers. |
| `Effects/…` | `BreakEffectPlayer`, `RocketEffectPlayer`, `BlastEffectPlayer`, `CameraShake`, `Wobble`, `Sparkle`, `ExpandingSprite`, `DebrisMotion`, `ParticleSet` and their settings. |
| `UI/…` | `TopBarView`, `GoalView`, `CelebrationView`, `FailPopupView`, `UISparkleBurst`. |

**Other**

| Class | Responsibility |
|---|---|
| `LevelController` | Runs LevelScene: builds the level, turns taps into moves, ends the level once the board settles. |
| `BoardInput` | Turns screen taps into board cells. |
| `LevelData`, `LevelRepository` | One level file; loads and validates every level from `Resources/Levels`. |
| `PlayerProgress` | The current level, saved with PlayerPrefs. |
| `SceneLoader`, `Services` | Scene switching; static access to shared services. |
| `LevelButton`, `ButtonPressEffect` | MainScene's Level button; the squash effect on buttons. |
| `BoardDebugMenu`, `LevelProgressWindow` | The editor menus above. |
| `MainSceneOnStartup` | Editor only: opens MainScene when the project starts with no scene open (e.g. a fresh clone). |

## File structure

```
BlastGame/Assets/_Project
├── Art/                  provided sprites (cubes, obstacles, special items, UI)
├── Data/                 ItemSpriteCatalog asset, special item recipes (Rocket, TNT)
├── Fonts/                Fredoka TextMesh Pro fonts and materials
├── Materials/            AdditiveGlow (additive blending for glow effects)
├── Prefabs/              ItemView, RocketView, TntView, ChaliceBoxView, GoalView
├── Resources/Levels/     level_01.json … level_10.json
├── Scenes/               MainScene, LevelScene
└── Scripts/
    ├── Core/             SceneLoader, Services
    ├── Levels/           LevelData, LevelRepository
    ├── Progress/         PlayerProgress
    ├── UI/               LevelButton, ButtonPressEffect
    ├── Editor/           editor menus, MainScene on startup
    └── Gameplay/
        ├── LevelController.cs, BoardInput.cs
        ├── Board/        board model and turn resolution
        ├── Items/        Item, DamageSource, Cubes/, Obstacles/, SpecialItems/ (Combos/, Explosions/, Recipes/)
        ├── Level/        session, goals, moves
        └── Views/        shared drawing helpers: BoardSortingOrders, SpriteFactory, ScreenBounds
            ├── Board/    BoardView and its timing: ExplosionTimeline, FallTimeline
            ├── Items/    ItemView and its subclasses, StripedMiddle, ItemSpriteCatalog
            ├── Effects/  effect players and their settings
            └── UI/       top bar, goals, celebration, fail popup
```

## Level files

Each `level_NN.json` has `level_number`, `grid_width`, `grid_height`, `move_count` and `grid`. The grid lists cell codes
row by row, from the bottom-left to the top-right:

- cubes: `r` `g` `b` `y` `rand`
- special items: `hro` `vro` `t`
- obstacles: `s` `v`, and the chalice box corners `cbBL` `cbBR` `cbTL` `cbTR`
