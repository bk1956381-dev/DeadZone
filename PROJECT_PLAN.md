# DeadZone: The Last Escape - Project Plan

## Goal

Build one complete, offline, single-player third-person zombie survival level for Android in the existing Unity project at `C:\Users\Laptop Gala\Desktop\DeadZone`. The player must collect five supply boxes and reach the evacuation gate within 180 seconds. Target stable 30 FPS on mid-range Android devices; verify performance on hardware before making a performance claim.

## Constraints

- Unity 6000.7.0f1, C#, URP and landscape orientation.
- Keep gameplay systems modular, Inspector-configurable and easy to explain.
- Prefer lecture techniques summarized in `COURSE_CONCEPTS.md`.
- Use lightweight geometry, limited zombies, simple colliders and modest lighting.
- Preserve all approved phase work. Phases 1-5 are approved and complete. Phase 6 is implemented and awaiting review; do not begin Phase 7 before approval.

## Ten-phase roadmap

1. **Project setup** - inspect pipeline, scenes, packages, Android toolchain and course requirements; add folders and planning notes; configure Android and verify compilation and Editor automation.
2. **Abandoned town environment** - build a compact blockout with roads, buildings, walls, obstacles, supply locations, spawn points and gate.
3. **Player controller, mobile controls and camera** - separate input reading from CharacterController movement; add camera-relative movement, Cinemachine, keyboard/mouse support and touch controls.
4. **Zombie AI** - add NavMesh chasing, detection, attacks, cooldowns and capped prefab spawning.
5. **Survival mechanics and missions** - add health, medical kits, supplies, score, timer, gate unlock and win/loss conditions.
6. **UI and game flow** - add responsive main menu, gameplay HUD, pause and result screens.
7. **Graphics, animations and audio** - add licensed audio, materials, animations and low-cost visual polish.
8. **Version 1 testing and Android APK** - test gameplay, optimize and build an APK; verify performance on an Android device.
9. **Advanced features** - add shooting, reloading, melee, crouching, enemy health, inventory and zombie patrol after Version 1 is complete.
10. **Final testing, Android APK, documentation and viva preparation** - complete final verification, produce the release APK and prepare the academic handoff.

## Phase 1 result

Complete. Android is active in the Editor, Phase 1 automation passed, and Android modules, packages and mobile input/orientation settings were verified. Startup warnings about the Android native extension and optional render-service package are recorded in `DEVELOPMENT_PROGRESS.md`.

## Phase 2 result

Complete. `Assets/Deadzone/Scenes/DeadzoneTown.unity` contains the generated 120 m by 120 m town and is enabled in the global build scene list alongside the preserved SampleScene. The scene has 12 buildings from four reusable prefabs, road and sidewalk routes, props, bounds, an evacuation gate, gameplay markers, lighting and a baked physics-collider NavMesh. Unity Editor automation generated the scene and reported 857 NavMesh triangles with all 16 player, supply, medical, zombie and escape marker locations reachable.

## Phase 3 result

Complete. The user confirmed all eight Unity Editor manual tests passed: directional walking, sprint, jump and landing, camera rotation, building collision, virtual joystick, mobile jump and mobile sprint. Physical Android multi-touch and device performance remain pending. No animation clips were present, so the player prefab uses procedural limb motion and leaves Animator integration optional.

## Current decisions

- Use Cinemachine 6.7.0, bundled and resolved by Unity 6000.7.0f1, and AI Navigation 2.0.17 for Unity 6000.7 compatibility.
- Enable both legacy and new Input System APIs: course examples use `Input.GetAxis`, while mobile UI uses Unity pointer events.
- Restrict orientation to landscape.
- Keep the Android Mobile quality level lightweight: hard shadows, 25-unit shadow distance, one cascade, 2x MSAA, VSync off and 0.8 URP render scale. Device performance is not yet measured.

## Phase 4 result

Validated in Unity Editor. The `Zombie.prefab` uses a separate stylized model hierarchy, shared materials, CapsuleCollider, NavMeshAgent, Zombie tag/layer and procedural idle/movement/attack motion. `DeadzoneTown` has a configured SpawnManager using six existing markers, initial count 3 and active cap 6. All 15 Editor Play Mode checks passed. The player-and-zombie capture is `Assets/Deadzone/Screenshots/Phase4_Player_Zombies.png`.

## Phase 5 result

Implemented and validated in Unity Editor. `DeadzoneTown` now has player health, one-use medical kits, five supply pickups with score, a 180-second mission timer, pause/resume, an evacuation gate locked until all supplies are collected, and victory/defeat/restart flow. The temporary HUD displays health, supplies, score, timer and objective. The complete automated Play Mode suite logged `PHASE5_PLAYMODE_OK allChecks=True`; Console showed 0 errors and 0 warnings after recompilation. See `DEVELOPMENT_PROGRESS.md` for individual checks and screenshots. Physical Android multi-touch and device performance remain pending.

## Phase 6 result

Implemented the main menu, touch-friendly gameplay HUD, pause/settings/how-to panels and mission victory/defeat screens. Music, SFX and camera-sensitivity preferences are stored locally; audio playback remains for Phase 7. The last completed Phase 6 Editor run passed 19 checks. It failed `settingsPersistAndCameraSensitivityApplies`, `playerMovementRegression` and `timerDefeatReason`; the timer remained at 0.20 seconds. Follow-up fixes reapply sensitivity after a scene loads and change the movement smoke input to the Phase 3 runner's clear direction, but Unity was closed before these changes could be retested. Phase 5's timer-expiry test previously passed. The latest Console view showed assertion errors and no C# compiler errors. No Phase 3-5 regression reruns were completed in this session. Android hardware, multi-touch, performance and alternate device resolutions remain unverified.
