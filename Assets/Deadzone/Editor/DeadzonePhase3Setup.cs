using System;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Builds the Phase 3 player, camera and touch HUD into DeadzoneTown.</summary>
public static class DeadzonePhase3Setup
{
    private const string ScenePath = "Assets/Deadzone/Scenes/DeadzoneTown.unity";
    private const string PlayerPrefabPath = "Assets/Deadzone/Prefabs/Player/Player.prefab";
    private const string PlayerMaterialsPath = "Assets/Deadzone/Materials/Player";

    [MenuItem("DeadZone/Phase 3/Build Player, Camera and Mobile Controls")]
    public static void BuildPhase3()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var town = GameObject.Find("DeadzoneTown");
        if (town == null) throw new InvalidOperationException("DeadzoneTown root is missing.");
        var spawn = town.transform.Find("GameplayPoints/PlayerSpawn/PlayerSpawnPoint");
        if (spawn == null) throw new InvalidOperationException("PlayerSpawnPoint is missing.");

        EnsureFolder("Assets/Deadzone/Materials", "Player");
        EnsureFolder("Assets/Deadzone/Prefabs", "Player");
        var playerLayer = EnsurePlayerLayer();
        var wardrobe = CreatePlayerMaterials();
        var playerPrefab = CreatePlayerPrefab(wardrobe, playerLayer);
        RemoveRoots("Player", "Main Camera", "Player Camera", "Mobile Controls");
        var preview = GameObject.Find("ScenePreviewCamera");
        if (preview != null) preview.SetActive(false);

        var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
        player.name = "Player";
        player.transform.SetPositionAndRotation(spawn.position + Vector3.up * 0.9f, spawn.rotation);
        player.layer = playerLayer;
        SetLayerRecursively(player.transform, playerLayer);
        var input = player.GetComponent<PlayerInput>();
        var movement = player.GetComponent<PlayerController>();
        var followTarget = player.transform.Find("CameraFollowTarget");

