using UnityEditor;
using System.IO;
using UnityEngine;
using UnityEngine.AI;
using Unity.Scripting.LifecycleManagement;

/// <summary>Runs deterministic AI checks against the real Phase 4 components in Play Mode.</summary>
[NoAutoStaticsCleanup]
public static class DeadzonePhase4PlayModeCheck
{
    private const string TestRequestPath = "Library/Phase4Tests.request";
    private static SpawnManager manager;
    private static PlayerController player;
    private static PlayerInput playerInput;
    private static ZombieController testZombie;
    private static PlayerDamageDebugReceiver receiver;
    private static int phase;
    private static double startedAt;
    private static int damageBefore;
    private static int damageAtFirstHit;
    private static bool failed;

    static DeadzonePhase4PlayModeCheck()
    {
        EditorApplication.delayCall += RunRequestedChecks;
    }

    private static void RunRequestedChecks()
    {
        if (!File.Exists(TestRequestPath)) return;
        File.Delete(TestRequestPath);
        if (EditorApplication.isPlaying)
        {
            EditorApplication.delayCall += Run;
            return;
        }
        EditorApplication.playModeStateChanged -= StartChecksAfterPlayMode;
        EditorApplication.playModeStateChanged += StartChecksAfterPlayMode;
        EditorApplication.isPlaying = true;
    }

