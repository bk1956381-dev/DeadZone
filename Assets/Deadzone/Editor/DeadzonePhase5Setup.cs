using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Builds the Phase 5 pickups, mission manager, escape trigger and temporary HUD.</summary>
public static class DeadzonePhase5Setup
{
    private const string ScenePath = "Assets/Deadzone/Scenes/DeadzoneTown.unity";
    private const string PrefabFolder = "Assets/Deadzone/Prefabs/Gameplay";
    private const string MaterialFolder = "Assets/Deadzone/Materials/Gameplay";

    [MenuItem("DeadZone/Phase 5/Build Survival Mission Systems")]
    public static void BuildPhase5()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var town = GameObject.Find("DeadzoneTown");
        var player = GameObject.FindGameObjectWithTag("Player");
        if (town == null || player == null) throw new InvalidOperationException("DeadzoneTown or the Player is missing.");

        var gameplayPoints = town.transform.Find("GameplayPoints");
        var supplyPoints = gameplayPoints != null ? gameplayPoints.Find("SupplyPoints") : null;
        var medicalPoints = gameplayPoints != null ? gameplayPoints.Find("MedicalKitPoints") : null;
        var escapeRoot = gameplayPoints != null ? gameplayPoints.Find("EscapeGate") : null;
        if (supplyPoints == null || medicalPoints == null || escapeRoot == null) throw new InvalidOperationException("Supply, medical or escape point group is missing.");
        var supplies = FindMarkers(supplyPoints, "SupplyPoint_");
        var medicalKits = FindMarkers(medicalPoints, "MedicalKitPoint_");
        if (supplies.Count != 5 || medicalKits.Count != 3) throw new InvalidOperationException("Expected five supply points and three medical kit points.");

        EnsureFolder("Assets/Deadzone/Materials", "Gameplay");
        EnsureFolder("Assets/Deadzone/Prefabs", "Gameplay");
        EnsureFolder("Assets/Deadzone", "Screenshots");
        var materials = CreateMaterials();
        var medPrefab = CreateMedicalKitPrefab(materials);
        var supplyPrefab = CreateSupplyPrefab(materials);

        var oldPickups = town.transform.Find("GameplaySystems/Phase5Collectibles");
        if (oldPickups != null) UnityEngine.Object.DestroyImmediate(oldPickups.gameObject);
        var systems = town.transform.Find("GameplaySystems");
        if (systems == null)
        {
            systems = new GameObject("GameplaySystems").transform;
            systems.SetParent(town.transform, false);
        }
        var pickupsRoot = new GameObject("Phase5Collectibles").transform;
        pickupsRoot.SetParent(systems, false);
        PlaceCollectibles(medPrefab, medicalKits, pickupsRoot, "MedicalKit_", 0.18f);
        PlaceCollectibles(supplyPrefab, supplies, pickupsRoot, "SupplyCrate_", 0.2f);

        var managerObject = systems.Find("GameManager");
        if (managerObject == null)
        {
            managerObject = new GameObject("GameManager").transform;
            managerObject.SetParent(systems, false);
        }
        var gameManager = managerObject.GetComponent<GameManager>();
        if (gameManager == null) gameManager = managerObject.gameObject.AddComponent<GameManager>();

        var playerHealth = player.GetComponent<PlayerHealth>();
        if (playerHealth == null) playerHealth = player.AddComponent<PlayerHealth>();
        var debugReceiver = player.GetComponent<PlayerDamageDebugReceiver>();
        if (debugReceiver != null) UnityEngine.Object.DestroyImmediate(debugReceiver);

        var gateTrigger = escapeRoot.Find("EscapeTrigger");
        if (gateTrigger != null) UnityEngine.Object.DestroyImmediate(gateTrigger.gameObject);
        var triggerObject = new GameObject("EscapeTrigger");
        triggerObject.transform.SetParent(escapeRoot, false);
        triggerObject.transform.position = new Vector3(48f, 1.2f, 56f);
        var trigger = triggerObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(12f, 2.5f, 4f);
        var body = triggerObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        var escapeGate = triggerObject.AddComponent<EscapeGate>();
        var gateArm = escapeRoot.Find("GateArm");
        var gateRenderer = gateArm != null ? gateArm.GetComponent<Renderer>() : null;

