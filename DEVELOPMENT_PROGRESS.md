# Development Progress

## Phase 1 - Project setup

**Status: complete.** The existing project opens in Unity 6000.7.0f1 with Android active. Phase 1 Editor automation verified registered packages and Android/mobile settings.

- Project path: `C:\Users\Laptop Gala\Desktop\DeadZone`; preserved scene: `Assets/Scenes/SampleScene.unity`.
- Cinemachine 6.7.0, AI Navigation 2.0.17, URP 17.7.0 and Input System 6.7.0 resolve in this Editor.
- Android SDK, NDK and OpenJDK are installed under `C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Data\PlaybackEngines\AndroidPlayer`. SDK command-line tools 21.0 and platforms android-34, android-36 and android-37.0 were found; NDK is 27.2.12479018; Java is 17.0.21.1.
- Android is the active build target. Landscape is enabled, portrait is disabled, and both legacy and new input backends are enabled.
- Mobile quality is configured for hard shadows, 25-unit shadow distance, one cascade, 2x MSAA, VSync off and 0.8 URP render scale.
- Phase 1 automation emitted `PHASE1_AUTOMATION_OK` in `Logs/Editor.log`.
- Startup log messages mention `Native extension for Android target not found` and missing optional `com.unity.android.render-service`. They did not prevent Android activation or the successful automation run. Older Safe Mode and unsupported PlayerSettings API compile errors remain in the historical log; corrected source subsequently imported and passed.
- Lectures 7-12 were not supplied. `COURSE_CONCEPTS.md` records this without inventing their contents; the two functionality summaries supplied were duplicates.

## Phase 2 - Abandoned town environment

**Status: complete.** Built and opened `Assets/Deadzone/Scenes/DeadzoneTown.unity` in Unity Editor. The existing SampleScene remains in place and enabled.

- Compact 120 m by 120 m blockout with intersecting main roads, two service roads, sidewalks, road markings, crosswalks, open walking lanes and multiple routes.
- 12 building instances: residential, corner shop and warehouse forms made from four reusable prefabs.
- Four abandoned vehicles, crates, barrels, barricades, trees, rubble, perimeter walls and a north evacuation gate.
- Named transforms: one player spawn, five supplies, three medical kits, six zombie spawns, one escape gate and three future ammo points.
- Unity Editor automation reported `PHASE2_NAV_BAKED triangles=857 gameplayMarkersReachable=16 surface=PhysicsColliders` and `PHASE2_TOWN_GENERATED dimensions=120x120 buildings=12 supplies=5 medical=3 zombieSpawns=6 navmesh=857`.
- `DeadzoneTown.unity` is enabled in `ProjectSettings/EditorBuildSettings.asset` beside `SampleScene.unity`.
- No APK or real-device frame-rate test was run. No external art assets were downloaded or purchased.

## Phase 3 - Player controller, mobile controls, camera and basic animations

**Status: complete.** The user manually tested the player in Unity Editor; all eight tests passed. `DeadZone > Phase 3 > Build Player, Camera and Mobile Controls` created the player prefab, camera setup and HUD in the town scene. The Editor log records `PHASE3_SETUP_OK player=Player.prefab controller=CharacterController camera=Cinemachine3 touchControls=Joystick+Look+Sprint+Jump scene=DeadzoneTown`.

### Assets and behavior

- `Assets/Deadzone/Prefabs/Player/Player.prefab`: `Player` tag/layer, CharacterController, PlayerInput, PlayerController, camera follow target and a replaceable low-poly humanoid model.
- Runtime scripts separate keyboard/touch input, movement, camera input, joystick, look area, sprint/jump buttons, safe-area layout and animation response.
- Keyboard mapping: WASD/arrows, Left Shift, Space and right-mouse drag. Movement is camera-relative and uses `CharacterController.Move`, gravity, jump-height calculation, smoothed facing and town colliders.
- Cinemachine 6.7 uses `CinemachineCamera`, `CinemachineOrbitalFollow`, `CinemachineRotationComposer` and `CinemachineDeoccluder`, checked against the installed package source.
- Landscape HUD uses a 1920 x 1080 CanvasScaler reference, safe-area anchors, separate joystick and look pointer handlers, plus Sprint and Jump buttons.
- No suitable animation clips are available in the project and no free external character asset was fetched. The temporary model has procedural idle/walk/run limb motion; `PlayerAnimation` can forward Speed and Grounded to a later Animator.
- The ScenePreviewCamera is disabled in active gameplay. Android Mobile quality and 2x MSAA remain configured; no device performance claim is made.

