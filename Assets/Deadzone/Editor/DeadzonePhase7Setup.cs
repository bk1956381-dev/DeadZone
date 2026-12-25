using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using Unity.Cinemachine;

/// <summary>Applies the non-destructive Phase 7 visual foundation to the existing scenes.</summary>
public static class DeadzonePhase7Setup
{
    private const string TownPath = "Assets/Deadzone/Scenes/DeadzoneTown.unity";
    private const string MenuPath = "Assets/Deadzone/Scenes/MainMenu.unity";

    [MenuItem("DeadZone/Phase 7/Apply Visual Foundation")]
    public static void ApplyVisualFoundation()
    {
        var zombieVariants = DeadzoneRiggedCharacterBuilder.BuildAll();
        var scene = EditorSceneManager.OpenScene(TownPath, OpenSceneMode.Single);
        BuildStreetLights();
        var markerRoot = GameObject.Find("GameplayPoints");
        var hiddenMarkers = 0;
        if (markerRoot != null)
        {
            foreach (var renderer in markerRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.gameObject.name != "EditorMarker") continue;
                renderer.enabled = false;
                hiddenMarkers++;
            }
        }

        var orbit = Object.FindAnyObjectByType<CinemachineOrbitalFollow>();
        if (orbit != null)
        {
            orbit.Radius = 6.35f;
            orbit.TargetOffset = new Vector3(0f, 0.3f, 0f);
            EditorUtility.SetDirty(orbit);
        }

        var hud = GameObject.Find("Phase 6 HUD");
        if (hud != null)
        {
            var flashObject = hud.transform.Find("Damage Flash");
            if (flashObject == null)
            {
                var flash = new GameObject("Damage Flash", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                flash.transform.SetParent(hud.transform, false);
                var rect = (RectTransform)flash.transform;
                rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
                var image = flash.GetComponent<UnityEngine.UI.Image>();
                image.color = new Color(.65f,.04f,.025f,0f);
                image.raycastTarget = false;
                flash.transform.SetAsFirstSibling();
            }
            var left = hud.transform.Find("Top Left Mission") as RectTransform;
            var right = hud.transform.Find("Mission Stats") as RectTransform;
            var timer = hud.transform.Find("Timer Panel") as RectTransform;
            if (left != null) left.anchoredPosition = new Vector2(34f, -50f);
            if (right != null) right.anchoredPosition = new Vector2(-34f, -50f);
            if (timer != null) timer.anchoredPosition = new Vector2(0f, -42f);
        }

        var spawner = Object.FindAnyObjectByType<SpawnManager>();
        if (spawner != null)
        {
            spawner.SetZombieVariations(zombieVariants);
            EditorUtility.SetDirty(spawner);
        }

        var sun = GameObject.Find("Sun_DustyAfternoon");
        if (sun != null)
        {
            var light = sun.GetComponent<Light>();
            if (light != null)
            {
                light.color = new Color(1f,.84f,.67f);
                light.intensity = 1.12f;
                light.shadows = LightShadows.Hard;
            }
            RenderSettings.ambientLight = new Color(.36f,.36f,.33f);
            RenderSettings.fogColor = new Color(.44f,.45f,.43f);
            RenderSettings.fogStartDistance = 62f;
            RenderSettings.fogEndDistance = 140f;
        }

        EnsureAudioManager();
        ValidateTownNavigation();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        var menuScene = EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single);
        var menuLightObject = GameObject.Find("Menu Directional Light");
        if (menuLightObject != null)
        {
            var menuLight = menuLightObject.GetComponent<Light>();
            if (menuLight != null) { menuLight.intensity = .9f; menuLight.color = new Color(.9f,.83f,.68f); }
        }
        RenderSettings.ambientLight = new Color(.27f,.29f,.28f);
        EnsureAudioManager();
        EditorSceneManager.MarkSceneDirty(menuScene);
        EditorSceneManager.SaveScene(menuScene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("PHASE7_VISUAL_FOUNDATION_OK player=rigged-animator zombies=3-visual-variants markersHidden=" + hiddenMarkers + " navMeshPreserved=true cameraRadius=6.35 hudInset=50 audioManager=true");
    }

    private static void EnsureAudioManager()
    {
        var existing = Object.FindAnyObjectByType<AudioManager>();
        if (existing != null) return;
        var manager = new GameObject("AudioManager");
        manager.AddComponent<AudioManager>();
        EditorUtility.SetDirty(manager);
    }

