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

Phase 6 uses Unity Canvas, CanvasScaler, RectTransform anchors and safe-area layout for landscape HUD and menus. Buttons and sliders use Unity UI events; settings are stored locally with PlayerPrefs and applied through a small settings manager. SceneManager handles menu, gameplay and replay transitions. The pause menu freezes gameplay with `Time.timeScale` and restores it on resume or scene changes. GameManager events update mission and result UI. Music and SFX preference sliders are stored, but audio playback is not connected yet. Lectures 7-12 were not supplied, so no course content for them is assumed.
