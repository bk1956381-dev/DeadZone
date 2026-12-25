using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Unity.Scripting.LifecycleManagement;

/// <summary>Runs deterministic checks against Phase 5 scene components in Play Mode.</summary>
[NoAutoStaticsCleanup]
public static class DeadzonePhase5PlayModeCheck
{
    private static GameManager manager;
    private static PlayerHealth health;
    private static PlayerController player;
    private static PlayerInput playerInput;
    private static SpawnManager spawner;
    private static EscapeGate gate;
    private static ZombieController testZombie;
    private static MedicalKit firstMedicalKit;
    private static MedicalKit fullHealthMedicalKit;
    private static SupplyCollectible firstSupply;
    private static double startedAt;
    private static float healthAtFirstAttack;
    private static float timerAtEnd;
    private static int phase;
    private static bool failed;

    [MenuItem("DeadZone/Phase 5/Run Survival Mission Play Mode Checks")]
    public static void Run()
    {
        if (!EditorApplication.isPlaying) throw new System.InvalidOperationException("Enter Play Mode before running Phase 5 checks.");
        manager = GameManager.Instance;
        player = Object.FindAnyObjectByType<PlayerController>();
        playerInput = Object.FindAnyObjectByType<PlayerInput>();
        health = Object.FindAnyObjectByType<PlayerHealth>();
        spawner = Object.FindAnyObjectByType<SpawnManager>();
        gate = Object.FindAnyObjectByType<EscapeGate>();
        if (manager == null || player == null || playerInput == null || health == null || spawner == null || gate == null)
            throw new System.InvalidOperationException("One or more Phase 5 scene references are missing.");

        manager.ResetForEditorTest();
        playerInput.SetAutomationInput(Vector2.zero, false, false);
        spawner.SetSpawningEnabled(false);
        foreach (var zombie in Object.FindObjectsByType<ZombieController>()) zombie.SetCombatEnabled(false);
        testZombie = Object.FindAnyObjectByType<ZombieController>();
        failed = false;
        phase = 0;
        Advance(0);
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Debug.Log("PHASE5_TEST_BEGIN");
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying) { Finish(false, "Play Mode ended before checks completed."); return; }
        // Scene reload briefly destroys the previous references; wait for sceneLoaded to rebind them.
        if (phase == 9) return;
        if (manager == null || health == null || player == null) { Finish(false, "Phase 5 scene objects were unloaded unexpectedly."); return; }

