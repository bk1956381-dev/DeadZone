# Course Concepts for DeadZone

## Source coverage

The supplied `Lecture 1-6.docx` covers Lectures 1–6. `Lecture_Game_Functionalities.docx` and `Lecture_Game_Functionalities - Copy.docx` have identical SHA-256 hashes and contain the same summary of Lectures 1–6 and 13–18. The summary states that Lectures 7–12 were not supplied. The three attachments therefore do not cover Lectures 1–18 in full.

## Core techniques to prioritize

- **Unity workflow:** scenes, GameObjects and components, Inspector configuration, folders, prefabs, materials, lighting, Play Mode and Console debugging.
- **C# scripts:** `MonoBehaviour`, matching class and file names, lifecycle methods (`Awake`, `Start`, `Update`, `LateUpdate`, `OnEnable`, `OnDisable`), serialized Inspector references and null checks.
- **Movement:** separate input reading from player movement; use `CharacterController.Move`, camera-relative direction, smooth rotation, gravity and `Time.deltaTime`.
- **Camera:** use Cinemachine for third-person follow/orbit; keep input enablement in a separate camera/input layer.
- **Animation:** Animator Controller, Idle/Locomotion states and a speed-driven Blend Tree when suitable clips are available.
- **Enemy behavior:** use `Vector3.Distance` for detection and `NavMeshAgent.SetDestination` for pursuit; expose ranges and cooldowns in the Inspector.
- **Spawning and timing:** use prefabs, `Instantiate`, `Random.Range`, delta-time timers and simple coroutines for delayed actions.
- **Collection and game state:** use trigger callbacks for pickups, a small stats component for health, and clear state transitions for mission outcomes.
- **Audio:** use Audio Sources and a small manager for looping music and one-shot effects.

## Concepts to explain if used

The supplied summaries describe UI as mentioned but not built, and do not teach a complete mobile touch-control system, game-state architecture, Android build configuration, or a full mission/score loop. These will need simple explanations in project documentation and viva notes. Prefer basic Unity components and C# events only where they make the code clearer.

## Input compatibility note

The project already includes `com.unity.inputsystem`. The project is configured to enable both input backends so lecture examples using `Input.GetAxis` remain available alongside touch/UI input. Keep input reading separate from movement logic.

## Phase 6 UI and flow

Phase 6 uses Unity Canvas, CanvasScaler, RectTransform anchors and safe-area layout for landscape HUD and menus. Buttons and sliders use Unity UI events; settings are stored locally with PlayerPrefs and applied through a small settings manager. SceneManager handles menu, gameplay and replay transitions. The pause menu freezes gameplay with `Time.timeScale` and restores it on resume or scene changes. GameManager events update mission and result UI. Music and SFX sliders are stored and now route volume values to the Phase 7 AudioManager; imported audio clips are still pending. Lectures 7-12 were not supplied, so no course content for them is assumed.

## Phase 7 audio and asset concepts (implementation in progress)

- `AudioManager` is a beginner-friendly singleton pattern using `DontDestroyOnLoad` and scene-loaded events to select optional menu or gameplay clips. It owns separate AudioSources for music, town ambience and effects. Clip references remain empty until licensed audio is imported, so audio playback is not yet verified.
- Existing Music and SFX sliders persist their values with PlayerPrefs and now call AudioManager volume methods. Current health, supply, zombie, gate and result events call audio hooks; these remain silent when no clip is assigned.
- Existing reusable Prefabs and shared Materials remain the basis for town, player and zombie objects. The Phase 7 Editor builder is designed to create a bone-weighted skinned mesh, a Humanoid Avatar, Animator Controllers, a Speed Blend Tree and Idle/Walk/Run/Jump/Land/Death clips for the player, plus Idle/Chase/Attack clips for zombies. It compiles, but remains unexecuted, so these generated assets and runtime parameters are not yet present in the saved prefabs.
- The existing NavMeshSurface/NavMeshAgent, SceneManager scene transitions, PlayerPrefs persistence and gameplay events remain the course concepts used by the project. Lectures 7-12 were not supplied; no lecture content is inferred from the new feature list.
