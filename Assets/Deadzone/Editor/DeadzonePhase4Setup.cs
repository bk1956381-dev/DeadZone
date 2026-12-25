using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>Creates and wires the Phase 4 zombie prefab and SpawnManager in DeadzoneTown.</summary>
[InitializeOnLoad]
public static class DeadzonePhase4Setup
{
    private const string ScenePath = "Assets/Deadzone/Scenes/DeadzoneTown.unity";
    private const string PrefabPath = "Assets/Deadzone/Prefabs/Zombies/Zombie.prefab";
    private const string MaterialPath = "Assets/Deadzone/Materials/Zombies";
    private const string SetupRequestPath = "Library/Phase4Setup.request";

    static DeadzonePhase4Setup()
    {
        EditorApplication.delayCall += RunRequestedSetup;
    }

    private static void RunRequestedSetup()
    {
        if (!File.Exists(SetupRequestPath)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.playModeStateChanged -= ResumeRequestedSetup;
            EditorApplication.playModeStateChanged += ResumeRequestedSetup;
            return;
        }
        File.Delete(SetupRequestPath);
        BuildPhase4();
    }

    private static void ResumeRequestedSetup(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode) return;
        EditorApplication.playModeStateChanged -= ResumeRequestedSetup;
        EditorApplication.delayCall += RunRequestedSetup;
    }

    [MenuItem("DeadZone/Phase 4/Build Zombie AI and Spawning")]
    public static void BuildPhase4()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var town = GameObject.Find("DeadzoneTown");
        if (town == null) throw new System.InvalidOperationException("DeadzoneTown root is missing.");
        var playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null) throw new System.InvalidOperationException("Player instance is missing from DeadzoneTown.");
        var markerRoot = town.transform.Find("GameplayPoints/ZombieSpawnPoints");
        if (markerRoot == null) throw new System.InvalidOperationException("ZombieSpawnPoints group is missing.");
        var markerChildren = markerRoot.GetComponentsInChildren<Transform>(true);
        var markers = new List<Transform>();
        foreach (var marker in markerChildren)
            if (marker != markerRoot && marker.name.StartsWith("ZombieSpawnPoint_")) markers.Add(marker);
        if (markers.Count != 6) throw new System.InvalidOperationException("Expected six ZombieSpawnPoint markers, found " + markers.Count + ".");

        EnsureFolder("Assets/Deadzone/Materials", "Zombies");
        EnsureFolder("Assets/Deadzone/Prefabs", "Zombies");
        EnsureFolder("Assets/Deadzone", "Screenshots");
        var zombieLayer = EnsureZombieTagAndLayer();
        var materials = CreateMaterials();
        var zombiePrefab = CreateZombiePrefab(materials, zombieLayer);

        var oldSystems = town.transform.Find("GameplaySystems");
        if (oldSystems != null) Object.DestroyImmediate(oldSystems.gameObject);
        var systems = new GameObject("GameplaySystems");
        systems.transform.SetParent(town.transform, false);
        var spawnerObject = new GameObject("SpawnManager");
        spawnerObject.transform.SetParent(systems.transform, false);
        var spawnManager = spawnerObject.AddComponent<SpawnManager>();
        spawnManager.Configure(zombiePrefab, playerObject.transform, markers.ToArray());
        var damageReceiver = playerObject.GetComponent<PlayerDamageDebugReceiver>();
        if (damageReceiver == null) playerObject.AddComponent<PlayerDamageDebugReceiver>();

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("Could not save Phase 4 scene changes.");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("PHASE4_SETUP_OK prefab=Zombie.prefab spawnPoints=" + markers.Count + " initial=3 maximum=6 playerDamageReceiver=debug");
    }

    private static Dictionary<string, Material> CreateMaterials()
    {
        var results = new Dictionary<string, Material>();
        results["Skin"] = MakeMaterial("Zombie_SickSkin", new Color(0.39f, 0.48f, 0.31f));
        results["Vest"] = MakeMaterial("Zombie_TornVest", new Color(0.34f, 0.2f, 0.13f));
        results["Pants"] = MakeMaterial("Zombie_DarkPants", new Color(0.15f, 0.18f, 0.18f));
        results["Hair"] = MakeMaterial("Zombie_Hair", new Color(0.08f, 0.07f, 0.065f));
        results["Bandage"] = MakeMaterial("Zombie_Bandage", new Color(0.64f, 0.57f, 0.39f));
        return results;
    }

    private static Material MakeMaterial(string name, Color color)
    {
        var path = MaterialPath + "/" + name + ".mat";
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

    private static GameObject CreateZombiePrefab(Dictionary<string, Material> materials, int layer)
    {
        var root = new GameObject("Zombie");
        root.tag = "Zombie";
        root.layer = layer;
        var capsule = root.AddComponent<CapsuleCollider>();
        capsule.center = new Vector3(0, 0.9f, 0);
        capsule.height = 1.8f;
        capsule.radius = 0.34f;
        var agent = root.AddComponent<NavMeshAgent>();
        agent.radius = 0.32f;
        agent.height = 1.8f;
        agent.baseOffset = 0f;
        agent.speed = 2.8f;
        agent.acceleration = 8f;
        agent.angularSpeed = 480f;
        agent.stoppingDistance = 1.5f;
        agent.autoBraking = true;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
        agent.avoidancePriority = Random.Range(25, 60);

        var ai = root.AddComponent<ZombieController>();
        ai.Configure(agent, 2.8f, 15f, 1.5f, 10, 1.5f);
        var model = new GameObject("ReplaceableZombieModel").transform;
        model.SetParent(root.transform, false);
        model.localRotation = Quaternion.Euler(10f, 0f, 0f);
        Primitive(model, "HunchedTorso", PrimitiveType.Capsule, new Vector3(0, 1.06f, 0), new Vector3(0.5f, 0.55f, 0.34f), materials["Vest"]);
        Primitive(model, "Head", PrimitiveType.Sphere, new Vector3(0, 1.73f, 0.06f), new Vector3(0.35f, 0.38f, 0.34f), materials["Skin"]);
        Primitive(model, "Hair", PrimitiveType.Sphere, new Vector3(0, 1.94f, 0.05f), new Vector3(0.36f, 0.16f, 0.33f), materials["Hair"]);
        Primitive(model, "TornShirt", PrimitiveType.Cube, new Vector3(0, 1.3f, -0.28f), new Vector3(0.48f, 0.2f, 0.12f), materials["Bandage"]);
        var leftLeg = Limb(model, "LeftLeg", new Vector3(-0.17f, 0.69f, 0), new Vector3(0, -0.31f, 0), new Vector3(0.2f, 0.4f, 0.21f), materials["Pants"]);
        var rightLeg = Limb(model, "RightLeg", new Vector3(0.17f, 0.69f, 0), new Vector3(0, -0.31f, 0), new Vector3(0.2f, 0.4f, 0.21f), materials["Pants"]);
        var leftArm = Limb(model, "LeftArm", new Vector3(-0.38f, 1.45f, 0.02f), new Vector3(0, -0.34f, 0.06f), new Vector3(0.18f, 0.43f, 0.18f), materials["Skin"]);
        var rightArm = Limb(model, "RightArm", new Vector3(0.38f, 1.45f, 0.02f), new Vector3(0, -0.34f, 0.06f), new Vector3(0.18f, 0.43f, 0.18f), materials["Vest"]);
        var animation = root.AddComponent<ZombieAnimation>();
        animation.Configure(ai, null, leftArm, rightArm, leftLeg, rightLeg);
        SetLayerRecursively(root.transform, layer);
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
    }

    private static Transform Limb(Transform parent, string name, Vector3 pivotPosition, Vector3 meshPosition, Vector3 scale, Material material)
    {
        var pivot = new GameObject(name).transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = pivotPosition;
        Primitive(pivot, name + "Mesh", PrimitiveType.Capsule, meshPosition, scale, material);
        return pivot;
    }

    private static void Primitive(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        var collider = part.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
    }

    private static int EnsureZombieTagAndLayer()
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        var manager = new SerializedObject(assets[0]);
        var tags = manager.FindProperty("tags");
        var found = false;
        for (var i = 0; i < tags.arraySize; i++) if (tags.GetArrayElementAtIndex(i).stringValue == "Zombie") found = true;
        if (!found)
        {
            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = "Zombie";
        }
        var layers = manager.FindProperty("layers");
        if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(9).stringValue)) layers.GetArrayElementAtIndex(9).stringValue = "Zombie";
        manager.ApplyModifiedProperties();
        return 9;
    }

    private static void SetLayerRecursively(Transform root, int layer)
    {
        root.gameObject.layer = layer;
        foreach (Transform child in root) SetLayerRecursively(child, layer);
    }

    private static void EnsureFolder(string parent, string child)
    {
        var path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
    }
}