    private static void StartChecksAfterPlayMode(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode) return;
        EditorApplication.playModeStateChanged -= StartChecksAfterPlayMode;
        EditorApplication.delayCall += Run;
    }

    [MenuItem("DeadZone/Phase 4/Run Zombie AI Play Mode Checks")]
    public static void Run()
    {
        if (!EditorApplication.isPlaying) throw new System.InvalidOperationException("Enter Play Mode before running Phase 4 checks.");
        manager = Object.FindAnyObjectByType<SpawnManager>();
        var playerObject = GameObject.FindGameObjectWithTag("Player");
        if (manager == null || playerObject == null) throw new System.InvalidOperationException("SpawnManager or Player is missing in Play Mode.");
        player = playerObject.GetComponent<PlayerController>();
        playerInput = playerObject.GetComponent<PlayerInput>();
        receiver = playerObject.GetComponent<PlayerDamageDebugReceiver>();
        if (player == null || playerInput == null || receiver == null) throw new System.InvalidOperationException("Player AI test references are incomplete.");

        failed = false;
        phase = 0;
        playerInput.SetAutomationInput(Vector2.zero, false, false);
        manager.SetSpawningEnabled(false);
        startedAt = EditorApplication.timeSinceStartup;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Debug.Log("PHASE4_TEST_BEGIN");
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying || manager == null || player == null)
        {
            Finish(false, "Play Mode ended before checks completed.");
            return;
        }

        if (phase == 0 && Elapsed() >= 0.6)
        {
            Check(manager.ActiveCount == 5, "initialSpawn", "active=" + manager.ActiveCount + " expected=5");
            Check(manager.MaximumActiveZombies == 10 && manager.SpawnInterval > 0f, "spawnSettings", "maximum=" + manager.MaximumActiveZombies + " interval=" + manager.SpawnInterval.ToString("F1"));
            var allIdle = true;
            var allOnNavMesh = true;
            foreach (var zombieObject in manager.ActiveZombies)
            {
                if (zombieObject == null) continue;
                var controller = zombieObject.GetComponent<ZombieController>();
                var agent = zombieObject.GetComponent<NavMeshAgent>();
                allIdle &= controller != null && controller.State == ZombieState.Idle;
                allOnNavMesh &= agent != null && agent.isOnNavMesh;
                if (testZombie == null && controller != null) testZombie = controller;
            }
            Check(allIdle, "idleOutsideDetection", "allSpawnedZombiesIdle=" + allIdle);
            Check(allOnNavMesh, "validNavMeshSpawns", "allSpawnedAgentsOnNavMesh=" + allOnNavMesh);
            Check(TryWarpZombieNearPlayer(8f), "testPosition", "sampled chase position around player");
            Advance(1);
        }
        else if (phase == 1 && Elapsed() >= 0.55)
        {
            var chasing = testZombie != null && testZombie.State == ZombieState.Chasing;
            var hasPath = testZombie != null && testZombie.GetComponent<NavMeshAgent>().hasPath;
            Check(chasing, "detectionAndChase", "state=" + (testZombie != null ? testZombie.State.ToString() : "missing"));
            Check(hasPath, "navMeshDestination", "agentHasPath=" + hasPath);
            var markers = Object.FindObjectsByType<Transform>();
            Transform farMarker = null;
            foreach (var marker in markers) if (marker.name == "ZombieSpawnPoint_05") farMarker = marker;
            if (farMarker != null)
            {
                NavMesh.SamplePosition(farMarker.position, out var startHit, 3f, NavMesh.AllAreas);
                NavMesh.SamplePosition(player.transform.position, out var targetHit, 3f, NavMesh.AllAreas);
                var path = new NavMeshPath();
                var pathComplete = NavMesh.CalculatePath(startHit.position, targetHit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
                Check(pathComplete && path.corners.Length >= 2, "townPathfinding", "pathComplete=" + pathComplete + " corners=" + path.corners.Length);
            }
            Check(TryWarpZombieNearPlayer(1.0f), "testAttackPosition", "sampled attack position around player");
            damageBefore = receiver.TotalDamageReceived;
            Advance(2);
        }
        else if (phase == 2 && Elapsed() >= 0.25)
        {
            Check(testZombie != null && testZombie.State == ZombieState.Attacking, "attackRange", "state=" + (testZombie != null ? testZombie.State.ToString() : "missing"));
            Check(receiver.TotalDamageReceived > damageBefore, "attackCallback", "damageEvents=" + (receiver.TotalDamageReceived - damageBefore));
            var screenshotPath = "Assets/Deadzone/Screenshots/Phase4_Player_Zombies.png";
            ScreenCapture.CaptureScreenshot(screenshotPath);
            Debug.Log("PHASE4_SCREENSHOT_REQUESTED path=" + screenshotPath);
            damageAtFirstHit = receiver.TotalDamageReceived;
            Advance(3);
        }
        else if (phase == 3 && Elapsed() >= 0.45)
        {
            Check(receiver.TotalDamageReceived == damageAtFirstHit, "attackCooldown", "noRepeatDuringCooldown=true");
            Advance(4);
        }
        else if (phase == 4 && Elapsed() >= 1.2)
        {
            Check(receiver.TotalDamageReceived > damageAtFirstHit, "attackRepeatsAfterCooldown", "totalDamage=" + receiver.TotalDamageReceived);
            TeleportPlayerToCenter();
            playerInput.SetAutomationInput(Vector2.zero, false, false);
            manager.SpawnInitialGroupForEditorTest();
            manager.SpawnInitialGroupForEditorTest();
            manager.SpawnInitialGroupForEditorTest();
            Check(manager.ActiveCount == 10, "maximumSpawnCount", "active=" + manager.ActiveCount + " maximum=" + manager.MaximumActiveZombies);
            var countAtCap = manager.ActiveCount;
            manager.SpawnInitialGroupForEditorTest();
            Check(manager.ActiveCount == countAtCap && manager.ActiveCount <= manager.MaximumActiveZombies, "spawnCapHolds", "before=" + countAtCap + " after=" + manager.ActiveCount);
            manager.SetSpawningEnabled(true);
            playerInput.ClearAutomationInput();
            Finish(!failed, "");
        }
    }

    private static bool TryWarpZombieNearPlayer(float distance)
    {
        if (testZombie == null) return false;
        var directions = new[] { player.transform.forward, player.transform.right, -player.transform.forward, -player.transform.right };
        foreach (var direction in directions)
        {
            var flatDirection = direction;
            flatDirection.y = 0f;
            if (flatDirection.sqrMagnitude < 0.01f) continue;
            var desired = player.transform.position + flatDirection.normalized * distance;
            if (!NavMesh.SamplePosition(desired, out var hit, 2f, NavMesh.AllAreas)) continue;
            var actualDistance = Vector3.Distance(hit.position, player.transform.position);
            if (distance > 2f && (actualDistance < 5f || actualDistance > 12f)) continue;
            if (distance <= 2f && actualDistance > testZombie.AttackRange) continue;
            var agent = testZombie.GetComponent<NavMeshAgent>();
            agent.isStopped = true;
            var moved = agent.Warp(hit.position);
            agent.ResetPath();
            return moved;
        }
        return false;
    }

    private static void TeleportPlayerToCenter()
    {
        if (!NavMesh.SamplePosition(Vector3.zero, out var hit, 8f, NavMesh.AllAreas)) return;
        var capsule = player.GetComponent<CharacterController>();
        capsule.enabled = false;
        player.transform.position = hit.position;
        capsule.enabled = true;
    }

    private static void Advance(int nextPhase)
    {
        phase = nextPhase;
        startedAt = EditorApplication.timeSinceStartup;
    }
    private static double Elapsed() => EditorApplication.timeSinceStartup - startedAt;
    private static void Check(bool passed, string name, string details)
    {
        if (passed) Debug.Log("PHASE4_TEST_OK " + name + " " + details);
        else { failed = true; Debug.LogError("PHASE4_TEST_FAIL " + name + " " + details); }
    }
    private static void Finish(bool passed, string reason)
    {
        EditorApplication.update -= Tick;
        if (manager != null) manager.SetSpawningEnabled(true);
        if (playerInput != null) playerInput.ClearAutomationInput();
        if (!string.IsNullOrEmpty(reason)) Debug.LogError("PHASE4_TEST_ABORT " + reason);
        Debug.Log((passed ? "PHASE4_PLAYMODE_OK" : "PHASE4_PLAYMODE_FAILED") + " allChecks=" + passed);
        manager = null;
        player = null;
        playerInput = null;
        testZombie = null;
        receiver = null;
    }
}
