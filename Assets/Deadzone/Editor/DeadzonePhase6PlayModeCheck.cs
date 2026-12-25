using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.Scripting.LifecycleManagement;

/// <summary>Runs the menu, mobile HUD, pause, settings and mission-result regression flow in Play Mode.</summary>
[NoAutoStaticsCleanup]
public static partial class DeadzonePhase6PlayModeCheck
{
    private static readonly List<string> checks = new List<string>();
    private static readonly List<string> failures = new List<string>();
    private static bool running;
    private static bool failed;
    private static int phase;
    private static double phaseStarted;
    private static MainMenuController menu;
    private static PauseMenuController pause;
    private static ResultsScreen results;
    private static GameManager manager;
    private static PlayerHealth health;
    private static PlayerInput playerInput;
    private static MobileInput mobileInput;

    [MenuItem("DeadZone/Phase 6/Run Mobile UI Play Mode Checks")]
    public static void Run()
    {
        if (!EditorApplication.isPlaying) { Debug.LogError("Enter Play Mode before running Phase 6 checks."); return; }
        if (SceneManager.GetActiveScene().name != "MainMenu") { Debug.LogError("Open MainMenu and enter Play Mode before running Phase 6 checks."); return; }
        if (running) return;
        EditorApplication.isPaused = false;
        running = true; failed = false; checks.Clear(); failures.Clear(); phase = 0;
        Time.timeScale = 1f;
        SceneManager.sceneLoaded += OnSceneLoaded;
        EditorApplication.update += Tick;
        Debug.Log("PHASE6_TEST_BEGIN");
    }

