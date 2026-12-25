# DeadZone: The Last Escape - Project Plan

## Goal

Build one complete, offline, single-player third-person zombie survival level for Android in the existing Unity project at `C:\Users\Laptop Gala\Desktop\DeadZone`. The player must collect five supply boxes and reach the evacuation gate within 180 seconds. Target stable 30 FPS on mid-range Android devices; verify performance on hardware before making a performance claim.

## Constraints

- Unity 6000.7.0f1, C#, URP and landscape orientation.
- Keep gameplay systems modular, Inspector-configurable and easy to explain.
- Prefer lecture techniques summarized in `COURSE_CONCEPTS.md`.
- Use lightweight geometry, limited zombies, simple colliders and modest lighting.
- Preserve completed Phase 1 and Phase 2 assets. Phase 3 is approved and complete. Phase 4 is in progress; stop for review before Phase 5.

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

In progress. Runtime source has been added for a configurable NavMesh zombie controller, a capped spawn manager, procedural animation, and a debug-only player damage receiver. Editor automation source can generate the stylized Zombie prefab, add the spawn manager to the town scene and run Play Mode checks. The connected Unity Editor could not be operated reliably in this session, so these scripts have not been confirmed as imported or executed; prefab/scene changes, test outcomes and the requested screenshot remain unverified. Do not proceed to Phase 5 until Editor validation and review are complete.