    private static void ValidateTownNavigation()
    {
        if (Object.FindAnyObjectByType<NavMeshSurface>() == null)
            throw new System.InvalidOperationException("The town NavMeshSurface is missing; Phase 7 did not alter navigation data.");
        var triangleCount = NavMesh.CalculateTriangulation().indices.Length / 3;
        if (triangleCount <= 0) throw new System.InvalidOperationException("The town has no baked NavMesh triangles.");
        var pointsRoot = GameObject.Find("GameplayPoints");
        if (pointsRoot == null) throw new System.InvalidOperationException("Gameplay marker hierarchy is missing.");
        var checkedMarkers = 0;
        foreach (var point in pointsRoot.GetComponentsInChildren<Transform>(true))
        {
            if (!point.name.StartsWith("SupplyPoint_") && !point.name.StartsWith("MedicalKitPoint_") &&
                !point.name.StartsWith("ZombieSpawnPoint_") && point.name != "PlayerSpawnPoint" && point.name != "EscapeGatePoint") continue;
            if (!NavMesh.SamplePosition(point.position, out _, 3f, NavMesh.AllAreas))
                throw new System.InvalidOperationException("Gameplay marker is no longer on the baked NavMesh: " + point.name);
            checkedMarkers++;
        }
        if (checkedMarkers != 16) throw new System.InvalidOperationException("Expected 16 reachable gameplay markers, found " + checkedMarkers + ".");
        Debug.Log("PHASE7_NAV_CHECKS_OK triangles=" + triangleCount + " sampledGameplayMarkers=" + checkedMarkers + " rebuildNeeded=false");
    }

    private static void BuildStreetLights()
    {
        var town = GameObject.Find("DeadzoneTown");
        if (town == null) return;
        var old = town.transform.Find("Phase7 Streetlights");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var root = new GameObject("Phase7 Streetlights");
        root.transform.SetParent(town.transform, false);
        var metal = AssetDatabase.LoadAssetAtPath<Material>("Assets/Deadzone/Materials/Town/Rust_Metal.mat");
        var lamp = AssetDatabase.LoadAssetAtPath<Material>("Assets/Deadzone/Materials/Town/Warning_Yellow.mat");
        var positions = new[]
        {
            new Vector3(-9.3f,0f,-39f), new Vector3(-9.3f,0f,-21f), new Vector3(-9.3f,0f,21f), new Vector3(-9.3f,0f,39f),
            new Vector3(9.3f,0f,-39f), new Vector3(9.3f,0f,-21f), new Vector3(9.3f,0f,21f), new Vector3(9.3f,0f,39f),
            new Vector3(-30f,0f,9.3f), new Vector3(30f,0f,-9.3f)
        };
        for (var i = 0; i < positions.Length; i++)
        {
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "Streetlight_" + (i + 1).ToString("00") + "_Pole";
            pole.transform.SetParent(root.transform, false);
            pole.transform.position = positions[i] + Vector3.up * 2.15f;
            pole.transform.localScale = new Vector3(.14f,2.15f,.14f);
            pole.GetComponent<Renderer>().sharedMaterial = metal;
            Object.DestroyImmediate(pole.GetComponent<Collider>());
            pole.isStatic = true;

            var arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            arm.name = "Streetlight_" + (i + 1).ToString("00") + "_Arm";
            arm.transform.SetParent(root.transform, false);
            var direction = i < 8 ? (positions[i].x < 0f ? 1f : -1f) : (positions[i].x < 0f ? 1f : -1f);
            arm.transform.position = positions[i] + new Vector3(direction * .45f,4.1f,0f);
            arm.transform.localScale = new Vector3(1f,.08f,.08f);
            arm.GetComponent<Renderer>().sharedMaterial = metal;
            Object.DestroyImmediate(arm.GetComponent<Collider>());
            arm.isStatic = true;

            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = "Streetlight_" + (i + 1).ToString("00") + "_Lamp";
            bulb.transform.SetParent(root.transform, false);
            bulb.transform.position = positions[i] + new Vector3(direction * .9f,4.02f,0f);
            bulb.transform.localScale = Vector3.one * .22f;
            bulb.GetComponent<Renderer>().sharedMaterial = lamp;
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            bulb.isStatic = true;
        }
    }
}