    private static void Tick()
    {
        if (!running) return;
        if (phase == 0)
        {
            menu = Object.FindAnyObjectByType<MainMenuController>();
            var mainPanel = GameObject.Find("Main Menu Panel");
            Check(SceneManager.GetActiveScene().name == "MainMenu" && menu != null && mainPanel != null && mainPanel.activeSelf, "mainMenuLoads", "scene=" + SceneManager.GetActiveScene().name);
            Capture("Phase6_MainMenu.png");
            menu.ShowHowToPlay();
            Check(GameObject.Find("Menu How To Panel") != null && GameObject.Find("Menu How To Panel").activeSelf, "howToOpens");
            Capture("Phase6_HowToPlay.png");
            menu.ShowSettings();
            var sliders = GameObject.Find("Menu Settings Panel").GetComponentsInChildren<Slider>(true);
            Check(sliders.Length == 3 && GameObject.Find("Menu Settings Panel").activeSelf, "settingsOpensAndHasThreeSliders", "sliders=" + sliders.Length);
            sliders[0].value = .43f; sliders[1].value = .62f; sliders[2].value = .16f;
            SettingsManager.Instance.Save();
            Check(Mathf.Abs(SettingsManager.Instance.MusicVolume - .43f) < .01f && Mathf.Abs(SettingsManager.Instance.SfxVolume - .62f) < .01f && Mathf.Abs(SettingsManager.Instance.CameraSensitivity - .16f) < .01f, "settingsValuesApplyAndSave");
            Capture("Phase6_Settings.png");
            menu.ShowMain();
            phase = 10;
            menu.Play();
            return;
        }
        if (phase == 11 && EditorApplication.timeSinceStartup - phaseStarted >= .35)
        {
            var elapsedSinceSceneLoad = (float)(EditorApplication.timeSinceStartup - phaseStarted);
            var expectedTimer = Mathf.Max(0f, manager.MissionDuration - elapsedSinceSceneLoad);
            Check(Mathf.Abs(manager.RemainingTime - expectedTimer) < .2f, "gameplayTimerStartsAtMissionDuration", "remaining=" + manager.RemainingTime.ToString("F2") + " expected=" + expectedTimer.ToString("F2") + " elapsed=" + elapsedSinceSceneLoad.ToString("F2"));
            var moved = playerInput != null && Vector3.Distance(playerStart, playerInput.transform.position) > .2f;
            if (playerInput != null) playerInput.SetAutomationInput(Vector2.zero, false, false);
            Check(moved, "playerMovementRegression", moved ? "moved=" + Vector3.Distance(playerStart, playerInput.transform.position).ToString("F2") : "no movement");
            var startTime = manager.RemainingTime;
            mobileInput.SetSprint(true);
            pause.Pause();
            Check(manager.State == GameState.Paused && Mathf.Approximately(Time.timeScale, 0f) && !mobileInput.SprintHeld, "pauseFreezesAndResetsHeldInput");
            Capture("Phase6_Pause.png");
            phase = 12; phaseStarted = EditorApplication.timeSinceStartup; savedTimer = startTime;
            return;
        }
        if (phase == 12 && EditorApplication.timeSinceStartup - phaseStarted >= .35)
        {
            Check(Mathf.Approximately(manager.RemainingTime, savedTimer), "pauseFreezesMissionTimer");
            pause.ShowSettings();
            var settingsPanel = GameObject.Find("Pause Settings Panel");
            Check(settingsPanel != null && settingsPanel.activeSelf, "pauseSettingsOpen");
            pause.ShowHowToPlay();
            var howPanel = GameObject.Find("Pause How To Panel");
            Check(howPanel != null && howPanel.activeSelf, "pauseHowToOpen");
            pause.ShowPause(); pause.Resume();
            Check(manager.State == GameState.Playing && Mathf.Approximately(Time.timeScale, 1f), "resumeRestoresGameplay");
            for (var i = 0; i < manager.RequiredSupplies; i++) manager.CollectSupply(100);
            var hudSupplies = GameObject.Find("Supply Counter").GetComponent<Text>().text;
            Check(manager.SuppliesCollected == manager.RequiredSupplies && manager.Score == manager.RequiredSupplies * 100 && hudSupplies.Contains("5 / 5"), "suppliesAndScoreUpdateImmediately", hudSupplies);
            Check(!GameObject.FindAnyObjectByType<EscapeGate>().IsLocked, "gateUnlocksAfterAllSupplies");
            manager.TryEscape();
            Check(manager.State == GameState.Victory && results != null && GameObject.Find("Mission Results").activeSelf && GameObject.Find("Results Details").GetComponent<Text>().text.Contains("FINAL SCORE"), "victoryResultsShowFinalStats");
            Capture("Phase6_Victory.png");
            phase = 20; results.Replay();
            return;
        }
        if (phase == 22 && manager != null && manager.State == GameState.Playing && manager.RemainingTime < manager.MissionDuration && EditorApplication.timeSinceStartup - phaseStarted >= .15)
        {
            manager.SetTimerForEditorTest(1.25f);
            Debug.Log("PHASE6_TIMER_TEST_BEGIN state=" + manager.State + " remaining=" + manager.RemainingTime.ToString("F2") + " timeScale=" + Time.timeScale + " editorPaused=" + EditorApplication.isPaused);
            phase = 21; phaseStarted = EditorApplication.timeSinceStartup; return;
        }
        if (phase == 22 && EditorApplication.timeSinceStartup - phaseStarted >= 2f)
        {
            Check(false, "timerRestartReady", "state=" + (manager != null ? manager.State.ToString() : "missing") + " remaining=" + (manager != null ? manager.RemainingTime.ToString("F2") : "missing") + " duration=" + (manager != null ? manager.MissionDuration.ToString("F2") : "missing"));
            phase = 21; phaseStarted = EditorApplication.timeSinceStartup; return;
        }
        if (phase == 31 && EditorApplication.timeSinceStartup - phaseStarted >= .15)
        {
            health.TakeDamage(1000);
            phase = 32; phaseStarted = EditorApplication.timeSinceStartup; return;
        }
        if (phase == 32 && EditorApplication.timeSinceStartup - phaseStarted >= .15)
        {
            var detailsObject = GameObject.Find("Results Details");
            var reason = detailsObject != null ? detailsObject.GetComponent<Text>().text : "missing result details";
            Check(manager.State == GameState.Defeat && manager.DefeatReason == "You were eliminated." && reason.Contains("You were eliminated."),
                "healthDefeatReason", "state=" + manager.State + " reason=" + manager.DefeatReason + " panelText=" + reason);
            phase = 40; results.MainMenu();
            return;
        }
        if (phase == 21 && (manager.State == GameState.Defeat || EditorApplication.timeSinceStartup - phaseStarted >= 2.5))
        {
            Check(manager.State == GameState.Defeat && manager.DefeatReason == "Time ran out." && manager.RemainingTime <= 0f,
                "timerDefeatReason", "state=" + manager.State + " reason=" + manager.DefeatReason + " remaining=" + manager.RemainingTime.ToString("F2") + " timeScale=" + Time.timeScale + " editorPaused=" + EditorApplication.isPaused + " waited=" + (EditorApplication.timeSinceStartup - phaseStarted).ToString("F2"));
            Capture("Phase6_Defeat.png");
            phase = 30; results.Replay();
            return;
        }
    }

