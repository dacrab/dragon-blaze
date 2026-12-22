# Dragon Blaze — Architecture

Unity **6000.3** (Unity 6). Assembly graph enforced by `asmdef` files.

## Principles
- **Prefer Unity built-ins** over custom code where Unity provides a real feature
  (AudioMixer/AudioSource, SceneManager, ObjectPool, JsonUtility, PlayerPrefs, Resources,
  TMP, Input System). Custom code exists only where Unity has no equivalent:
  the typed `EventBus` and `ServiceLocator`.
- **Data-driven configuration** via `ScriptableObject`s instead of hardcoded values or
  scene-scattered fields.
- **Composition over inheritance**, minimal public surface, sealed classes.
- Everything must be **easily expandable**: adding content means adding data (scenes in
  `levelOrder`, new `PowerUpSO` assets, new `StateSettings`), not wiring new code paths.

## Assembly graph (`Assets/Scripts`)
```
Core  (no scripts depend on it)          EventBus, ServiceLocator, GameConfig, persistence, pools, managers
   ├── Gameplay  (characters, combat, items, dialogue)
   ├── Environment (traps, platforms, parallax)
   └── UI        (managers, menus, HUD)
Debug  (UNITY_EDITOR || DEVELOPMENT_BUILD)  depends on Core + Gameplay
```
Rules:
- `Gameplay` and `Environment` may reference `Core` only.
- `UI` may reference `Core` + `Gameplay`.
- Never introduce a reference back up the graph (e.g. Gameplay → UI). If a type is needed
  across layers, it lives in `Core` behind an interface.

## Core systems
| System | Type | Purpose |
|---|---|---|
| `EventBus` | static, typed | `Raise<T>/Subscribe<T>/Unsubscribe<T>` for `struct` events (`Core/Events/GameEvents.cs`). One canonical eventing pattern. |
| `ServiceLocator` | static | `Register<T>/Unregister<T>/Get<T>`. Services register in `Awake`, unregister in `OnDestroy`. Reset on domain reload. |
| `GameConfig` | `ScriptableObject` | Required singleton loaded from `Resources/GameConfig.asset` via `GameConfig.Default`; a missing asset fails fast. Holds `levelOrder`, audio tracks/overrides, UI click sound, save file name, UI thresholds, `StateSettings`. |
| `SaveService` (`Core/Persistence`) | class | JSON save file written through a temp file and moved into place; `Load()` returns null when the file is missing or unreadable. Pure logic, EditMode-testable. |
| `VfxPool` / `VfxRecycler` | static / component | Built-in `UnityEngine.Pool.ObjectPool` wrapper; particle instances return themselves when finished. |
| `KinematicBody` (`Core.Physics`) | static helpers | Resolves (and promotes Static→Kinematic) a `Rigidbody2D`, then moves bodies via `MovePosition` on the physics step; falls back to transform writes when no body exists. Used by platforms, traps, melee chase, and projectiles — no transform-driven movement of physics objects in `Update`. |
| `RuntimeInitializer` | static | Physics config applied `BeforeSceneLoad`. |

### Service-backed managers
`GameManager`, `GameStateManager`, `AudioManager`, and `LoadingManager` register an interface into
`ServiceLocator` and are **self-bootstrapped** via
`[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` so services exist regardless of scene
wiring. Any redundant scene-placed manager is destroyed by the duplicate guard; their static
instance guards reset at `SubsystemRegistration` so domain reload can be disabled safely.
`DialogueController` and `UIManager` are scene-owned and register into the locator in `Awake`.

| Manager | Interface | Responsibility |
|---|---|---|
| `GameManager` (`Core.Managers`) | `IGameManager` | Coins, save/load, level-complete handler. |
| `GameStateManager` (`Core.State`) | `IGameStateManager` | State machine driven by `GameConfig.StateSettings`; scene → state by name. |
| `AudioManager` (`Core.Managers`) | `IAudioManager` | Scene-driven music + pooled one-shot SFX routed through `Resources/GameMixer.mixer` (`Master/Music`, `Master/SFX`); `VolumeSlider` writes linear music/sound volume through this service and `PlayerPrefs`, mapped to mixer decibels. |
| `LoadingManager` (`UI.Menus`) | `ISceneLoader` | `LoadScene(name)` / `LoadNextLevel()` with loading-screen progress. |
| `DialogueController` (`Gameplay.Dialogue`) | `IDialogueController` | Scene-owned typed dialogue queue + unscaled typewriter, skip/close cleanup. |
| `UIManager` (`UI.Managers`) | — | Scene-owned UI manager split across partial files for screens/navigation, HUD, and indicators. |

## Scene navigation
`GameConfig.levelOrder` lists scene **names** in play order
(`MainMenu, Level1, Level2, Level3, Level4, Credits`). Navigation is name-based
(`SceneManager.LoadScene(name)`), so **reordering build indices never breaks level flow**.
To add content: add the scene to `levelOrder` + Build Settings; `TryGetNextLevel` drives
"next level" automatically. Index 0 = main menu, index 1 = first level.

## Gameplay and input contracts
- `InputReader` keeps the serialized `InputActions` asset as source of truth and caches typed action references resolved from it; it re-resolves/re-binds safely if the asset is rebuilt and preserves binding overrides.
- `GameStateManager.IsCurrentlyPlaying` gates player movement/jump/dash/attack, NPC interaction (also allowed in Dialogue for advancing), and level exits, so paused/dialogue/game-over input cannot leak actions.
- `Health` owns its bookkeeping and serialized façade; i-frame flashes skip zero duration/count and use generation ownership so canceled loops cannot clear a newer hit or respawn.
- `VfxPool` relies on pooled prefabs using `ParticleSystemStopAction.None` and its `VfxRecycler`; legacy auto-destruct components are removed from VFX prefabs.