### Verification and limitations

- Unity Editor setup automation completed; the player, camera and touch HUD appeared in the saved scene.
- Entered Play Mode and visually verified that the survivor spawned and the HUD rendered. NavMesh speckles shown in Editor Game view are gizmo overlays.
- No current Phase 3 C# compile error was found in the latest Editor log. It does contain Unity/package import messages (`BeginImportAsyncTask called while OndemandScheduler was stopped` and an optional Cinemachine sample assembly reference with no target assembly definition).
- User-confirmed manual Editor tests all passed: walking/directional movement, sprinting, jumping and landing, camera rotation, building collision, virtual joystick, mobile jump button and mobile sprint button. These were tested by the user in Unity; they are not results from the automated smoke-check menu.
- The player UI screenshot was visible in the session. Controls appear as square fallback Images because no UI sprite asset was added; this does not affect pointer hit handling.
- Physical Android multi-touch and device performance remain pending.

## Git checkpoints

- Local Git repository on `main` with a Unity-appropriate `.gitignore`.
- Phase 1 checkpoint: `928dd0e` (`Phase 1 project setup checkpoint`); later Phase 1 and AI Navigation compatibility checkpoints are in local history.
- Phase 2 checkpoint: `71a8bab` (`Complete Phase 2 abandoned town environment`). Phase 3 checkpoint: `1a5d5ed` (`Complete Phase 3 player controller and mobile controls`), including player, camera, HUD and documentation.
- Phase 4 source checkpoint: `eb0e5f4` (`Add Phase 4 zombie AI and spawn systems`). Editor-generated prefab/scene assets and test results are not included because Unity automation did not run.

## Phase 4 - Zombie AI, spawning and attack system

**Status: implementation source prepared; not verified complete.** Added beginner-oriented runtime code for idle/detect/chase/attack behavior, throttled NavMesh destination updates, configurable damage and cooldown, a debug damage callback, capped random spawn attempts at the six existing markers, NavMesh sampling, player-distance checks and spawn spacing. The temporary visual is designed as a separate replaceable model with shared materials and procedural limb motion. Editor automation source is present to build the prefab and wire the scene, then check spawning, idle state, chase path, town NavMesh path, attack callback/cooldown and the six-zombie cap in Play Mode. It also requests a player-and-zombies screenshot.

- The Unity window accessibility tree identified the Editor, but its screenshot showed the Codex window; a subsequent menu interaction was blocked by the desktop bridge reporting user input. A file-triggered setup/test request was written under ignored `Library`, but remained unconsumed during this work. This means the scripts were not proven imported, there is no verified Phase 4 compilation result, and no Play Mode check or screenshot can be claimed.
- No errors were found by inspecting the current source, but that is not a substitute for Unity compilation. Remaining required validation: let Unity import and run `DeadZone > Phase 4 > Build Zombie AI and Spawning`, then enter Play Mode and run `DeadZone > Phase 4 > Run Zombie AI Play Mode Checks`; inspect the generated screenshot and fix any reported failures.
- Physical Android multi-touch and device performance testing remain pending. Shooting, reloading, melee, patrol and enemy health are still out of scope for Phase 4.

## Phase boundary

Phase 3 is approved and complete. The eight manual Editor tests passed as user-confirmed above. Physical Android multi-touch and device performance remain pending. Phase 4 source is prepared but awaits Unity Editor compilation and Play Mode validation. Do not start Phase 5 before that validation and user approval.