        var hud = BuildHud(playerHealth, gameManager);
        var spawnManager = systems.GetComponentInChildren<SpawnManager>(true);
        gameManager.Configure(playerHealth, player.GetComponent<PlayerController>(), player.GetComponent<PlayerInput>(), spawnManager, escapeGate, hud);
        escapeGate.Configure(gameManager, gateRenderer, gateArm);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Phase 5 scene changes.");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("PHASE5_SETUP_OK health=100 supplies=5 medicalKits=3 timer=180 gate=locked gameplayHUD=true");
    }

    private static Dictionary<string, Material> CreateMaterials()
    {
        return new Dictionary<string, Material>
        {
            ["MedicalRed"] = MakeMaterial("MedicalKit_Red", new Color(0.72f, 0.12f, 0.08f)),
            ["MedicalWhite"] = MakeMaterial("MedicalKit_White", new Color(0.92f, 0.89f, 0.78f)),
            ["CrateWood"] = MakeMaterial("SupplyCrate_Wood", new Color(0.37f, 0.24f, 0.12f)),
            ["CrateStrap"] = MakeMaterial("SupplyCrate_Straps", new Color(0.75f, 0.55f, 0.22f)),
            ["CrateMark"] = MakeMaterial("SupplyCrate_Markings", new Color(0.84f, 0.76f, 0.57f))
        };
    }

    private static Material MakeMaterial(string name, Color color)
    {
        var path = MaterialFolder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color;
        material.enableInstancing = true;
        return material;
    }

    private static GameObject CreateMedicalKitPrefab(Dictionary<string, Material> materials)
    {
        const string path = PrefabFolder + "/MedicalKit.prefab";
        var root = new GameObject("MedicalKit");
        var box = root.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 0.36f, 0f);
        box.size = new Vector3(1f, 0.72f, 0.82f);
        AddPickupBody(root);
        root.AddComponent<MedicalKit>();
        AddVisual(root.transform, "RedMedicalCase", PrimitiveType.Cube, new Vector3(0f, 0.35f, 0f), new Vector3(0.9f, 0.58f, 0.72f), materials["MedicalRed"]);
        AddVisual(root.transform, "WhiteTopCross", PrimitiveType.Cube, new Vector3(0f, 0.66f, -0.01f), new Vector3(0.18f, 0.035f, 0.38f), materials["MedicalWhite"]);
        AddVisual(root.transform, "WhiteCrossBar", PrimitiveType.Cube, new Vector3(0f, 0.68f, -0.01f), new Vector3(0.46f, 0.035f, 0.16f), materials["MedicalWhite"]);
        var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return saved;
    }

    private static GameObject CreateSupplyPrefab(Dictionary<string, Material> materials)
    {
        const string path = PrefabFolder + "/SupplyCollectible.prefab";
        var root = new GameObject("SupplyCollectible");
        var box = root.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 0.58f, 0f);
        box.size = new Vector3(1.15f, 1.16f, 1.05f);
        AddPickupBody(root);
        root.AddComponent<SupplyCollectible>();
        AddVisual(root.transform, "WoodenSupplyCrate", PrimitiveType.Cube, new Vector3(0f, 0.56f, 0f), new Vector3(1.08f, 1.05f, 0.98f), materials["CrateWood"]);
        AddVisual(root.transform, "FrontStrap", PrimitiveType.Cube, new Vector3(0f, 0.57f, -0.5f), new Vector3(0.14f, 1.08f, 0.045f), materials["CrateStrap"]);
        AddVisual(root.transform, "TopStrap", PrimitiveType.Cube, new Vector3(0f, 1.1f, 0f), new Vector3(1.1f, 0.08f, 0.12f), materials["CrateStrap"]);
        AddVisual(root.transform, "SupplyMark", PrimitiveType.Cube, new Vector3(0f, 0.58f, -0.53f), new Vector3(0.34f, 0.26f, 0.03f), materials["CrateMark"]);
        var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return saved;
    }

    private static void AddPickupBody(GameObject root)
    {
        var body = root.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    private static void AddVisual(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        var visual = GameObject.CreatePrimitive(type);
        visual.name = name;
        visual.transform.SetParent(parent, false);
        visual.transform.localPosition = position;
        visual.transform.localScale = scale;
        visual.GetComponent<Renderer>().sharedMaterial = material;
        var collider = visual.GetComponent<Collider>();
        if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
    }

    private static List<Transform> FindMarkers(Transform parent, string prefix)
    {
        var results = new List<Transform>();
        foreach (var child in parent.GetComponentsInChildren<Transform>(true))
            if (child != parent && child.name.StartsWith(prefix)) results.Add(child);
        results.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return results;
    }

    private static void PlaceCollectibles(GameObject prefab, List<Transform> points, Transform parent, string namePrefix, float heightOffset)
    {
        for (var i = 0; i < points.Count; i++)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = namePrefix + (i + 1).ToString("00");
            instance.transform.SetParent(parent, true);
            instance.transform.SetPositionAndRotation(points[i].position + Vector3.up * heightOffset, Quaternion.identity);
        }
    }

    private static GameplayHUD BuildHud(PlayerHealth playerHealth, GameManager gameManager)
    {
        var canvas = GameObject.Find("Mobile Controls");
        var safeArea = canvas != null ? canvas.transform.Find("SafeArea") : null;
        if (safeArea == null) throw new InvalidOperationException("Phase 3 Mobile Controls/SafeArea Canvas is missing.");
        var oldHud = safeArea.Find("Gameplay HUD");
        if (oldHud != null) UnityEngine.Object.DestroyImmediate(oldHud.gameObject);

        var hudRoot = CreateRect("Gameplay HUD", safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var hud = hudRoot.AddComponent<GameplayHUD>();
        var panel = CreateRect("Mission Panel", hudRoot.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -25f), new Vector2(590f, 214f));
        var panelRect = (RectTransform)panel.transform;
        panelRect.pivot = new Vector2(0f, 1f);
        var panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0.035f, 0.055f, 0.055f, 0.78f);
        panelImage.raycastTarget = false;

        var healthText = CreateText("Health", panel.transform, "HEALTH  100 / 100", new Vector2(24f, -16f), new Vector2(520f, 34f), 27, TextAnchor.MiddleLeft);
        var healthBackground = CreateImage("Health Bar Background", panel.transform, new Vector2(24f, -57f), new Vector2(520f, 19f), new Color(0.12f, 0.1f, 0.1f, 1f));
        var healthFill = CreateImage("Health Bar Fill", healthBackground.transform, Vector2.zero, Vector2.one, new Color(0.16f, 0.76f, 0.29f, 1f));
        var fillRect = (RectTransform)healthFill.transform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        healthFill.type = Image.Type.Filled;
        healthFill.fillMethod = Image.FillMethod.Horizontal;
        healthFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        healthFill.fillAmount = 1f;
        var suppliesText = CreateText("Supplies", panel.transform, "SUPPLIES  0 / 5", new Vector2(24f, -83f), new Vector2(300f, 31f), 23, TextAnchor.MiddleLeft);
        var scoreText = CreateText("Score", panel.transform, "SCORE  0", new Vector2(340f, -83f), new Vector2(220f, 31f), 23, TextAnchor.MiddleLeft);
        var timerText = CreateText("Timer", panel.transform, "03:00", new Vector2(24f, -119f), new Vector2(140f, 34f), 28, TextAnchor.MiddleLeft);
        var objectiveText = CreateText("Objective", panel.transform, "OBJECTIVE  Collect all five supply boxes", new Vector2(24f, -158f), new Vector2(540f, 34f), 21, TextAnchor.MiddleLeft);

        var overlay = CreateRect("Result Overlay", hudRoot.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var overlayImage = overlay.AddComponent<Image>();
        overlayImage.color = new Color(0.015f, 0.025f, 0.03f, 0.83f);
        var resultText = CreateText("Result Message", overlay.transform, "MISSION FAILED", Vector2.zero, Vector2.zero, 64, TextAnchor.MiddleCenter, stretch: true);
        var buttonObject = CreateRect("Restart Button", overlay.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(260f, 72f));
        var buttonImage = buttonObject.AddComponent<Image>();
        buttonImage.color = new Color(0.55f, 0.25f, 0.12f, 1f);
        var restart = buttonObject.AddComponent<Button>();
        restart.targetGraphic = buttonImage;
        CreateText("Restart Label", buttonObject.transform, "RESTART", Vector2.zero, Vector2.zero, 27, TextAnchor.MiddleCenter, stretch: true);
        overlay.SetActive(false);

        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        hud.Configure(playerHealth, gameManager, healthText, healthFill, suppliesText, scoreText, timerText, objectiveText, overlay, resultText, restart);
        return hud;
    }

    private static GameObject CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return go;
    }

    private static Image CreateImage(string name, Transform parent, Vector2 position, Vector2 size, Color color)
    {
        var go = CreateRect(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), position, size);
        var image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Text CreateText(string name, Transform parent, string content, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment, bool stretch = false)
    {
        var go = CreateRect(name, parent, stretch ? Vector2.zero : new Vector2(0f, 1f), stretch ? Vector2.one : new Vector2(0f, 1f), position, size);
        var rect = (RectTransform)go.transform;
        rect.pivot = stretch ? new Vector2(0.5f, 0.5f) : new Vector2(0f, 1f);
        var label = go.AddComponent<Text>();
        label.text = content;
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = fontSize;
        label.alignment = alignment;
        label.color = Color.white;
        label.raycastTarget = false;
        return label;
    }

    private static void EnsureFolder(string parent, string child)
    {
        var path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
    }
}