        if (phase == 0 && Elapsed() >= 0.35)
        {
            Check(manager.State == GameState.Playing && health.CurrentHealth == 100, "initialPlayerState", "state=" + manager.State + " health=" + health.CurrentHealth);
            Check(manager.RequiredSupplies == 5 && manager.SuppliesCollected == 0 && manager.Score == 0, "initialMissionValues", "required=" + manager.RequiredSupplies + " supplies=" + manager.SuppliesCollected + " score=" + manager.Score);
            Check(manager.RemainingTime < manager.MissionDuration && manager.RemainingTime > 0f, "timerCountsDown", "remaining=" + manager.RemainingTime.ToString("F1"));
            Check(gate.IsLocked && !gate.TryEscapeForEditorTest(), "gateLockedBeforeSupplies", "state=" + manager.State);
            Capture("Phase5_Gameplay_HUD.png");
            manager.PauseGame();
            timerAtEnd = manager.RemainingTime;
            Advance(1);
        }
        else if (phase == 1 && Elapsed() >= 0.25)
        {
            Check(manager.State == GameState.Paused && Mathf.Approximately(manager.RemainingTime, timerAtEnd), "pauseFreezesTimer", "remaining=" + manager.RemainingTime.ToString("F2"));
            Check(GameplayHUD.FormatTime(180f) == "03:00", "timerUsesMmSs", "formatted=" + GameplayHUD.FormatTime(180f));
            manager.ResumeGame();
            var warped = TryWarpZombieNearPlayer(1.05f);
            Check(warped, "zombieAttackTestPosition", "sampledNavMeshNearPlayer=" + warped);
            if (testZombie != null) testZombie.SetCombatEnabled(true);
            Advance(2);
        }
        else if (phase == 2 && Elapsed() >= 0.35)
        {
            Check(health.CurrentHealth == 90, "zombieAttackDamagesPlayer", "health=" + health.CurrentHealth + " expected=90");
            healthAtFirstAttack = health.CurrentHealth;
            Advance(3);
        }
        else if (phase == 3 && Elapsed() >= 0.45)
        {
            Check(health.CurrentHealth == healthAtFirstAttack, "zombieCooldownPreventsRepeat", "health=" + health.CurrentHealth);
            Advance(4);
        }
        else if (phase == 4 && Elapsed() >= 1.05)
        {
            Check(health.CurrentHealth < healthAtFirstAttack, "zombieAttacksAgainAfterCooldown", "health=" + health.CurrentHealth);
            foreach (var zombie in Object.FindObjectsByType<ZombieController>()) zombie.SetCombatEnabled(false);
            health.SetHealthForEditorTest(50);
            firstMedicalKit = FindNamed<MedicalKit>("MedicalKit_01");
            fullHealthMedicalKit = FindNamed<MedicalKit>("MedicalKit_02");
            Check(firstMedicalKit != null && fullHealthMedicalKit != null, "medicalKitPlacements", "foundTwoKits=" + (firstMedicalKit != null && fullHealthMedicalKit != null));
            if (firstMedicalKit != null) TeleportPlayer(firstMedicalKit.transform.position);
            Capture("Phase5_MedicalKit.png");
            Advance(5);
        }
        else if (phase == 5 && Elapsed() >= 0.3)
        {
            Check(health.CurrentHealth == 75 && firstMedicalKit == null, "medicalKitRestores25AndConsumesOnce", "health=" + health.CurrentHealth + " consumed=" + (firstMedicalKit == null));
            health.SetHealthForEditorTest(health.MaximumHealth);
            if (fullHealthMedicalKit != null) TeleportPlayer(fullHealthMedicalKit.transform.position);
            Advance(6);
        }
        else if (phase == 6 && Elapsed() >= 0.3)
        {
            Check(fullHealthMedicalKit != null && !fullHealthMedicalKit.IsConsumed, "fullHealthKitStaysAvailable", "available=" + (fullHealthMedicalKit != null));
            firstSupply = FindNamed<SupplyCollectible>("SupplyCrate_01");
            Check(firstSupply != null, "supplyPlacements", "firstSupplyFound=" + (firstSupply != null));
            if (firstSupply != null) TeleportPlayer(firstSupply.transform.position);
            Capture("Phase5_Supply_Crate.png");
            Advance(7);
        }
        else if (phase == 7 && Elapsed() >= 0.3)
        {
            Check(manager.SuppliesCollected == 1 && manager.Score == 100 && firstSupply == null, "supplyTriggerAndScore", "supplies=" + manager.SuppliesCollected + " score=" + manager.Score);
            var supplies = Object.FindObjectsByType<SupplyCollectible>();
            var collected = 0;
            foreach (var supply in supplies) if (supply.CollectForEditorTest()) collected++;
            Check(collected == 4 && manager.SuppliesCollected == 5 && manager.Score == 500, "allSuppliesCountOnceAndScore", "extraCollected=" + collected + " supplies=" + manager.SuppliesCollected + " score=" + manager.Score);
            Check(!gate.IsLocked, "gateUnlocksAfterFiveSupplies", "locked=" + gate.IsLocked);
            TeleportPlayer(gate.transform.position);
            Capture("Phase5_Evacuation_Gate.png");
            var escaped = manager.State == GameState.Victory || gate.TryEscapeForEditorTest();
            Check(escaped && manager.State == GameState.Victory, "unlockedGateWins", "state=" + manager.State);
            timerAtEnd = manager.RemainingTime;
            Advance(8);
        }
        else if (phase == 8 && Elapsed() >= 0.3)
        {
            Check(Mathf.Approximately(manager.RemainingTime, timerAtEnd), "timerStopsAtEnding", "remaining=" + manager.RemainingTime.ToString("F2"));
            SceneManager.sceneLoaded -= OnRestarted;
            SceneManager.sceneLoaded += OnRestarted;
            phase = 9;
            manager.RestartScene();
        }
        else if (phase == 10 && Elapsed() >= 0.35)
        {
            Check(manager.State == GameState.Playing && health.CurrentHealth == 100 && manager.SuppliesCollected == 0 && manager.Score == 0 && gate.IsLocked && manager.RemainingTime > manager.MissionDuration - 1f, "restartResetsMission", "health=" + health.CurrentHealth + " supplies=" + manager.SuppliesCollected + " score=" + manager.Score + " timer=" + manager.RemainingTime.ToString("F1"));
            manager.SetTimerForEditorTest(0.12f);
            Advance(11);
        }
        else if (phase == 11 && Elapsed() >= 0.3)
        {
            Check(manager.State == GameState.Defeat && Mathf.Approximately(Time.timeScale, 1f), "timerExpiryDefeat", "state=" + manager.State + " timeScale=" + Time.timeScale);
            manager.ResetForEditorTest();
            health.TakeDamage(1000, null);
            Check(health.CurrentHealth == 0 && manager.State == GameState.Defeat, "zeroHealthDefeatAndClamp", "health=" + health.CurrentHealth + " state=" + manager.State);
            Finish(!failed, string.Empty);
        }
    }

    private static void OnRestarted(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= OnRestarted;
        EditorApplication.delayCall += RebindAfterRestart;
    }

    private static void RebindAfterRestart()
    {
        manager = GameManager.Instance;
        health = Object.FindAnyObjectByType<PlayerHealth>();
        gate = Object.FindAnyObjectByType<EscapeGate>();
        player = Object.FindAnyObjectByType<PlayerController>();
        playerInput = Object.FindAnyObjectByType<PlayerInput>();
        spawner = Object.FindAnyObjectByType<SpawnManager>();
        if (manager == null || health == null || gate == null || player == null || playerInput == null || spawner == null)
        {
            Finish(false, "Restarted scene was missing Phase 5 references.");
            return;
        }
        playerInput.SetAutomationInput(Vector2.zero, false, false);
        spawner.SetSpawningEnabled(false);
        foreach (var zombie in Object.FindObjectsByType<ZombieController>()) zombie.SetCombatEnabled(false);
        Advance(10);
    }

    private static bool TryWarpZombieNearPlayer(float distance)
    {
        if (testZombie == null) return false;
        var directions = new[] { player.transform.forward, player.transform.right, -player.transform.forward, -player.transform.right };
        foreach (var originalDirection in directions)
        {
            var direction = originalDirection;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f) continue;
            var desired = player.transform.position + direction.normalized * distance;
            if (!NavMesh.SamplePosition(desired, out var hit, 2f, NavMesh.AllAreas)) continue;
            var agent = testZombie.GetComponent<NavMeshAgent>();
            agent.isStopped = true;
            agent.ResetPath();
            return agent.Warp(hit.position);
        }
        return false;
    }

    private static void TeleportPlayer(Vector3 position)
    {
        var character = player.GetComponent<CharacterController>();
        character.enabled = false;
        player.transform.position = position;
        character.enabled = true;
        Physics.SyncTransforms();
    }

    private static T FindNamed<T>(string objectName) where T : Component
    {
        foreach (var component in Object.FindObjectsByType<T>())
            if (component.name == objectName) return component;
        return null;
    }

    private static void Capture(string fileName)
    {
        var path = "Assets/Deadzone/Screenshots/" + fileName;
        ScreenCapture.CaptureScreenshot(path);
        Debug.Log("PHASE5_SCREENSHOT_REQUESTED path=" + path);
    }

    private static void Advance(int nextPhase)
    {
        phase = nextPhase;
        startedAt = EditorApplication.timeSinceStartup;
    }

    private static double Elapsed() => EditorApplication.timeSinceStartup - startedAt;

    private static void Check(bool passed, string name, string details)
    {
        if (passed) Debug.Log("PHASE5_TEST_OK " + name + " " + details);
        else { failed = true; Debug.LogError("PHASE5_TEST_FAIL " + name + " " + details); }
    }

    private static void Finish(bool passed, string reason)
    {
        EditorApplication.update -= Tick;
        SceneManager.sceneLoaded -= OnRestarted;
        if (playerInput != null) playerInput.ClearAutomationInput();
        if (spawner != null) spawner.SetSpawningEnabled(true);
        if (!string.IsNullOrEmpty(reason)) Debug.LogError("PHASE5_TEST_ABORT " + reason);
        Debug.Log((passed ? "PHASE5_PLAYMODE_OK" : "PHASE5_PLAYMODE_FAILED") + " allChecks=" + passed);
        EditorApplication.isPlaying = false;
        manager = null;
        health = null;
        player = null;
        playerInput = null;
        spawner = null;
        gate = null;
        testZombie = null;
    }
}
