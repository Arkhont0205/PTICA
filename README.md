# PTICA

PTICA is a small 2D game made with C#, WPF and OpenTK. WPF provides the application window and menus; an OpenGL renderer draws the game world inside a WPF control.

The project is intentionally organized around a simple frame loop: read input, update the world, build draw commands, then render the frame.

## Requirements and running the game

- Windows
- .NET 10 SDK

From the repository root:

```powershell
dotnet restore .\PTICA.csproj
dotnet build .\PTICA.csproj --configuration Debug
dotnet run --project .\PTICA.csproj
```

In VS Code, `F5` runs the `Run PTICA (Debug)` configuration. It runs the `Build PTICA (Debug)` task first. There is currently no separate test project.

### Controls

| Input | Action |
|---|---|
| `W`, `A`, `S`, `D` | Move the player |
| `E` | Start the nearby activity |
| `Escape` | Pause/resume; return to the menu after game over |
| Left mouse button | Clean dirt in the minigame |
| `F11` | Toggle fullscreen |

The player faces the last horizontal direction pressed. The `Editor` button in Settings is a disabled placeholder; there is no in-game scene editor.

## Project at a glance

```text
App.xaml
  └─ MainWindow
       ├─ WorldView ── OpenTK GLWpfControl
       │    └─ MainViewModel ── World ── Player, activities, rating
       ├─ MainMenuView ── MainMenuViewModel
       ├─ HudView ── HudViewModel
       └─ GameOverView

Data/       Scene data, paths, JSON loading
Core/       Input, game states, animation, audio, WPF commands
Gameplay/   Player, world, collision, activities, rating
Rendering/  OpenGL drawing, textures, fonts, noise, asset paths
ViewModels/ Application, menu, HUD and minigame state
Views/      WPF controls and the OpenGL host
Assets/     Scene JSON, sprites, audio and fonts
```

## How the application runs

### Startup

1. `App.xaml` loads `MainWindow.xaml` and registers global WPF styles, the application font and value converters.
2. `MainWindow` creates a `MainViewModel`, gets the `Renderer` and `AssetManager` from `WorldView`, and connects the view to the model.
3. `WorldView` starts `GLWpfControl` with an OpenGL 3.3 context. On the first render callback it initializes OpenGL and calls `MainViewModel.Initialize()`.
4. Initialization loads the shared font and stain textures, starts menu music and begins loading the default scene.

### Frame pipeline

`WorldView` receives WPF rendering callbacks and invalidates the GL control. Its `GlControl_OnRender` callback:

1. Resizes the renderer when the control size changes.
2. Calculates frame time and caps a long frame at `0.1` seconds.
3. Calls `MainViewModel.Tick(dt)`.

`Tick` updates the active game state and draws the frame:

- In `Playing`, it updates the player, activities, nearby-activity hint and rating.
- In `Minigame`, it updates the activities and minigame.
- It sets the camera, begins the world frame and calls `World.Render`.
- During a minigame, it draws the minigame in a screen-space overlay.
- It clears per-frame input flags.

WPF draws the menu, HUD, game-over panel and CRT effect as separate layers over the GL control. The HUD is visible during normal play; the game-over view is shown when the rating reaches zero.

### State transitions

```text
MainMenu ── Play ──> Playing ── E near activity ──> Minigame
                         │                            │
                         └──────── Escape ────────────┴──> Paused
                                                             │
                                                          Resume
                                                             │
                                                             └──> previous state

Playing ── rating reaches zero ──> GameOver
GameOver ── Play again ──> Playing
GameOver ── Main menu ──> MainMenu
```

`GameState` defines these states. `MainViewModel` owns the current state and coordinates the world, menu, sound, rating and minigame host. `MainWindow` handles Escape and F11 because those actions apply to the whole window.

## World coordinates, sprites and camera

The world is a 2D plane:

- `X` is horizontal: negative is left, positive is right.
- `Z` is depth and screen vertical position: smaller values are farther up the screen.
- `W` decreases `Z`; `S` increases it.
- A sprite's `X`, `Z` position is its bottom-center anchor.
- Scene objects have a world-space `Width` and `Height`. The dimensions can be changed independently, so a sprite can be stretched.

The renderer has no depth buffer for scene ordering. `World.Render` sorts sprites by `Z` and draws them as 2D quads. It checks sprite texture boxes and hitboxes to decide whether an object should fade while the player is behind it. The fading option is stored on each placed object as `FadeWhenPlayerBehind`.

The player is `1.5` world units wide and `2` high; its movement speed is `5`. Change these values in `Gameplay/Player.cs`. The world clamps player coordinates to `-18..18`; the ground spans `-22..22`.

`Renderer.DefaultWorldViewWidth` is the renderer's default width, while `MainViewModel.Tick` currently passes `Renderer.DefaultWorldViewWidth - 10f` (14 units) to the camera. Decreasing the width zooms in; increasing it zooms out. The visible world height is calculated from the viewport aspect ratio.

## Scene data

The game loads `Assets/Scenes/test-2d.json`. Assets are copied to the build output by `PTICA.csproj`; paths in JSON are relative to the application base directory. Edit the JSON in the repository and rebuild to copy it to the output directory.

The top-level scene contains:

| Property | Purpose |
|---|---|
| `Name` | Scene name |
| `Objects` | Placed sprites |
| `PlayerSpawn` | Player start position (`X`, `Z`) |
| `SpriteAssets` | Hitbox and texture-box fractions, shared by a texture path |
| `ActivitySpawns` | Activity type, position, radius and optional `LinkedPointIds` data; links are currently not used by gameplay |

A placed object has `Name`, `SpritePath`, `X`, `Z`, `Width`, `Height` and `FadeWhenPlayerBehind`. The last property enables or disables its fade and hitbox highlight when the player passes behind it.

`SpriteAssets` stores normalized rectangles for each texture path. Their coordinates and sizes are fractions from `0` to `1`:

- `HitboxX`, `HitboxY`, `HitboxWidth`, `HitboxHeight`: collision rectangle. Defaults to the lower third.
- `TextureBoxX`, `TextureBoxY`, `TextureBoxWidth`, `TextureBoxHeight`: visible area used for overlap checks. Defaults to the whole sprite.

When the player is behind an object, the object's texture box overlaps the player's texture box, and their hitboxes do not overlap, the object is drawn at reduced opacity. Its hitbox is overlaid with gray at 70% transparency. Physical collision resolution uses hitboxes.

Example:

```json
{
  "Name": "2d-test-scene",
  "Objects": [
    {
      "Name": "Cashbox",
      "SpritePath": "Assets/Sprites/Props/cashbox.png",
      "X": 0,
      "Z": 1.5,
      "Width": 4,
      "Height": 4.5,
      "FadeWhenPlayerBehind": true
    }
  ],
  "PlayerSpawn": { "X": 0, "Z": 0 }
}
```

`SceneData.CreateDefault()` supplies a fallback scene if the JSON file is missing or cannot be loaded. A legacy `TexturePath` on a scene object is mapped to `SpritePath` for older scene files.

### Adding an object or activity to the scene

1. Put a PNG under `Assets/Sprites/` and use its project-relative path.
2. Add a matching `SpriteAssets` entry. Set the normalized hitbox/texture-box fractions if the defaults are unsuitable.
3. Add an `Objects` entry with its name, sprite path, bottom-center position, width and height. Set `FadeWhenPlayerBehind` per object.
4. To add an activity spawn, add an `ActivitySpawns` entry. Its `ActivityTypeId` must be registered in `MainViewModel`; currently the built-in type is `dirt`.
5. Rebuild and run the game to test the scene.

## Gameplay systems

### Player and world

`Player.Update` reads WASD from `InputState`, normalizes diagonal movement, applies speed, resolves collisions, clamps the player to the world bounds, selects the idle/walk animation and updates its frame. The world supplies the collision resolver.

