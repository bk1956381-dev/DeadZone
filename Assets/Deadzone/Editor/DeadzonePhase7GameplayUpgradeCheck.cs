using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>Reports concrete Play Mode checks for the Phase 7 minimap and zombie balance.</summary>
public static class DeadzonePhase7GameplayUpgradeCheck
{
    [MenuItem("DeadZone/Phase 7/Run Gameplay Upgrade Checks (Play Mode)")]
    public static void RunChecks()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogError("Enter Play Mode in DeadzoneTown, then run DeadZone > Phase 7 > Run Gameplay Upgrade Checks (Play Mode).");
            return;
        }

        var failures = new List<string>();
        var player = Object.FindAnyObjectByType<PlayerHealth>();
        var manager = GameManager.Instance;
        var spawner = Object.FindAnyObjectByType<SpawnManager>();
        var gate = Object.FindAnyObjectByType<EscapeGate>();
        var minimap = Object.FindAnyObjectByType<MinimapController>();
        var supplies = Object.FindObjectsByType<SupplyCollectible>(FindObjectsInactive.Include);
        var medicalKits = Object.FindObjectsByType<MedicalKit>(FindObjectsInactive.Include);
        Check(failures, SceneManager.GetActiveScene().name == "DeadzoneTown", "playableTownScene");
        Check(failures, player != null && player.gameObject.activeInHierarchy, "playerAndHealthActive");
        Check(failures, manager != null && manager.State == GameState.Playing, "missionManagerPlaying");
        Check(failures, minimap != null && minimap.IsReady, "minimapCreatedAndReady");
        Check(failures, supplies.Length == 5, "fiveSupplyPickups", "count=" + supplies.Length);
        Check(failures, medicalKits.Length == 3, "threeMedicalPickups", "count=" + medicalKits.Length);
        Check(failures, gate != null && gate.IsLocked, "gateInitiallyLocked");
        Check(failures, spawner != null && spawner.InitialZombieCount == 5 && spawner.MaximumActiveZombies == 10,
            "spawnBalanceConfigured", "initial=" + (spawner != null ? spawner.InitialZombieCount : -1) + " maximum=" + (spawner != null ? spawner.MaximumActiveZombies : -1));
        Check(failures, spawner != null && spawner.ActiveCount == 5, "fiveInitialZombiesSpawned", "active=" + (spawner != null ? spawner.ActiveCount : -1));

        var validSpawnPoints = 0;
        if (spawner != null && spawner.SpawnPoints != null)
            foreach (var point in spawner.SpawnPoints)
                if (point != null && NavMesh.SamplePosition(point.position, out _, 2f, NavMesh.AllAreas)) validSpawnPoints++;
        Check(failures, spawner != null && spawner.SpawnPoints != null && validSpawnPoints == spawner.SpawnPoints.Length,
            "allSpawnPointsOnNavMesh", "valid=" + validSpawnPoints + " total=" + (spawner != null && spawner.SpawnPoints != null ? spawner.SpawnPoints.Length : 0));

        var markedSupplies = 0;
        foreach (var supply in supplies)
            if (supply != null && supply.GetComponent<MissionWorldMarker>() != null) markedSupplies++;
        var markedKits = 0;
        foreach (var kit in medicalKits)
            if (kit != null && kit.GetComponent<MissionWorldMarker>() != null) markedKits++;
        Check(failures, markedSupplies == supplies.Length, "allSuppliesHaveWorldDirections", "marked=" + markedSupplies);
        Check(failures, markedKits == medicalKits.Length, "allMedicalKitsHaveWorldDirections", "marked=" + markedKits);
        Check(failures, gate != null && gate.GetComponent<MissionWorldMarker>() != null, "exitHasWorldDirectionMarker");

        var result = failures.Count == 0 ? "OK" : "FAIL";
        Debug.Log("PHASE7_GAMEPLAY_UPGRADE_CHECK_" + result + " passed=" + (13 - failures.Count) + "/13 failures=[" + string.Join(";", failures) + "]");
    }

    [MenuItem("DeadZone/Phase 7/Capture Gameplay Upgrade Screenshot (Play Mode)")]
    public static void CaptureScreenshot()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogError("Enter Play Mode in DeadzoneTown before capturing the gameplay upgrade screenshot.");
            return;
        }
        var path = "Assets/Deadzone/Screenshots/Phase7_Gameplay_Upgrade.png";
        ScreenCapture.CaptureScreenshot(path);
        Debug.Log("PHASE7_GAMEPLAY_SCREENSHOT_REQUESTED path=" + path + " (Unity saves after the next rendered frame).");
    }

    private static void Check(List<string> failures, bool passed, string name, string detail = "")
    {
        if (passed) Debug.Log("PHASE7_GAMEPLAY_CHECK_OK " + name + (string.IsNullOrEmpty(detail) ? "" : " " + detail));
        else
        {
            failures.Add(name + (string.IsNullOrEmpty(detail) ? "" : ":" + detail));
            Debug.LogError("PHASE7_GAMEPLAY_CHECK_FAIL " + name + (string.IsNullOrEmpty(detail) ? "" : " " + detail));
        }
    }
}