## Config → data flow
- `GameConfig.Default` (Resources asset) for global tuning.
- `PlayerConfigSO`, `EnemyConfigSO` for character/enemy stats.
- `PowerUpSO` subclasses (`SpeedPowerUp`, `JumpPowerUp`) describe timed player effects.
- `CollectibleEffect` subclasses in `Assets/Resources/Collectibles` describe what a pickup does;
  `Collectible` prefabs reference an effect asset instead of switching on a hardcoded type.

## Adding content without new code paths
- **Level**: add the scene to Build Settings + `GameConfig.levelOrder`.
- **Menu/outro**: add the scene name to `GameConfig.menuScenes`; add a `SceneMusic` entry for a unique track.
- **Pickup**: create a `CoinEffect`, `HealthEffect`, or `PowerUpCollectibleEffect` asset and assign it
  to a prefab; a genuinely new pickup behaviour is a new `CollectibleEffect` subtype.
- **Power-up**: configure an existing `PowerUpSO` asset; add a subtype only for a new mechanic.
- **Enemy**: author a prefab and an `EnemyConfigSO` asset; patrol/chase read the config.
- **Room encounter**: list enemy objects on `Room.enemies` and set `startActive`.
- **UI action**: wire a button to the existing public `UIManager` methods; `UiButtonSound` adds one click sound through `IAudioManager`, configured by `GameConfig.uiClickSound`.

## Add-ons and editor assets
- **2D Tilemap Extras**: `RuleTile_<Biome>.asset` under `Assets/Tiles/HD/<Biome>/` maps the 16
  cardinal-neighbour masks to the existing HD tile sprites for authoring new terrain. Existing
  scenes keep their painted `Tile` assets unchanged.
- **Sprite Atlas V2**: `Assets/Art/Atlases/*.spriteatlasv2` pack UI, collectibles, and each biome's
  tiles. Packing is enabled via `EditorSettings.spritePackerMode = SpriteAtlasV2`; references stay
  by sprite GUID and the atlases are included in builds.
- **Cinemachine 3**: `CinemachineCamera.prefab` uses modern `CinemachineCamera` +
  `CinemachinePositionComposer` (no deprecated CM2 components), carries `CinemachineImpulseListener`
  (channel 1, 2D); levels override tracking target/ortho-size/confiner. `Player.prefab` carries
  `CinemachineImpulseSource`, fired by `Health` on player damage/death.
- **PrimeTween**: unscaled UI polish (power-up indicator spawn/fade) in `UIManager.Hud.cs`.
- **NaughtyAttributes**: `[MinValue]` inspector validation on `PlayerConfigSO` tuning fields; field
  names and serialization are unchanged.

## Conventions
- **Serialization**: never rename/remove `[SerializeField]` fields or public members that
  scenes/prefabs/assets reference (serialized by name). Never hand-edit scene/prefab YAML
  beyond adding new asset `.meta` files. Move files **with** their `.meta` to keep guids.
- **Style** (`.editorconfig`): 4-space indent, Allman braces, LF, final newline, no tabs.
- **Async**: Unity `Awaitable` + `CancellationTokenSource` for cancellable loops
  (`DialogueController`, i-frames). Fire-and-forget with `_ = MethodAsync()` only when the
  method self-cancels or is short-lived.
- **Events**: gameplay events are `readonly struct`s in `GameEvents.cs`; keep payloads
  value types. Prefer raising events over direct coupling.
- **Registration lifecycle**: register in `Awake`, unregister in `OnDestroy` guarded by a
  reference equality check (`ServiceLocator.Get<T>() == this`).

## Gameplay systems notes
- Damage: single hits go through `CombatExtensions.DamagePlayer`; damage-over-time uses `Health.TakeDamagePerSecond`, which bypasses i-frame arming (FireTrap).
- Player power-ups apply timed stat modifiers (`IPlayer.AddModifier`); modifiers revert on respawn/scene change.
- Room activation is data-driven: `Room.startActive` flags initially live rooms; all other rooms spawn enemies on player entry.
- Contact hazards pick a class by intent: `ContactDamage` hits once on entry, `FireTrap` applies damage-per-second on `OnTriggerStay2D`. Never apply a raw damage value per physics step — that scales with framerate.
- Enemy facing has one owner: `SpriteFacing` writes `localScale` for both patrol and chase, so they cannot fight over it.
- Cursor state has one owner: `GameStateManager.ApplyState` derives it from `StateSettings`; UI screens only change game state and never write `Cursor` directly.
- Menu-type scenes (main menu, credits) are listed in `GameConfig.menuScenes`; they get the free-cursor/UI-input state instead of gameplay state, so adding a non-level scene is data, not a code branch.

## Testing
- `Assets/Tests/EditMode` — pure logic: `EventBus`, `ServiceLocator`, `PlayerStats`,
  `GameConfig` (state settings, `levelOrder` navigation, `menuScenes`), `SaveService`
  (round-trip, corrupt file, no temp-file leftovers), `CollectibleEffect` behaviour.
  Run headless with the Unity CLI
  (`unity test --mode EditMode|PlayMode`).
- Add tests for any new pure logic in `Core` (persistence, config, math) so it stays
  editor-independent.

## Startup order (play mode)
1. `SubsystemRegistration` resets static systems (EventBus, ServiceLocator, pools, config cache).
2. `BeforeSceneLoad` bootstraps GameManager, GameStateManager, AudioManager, and LoadingManager; physics config applied.
3. Scene `Awake` runs; managers register services; `GameManager` loads save; `GameStateManager` derives state from scene name.
