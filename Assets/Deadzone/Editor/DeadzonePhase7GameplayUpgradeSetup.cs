using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>Idempotently adds mobile mission guidance and the Phase 7 zombie balance to the existing town.</summary>
public static class DeadzonePhase7GameplayUpgradeSetup
{
    private const string TownPath = "Assets/Deadzone/Scenes/DeadzoneTown.unity";

    [MenuItem("DeadZone/Phase 7/Build Gameplay Upgrade (Minimap and Zombie Balance)")]
    public static void BuildGameplayUpgrade()
    {
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("Stop Play Mode before saving the Phase 7 gameplay upgrade.");

        var townAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(TownPath);
        if (townAsset == null) throw new InvalidOperationException("DeadzoneTown scene is missing: " + TownPath);
        var scene = SceneManager.GetActiveScene().path == TownPath
            ? SceneManager.GetActiveScene()
            : EditorSceneManager.OpenScene(TownPath, OpenSceneMode.Single);

        // Reuse the established repair routine for the existing manager, pickups and scene references.
        DeadzoneGameplaySceneAudit.RepairAndAuditPlayableTown();

        var playerController = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
        var player = playerController != null ? playerController.transform : null;
        var spawner = UnityEngine.Object.FindAnyObjectByType<SpawnManager>();
        var gate = UnityEngine.Object.FindAnyObjectByType<EscapeGate>();
        var hud = UnityEngine.Object.FindAnyObjectByType<GameplayHUD>();
        if (player == null || spawner == null || gate == null || hud == null)
            throw new InvalidOperationException("The playable player, spawner, gate or HUD reference is missing.");

        var pointsRoot = GameObject.Find("GameplayPoints");
        var spawnPoints = FindNamedMarkers(pointsRoot, "ZombieSpawnPoint_");
        var supplyPoints = FindNamedMarkers(pointsRoot, "SupplyPoint_");
        var variations = spawner.ZombieVariations != null && spawner.ZombieVariations.Length > 0
            ? spawner.ZombieVariations
            : new[] { spawner.ZombiePrefab };
        spawner.ConfigureForPlayableStart(variations, player, spawnPoints);

        if (supplyPoints.Length > 1 && spawnPoints.Length > 3)
            PlaceMarkerNearObjective(spawnPoints[3], supplyPoints[1].position, player.position, spawnPoints, 9.25f, 6.5f);
        if (supplyPoints.Length > 3 && spawnPoints.Length > 4)
            PlaceMarkerNearObjective(spawnPoints[4], supplyPoints[3].position, player.position, spawnPoints, 9.25f, 6.5f);

        foreach (var supply in UnityEngine.Object.FindObjectsByType<SupplyCollectible>(FindObjectsInactive.Include))
            EnsureWorldMarker(supply.gameObject, MissionWorldMarker.MarkerKind.Supply);
        foreach (var kit in UnityEngine.Object.FindObjectsByType<MedicalKit>(FindObjectsInactive.Include))
            EnsureWorldMarker(kit.gameObject, MissionWorldMarker.MarkerKind.MedicalKit);
        EnsureWorldMarker(gate.gameObject, MissionWorldMarker.MarkerKind.Gate);

        var minimap = hud.GetComponent<MinimapController>();
        if (minimap == null) minimap = Undo.AddComponent<MinimapController>(hud.gameObject);
        minimap.Configure(player, gate, spawner);

        var stats = hud.transform.Find("Mission Stats") as RectTransform;
        if (stats != null) stats.anchoredPosition = new Vector2(-28f, -244f);

        // The marker-only change keeps every route on the current baked NavMesh.
        var navigation = UnityEngine.Object.FindAnyObjectByType<Unity.AI.Navigation.NavMeshSurface>();
        if (navigation == null) throw new InvalidOperationException("NavMeshSurface is missing; existing navigation was not modified.");
        var triangles = NavMesh.CalculateTriangulation().indices.Length / 3;
        if (triangles <= 0) throw new InvalidOperationException("The existing town NavMesh has no triangles.");
        var validMarkers = spawnPoints.Count(point => NavMesh.SamplePosition(point.position, out _, 2f, NavMesh.AllAreas));
        if (validMarkers != spawnPoints.Length)
            throw new InvalidOperationException("A zombie spawn marker is outside the baked NavMesh; markers were not saved.");

        EditorUtility.SetDirty(spawner);
        EditorUtility.SetDirty(minimap);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("PHASE7_GAMEPLAY_UPGRADE_OK minimap=2D-top-right playerFacing=true supplies=5 medicalKits=3 gate=locked-green-when-unlocked " +
            "worldMarkers=pickup-distance-and-gate-state initialZombies=" + spawner.InitialZombieCount +
            " maxZombies=" + spawner.MaximumActiveZombies + " spawnPoints=" + spawnPoints.Length +
            " navTriangles=" + triangles + " validNavPoints=" + validMarkers + " rebuiltNavMesh=false");
    }

    private static Transform[] FindNamedMarkers(GameObject root, string prefix)
    {
        if (root == null) return Array.Empty<Transform>();
        return root.GetComponentsInChildren<Transform>(true)
            .Where(item => item != root.transform && item.name.StartsWith(prefix, StringComparison.Ordinal))
            .OrderBy(item => item.name, StringComparer.Ordinal).ToArray();
    }

    private static void PlaceMarkerNearObjective(Transform marker, Vector3 objective, Vector3 player, Transform[] allSpawnPoints, float minimumPlayerDistance, float radius)
    {
        if (marker == null) return;
        var spacing = 5.5f;
        for (var i = 0; i < 24; i++)
        {
            var angle = i * 15f * Mathf.Deg2Rad;
            var desired = objective + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
            if (!NavMesh.SamplePosition(desired, out var hit, 2.5f, NavMesh.AllAreas)) continue;
            if (Vector3.Distance(hit.position, player) < minimumPlayerDistance) continue;
            var overlaps = false;
            foreach (var other in allSpawnPoints)
                if (other != null && other != marker && Vector3.Distance(hit.position, other.position) < spacing) { overlaps = true; break; }
            if (overlaps) continue;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(player, hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
            marker.position = hit.position;
            EditorUtility.SetDirty(marker);
            return;
        }
        Debug.LogWarning("PHASE7_OBJECTIVE_SPAWN_KEEP_EXISTING marker=" + marker.name + " reason=no-safe-connected-navmesh-position");
    }

    private static void EnsureWorldMarker(GameObject target, MissionWorldMarker.MarkerKind kind)
    {
        var marker = target.GetComponent<MissionWorldMarker>();
        if (marker == null) marker = Undo.AddComponent<MissionWorldMarker>(target);
        marker.Configure(kind, UnityEngine.Object.FindAnyObjectByType<PlayerHealth>()?.transform);
        EditorUtility.SetDirty(marker);
    }
}