`World.LoadScene` loads sprite assets and placed objects, copies activity spawn points and positions the player at `PlayerSpawn`. `World.Update` updates the player and activities and starts the nearest activity when `E` is pressed within its radius. `World.Render` draws the tiled ground, activity effects and depth-sorted sprites.

Activities spawn after an initial delay and then at `World.SpawnInterval`; at most `World.MaxConcurrentActivities` run at once. `RatingSystem` starts at 10 and subtracts the active penalty rate each second. It raises `GameOver` when the rating reaches zero.

### Activities and minigames

An activity moves through `WaitingGrace`, `Penalizing` and `Resolved`. Its base class owns the grace timer and exposes `Update`, `Render`, `CreateMiniGame` and `Resolve`.

The `DirtActivity` implementation draws a deterministic cluster of dirt splats at its spawn point. It gives the player 15 seconds before applying a rating penalty. Starting it opens `DirtCleanupMiniGameViewModel`; holding the left mouse button wipes dirt near the cursor. Cleaning below the completion threshold resolves the activity.

New activity types are registered in the `MainViewModel` constructor with `ActivityRegistry.Register`. Each type needs an `ActivityRuntime` implementation and can return its own `MiniGameViewModel`.

## Source file guide

### Application and window

| File | Responsibility |
|---|---|
| `App.xaml` | Startup URI, global font/styles, Boolean and string visibility converters |
| `App.xaml.cs` | WPF application entry point |
| `AssemblyInfo.cs` | WPF theme resource lookup metadata |
| `MainWindow.xaml` | Composes the world view, HUD, menu, game-over view and CRT layer |
| `MainWindow.xaml.cs` | Creates and connects the main view model. `UpdateAspect` keeps a 4:3 viewport; `OnPreviewKeyDown` handles Escape/F11; `ToggleFullscreen`, focus handling and `OnClosed` manage the window lifecycle |
| `StringToVisibilityConverter.cs` | Shows a WPF element for a non-empty string; `ConvertBack` is unsupported |

### `Core/`

| File / type | Responsibility and important functions |
|---|---|
| `GameState.cs` / `GameState` | Application states: menu, play, minigame, pause and game over |
| `InputState.cs` / `InputState` | Stores held and just-pressed keys/mouse buttons. `KeyDown`/`KeyUp`, `MouseDown`/`MouseUp` and `MouseMove` update input; `WasPressed` and mouse-pressed flags are cleared by `EndFrame`; `Reset` clears all input |
| `Animation.cs` / `Animation` | Immutable animation description: texture IDs, frame duration and looping |
| `SpriteAnimator.cs` / `SpriteAnimator` | `Play` switches animation; `Update` advances frames; `CurrentTextureId` is the current frame |
| `RelayCommand.cs` / `RelayCommand` | Small `ICommand` adapter for WPF buttons |
| `AudioManager.cs` / `AudioManager` | `PlayMusic` and `PlayEffect` use WPF `MediaPlayer`; `SetMuted`/`ToggleMute` control volume; `OnMusicEnded` loops music; `Dispose` stops players |

### `Data/`

| File / type | Responsibility and important functions |
|---|---|
| `SceneData.cs` / `SceneData` | Scene DTOs: `SceneObjectData`, `PlayerSpawnData`, `SpriteAssetData` and `ActivitySpawnData`. `CreateDefault` and `CreateDefaultSpriteAssets` define fallback data |
| `ScenePaths.cs` / `ScenePaths` | `Full` resolves paths relative to the application directory; `Exists` checks the scene file; `EnsureRoot` creates its directory |
| `SceneSerializer.cs` / `SceneSerializer` | `LoadAsync` reads JSON; `SaveAsync` writes indented JSON |
| `SceneService.cs` / `SceneService` | `PreloadAsync` loads/caches the scene once and writes a default file if absent; `GetSceneAsync` returns the cached or newly loaded scene |

### `Gameplay/`

