# DeadZone: The Last Escape - Project Plan

## Goal

Build one complete, offline, single-player third-person zombie survival level for Android in the existing Unity project at `C:\Users\Laptop Gala\Desktop\DeadZone`. The player must collect five supply boxes and reach the evacuation gate within 180 seconds. Target stable 30 FPS on mid-range Android devices; verify performance on hardware before making a performance claim.

## Constraints

- Unity 6000.7.0f1, C#, URP and landscape orientation.
- Keep gameplay systems modular, Inspector-configurable and easy to explain.
- Prefer lecture techniques summarized in `COURSE_CONCEPTS.md`.
- Use lightweight geometry, limited zombies, simple colliders and modest lighting.
- Preserve existing project content. Do not begin Phase 2 before Phase 1 is complete and reviewed.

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

## Phase 1 exit criteria

- Rendering, scene, package and input configuration are documented.
- Required packages resolve without errors.
- Android Build Support, SDK, NDK and OpenJDK paths are verified.
- Android is the active build target.
- Project compiles and Editor automation completes successfully.
- Project folders, docs and an initial Git checkpoint exist.
- Stop for review before Phase 2.

**Phase 1 result:** Complete. Android is active in the Editor, the Phase 1 automation success marker is recorded in `Logs/Editor.log`, and the platform/package/settings checks passed. Startup warnings still mention the missing Android native extension and optional Android render-service package; see `DEVELOPMENT_PROGRESS.md`. No APK or device performance claim is made here.

## Current decisions

- Use Cinemachine 6.7.0, bundled and resolved by Unity 6000.7.0f1, and AI Navigation 2.0.17 for Unity 6000.7 compatibility.
- Enable both legacy and new Input System APIs: course examples use `Input.GetAxis`, while mobile UI can use the Input System.
- Restrict orientation to landscape.
- Keep the Android Mobile quality level lightweight; final device performance remains unverified.
