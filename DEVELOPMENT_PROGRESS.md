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

### Scene contents

- Compact 120 m by 120 m blockout with intersecting main roads, two service roads, sidewalks, road markings, crosswalks, open walking lanes and multiple routes.
- 12 building instances: residential, corner shop and warehouse forms made from four reusable prefabs.
- Four abandoned vehicles, crates, barrels, barricades, trees, rubble, perimeter walls and a north evacuation gate.
- Hierarchy groups for environment, lighting, navigation and gameplay points.
- Named transforms: one player spawn, five supplies, three medical kits, six zombie spawns, one escape gate and three future ammo points.
- Lightweight shared URP materials and static environment geometry. The NavMeshSurface collects physics colliders and was baked with AI Navigation.

### Verification

- Unity menu automation `DeadZone > Phase 2 > Generate Abandoned Town` completed. Latest `Logs/Editor.log` markers report `PHASE2_TOWN_GENERATED dimensions=120x120 buildings=12 supplies=5 medical=3 zombieSpawns=6 navmesh=857` and `PHASE2_NAV_BAKED triangles=857 gameplayMarkersReachable=16 surface=PhysicsColliders`.
- All 16 player/supply/medical/zombie/escape marker locations passed `NavMesh.SamplePosition`; no unreachable-marker warning was recorded.
- The generated town scene was opened in the Editor and rendered in the Game view. The Editor view displays navigation/gizmo overlays, so the Game view is a blockout preview rather than a clean marketing capture.
- `DeadzoneTown.unity` is enabled in `ProjectSettings/EditorBuildSettings.asset` beside `SampleScene.unity`.
- The initial implementation emitted obsolete camera-property and static-lifecycle analyzer warnings. Those were removed in source and a fresh generation completed. The historical Editor log still contains earlier compile diagnostics from previous iterations; there were no current Phase 2 errors during the final successful generation.
- No APK or real-device frame-rate test was run. No external art assets were downloaded or purchased.

## Git checkpoints

- Local Git repository on `main` with a Unity-appropriate `.gitignore`.
- Phase 1 checkpoint: `928dd0e` (`Phase 1 project setup checkpoint`); later Phase 1 and AI Navigation compatibility checkpoints are in local history.
- Phase 2 checkpoint: `71a8bab` (`Complete Phase 2 abandoned town environment`), including the scene, generator, materials, prefabs, build scene entry and updated records.

## Phase boundary

Phase 2 is complete and ready for review. Phase 3 has not started. The next phase is player movement, camera and mobile controls after approval.