        var mainCameraObject = new GameObject("Main Camera");
        mainCameraObject.tag = "MainCamera";
        mainCameraObject.transform.position = player.transform.position + new Vector3(0, 2.4f, -5.2f);
        mainCameraObject.AddComponent<Camera>().fieldOfView = 48f;
        mainCameraObject.AddComponent<AudioListener>();
        var brain = mainCameraObject.AddComponent<CinemachineBrain>();
        brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.35f);

        var cameraObject = new GameObject("Player Camera");
        var cinemachineCamera = cameraObject.AddComponent<CinemachineCamera>();
        cinemachineCamera.Follow = followTarget;
        cinemachineCamera.LookAt = followTarget;
        var orbit = cameraObject.AddComponent<CinemachineOrbitalFollow>();
        orbit.Radius = 5.2f;
        orbit.TargetOffset = Vector3.zero;
        orbit.VerticalAxis.Range = new Vector2(-12f, 48f);
        orbit.VerticalAxis.Value = 16f;
        orbit.VerticalAxis.Wrap = false;
        orbit.HorizontalAxis.Range = new Vector2(-180f, 180f);
        orbit.HorizontalAxis.Wrap = true;
        var composer = cameraObject.AddComponent<CinemachineRotationComposer>();
        composer.Damping = new Vector2(0.35f, 0.35f);
        var deoccluder = cameraObject.AddComponent<CinemachineDeoccluder>();
        deoccluder.IgnoreTag = "Player";
        deoccluder.CollideAgainst = ~(1 << playerLayer);
        var avoidance = deoccluder.AvoidObstacles;
        avoidance.Enabled = true;
        avoidance.CameraRadius = 0.25f;
        avoidance.MaximumEffort = 4;
        avoidance.Damping = 0.35f;
        avoidance.DampingWhenOccluded = 0.2f;
        deoccluder.AvoidObstacles = avoidance;
        var cameraController = cameraObject.AddComponent<CameraController>();
        cameraController.Configure(input, orbit);
        input.Configure(null, mainCameraObject.transform);

        var mobile = BuildMobileControls();
        input.Configure(mobile, mainCameraObject.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the Phase 3 scene.");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("PHASE3_SETUP_OK player=Player.prefab controller=CharacterController camera=Cinemachine3 touchControls=Joystick+Look+Sprint+Jump scene=DeadzoneTown");
    }

    private static Dictionary<string, Material> CreatePlayerMaterials()
    {
        var materials = new Dictionary<string, Material>();
        materials["Jacket"] = MakeMaterial("Survivor_Jacket", new Color(0.78f, 0.31f, 0.12f));
        materials["Pants"] = MakeMaterial("Survivor_Pants", new Color(0.18f, 0.25f, 0.23f));
        materials["Skin"] = MakeMaterial("Survivor_Skin", new Color(0.72f, 0.51f, 0.35f));
        materials["Hair"] = MakeMaterial("Survivor_Hair", new Color(0.11f, 0.09f, 0.08f));
        materials["Boots"] = MakeMaterial("Survivor_Boots", new Color(0.19f, 0.12f, 0.08f));
        materials["Pack"] = MakeMaterial("Survivor_Pack", new Color(0.25f, 0.27f, 0.18f));
        return materials;
    }

    private static Material MakeMaterial(string name, Color color)
    {
        var path = PlayerMaterialsPath + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.color = color;
        mat.enableInstancing = true;
        return mat;
    }

    private static GameObject CreatePlayerPrefab(Dictionary<string, Material> materials, int playerLayer)
    {
        var root = new GameObject("Player");
        root.tag = "Player";
        root.layer = playerLayer;
        var capsule = root.AddComponent<CharacterController>();
        capsule.height = 1.8f;
        capsule.radius = 0.32f;
        capsule.center = new Vector3(0, 0.9f, 0);
        capsule.stepOffset = 0.3f;
        capsule.slopeLimit = 48f;
        capsule.skinWidth = 0.045f;
        var playerInput = root.AddComponent<PlayerInput>();
        var controller = root.AddComponent<PlayerController>();
        controller.Configure(capsule, playerInput);
        var target = new GameObject("CameraFollowTarget").transform;
        target.SetParent(root.transform, false);
        target.localPosition = new Vector3(0, 1.3f, 0);

        var model = new GameObject("ReplaceableSurvivorModel").transform;
        model.SetParent(root.transform, false);
        var torso = MakePrimitive(model, "JacketBody", PrimitiveType.Capsule, new Vector3(0, 1.12f, 0), new Vector3(0.48f, 0.52f, 0.32f), materials["Jacket"]);
        MakePrimitive(model, "Head", PrimitiveType.Sphere, new Vector3(0, 1.78f, 0.01f), new Vector3(0.34f, 0.36f, 0.32f), materials["Skin"]);
        MakePrimitive(model, "Hair", PrimitiveType.Sphere, new Vector3(0, 1.96f, 0.01f), new Vector3(0.35f, 0.18f, 0.33f), materials["Hair"]);
        MakePrimitive(model, "Backpack", PrimitiveType.Cube, new Vector3(0, 1.14f, 0.27f), new Vector3(0.44f, 0.52f, 0.22f), materials["Pack"]);
        var leftLeg = MakeLimbPivot(model, "LeftLeg", new Vector3(-0.17f, 0.7f, 0), PrimitiveType.Capsule, new Vector3(0, -0.31f, 0), new Vector3(0.19f, 0.39f, 0.2f), materials["Pants"]);
        var rightLeg = MakeLimbPivot(model, "RightLeg", new Vector3(0.17f, 0.7f, 0), PrimitiveType.Capsule, new Vector3(0, -0.31f, 0), new Vector3(0.19f, 0.39f, 0.2f), materials["Pants"]);
        MakePrimitive(model, "LeftBoot", PrimitiveType.Cube, new Vector3(-0.17f, 0.1f, 0.07f), new Vector3(0.2f, 0.18f, 0.34f), materials["Boots"]);
        MakePrimitive(model, "RightBoot", PrimitiveType.Cube, new Vector3(0.17f, 0.1f, 0.07f), new Vector3(0.2f, 0.18f, 0.34f), materials["Boots"]);
        var leftArm = MakeLimbPivot(model, "LeftArm", new Vector3(-0.36f, 1.46f, 0), PrimitiveType.Capsule, new Vector3(0, -0.28f, 0), new Vector3(0.17f, 0.36f, 0.18f), materials["Jacket"]);
        var rightArm = MakeLimbPivot(model, "RightArm", new Vector3(0.36f, 1.46f, 0), PrimitiveType.Capsule, new Vector3(0, -0.28f, 0), new Vector3(0.17f, 0.36f, 0.18f), materials["Jacket"]);
        var animation = root.AddComponent<PlayerAnimation>();
        animation.Configure(controller, null, leftArm, rightArm, leftLeg, rightLeg);
        SetLayerRecursively(root.transform, playerLayer);
        PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
    }

    private static Transform MakeLimbPivot(Transform parent, string name, Vector3 position, PrimitiveType type, Vector3 childPosition, Vector3 scale, Material material)
    {
        var pivot = new GameObject(name).transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = position;
        MakePrimitive(pivot, name + "Mesh", type, childPosition, scale, material);
        return pivot;
    }

    private static GameObject MakePrimitive(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        var collider = part.GetComponent<Collider>();
        if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
        return part;
    }

    private static MobileInput BuildMobileControls()
    {
        var canvasObject = new GameObject("Mobile Controls", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(MobileInput));
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        var safeObject = CreateRect("SafeArea", canvasObject.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        safeObject.AddComponent<SafeAreaPanel>();
        var mobile = canvasObject.GetComponent<MobileInput>();
        var lookImage = CreateImage("Right Touch Look Area", safeObject.transform, new Vector2(0.5f, 0), Vector2.one, Vector2.zero, Vector2.zero, new Color(0.1f, 0.2f, 0.3f, 0.015f));
        lookImage.raycastTarget = true;
        lookImage.gameObject.AddComponent<TouchLook>().Configure(mobile);

        var joystickImage = CreateImage("Movement Joystick", safeObject.transform, Vector2.zero, Vector2.zero, new Vector2(130, 130), new Vector2(270, 270), new Color(0.12f, 0.16f, 0.18f, 0.62f));
        var joystick = joystickImage.gameObject.AddComponent<VirtualJoystick>();
        var knobImage = CreateImage("Joystick Knob", joystickImage.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(108, 108), new Color(0.85f, 0.78f, 0.6f, 0.88f));
        joystick.Configure(knobImage.rectTransform);
        mobile.Configure(joystick);

        CreateTouchButton(safeObject.transform, mobile, "Sprint", TouchAction.Sprint, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-325, 145), new Vector2(140, 140));
        CreateTouchButton(safeObject.transform, mobile, "Jump", TouchAction.Jump, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-155, 145), new Vector2(140, 140));

        var eventSystem = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            var eventObject = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            eventObject.transform.SetAsLastSibling();
        }
        else if (eventSystem.GetComponent<BaseInputModule>() == null) eventSystem.gameObject.AddComponent<StandaloneInputModule>();
        return mobile;
    }

    private static void CreateTouchButton(Transform parent, MobileInput mobile, string label, TouchAction action, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
    {
        var image = CreateImage(label + " Button", parent, anchorMin, anchorMax, position, size, new Color(0.45f, 0.2f, 0.12f, 0.76f));
        image.gameObject.AddComponent<TouchButton>().Configure(mobile, action);
        var textObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(image.transform, false);
        var rect = (RectTransform)textObject.transform;
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        var text = textObject.GetComponent<Text>();
        text.text = label.ToUpperInvariant();
        text.alignment = TextAnchor.MiddleCenter;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 26;
        text.color = Color.white;
        text.raycastTarget = false;
    }

    private static Image CreateImage(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, Color color)
    {
        var go = CreateRect(name, parent, anchorMin, anchorMax, position, size);
        var image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = true;
        return image;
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

    private static int EnsurePlayerLayer()
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tagManager.FindProperty("layers");
        if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(8).stringValue))
        {
            layers.GetArrayElementAtIndex(8).stringValue = "Player";
            tagManager.ApplyModifiedProperties();
        }
        return 8;
    }

    private static void SetLayerRecursively(Transform root, int layer)
    {
        root.gameObject.layer = layer;
        foreach (Transform child in root) SetLayerRecursively(child, layer);
    }

    private static void RemoveRoots(params string[] names)
    {
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (var name in names)
                if (root.name == name) UnityEngine.Object.DestroyImmediate(root);
    }

    private static void EnsureFolder(string parent, string child)
    {
        var path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
    }
}