    private static Vector3 playerStart;
    private static float savedTimer;

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!running) return;
        if (phase == 10 && scene.name == "DeadzoneTown")
        {
            manager = Object.FindAnyObjectByType<GameManager>(); health = Object.FindAnyObjectByType<PlayerHealth>();
            playerInput = Object.FindAnyObjectByType<PlayerInput>(); mobileInput = Object.FindAnyObjectByType<MobileInput>();
            pause = Object.FindAnyObjectByType<PauseMenuController>(); results = Object.FindAnyObjectByType<ResultsScreen>();
            var spawner = Object.FindAnyObjectByType<SpawnManager>();
            if (spawner != null) spawner.SetSpawningEnabled(false);
            foreach (var zombie in Object.FindObjectsByType<ZombieController>()) zombie.SetCombatEnabled(false);
            var camera = Object.FindAnyObjectByType<CameraController>();
            Check(manager != null && health != null && manager.State == GameState.Playing && health.CurrentHealth == 100 && manager.SuppliesCollected == 0 && manager.Score == 0, "playStartsCleanMission");
            Check(camera != null && Mathf.Abs(camera.Sensitivity - .16f) < .01f, "settingsPersistAndCameraSensitivityApplies");
            var mobileCanvas = GameObject.Find("Mobile Controls");
            var scaler = mobileCanvas != null ? mobileCanvas.GetComponent<CanvasScaler>() : null;
            Check(pause != null && results != null && mobileInput != null && scaler != null && scaler.referenceResolution == new Vector2(1920, 1080),
                "gameplayUiReferencesAndReferenceResolution", "pause=" + (pause != null) + " results=" + (results != null) + " mobileInput=" + (mobileInput != null) + " scaler=" + (scaler != null));
            if (manager == null || health == null || playerInput == null || pause == null || results == null || mobileInput == null)
            { Finish(); return; }
            Capture("Phase6_GameplayHUD.png");
            playerStart = playerInput.transform.position;
            playerInput.SetAutomationInput(Vector2.right, false, false);
            phase = 11; phaseStarted = EditorApplication.timeSinceStartup;
        }
        else if (phase == 20 && scene.name == "DeadzoneTown")
        {
            manager = Object.FindAnyObjectByType<GameManager>(); health = Object.FindAnyObjectByType<PlayerHealth>(); results = Object.FindAnyObjectByType<ResultsScreen>();
            Check(manager != null && manager.State == GameState.Playing && manager.SuppliesCollected == 0 && manager.Score == 0 && health.CurrentHealth == 100, "restartResetsMission");
            phase = 22; phaseStarted = EditorApplication.timeSinceStartup;
        }
        else if (phase == 30 && scene.name == "DeadzoneTown")
        {
            manager = Object.FindAnyObjectByType<GameManager>(); health = Object.FindAnyObjectByType<PlayerHealth>(); results = Object.FindAnyObjectByType<ResultsScreen>();
            phase = 31; phaseStarted = EditorApplication.timeSinceStartup;
        }
        else if (phase == 40 && scene.name == "MainMenu")
        {
            Check(SettingsManager.Instance != null && Mathf.Abs(SettingsManager.Instance.MusicVolume - .43f) < .01f && Mathf.Abs(SettingsManager.Instance.SfxVolume - .62f) < .01f, "settingsPersistAcrossScenes");
            menu = Object.FindAnyObjectByType<MainMenuController>();
            Check(menu != null && GameObject.Find("Main Menu Panel").activeSelf, "resultsReturnToMainMenu");
            Finish();
        }
    }

    private static void Capture(string fileName) => ScreenCapture.CaptureScreenshot("Assets/Deadzone/Screenshots/" + fileName);
    private static void Check(bool passed, string name, string detail = "")
    {
        if (passed) { checks.Add(name); Debug.Log("PHASE6_TEST_OK " + name + (string.IsNullOrEmpty(detail) ? "" : " " + detail)); }
        else { failed = true; failures.Add(name); Debug.LogError("PHASE6_TEST_FAIL " + name + (string.IsNullOrEmpty(detail) ? "" : " " + detail)); }
    }
    private static void Finish()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded; EditorApplication.update -= Tick; running = false; Time.timeScale = 1f;
        Debug.Log("PHASE6_PLAYMODE_" + (failed ? "FAIL" : "OK") + " checks=" + checks.Count + " allChecks=" + !failed + " names=" + string.Join(",", checks) + " failed=" + string.Join(",", failures));
    }
}
