using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Inspects and repairs serialized town gameplay wiring without entering Play Mode.</summary>
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class DeadzoneGameplaySceneAudit
{
    private const string TownPath = "Assets/Deadzone/Scenes/DeadzoneTown.unity";
    private const string ZombiePath = "Assets/Deadzone/Prefabs/Zombies/Zombie.prefab";
    private const string SupplyPath = "Assets/Deadzone/Prefabs/Gameplay/SupplyCollectible.prefab";
    private const string MedicalPath = "Assets/Deadzone/Prefabs/Gameplay/MedicalKit.prefab";
    private static readonly Dictionary<Light, LightShadows> SavedLightShadows = new Dictionary<Light, LightShadows>();
    private static readonly Dictionary<UniversalAdditionalCameraData, bool> SavedCameraPostProcessing = new Dictionary<UniversalAdditionalCameraData, bool>();
    private static bool shadowsAreTemporarilyOff;
    private static float? savedRenderScale;
    private static bool? savedLodCrossFade;

    static DeadzoneGameplaySceneAudit()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    [MenuItem("DeadZone/Phase 7/Dot Test/Toggle Camera Post Processing (Play Mode)")]
    public static void ToggleCameraPostProcessingForDotTest()
    {
        RequireDotTestPlayMode();
        var camera = GetActiveRenderCamera();
        var data = camera != null ? camera.GetComponent<UniversalAdditionalCameraData>() : null;
        if (camera == null)
        {
            Debug.LogWarning("PHASE7_DOT_TEST_POSTPROCESSING skipped reason=no-active-render-camera");
            return;
        }
        if (data == null)
        {
            Debug.LogWarning("PHASE7_DOT_TEST_POSTPROCESSING skipped reason=missing-UniversalAdditionalCameraData camera=" +
                camera.name + " tag=" + camera.tag + " allowHDR=" + camera.allowHDR +
                "; no component was added and no scene setting was changed. URP post-processing cannot be toggled per-camera by this diagnostic until the camera's existing URP data is available.");
            return;
        }
        if (!SavedCameraPostProcessing.ContainsKey(data)) SavedCameraPostProcessing[data] = data.renderPostProcessing;
        data.renderPostProcessing = !data.renderPostProcessing;
        Debug.Log("PHASE7_DOT_TEST_POSTPROCESSING enabled=" + data.renderPostProcessing + " camera=" + camera.name +
            " original=" + SavedCameraPostProcessing[data] + "; run again to toggle, or exit Play Mode to restore the original state.");
    }

    [MenuItem("DeadZone/Phase 7/Dot Test/Toggle Scene Light Shadows (Play Mode)")]
    public static void ToggleSceneLightShadowsForDotTest()
    {
        RequireDotTestPlayMode();
        var lights = FindAll<Light>().Where(light => light.isActiveAndEnabled && light.shadows != LightShadows.None).ToArray();
        if (!shadowsAreTemporarilyOff)
        {
            SavedLightShadows.Clear();
            foreach (var light in lights)
            {
                SavedLightShadows[light] = light.shadows;
                light.shadows = LightShadows.None;
            }
            shadowsAreTemporarilyOff = true;
            Debug.Log("PHASE7_DOT_TEST_SHADOWS enabled=False lightsChanged=" + SavedLightShadows.Count +
                "; compare the dots, then run this command again to restore the original states.");
            return;
        }
        foreach (var pair in SavedLightShadows)
            if (pair.Key != null) pair.Key.shadows = pair.Value;
        var restored = SavedLightShadows.Count;
        SavedLightShadows.Clear();
        shadowsAreTemporarilyOff = false;
        Debug.Log("PHASE7_DOT_TEST_SHADOWS restoredLights=" + restored);
    }

    [MenuItem("DeadZone/Phase 7/Dot Test/Toggle Render Scale (Play Mode)")]
    public static void ToggleRenderScaleForDotTest()
    {
        RequireDotTestPlayMode();
        var pipeline = GetActiveUrpAsset();
        if (pipeline == null)
        {
            Debug.LogWarning("PHASE7_DOT_TEST_RENDER_SCALE skipped reason=no-active-URP-asset qualityAsset=" +
                (QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline.name : "none") +
                " activeRP=" + (GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.name : "none"));
            return;
        }
        if (!savedRenderScale.HasValue) savedRenderScale = pipeline.renderScale;
        var original = savedRenderScale.Value;
        pipeline.renderScale = Mathf.Approximately(pipeline.renderScale, original) ? 1f : original;
        Debug.Log("PHASE7_DOT_TEST_RENDER_SCALE scale=" + pipeline.renderScale.ToString("F2") +
            " original=" + original.ToString("F2") + "; run again to switch back, then exit Play Mode to discard the temporary test.");
    }

    [MenuItem("DeadZone/Phase 7/Dot Test/Toggle LOD Crossfade (Play Mode)")]
    public static void ToggleLodCrossFadeForDotTest()
    {
        RequireDotTestPlayMode();
        if (!savedLodCrossFade.HasValue) savedLodCrossFade = QualitySettings.enableLODCrossFade;
        QualitySettings.enableLODCrossFade = !QualitySettings.enableLODCrossFade;
        Debug.Log("PHASE7_DOT_TEST_LOD_CROSSFADE enabled=" + QualitySettings.enableLODCrossFade +
            " original=" + savedLodCrossFade.Value + "; run again to toggle, or exit Play Mode to restore the original state.");
    }

    [MenuItem("DeadZone/Phase 7/Audit White Dot Sources (Play Mode)")]
    public static void AuditWhiteDotSources()
    {
        if (!EditorApplication.isPlaying)
            throw new InvalidOperationException("Enter Play Mode and show the white dots, then run this audit from the Console menu.");

        var particles = FindAll<ParticleSystem>();
        Debug.Log("PHASE7_DOT_AUDIT scene=" + SceneManager.GetActiveScene().path + " particleSystems=" + particles.Length);
        foreach (var particle in particles)
        {
            var emission = particle.emission;
            var shape = particle.shape;
            Debug.Log("PHASE7_DOT_PARTICLE name=" + particle.name + " active=" + particle.gameObject.activeInHierarchy +
                " playing=" + particle.isPlaying + " particles=" + particle.particleCount +
                " emission=" + emission.enabled + " shape=" + shape.shapeType + " position=" + particle.transform.position);
        }

        var visualEffects = new List<string>();
        foreach (var transform in FindAll<Transform>())
            foreach (var component in transform.GetComponents<Component>())
                if (component != null && component.GetType().Name.IndexOf("VisualEffect", StringComparison.OrdinalIgnoreCase) >= 0)
                    visualEffects.Add(transform.name + ":" + component.GetType().FullName);
        var renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include);
        var suspiciousMaterials = new List<string>();
        foreach (var renderer in renderers)
        {
            if (renderer == null || !renderer.gameObject.scene.IsValid()) continue;
            foreach (var material in renderer.sharedMaterials)
            {
                if (material == null || material.shader == null) continue;
                var description = renderer.name + "/" + material.name + "/" + material.shader.name;
                if (description.IndexOf("dot", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    description.IndexOf("snow", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    description.IndexOf("particle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    description.IndexOf("star", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    description.IndexOf("debug", StringComparison.OrdinalIgnoreCase) >= 0)
                    suspiciousMaterials.Add(description);
            }
        }
        var cameras = FindAll<Camera>();
        var renderCamera = GetActiveRenderCamera();
        Debug.Log("PHASE7_DOT_ACTIVE_RENDER_CAMERA name=" + (renderCamera != null ? renderCamera.name : "none") +
            " tag=" + (renderCamera != null ? renderCamera.tag : "n/a") +
            " cameraEnabled=" + (renderCamera != null && renderCamera.isActiveAndEnabled) +
            " cinemachineBrain=" + (renderCamera != null && renderCamera.GetComponent("CinemachineBrain") != null) +
            " hasUniversalAdditionalCameraData=" + (renderCamera != null && renderCamera.GetComponent<UniversalAdditionalCameraData>() != null));
        foreach (var camera in cameras)
        {
            var additionalData = camera.GetComponent<UniversalAdditionalCameraData>();
            Debug.Log("PHASE7_DOT_CAMERA name=" + camera.name + " active=" + camera.gameObject.activeInHierarchy +
                " enabled=" + camera.enabled + " clear=" + camera.clearFlags + " hdr=" + camera.allowHDR +
                " msaa=" + camera.allowMSAA + " postProcessing=" + (additionalData != null && additionalData.renderPostProcessing) +
                " cameraAA=" + (additionalData != null ? additionalData.antialiasing.ToString() : "no-URP-data") +
                " renderShadows=" + (additionalData != null && additionalData.renderShadows));
        }
        var pipeline = GetActiveUrpAsset();
        var qualityIndex = QualitySettings.GetQualityLevel();
        var qualityName = qualityIndex >= 0 && qualityIndex < QualitySettings.names.Length ? QualitySettings.names[qualityIndex] : "unknown";
        Debug.Log("PHASE7_DOT_PIPELINE quality=" + qualityName +
            " pipeline=" + (pipeline != null ? pipeline.name : "none") +
            " renderScale=" + (pipeline != null ? pipeline.renderScale.ToString("F2") : "n/a") +
            " msaa=" + (pipeline != null ? pipeline.msaaSampleCount.ToString() : "n/a") +
            " hdr=" + (pipeline != null && pipeline.supportsHDR) +
            " mainShadows=" + (pipeline != null && pipeline.supportsMainLightShadows) +
            " additionalShadows=" + (pipeline != null && pipeline.supportsAdditionalLightShadows) +
            " qualityAsset=" + (QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline.name : "none") +
            " activeRP=" + (GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.name : "none"));
        foreach (var volume in FindAll<Volume>())
        {
            var profile = volume.profile != null ? volume.profile : volume.sharedProfile;
            var overrides = new List<string>();
            if (profile != null)
                foreach (var component in profile.components)
                    overrides.Add(component.GetType().Name + "(active=" + component.active + ")");
            Debug.Log("PHASE7_DOT_VOLUME name=" + volume.name + " active=" + volume.gameObject.activeInHierarchy +
                " enabled=" + volume.enabled + " global=" + volume.isGlobal + " weight=" + volume.weight +
                " profile=" + (profile != null ? profile.name : "none") + " overrides=[" + string.Join(";", overrides) + "]");
        }
        foreach (var light in FindAll<Light>())
            if (light.isActiveAndEnabled)
                Debug.Log("PHASE7_DOT_LIGHT name=" + light.name + " type=" + light.type + " shadows=" + light.shadows +
                    " intensity=" + light.intensity.ToString("F2") + " range=" + light.range.ToString("F1") +
                    " cullingMask=" + light.cullingMask);
        foreach (var group in FindAll<LODGroup>())
            Debug.Log("PHASE7_DOT_LOD name=" + group.name + " enabled=" + group.enabled + " fade=" + group.fadeMode +
                " animateCrossFade=" + group.animateCrossFading + " size=" + group.size.ToString("F2"));
        foreach (var probe in FindAll<ReflectionProbe>())
            Debug.Log("PHASE7_DOT_REFLECTION_PROBE name=" + probe.name + " active=" + probe.gameObject.activeInHierarchy +
                " enabled=" + probe.enabled + " mode=" + probe.mode + " refresh=" + probe.refreshMode +
                " resolution=" + probe.resolution);
        var drawingScripts = new List<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets/Deadzone/Scripts" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var source = File.ReadAllText(path);
            if (source.Contains("Gizmos.Draw") || source.Contains("Debug.Draw") || source.Contains("Graphics.DrawMesh"))
                drawingScripts.Add(path);
        }
        var sceneView = SceneView.lastActiveSceneView;
        Debug.Log("PHASE7_DOT_RENDER_AUDIT visualEffects=" + visualEffects.Count + " suspiciousMaterials=" + suspiciousMaterials.Count +
            " rendererCount=" + renderers.Length + " sceneViewGizmos=" + (sceneView != null && sceneView.drawGizmos) +
            " suspectMaterialDetails=[" + string.Join(";", suspiciousMaterials) + "]" +
            " visualEffectDetails=[" + string.Join(";", visualEffects) + "]" +
            " runtimeDrawScripts=[" + string.Join(";", drawingScripts) + "]");
        Debug.Log("PHASE7_DOT_MANUAL_CHECK Gizmos and particle sources are not implicated by this audit. Compare the visible dots after each single reversible test: Dot Test/Toggle Camera Post Processing, then restore; Dot Test/Toggle Scene Light Shadows, then restore; Dot Test/Toggle Render Scale, then restore. Record the first setting that removes the dots. These changes are temporary to Play Mode. Do not disable or delete NavMesh data.");
    }

    private static void RequireDotTestPlayMode()
    {
        if (!EditorApplication.isPlaying)
            throw new InvalidOperationException("Enter Play Mode and show the dots before running this temporary rendering test.");
    }

    private static Camera GetActiveRenderCamera()
    {
        var main = Camera.main;
        if (main != null && main.isActiveAndEnabled) return main;

        var cameras = FindAll<Camera>().Where(camera => camera.isActiveAndEnabled).ToArray();
        var brainOutput = cameras.FirstOrDefault(camera => camera.GetComponent("CinemachineBrain") != null);
        if (brainOutput != null) return brainOutput;
        var taggedMain = cameras.FirstOrDefault(camera => camera.CompareTag("MainCamera"));
        return taggedMain ?? cameras.FirstOrDefault();
    }

    private static UniversalRenderPipelineAsset GetActiveUrpAsset()
    {
        return GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset ??
            QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.ExitingPlayMode) return;

        foreach (var pair in SavedCameraPostProcessing)
            if (pair.Key != null) pair.Key.renderPostProcessing = pair.Value;
        SavedCameraPostProcessing.Clear();

        foreach (var pair in SavedLightShadows)
            if (pair.Key != null) pair.Key.shadows = pair.Value;
        SavedLightShadows.Clear();
        shadowsAreTemporarilyOff = false;

        if (savedRenderScale.HasValue)
        {
            var pipeline = GetActiveUrpAsset();
            if (pipeline != null) pipeline.renderScale = savedRenderScale.Value;
            savedRenderScale = null;
        }
        if (savedLodCrossFade.HasValue)
        {
            QualitySettings.enableLODCrossFade = savedLodCrossFade.Value;
            savedLodCrossFade = null;
        }
    }

    [MenuItem("DeadZone/Phase 7/Audit Playable Town Scene")]
    public static void AuditPlayableTown()
    {
        OpenTown();
        Report(false);
    }

    [MenuItem("DeadZone/Phase 7/Repair and Audit Playable Town")]
    public static void RepairAndAuditPlayableTown()
    {
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("Stop Play Mode before repairing the saved town scene.");

        var scene = OpenTown();
        var variants = LoadAvailableZombieVariants();
        foreach (var prefab in variants)
            if (prefab.GetComponent<ZombieController>() == null || prefab.GetComponent<NavMeshAgent>() == null || prefab.GetComponentInChildren<Collider>(true) == null)
                throw new InvalidOperationException("Zombie prefab does not retain its AI, NavMeshAgent and collider: " + prefab.name);
        var playerController = FindRequired<PlayerController>("PlayerController");
        var player = playerController.transform;
        if (player.gameObject.tag != "Player") player.gameObject.tag = "Player";
        var playerHealth = player.GetComponent<PlayerHealth>();
        if (playerHealth == null) playerHealth = Undo.AddComponent<PlayerHealth>(player.gameObject);
        var playerInput = player.GetComponent<PlayerInput>();
        if (playerInput == null) throw new InvalidOperationException("PlayerInput is missing from the tagged player prefab instance.");
        player.gameObject.SetActive(true);

        var pointsRoot = GameObject.Find("GameplayPoints");
        if (pointsRoot == null)
        {
            pointsRoot = new GameObject("GameplayPoints");
            Undo.RegisterCreatedObjectUndo(pointsRoot, "Create GameplayPoints");
        }
        pointsRoot.SetActive(true);
        var spawnPoints = EnsureMarkers(pointsRoot.transform, "ZombieSpawnPoint_", 6, player.position, 9.75f);
        var supplyPoints = EnsureMarkers(pointsRoot.transform, "SupplyPoint_", 5, player.position, 6.5f);
        var medicalPoints = EnsureMarkers(pointsRoot.transform, "MedicalKitPoint_", 3, player.position, 12f);

        // Put three distinct spawn markers inside detection range and outside melee range.
        var closeSpawnCount = 0;
        for (var i = 0; i < Mathf.Min(3, spawnPoints.Length); i++)
            if (PlaceNearPlayer(spawnPoints[i], player, 9.75f, i * 120f, 8.75f, 5.5f)) closeSpawnCount++;
        PlaceNearPlayer(supplyPoints[0], player, 6.25f, 45f, 3.5f, 2f);
        PlaceNearPlayer(medicalPoints[0], player, 8.5f, 225f, 5f, 2f);

        EnsurePickupPrefabIndicator(SupplyPath, false);
        EnsurePickupPrefabIndicator(MedicalPath, true);
        EnsurePickups<SupplyCollectible>(SupplyPath, supplyPoints, "SupplyCrate_", .04f);
        EnsurePickups<MedicalKit>(MedicalPath, medicalPoints, "MedicalKit_", .04f);

        var systems = GameObject.Find("GameplaySystems");
        if (systems == null)
        {
            systems = new GameObject("GameplaySystems");
            Undo.RegisterCreatedObjectUndo(systems, "Create GameplaySystems");
        }
        var spawnManager = FindAny<SpawnManager>();
        if (spawnManager == null) spawnManager = Undo.AddComponent<SpawnManager>(systems);
        spawnManager.gameObject.SetActive(true);
        spawnManager.enabled = true;
        spawnManager.ConfigureForPlayableStart(variants, player, spawnPoints);
        EditorUtility.SetDirty(spawnManager);

        var gameManager = FindAny<GameManager>();
        if (gameManager == null) gameManager = Undo.AddComponent<GameManager>(systems);
        gameManager.gameObject.SetActive(true);
        gameManager.ConfigurePlayableMission(5, 180f);
        var gate = FindAny<EscapeGate>();
        var hud = FindAny<GameplayHUD>();
        if (gate == null) throw new InvalidOperationException("EscapeGate is missing from DeadzoneTown; repair stopped before scene save.");
        if (hud == null) throw new InvalidOperationException("GameplayHUD is missing from DeadzoneTown; repair stopped before scene save.");

        gameManager.Configure(playerHealth, playerController, playerInput, spawnManager, gate, hud);
        var gateRoot = gate.transform.parent != null ? gate.transform.parent : gate.transform;
        var gateArm = FindChild(gateRoot, "GateArm");
        var gateRenderer = gateArm != null ? gateArm.GetComponent<Renderer>() : null;
        if (gateRenderer == null) gateRenderer = FindChild(gateRoot, "GateIndicator")?.GetComponent<Renderer>();
        gate.Configure(gameManager, gateRenderer, gateArm);
        hud.BindGameplaySystems(playerHealth, gameManager);
        EnsureDirectionGuidance(hud);
        EditorUtility.SetDirty(gameManager);
        EditorUtility.SetDirty(gate);
        EditorUtility.SetDirty(hud);

        foreach (var pickup in FindAll<SupplyCollectible>()) pickup.gameObject.SetActive(true);
        foreach (var pickup in FindAll<MedicalKit>()) pickup.gameObject.SetActive(true);
        foreach (var marker in pointsRoot.GetComponentsInChildren<Renderer>(true))
            if (marker.gameObject.name == "EditorMarker") marker.enabled = false;

        var navSurface = FindAny<NavMeshSurface>();
        if (navSurface == null) Debug.LogError("PHASE7_AUDIT_FAIL missing NavMeshSurface");
        var triangles = NavMesh.CalculateTriangulation().indices.Length / 3;
        var validSpawnMarkers = 0;
        foreach (var point in spawnPoints)
            if (NavMesh.SamplePosition(point.position, out _, 1.5f, NavMesh.AllAreas)) validSpawnMarkers++;

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Unity did not save the repaired DeadzoneTown scene.");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("PHASE7_GAMEPLAY_REPAIR_OK scene=" + scene.path +
            " player=" + player.name + " playerHealth=" + (playerHealth != null) +
            " spawnManager=" + spawnManager.name + " initial=" + spawnManager.InitialZombieCount + " max=" + spawnManager.MaximumActiveZombies +
            " zombiePrefab=" + (spawnManager.ZombiePrefab != null ? spawnManager.ZombiePrefab.name : "MISSING") +
            " variants=" + variants.Length + " spawnPoints=" + spawnPoints.Length + " closeSpawnPoints=" + closeSpawnCount +
            " navValidSpawnPoints=" + validSpawnMarkers + " navTriangles=" + triangles +
            " supplies=" + FindAll<SupplyCollectible>().Length + " medicalKits=" + FindAll<MedicalKit>().Length +
            " manager=" + (gameManager != null) + " gate=" + (gate != null) + " hud=" + (hud != null));
        Report(true);
    }

    private static Scene OpenTown()
    {
        if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(TownPath))
            throw new FileNotFoundException("Playable town scene is missing.", TownPath);
        var active = SceneManager.GetActiveScene();
        if (active.path == TownPath) return active;
        return EditorSceneManager.OpenScene(TownPath, OpenSceneMode.Single);
    }

    private static void Report(bool afterRepair)
    {
        var player = FindAny<PlayerController>();
        var spawner = FindAny<SpawnManager>();
        var manager = FindAny<GameManager>();
        var health = FindAny<PlayerHealth>();
        var gate = FindAny<EscapeGate>();
        var hud = FindAny<GameplayHUD>();
        var navigation = FindAny<NavMeshSurface>();
        var supplies = FindAll<SupplyCollectible>();
        var kits = FindAll<MedicalKit>();
        var spawnMarkers = FindMarkers("ZombieSpawnPoint_");
        var invalidSpawnPoints = 0;
        var distances = new List<string>();
        foreach (var point in spawnMarkers)
        {
            var valid = NavMesh.SamplePosition(point.position, out var hit, 2f, NavMesh.AllAreas);
            if (!valid) invalidSpawnPoints++;
            distances.Add(point.name + "=" + (player != null ? Vector3.Distance(player.transform.position, point.position).ToString("F1") : "no-player") + (valid ? "m/nav:" + Vector3.Distance(hit.position, point.position).ToString("F1") : "m/nav:INVALID"));
        }

        var variantNames = new List<string>();
        foreach (var path in new[] { ZombiePath, "Assets/Deadzone/Prefabs/Zombies/Zombie_Damaged.prefab", "Assets/Deadzone/Prefabs/Zombies/Zombie_Heavy.prefab" })
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var model = prefab != null ? FindChild(prefab.transform, "ReplaceableZombieModel") : null;
            var renderer = model != null ? model.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
            var scriptOk = prefab != null && prefab.GetComponent<ZombieController>() != null && prefab.GetComponent<NavMeshAgent>() != null;
            variantNames.Add(Path.GetFileNameWithoutExtension(path) + ":exists=" + (prefab != null) + ",scriptAgent=" + scriptOk + ",visibleMesh=" + (renderer != null && renderer.sharedMesh != null && renderer.sharedMaterials.Length > 0));
        }

        Debug.Log("PHASE7_GAMEPLAY_AUDIT afterRepair=" + afterRepair +
            " scene=" + SceneManager.GetActiveScene().path +
            " player=" + (player != null && player.gameObject.activeInHierarchy) +
            " health=" + (health != null) + " gameManager=" + (manager != null) +
            " spawner=" + (spawner != null && spawner.isActiveAndEnabled) +
            " spawnPoints=" + spawnMarkers.Length + " invalidSpawnPoints=" + invalidSpawnPoints +
            " spawnDistances=[" + string.Join(";", distances) + "]" +
            " zombieVariants=[" + string.Join(";", variantNames) + "]" +
            " navSurface=" + (navigation != null) + " navTriangles=" + NavMesh.CalculateTriangulation().indices.Length / 3 +
            " supplies=" + supplies.Length + " medicalKits=" + kits.Length +
            " requiredSupplies=" + (manager != null ? manager.RequiredSupplies : -1) +
            " pointsEach=" + (supplies.Length > 0 ? supplies[0].PointsAwarded : -1) +
            " medicalHeal=" + (kits.Length > 0 ? kits[0].HealingAmount : -1) +
            " gate=" + (gate != null) + " gateLocked=" + (gate != null && gate.IsLocked) +
            " hud=" + (hud != null) + " hudBindings=" + (hud != null && hud.HasCoreBindings));
    }

    private static GameObject[] LoadAvailableZombieVariants()
    {
        var paths = new[]
        {
            ZombiePath,
            "Assets/Deadzone/Prefabs/Zombies/Zombie_Damaged.prefab",
            "Assets/Deadzone/Prefabs/Zombies/Zombie_Heavy.prefab"
        };
        var available = new List<GameObject>();
        foreach (var path in paths)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null) available.Add(prefab);
        }
        if (available.Count == 0) throw new FileNotFoundException("No zombie prefab exists; import or generate a working zombie prefab before repairing the town.", ZombiePath);
        if (available.Count < paths.Length)
            Debug.LogWarning("PHASE7_AUDIT_ZOMBIE_VARIANTS missing=" + (paths.Length - available.Count) + " usingAvailablePrefabs=" + available.Count + "; no placeholder art was generated.");
        return available.ToArray();
    }

    private static Transform[] EnsureMarkers(Transform parent, string prefix, int count, Vector3 origin, float radius)
    {
        var markers = FindMarkers(parent, prefix);
        for (var i = markers.Length; i < count; i++)
        {
            var point = new GameObject(prefix + (i + 1).ToString("00"));
            Undo.RegisterCreatedObjectUndo(point, "Create " + point.name);
            point.transform.SetParent(parent, false);
            var angle = i * 137.5f * Mathf.Deg2Rad;
            var desired = origin + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius;
            point.transform.position = FindNavPosition(desired, origin, radius) ?? desired;
        }
        return FindMarkers(parent, prefix);
    }

    private static bool PlaceNearPlayer(Transform marker, Transform player, float radius, float angleOffset, float minimumDistance, float spacing)
    {
        for (var i = 0; i < 24; i++)
        {
            var angle = (angleOffset + i * 15f) * Mathf.Deg2Rad;
            var direction = player.forward * Mathf.Cos(angle) + player.right * Mathf.Sin(angle);
            direction.y = 0f;
            if (direction.sqrMagnitude < .01f) continue;
            var candidate = player.position + direction.normalized * radius;
            var sampled = FindNavPosition(candidate, player.position, radius);
            if (!sampled.HasValue || Vector3.Distance(sampled.Value, player.position) < minimumDistance) continue;
            if (spacing > 0f)
            {
                var nearby = FindMarkers("ZombieSpawnPoint_");
                var tooClose = false;
                foreach (var other in nearby)
                    if (other != marker && other.gameObject.name != "ZombieSpawnPoint_01" && other.gameObject.name != "ZombieSpawnPoint_02" && other.gameObject.name != "ZombieSpawnPoint_03" && Vector3.Distance(sampled.Value, other.position) < spacing) tooClose = true;
                if (tooClose) continue;
            }
            marker.position = sampled.Value;
            EditorUtility.SetDirty(marker);
            return true;
        }
        Debug.LogWarning("PHASE7_REPAIR_NO_NAVMESH_NEAR_PLAYER marker=" + marker.name + " requestedRadius=" + radius);
        return false;
    }

    private static Vector3? FindNavPosition(Vector3 desired, Vector3 origin, float radius)
    {
        if (!NavMesh.SamplePosition(desired, out var hit, 2f, NavMesh.AllAreas)) return null;
        var path = new NavMeshPath();
        if (!NavMesh.CalculatePath(origin, hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return null;
        return hit.position;
    }

    private static void EnsurePickupPrefabIndicator(string prefabPath, bool medical)
    {
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        if (root == null) throw new InvalidOperationException("Could not open pickup prefab: " + prefabPath);
        try
        {
            var old = root.transform.Find("Phase7 Pickup Indicator");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var indicator = new GameObject("Phase7 Pickup Indicator");
            indicator.transform.SetParent(root.transform, false);
            indicator.transform.localPosition = Vector3.up * (medical ? 1.48f : 1.62f);

            var red = LoadOrCreateMaterial("MedicalBeacon_Red", new Color(.9f, .055f, .045f));
            var white = LoadOrCreateMaterial("MedicalBeacon_White", new Color(1f, .95f, .8f));
            var yellow = LoadOrCreateMaterial("SupplyBeacon_Amber", new Color(1f, .62f, .04f));
            if (medical)
            {
                for (var side = 0; side < 4; side++)
                {
                    var face = new GameObject("Medical Cross Face " + (side + 1));
                    face.transform.SetParent(indicator.transform, false);
                    face.transform.localRotation = Quaternion.Euler(0f, side * 90f, 0f);
                    CreatePickupCube(face.transform, "Red Backing", Vector3.zero, new Vector3(.5f, .5f, .075f), red);
                    CreatePickupCube(face.transform, "White Vertical", new Vector3(0f, 0f, -.045f), new Vector3(.12f, .38f, .035f), white);
                    CreatePickupCube(face.transform, "White Horizontal", new Vector3(0f, 0f, -.047f), new Vector3(.38f, .12f, .035f), white);
                }
            }
            else
            {
                var diamond = CreatePickupCube(indicator.transform, "Floating Supply Diamond", Vector3.zero, Vector3.one * .42f, yellow);
                diamond.transform.localRotation = Quaternion.Euler(0f, 45f, 45f);
            }
            EditorUtility.SetDirty(root);
            if (PrefabUtility.SaveAsPrefabAsset(root, prefabPath) == null)
                throw new InvalidOperationException("Could not save pickup indicator prefab: " + prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static Material LoadOrCreateMaterial(string materialName, Color color)
    {
        var path = "Assets/Deadzone/Materials/Gameplay/" + materialName + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null) throw new InvalidOperationException("No Lit or Standard shader is available for pickup indicators.");
            material = new Material(shader) { name = materialName };
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 1.15f);
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    private static GameObject CreatePickupCube(Transform parent, string objectName, Vector3 position, Vector3 scale, Material material)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = objectName;
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = position;
        cube.transform.localScale = scale;
        cube.GetComponent<Renderer>().sharedMaterial = material;
        var collider = cube.GetComponent<Collider>();
        if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
        return cube;
    }

    private static void EnsureDirectionGuidance(GameplayHUD hud)
    {
        Text objective = null;
        foreach (var label in hud.GetComponentsInChildren<Text>(true))
            if (label.name == "Mission Objective" || label.name == "Objective") { objective = label; break; }

        var parent = objective != null ? objective.transform.parent : FindChild(hud.transform, "Top Left Mission");
        if (parent == null) parent = hud.transform;
        var guidanceObject = parent.Find("Direction Guidance");
        Text guidance;
        if (guidanceObject == null)
        {
            var created = new GameObject("Direction Guidance", typeof(RectTransform), typeof(Text));
            Undo.RegisterCreatedObjectUndo(created, "Add mission direction guidance");
            created.transform.SetParent(parent, false);
            guidance = created.GetComponent<Text>();
        }
        else guidance = guidanceObject.GetComponent<Text>() ?? guidanceObject.gameObject.AddComponent<Text>();

        var objectiveRect = objective != null ? objective.rectTransform : null;
        var guidanceRect = guidance.rectTransform;
        guidanceRect.anchorMin = new Vector2(0f, 1f);
        guidanceRect.anchorMax = new Vector2(0f, 1f);
        guidanceRect.pivot = new Vector2(0f, 1f);
        var y = objectiveRect != null ? objectiveRect.anchoredPosition.y - objectiveRect.sizeDelta.y - 4f : -135f;
        guidanceRect.anchoredPosition = new Vector2(objectiveRect != null ? objectiveRect.anchoredPosition.x : 18f, y);
        guidanceRect.sizeDelta = new Vector2(objectiveRect != null ? objectiveRect.sizeDelta.x : 470f, 32f);
        guidance.font = objective != null ? objective.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        guidance.fontSize = 18;
        guidance.fontStyle = FontStyle.Bold;
        guidance.color = new Color(1f, .72f, .28f);
        guidance.alignment = TextAnchor.MiddleLeft;
        guidance.horizontalOverflow = HorizontalWrapMode.Overflow;
        guidance.verticalOverflow = VerticalWrapMode.Overflow;
        guidance.raycastTarget = false;
        var parentRect = parent as RectTransform;
        if (parentRect != null) parentRect.sizeDelta = new Vector2(parentRect.sizeDelta.x, Mathf.Max(parentRect.sizeDelta.y, Mathf.Abs(y) + 42f));

        if (objective != null)
        {
            objective.resizeTextForBestFit = true;
            objective.resizeTextMinSize = 15;
            objective.resizeTextMaxSize = 20;
            objective.horizontalOverflow = HorizontalWrapMode.Wrap;
            objective.verticalOverflow = VerticalWrapMode.Overflow;
            objective.rectTransform.sizeDelta = new Vector2(objective.rectTransform.sizeDelta.x, Mathf.Max(56f, objective.rectTransform.sizeDelta.y));
            EditorUtility.SetDirty(objective);
        }
        hud.BindDirectionGuidance(guidance);
        EditorUtility.SetDirty(guidance);
    }

    private static void EnsurePickups<T>(string prefabPath, Transform[] points, string prefix, float height) where T : Component
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) throw new FileNotFoundException("Cannot restore missing scene pickups because the source prefab is missing.", prefabPath);
        var existing = FindAll<T>();
        Array.Sort(existing, (a, b) => string.CompareOrdinal(a.name, b.name));
        var parent = GameObject.Find("Phase5Collectibles");
        if (parent == null)
        {
            parent = new GameObject("Phase5Collectibles");
            var systems = GameObject.Find("GameplaySystems");
            if (systems != null) parent.transform.SetParent(systems.transform, false);
        }
        for (var activeParent = parent.transform; activeParent != null; activeParent = activeParent.parent)
            activeParent.gameObject.SetActive(true);
        for (var i = 0; i < points.Length; i++)
        {
            T item = i < existing.Length ? existing[i] : null;
            if (item == null)
            {
                var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
                if (instance == null) throw new InvalidOperationException("Could not instantiate pickup prefab " + prefabPath);
                Undo.RegisterCreatedObjectUndo(instance, "Restore " + prefix + (i + 1).ToString("00"));
                instance.name = prefix + (i + 1).ToString("00");
                instance.transform.SetParent(parent.transform, true);
                item = instance.GetComponent<T>();
            }
            item.gameObject.name = prefix + (i + 1).ToString("00");
            item.gameObject.SetActive(true);
            if (item is SupplyCollectible supply) supply.ConfigurePointsAwarded(100);
            if (item is MedicalKit kit) kit.ConfigureHealingAmount(25);
            item.transform.SetPositionAndRotation(points[i].position + Vector3.up * height, Quaternion.identity);
            EditorUtility.SetDirty(item.gameObject);
        }
    }

    private static Transform[] FindMarkers(string prefix) => FindMarkers(GameObject.Find("GameplayPoints")?.transform, prefix);
    private static Transform[] FindMarkers(Transform root, string prefix)
    {
        if (root == null) return Array.Empty<Transform>();
        var found = new List<Transform>();
        foreach (var item in root.GetComponentsInChildren<Transform>(true))
            if (item != root && item.name.StartsWith(prefix, StringComparison.Ordinal)) found.Add(item);
        found.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return found.ToArray();
    }

    private static Transform FindChild(Transform root, string exactName)
    {
        if (root == null) return null;
        foreach (var item in root.GetComponentsInChildren<Transform>(true))
            if (item.name == exactName) return item;
        return null;
    }

    private static T FindRequired<T>(string label) where T : Component
    {
        var component = FindAny<T>();
        if (component == null) throw new InvalidOperationException("Playable town is missing " + label + ".");
        return component;
    }

    private static T FindAny<T>() where T : Component
    {
        var all = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include);
        return all.Length > 0 ? all[0] : null;
    }

    private static T[] FindAll<T>() where T : Component => UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include);
}