| File / type | Responsibility and important functions |
|---|---|
| `Player.cs` / `Player` | Player position, speed, facing and animator. `Update` handles movement, collision response and animation selection |
| `World.cs` / `World` | `LoadScene` creates runtime sprites and spawn points; `Update` updates player/activities; `UpdateDuringMinigame` keeps activities ticking; `UpdateActivities` updates timers, calls `TrySpawnOne` and finds the nearest activity; `ResolveCollision` separates overlapping hitboxes; `Render` draws ground and depth-sorted sprites; `GetWorldBox` converts normalized boxes to world coordinates |
| `RatingSystem.cs` / `RatingSystem` | `Reset` restores the rating; `Update` sums active penalties and raises `GameOver` when it reaches zero |
| `Activities/ActivityRuntime.cs` | Base activity states and grace timer. `Update` advances the timer; subclasses implement `Render` and `CreateMiniGame`; `Resolve` ends the activity |
| `Activities/ActivityRegistry.cs` | `Register` maps activity type IDs from JSON to factories; `Create` builds a runtime activity for a spawn point |
| `Activities/DirtActivity.cs` | Constructor creates seeded splats; `Render` draws them and the penalty pulse; `CreateMiniGame` creates the cleaning minigame |

### `ViewModels/`

| File / type | Responsibility and important functions |
|---|---|
| `MainViewModel.cs` / `MainViewModel` | `Initialize` loads shared resources; `StartGameAsync` loads the scene; `PauseGame`/`ResumeGame` change state; `Tick` updates and renders; `UpdateHud`, `OnMinigameRequested` and `OnGameOver` coordinate gameplay; `ReturnToMenu`, `Shutdown` and `CreatePlayer` handle lifecycle |
| `MainMenuViewModel.cs` / `MainMenuViewModel` | Exposes WPF `ICommand`s for play, settings, sound, fullscreen, resume, return and quit. `SetMuted`, `SetPaused`, `SetFullscreen` and `CloseSettings` update menu state |
| `HudViewModel.cs` / `HudViewModel` | Stores the hint and game-over text; computes `RatingStars` and `RatingText` when `Rating` changes |
| `MiniGameViewModel.cs` / `MiniGameViewModel` | Minigame lifecycle: `PrepareAsync` calls `PrepareCoreAsync`; subclasses implement `Update`/`Render`; `TickAnimation` advances entry/exit; `Finish` reports a result |
| `MiniGameHost.cs` / `MiniGameHost` | `LaunchAsync` creates a minigame, supplies shared assets/audio and relays its result; `Cancel` clears the active game |
| `DirtCleanupMiniGameViewModel.cs` | `PrepareCoreAsync` generates dirt; `Update` removes it around the cursor; `Render` draws floor/dirt and hint; helpers apply the mask and sample dirt values |

### `Rendering/`

| File / type | Responsibility and important functions |
|---|---|
| `Renderer.cs` / `Renderer` | `Initialize`/`Shutdown` manage OpenGL; `SetWorldCamera`/`ScreenToWorld` configure/convert coordinates; `BeginFrame`/`EndFrame` bracket a frame; `DrawBatch` submits world commands; `BeginOverlay2D`/`EndOverlay2D` switch projection; `DrawRect2D`, `DrawQuad2D`, `DrawText2D` and `MeasureText2D` draw UI; `EmitQuad`, `Flush` and shader/buffer helpers implement rendering |
| `DrawCommnd.cs` / `DrawCommand` | Data sent to the renderer: sprite/rectangle type, texture, bounds, color, UV scale and horizontal flip |
| `AssetManager.cs` / `AssetManager` | `LoadTexture`/`LoadTextureOrDefault`, `Solid`, `GetFont` and `GetStain` cache resources; `GetTextureAspect` returns image proportions; `Dispose` frees GL textures |
| `TextureLoader.cs` / `TextureLoader` | `Load` decodes PNGs with WPF imaging and uploads OpenGL textures; `CreateSolid` creates a 1-pixel color texture; `CreateStain` generates an alpha texture using private noise helpers |
| `AssetsPaths.cs` / `AssetPaths` | Central relative paths for player, environment, prop, audio and sprite resources |
| `FontAtlas.cs` / `FontAtlas` | Glyph metrics and texture ID for a font atlas |
| `FontAtlasLoader.cs` / `FontAtlasLoader` | `Load` renders supported characters with WPF, builds the atlas and uploads it to OpenGL; helpers resolve the font and supported character set |
| `Noise.cs` / `Noise` | `GenerateDirtBlobs` creates a seeded dirt mask using clustered blobs and private value noise |

### `Views/`

Each `.xaml` file defines a WPF visual; its `.xaml.cs` partial class calls `InitializeComponent`. Most game logic remains in the view models.

| View | Purpose |
|---|---|
| `WorldView.xaml` / `WorldView.xaml.cs` | Hosts OpenTK's `GLWpfControl`; forwards keyboard/mouse state; `GlControl_OnRender` initializes/resizes the renderer, calculates `dt` and calls `Tick`; `Shutdown` disposes GL resources |
| `MainMenuView.xaml` / `MainMenuView.xaml.cs` | Main, settings and pause panels; the Editor placeholder is disabled |
| `HudView.xaml` / `HudView.xaml.cs` | Rating display and nearby-activity hint |
| `GameOverView.xaml` / `GameOverView.xaml.cs` | Final rating and restart/menu buttons |
| `CrtOverlayView.xaml` / `CrtOverlayView.xaml.cs` | Decorative scanline overlay, hidden during normal gameplay |

### Assets and project configuration

| Path | Contents |
|---|---|
| `Assets/Scenes/test-2d.json` | Default test scene |
| `Assets/Sprites/Characters/` | `idle_0.png`, `idle_1.png` and `walk_0.png`–`walk_3.png`; the current walk animation uses frames 0, 1 and 2, then repeats frame 1 |
| `Assets/Sprites/Environment/ground.png` | Repeating ground texture |
| `Assets/Sprites/Props/cashbox.png` | Test-scene prop sprite |
| `Assets/Audio/` | `10 Shop.mp3` and `11 Battle.mp3` music; `game_over.wav`, `penalty.wav`, `success.wav` and `wipe.wav` effects |
| `Assets/Fonts/myfont.ttf` | Application/UI font |
| `PTICA.csproj` | .NET 10 WPF target, NuGet dependencies and asset-copy rules |
| `.vscode/tasks.json` | Debug build task |
| `.vscode/launch.json` | Debug launch configuration |
| `.gitignore` | Build output, IDE state, logs and OS files excluded from Git |

## Rendering details

`Renderer.BeginFrame` clears the buffer and builds an orthographic projection. The camera width determines horizontal world coverage; height follows the control's aspect ratio. `World` and activities produce `DrawCommand` arrays. `DrawBatch` converts each command into two triangles, batches vertices by texture and flushes them to OpenGL. Alpha blending is enabled and depth testing is disabled, so the order of submitted commands determines which sprite appears in front.

`BeginOverlay2D` temporarily switches to pixel-like screen coordinates for minigame UI and saves the world projection. `EndOverlay2D` restores it. `DrawText2D` uses the glyph UVs and measurements stored in `FontAtlas`.

## Extending the project

- Add sprites, audio or fonts under the corresponding `Assets` directory. Add a named path to `Rendering/AssetsPaths.cs` when it is used directly in code.
- To change the test layout, update `Assets/Scenes/test-2d.json` and rebuild.
- To add an activity, create an `ActivityRuntime` subclass, implement its rendering/minigame creation, then register its type in `MainViewModel`.
- To change movement, collision or layering, start with `Gameplay/Player.cs` and `Gameplay/World.cs`.
- To change drawing, start with `Rendering/Renderer.cs` and `Rendering/DrawCommnd.cs`.
- After code changes, run `dotnet build .\PTICA.csproj --configuration Debug` and manually test the affected game flow.
