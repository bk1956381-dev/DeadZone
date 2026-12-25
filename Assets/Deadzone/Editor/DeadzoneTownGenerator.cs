using System;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Builds the Phase 2 town from reusable primitives and saved prefabs.
/// Run from DeadZone > Phase 2 > Generate Abandoned Town.
/// </summary>
[NoAutoStaticsCleanup]
public static class DeadzoneTownGenerator
{
    private const string ScenePath = "Assets/Deadzone/Scenes/DeadzoneTown.unity";
    private const string MaterialFolder = "Assets/Deadzone/Materials/Town";
    private const string PrefabFolder = "Assets/Deadzone/Prefabs/Town";

    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

    [MenuItem("DeadZone/Phase 2/Generate Abandoned Town")]
    public static void Generate()
    {
        EnsureFolder("Assets/Deadzone/Materials", "Town");
        EnsureFolder("Assets/Deadzone/Prefabs", "Town");
        Materials.Clear();
        CreateMaterials();
        CreateBuildingPrefabs();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var town = new TownBuilder();
        town.Build();
        var sceneView = SceneView.lastActiveSceneView;
        if (sceneView != null)
            sceneView.LookAt(Vector3.zero, Quaternion.Euler(58, 0, 0), 88);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new InvalidOperationException("Could not save the generated town scene.");

        var sceneSettings = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        var townSceneIndex = sceneSettings.FindIndex(item => item.path == ScenePath);
        if (townSceneIndex < 0)
            sceneSettings.Add(new EditorBuildSettingsScene(ScenePath, true));
        else if (!sceneSettings[townSceneIndex].enabled)
            sceneSettings[townSceneIndex] = new EditorBuildSettingsScene(ScenePath, true);
        EditorBuildSettings.scenes = sceneSettings.ToArray();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("PHASE2_TOWN_GENERATED dimensions=120x120 buildings=12 supplies=5 medical=3 zombieSpawns=6 navmesh=" + town.NavMeshTriangleCount);
    }

    private static void EnsureFolder(string parent, string child)
    {
        var path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path))
            AssetDatabase.CreateFolder(parent, child);
    }

    private static void CreateMaterials()
    {
        AddMaterial("Road_Asphalt", new Color(0.105f, 0.12f, 0.13f));
        AddMaterial("Weathered_Concrete", new Color(0.43f, 0.43f, 0.39f));
        AddMaterial("Sidewalk_Concrete", new Color(0.34f, 0.35f, 0.33f));
        AddMaterial("Residential_Dust", new Color(0.43f, 0.34f, 0.27f));
        AddMaterial("Residential_Ash", new Color(0.36f, 0.38f, 0.36f));
        AddMaterial("Commercial_Faded", new Color(0.42f, 0.34f, 0.25f));
        AddMaterial("Warehouse_Rust", new Color(0.33f, 0.28f, 0.23f));
        AddMaterial("Roof_Dark", new Color(0.16f, 0.18f, 0.18f));
        AddMaterial("Window_Smoke", new Color(0.14f, 0.23f, 0.25f));
        AddMaterial("Door_Wood", new Color(0.23f, 0.16f, 0.11f));
        AddMaterial("Door_Metal", new Color(0.2f, 0.22f, 0.21f));
        AddMaterial("Road_Marking", new Color(0.78f, 0.68f, 0.39f));
        AddMaterial("Rust_Metal", new Color(0.35f, 0.19f, 0.12f));
        AddMaterial("Wood_Crate", new Color(0.34f, 0.23f, 0.13f));
        AddMaterial("Barrel_Olive", new Color(0.27f, 0.3f, 0.19f));
        AddMaterial("Foliage_Olive", new Color(0.22f, 0.29f, 0.18f));
        AddMaterial("Trunk", new Color(0.25f, 0.18f, 0.12f));
        AddMaterial("Warning_Yellow", new Color(0.83f, 0.58f, 0.12f));
        AddMaterial("Checkpoint_Red", new Color(0.56f, 0.15f, 0.11f));
        AddMaterial("Tire_Rubber", new Color(0.075f, 0.08f, 0.075f));
        AddMaterial("Vehicle_Dust", new Color(0.26f, 0.3f, 0.28f));
        AddMaterial("Ground_Dirt", new Color(0.23f, 0.24f, 0.2f));
    }

    private static Material AddMaterial(string name, Color color)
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
        Materials[name] = material;
        return material;
    }

    private static void CreateBuildingPrefabs()
    {
        SaveBuildingPrefab("Residential_A", "Residential_Dust", false, false);
        SaveBuildingPrefab("Residential_B", "Residential_Ash", true, false);
        SaveBuildingPrefab("Corner_Shop", "Commercial_Faded", false, true);
        SaveBuildingPrefab("Warehouse", "Warehouse_Rust", true, true);
    }

    private static void SaveBuildingPrefab(string prefabName, string wallMaterial, bool metalDoor, bool flatRoof)
    {
        var path = PrefabFolder + "/" + prefabName + ".prefab";
        var root = new GameObject(prefabName);
        root.isStatic = true;
        AddBox(root.transform, "MainStructure", new Vector3(0, 5, 0), new Vector3(13, 10, 10), Materials[wallMaterial], true, true);

        var front = -5.12f;
        if (flatRoof)
        {
            AddBox(root.transform, "FlatRoof", new Vector3(0, 10.12f, 0), new Vector3(14, 0.45f, 11), Materials["Roof_Dark"], false, true);
            AddBox(root.transform, "FrontParapet", new Vector3(0, 10.55f, front), new Vector3(14, 0.65f, 0.45f), Materials[wallMaterial], false, true);
        }
        else
        {
            var roofMaterial = Materials["Roof_Dark"];
            AddBox(root.transform, "LeftRoofSlope", new Vector3(-3.25f, 10.15f, 0), new Vector3(7.4f, 0.38f, 11), roofMaterial, false, true).transform.localRotation = Quaternion.Euler(0, 0, -22);
            AddBox(root.transform, "RightRoofSlope", new Vector3(3.25f, 10.15f, 0), new Vector3(7.4f, 0.38f, 11), roofMaterial, false, true).transform.localRotation = Quaternion.Euler(0, 0, 22);
        }

        var windowXs = new[] { -4.25f, 0, 4.25f };
        foreach (var x in windowXs)
        {
            if (Mathf.Abs(x) < 0.1f && !metalDoor) continue;
            AddWindow(root.transform, x, front - 0.035f, 5.8f);
        }
        AddWindow(root.transform, -6.58f, 0.9f, 5.7f, true);
        AddWindow(root.transform, 6.58f, 0.9f, 5.7f, true);

        var door = AddBox(root.transform, "FrontDoor", new Vector3(metalDoor ? 0 : 4.25f, 1.45f, front - 0.06f), new Vector3(2.25f, 2.9f, 0.18f), Materials[metalDoor ? "Door_Metal" : "Door_Wood"], false, true);
        AddBox(root.transform, "DoorHeader", new Vector3(door.transform.localPosition.x, 3.05f, front - 0.09f), new Vector3(2.6f, 0.22f, 0.28f), Materials["Roof_Dark"], false, true);
        if (metalDoor)
        {
            for (var i = -2; i <= 2; i++)
                AddBox(root.transform, "ShopSignStripe_" + i, new Vector3(i * 1.3f, 8.2f, front - 0.06f), new Vector3(1.05f, 0.28f, 0.15f), i % 2 == 0 ? Materials["Warning_Yellow"] : Materials["Checkpoint_Red"], false, true);
        }
        PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
    }

    private static void AddWindow(Transform parent, float x, float z, float y, bool side = false)
    {
        var position = side ? new Vector3(x, y, z) : new Vector3(x, y, z);
        AddBox(parent, "WindowFrame", position, side ? new Vector3(0.16f, 2.05f, 2.3f) : new Vector3(2.3f, 2.05f, 0.16f), Materials["Roof_Dark"], false, true);
        var inset = position + (side ? new Vector3(Mathf.Sign(x) * 0.1f, 0, 0) : new Vector3(0, 0, -0.1f));
        AddBox(parent, "SmokedWindow", inset, side ? new Vector3(0.12f, 1.7f, 1.95f) : new Vector3(1.95f, 1.7f, 0.12f), Materials["Window_Smoke"], false, true);
        AddBox(parent, "WindowCrossVertical", inset, side ? new Vector3(0.15f, 1.85f, 0.12f) : new Vector3(0.12f, 1.85f, 0.15f), Materials["Weathered_Concrete"], false, true);
        AddBox(parent, "WindowCrossHorizontal", inset, side ? new Vector3(0.15f, 0.12f, 2f) : new Vector3(2f, 0.12f, 0.15f), Materials["Weathered_Concrete"], false, true);
    }

    private static GameObject AddBox(Transform parent, string name, Vector3 localPosition, Vector3 size, Material material, bool collider, bool makeStatic)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().sharedMaterial = material;
        var box = part.GetComponent<BoxCollider>();
        box.enabled = collider;
        part.isStatic = makeStatic;
        return part;
    }

    private sealed class TownBuilder
    {
        private Transform environment;
        private Transform roads;
        private Transform buildings;
        private Transform props;
        private Transform boundaries;
        private Transform gameplay;
        private Transform playerSpawn;
        private Transform supplies;
        private Transform medical;
        private Transform zombies;
        private Transform escape;
        private Transform ammo;
        public int NavMeshTriangleCount { get; private set; }

        public void Build()
        {
            var root = new GameObject("DeadzoneTown");
            environment = Group(root.transform, "Environment");
            var ground = Group(environment, "Ground");
            roads = Group(environment, "Roads");
            buildings = Group(environment, "Buildings");
            props = Group(environment, "Props");
            boundaries = Group(environment, "Boundaries");
            var lighting = Group(root.transform, "Lighting");
            var navigation = Group(root.transform, "Navigation");
            gameplay = Group(root.transform, "GameplayPoints");
            playerSpawn = Group(gameplay, "PlayerSpawn");
            supplies = Group(gameplay, "SupplyPoints");
            medical = Group(gameplay, "MedicalKitPoints");
            zombies = Group(gameplay, "ZombieSpawnPoints");
            escape = Group(gameplay, "EscapeGate");
            ammo = Group(gameplay, "FutureAmmoSpawnPoints");

            BuildGround(ground);
            BuildRoads();
            BuildBuildings();
            BuildProps();
            BuildBoundaryWalls();
            BuildGameplayPoints();
            BuildLighting(lighting);
            BuildPreviewCamera(root.transform);
            BuildNavigation(navigation);
        }

        private void BuildGround(Transform parent)
        {
            AddBox(parent, "TownGround_120m", new Vector3(0, -0.3f, 0), new Vector3(120, 0.6f, 120), Materials["Ground_Dirt"], true, true);
            for (var x = -52; x <= 52; x += 13)
            for (var z = -52; z <= 52; z += 13)
            {
                if (Mathf.Abs(x) < 8 || Mathf.Abs(z) < 8 || x == -26 || z == 39) continue;
                var grass = AddBox(parent, "DirtPatch", new Vector3(x, 0.012f, z), new Vector3(9.5f, 0.025f, 9.5f), Materials["Ground_Dirt"], false, true);
                grass.transform.localScale = new Vector3(9.5f, 0.025f, 9.5f);
            }
        }

        private void BuildRoads()
        {
            AddBox(roads, "MainStreet_NorthSouth", new Vector3(0, 0.035f, 0), new Vector3(12, 0.12f, 120), Materials["Road_Asphalt"], false, true);
            AddBox(roads, "MainStreet_EastWest", new Vector3(0, 0.04f, 0), new Vector3(120, 0.13f, 12), Materials["Road_Asphalt"], false, true);
            AddBox(roads, "WestServiceRoad", new Vector3(-34, 0.04f, 0), new Vector3(7, 0.13f, 120), Materials["Road_Asphalt"], false, true);
            AddBox(roads, "NorthServiceRoad", new Vector3(0, 0.04f, 34), new Vector3(120, 0.13f, 7), Materials["Road_Asphalt"], false, true);

            AddSidewalkPair(roads, true, 0, 8.5f, 120);
            AddSidewalkPair(roads, false, 0, 8.5f, 120);
            AddSidewalkPair(roads, true, -34, 5f, 120);
            AddSidewalkPair(roads, false, 34, 5f, 120);

            for (var z = -51; z <= 51; z += 13)
            {
                AddBox(roads, "BrokenCenterLine", new Vector3(0, 0.115f, z), new Vector3(0.22f, 0.018f, 5.5f), Materials["Road_Marking"], false, true);
                AddBox(roads, "BrokenCenterLine_West", new Vector3(-34, 0.115f, z), new Vector3(0.18f, 0.018f, 4.5f), Materials["Road_Marking"], false, true);
            }
            for (var x = -53; x <= 53; x += 13)
            {
                AddBox(roads, "BrokenCenterLine_EastWest", new Vector3(x, 0.12f, 0), new Vector3(5.5f, 0.018f, 0.22f), Materials["Road_Marking"], false, true);
                AddBox(roads, "BrokenCenterLine_North", new Vector3(x, 0.12f, 34), new Vector3(4.5f, 0.018f, 0.18f), Materials["Road_Marking"], false, true);
            }

            // Short crosswalk bars make the main intersection readable at a glance.
            for (var i = -4; i <= 4; i++)
            {
                AddBox(roads, "Crosswalk_North", new Vector3(i * 1.15f, 0.13f, 8.1f), new Vector3(0.65f, 0.02f, 2.3f), Materials["Weathered_Concrete"], false, true);
                AddBox(roads, "Crosswalk_South", new Vector3(i * 1.15f, 0.13f, -8.1f), new Vector3(0.65f, 0.02f, 2.3f), Materials["Weathered_Concrete"], false, true);
            }
        }

        private void AddSidewalkPair(Transform parent, bool vertical, float center, float offset, float length)
        {
            for (var sign = -1; sign <= 1; sign += 2)
            {
                var position = vertical ? new Vector3(center + sign * offset, 0.12f, 0) : new Vector3(0, 0.12f, center + sign * offset);
                var size = vertical ? new Vector3(3.1f, 0.2f, length) : new Vector3(length, 0.2f, 3.1f);
                AddBox(parent, "Pavement", position, size, Materials["Sidewalk_Concrete"], true, true);
            }
        }

        private void BuildBuildings()
        {
            PlaceBuilding("House_NW_01", "Residential_A", new Vector3(-47, 0, 48), 90);
            PlaceBuilding("House_NW_02", "Residential_B", new Vector3(-14, 0, 48), 270);
            PlaceBuilding("House_NW_03", "Residential_A", new Vector3(-47, 0, 20), 0);
            PlaceBuilding("House_NW_04", "Residential_B", new Vector3(-14, 0, 20), 180);
            PlaceBuilding("CornerShop_NorthEast", "Corner_Shop", new Vector3(20, 0, 47), 180);
            PlaceBuilding("House_NE_01", "Residential_B", new Vector3(46, 0, 44), 0);
            PlaceBuilding("House_NE_02", "Residential_A", new Vector3(21, 0, 20), 90);
            PlaceBuilding("House_NE_03", "Residential_B", new Vector3(46, 0, 17), 270);
            PlaceBuilding("House_SW_01", "Residential_A", new Vector3(-47, 0, -19), 180);
            PlaceBuilding("House_SW_02", "Residential_B", new Vector3(-14, 0, -20), 0);
            PlaceBuilding("House_SW_03", "Residential_A", new Vector3(-47, 0, -48), 90);
            PlaceBuilding("Warehouse_SE", "Warehouse", new Vector3(43, 0, -44), 180);
        }

        private void PlaceBuilding(string name, string prefabName, Vector3 position, float yaw)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/" + prefabName + ".prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = name;
            instance.transform.SetParent(buildings, false);
            instance.transform.position = position;
            instance.transform.rotation = Quaternion.Euler(0, yaw, 0);
            instance.isStatic = true;
        }

        private void BuildProps()
        {
            // Compact wrecks sit beside streets and leave broad walking lanes open.
            CreateCar("AbandonedSedan_01", new Vector3(-16, 0, -6), 12);
            CreateCar("AbandonedVan_02", new Vector3(15, 0, 7), 168);
            CreateCar("AbandonedTruck_03", new Vector3(-42, 0, 6), 90, true);
            CreateCar("AbandonedSedan_04", new Vector3(37, 0, 5), 84);

            var cratePoints = new[]
            {
                new Vector3(-27, 0, 13), new Vector3(-20, 0, 13), new Vector3(13, 0, 24),
                new Vector3(29, 0, -18), new Vector3(-50, 0, -31), new Vector3(50, 0, 28),
                new Vector3(-18, 0, -37), new Vector3(29, 0, 49), new Vector3(52, 0, -28),
                new Vector3(-51, 0, 32), new Vector3(13, 0, -49), new Vector3(-27, 0, 49)
            };
            for (var i = 0; i < cratePoints.Length; i++) CreateCrate("SupplyCrate_" + (i + 1).ToString("00"), cratePoints[i], i % 3 == 0 ? 1.7f : 1.25f);

            var barrelPoints = new[] { new Vector3(-24, 0, 8), new Vector3(25, 0, 11), new Vector3(-52, 0, -10), new Vector3(52, 0, 10), new Vector3(-10, 0, 50), new Vector3(18, 0, -50), new Vector3(-51, 0, 8), new Vector3(52, 0, -6) };
            for (var i = 0; i < barrelPoints.Length; i++) CreateBarrel("RustBarrel_" + (i + 1).ToString("00"), barrelPoints[i]);

            for (var i = 0; i < 8; i++)
            {
                var side = i % 2 == 0 ? -1 : 1;
                var x = (i < 4 ? -1 : 1) * (10 + (i % 4) * 7);
                var z = side * (13 + (i * 7) % 31);
                CreateBarricade("RoadBarricade_" + (i + 1).ToString("00"), new Vector3(x, 0, z), i % 2 == 0 ? 90 : 0);
            }

            for (var i = 0; i < 16; i++)
            {
                var x = (i % 4) * 27 - 40;
                var z = (i / 4) * 29 - 43;
                if (Mathf.Abs(x) < 10 || Mathf.Abs(z) < 9) continue;
                CreateTree("OliveTree_" + (i + 1).ToString("00"), new Vector3(x, 0, z), 0.8f + (i % 3) * 0.18f);
            }
            CreateRubble("RubblePile_01", new Vector3(-23, 0, -9));
            CreateRubble("RubblePile_02", new Vector3(28, 0, 9));
            CreateRubble("RubblePile_03", new Vector3(-51, 0, 17));
            CreateRubble("RubblePile_04", new Vector3(51, 0, -15));
        }

        private void CreateCar(string name, Vector3 position, float yaw, bool truck = false)
        {
            var root = Group(props, name);
            root.position = position;
            root.rotation = Quaternion.Euler(0, yaw, 0);
            var length = truck ? 7.2f : 5.5f;
            var width = truck ? 2.7f : 2.3f;
            AddBox(root, "Chassis", new Vector3(0, 0.9f, 0), new Vector3(width, 0.85f, length), Materials["Vehicle_Dust"], true, true);
            AddBox(root, "Cabin", new Vector3(0, 1.72f, truck ? -0.65f : 0.15f), new Vector3(width * 0.86f, 0.85f, truck ? 3.4f : 2.75f), Materials["Window_Smoke"], false, true);
            AddBox(root, "Hood", new Vector3(0, 1.35f, length * 0.34f), new Vector3(width, 0.3f, length * 0.28f), Materials["Vehicle_Dust"], false, true);
            for (var side = -1; side <= 1; side += 2)
            for (var z = -1; z <= 1; z += 2)
            {
                var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.name = "Tire";
                wheel.transform.SetParent(root, false);
                wheel.transform.localPosition = new Vector3(side * width * 0.52f, 0.48f, z * length * 0.31f);
                wheel.transform.localScale = new Vector3(0.78f, 0.22f, 0.78f);
                wheel.transform.localRotation = Quaternion.Euler(0, 0, 90);
                wheel.GetComponent<Renderer>().sharedMaterial = Materials["Tire_Rubber"];
                UnityEngine.Object.DestroyImmediate(wheel.GetComponent<Collider>());
                wheel.isStatic = true;
            }
        }

        private void CreateCrate(string name, Vector3 position, float size)
        {
            var crate = AddBox(props, name, position + new Vector3(0, size * 0.5f, 0), new Vector3(size, size, size), Materials["Wood_Crate"], true, true);
            for (var i = -1; i <= 1; i += 2)
                AddBox(crate.transform, "CrateBand", new Vector3(i * 0.26f, 0, -0.51f), new Vector3(0.1f, 0.99f, 0.035f), Materials["Rust_Metal"], false, true);
        }

        private void CreateBarrel(string name, Vector3 position)
        {
            var barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            barrel.name = name;
            barrel.transform.SetParent(props, false);
            barrel.transform.position = position + new Vector3(0, 0.65f, 0);
            barrel.transform.localScale = new Vector3(1.1f, 0.65f, 1.1f);
            barrel.GetComponent<Renderer>().sharedMaterial = Materials["Barrel_Olive"];
            barrel.isStatic = true;
            for (var y = 0.36f; y <= 0.92f; y += 0.56f)
            {
                var band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                band.name = "Barrel_RustBand";
                band.transform.SetParent(barrel.transform, false);
                band.transform.localPosition = new Vector3(0, y, 0);
                band.transform.localScale = new Vector3(1.04f, 0.07f, 1.04f);
                band.GetComponent<Renderer>().sharedMaterial = Materials["Rust_Metal"];
                UnityEngine.Object.DestroyImmediate(band.GetComponent<Collider>());
                band.isStatic = true;
            }
        }

        private void CreateBarricade(string name, Vector3 position, float yaw)
        {
            var root = Group(props, name);
            root.position = position;
            root.rotation = Quaternion.Euler(0, yaw, 0);
            AddBox(root, "ConcreteBarrier", new Vector3(0, 0.58f, 0), new Vector3(5.2f, 1.15f, 0.7f), Materials["Weathered_Concrete"], true, true);
            for (var i = -2; i <= 2; i++)
                AddBox(root, "YellowWarningStripe", new Vector3(i * 0.95f, 0.59f, -0.37f), new Vector3(0.4f, 1.12f, 0.06f), Materials["Warning_Yellow"], false, true).transform.localRotation = Quaternion.Euler(0, 0, 25);
        }

        private void CreateTree(string name, Vector3 position, float scale)
        {
            var root = Group(props, name);
            root.position = position;
            root.localScale = Vector3.one * scale;
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Trunk";
            trunk.transform.SetParent(root, false);
            trunk.transform.localPosition = new Vector3(0, 1.4f, 0);
            trunk.transform.localScale = new Vector3(0.45f, 1.4f, 0.45f);
            trunk.GetComponent<Renderer>().sharedMaterial = Materials["Trunk"];
            trunk.isStatic = true;
            var foliage = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            foliage.name = "OliveCanopy";
            foliage.transform.SetParent(root, false);
            foliage.transform.localPosition = new Vector3(0, 3.6f, 0);
            foliage.transform.localScale = new Vector3(3.2f, 3.1f, 3.2f);
            foliage.GetComponent<Renderer>().sharedMaterial = Materials["Foliage_Olive"];
            UnityEngine.Object.DestroyImmediate(foliage.GetComponent<Collider>());
            foliage.isStatic = true;
        }

        private void CreateRubble(string name, Vector3 position)
        {
            var root = Group(props, name);
            var pieces = new[]
            {
                new Vector3(-0.7f, 0.35f, 0), new Vector3(0.3f, 0.28f, 0.5f), new Vector3(0.9f, 0.22f, -0.4f), new Vector3(-0.1f, 0.2f, -0.7f)
            };
            for (var i = 0; i < pieces.Length; i++)
            {
                var size = i % 2 == 0 ? 0.9f : 0.65f;
                var stone = AddBox(root, "RubbleBlock", position + pieces[i], new Vector3(size, size, size), Materials["Weathered_Concrete"], i == 0, true);
                stone.transform.rotation = Quaternion.Euler(i * 13, i * 21, i * 8);
            }
        }

        private void BuildBoundaryWalls()
        {
            for (var x = -54; x <= 54; x += 12)
            {
                if (x != 42 && x != 54) AddBox(boundaries, "NorthPerimeterWall", new Vector3(x, 2.5f, 59), new Vector3(12, 5, 1), Materials["Weathered_Concrete"], true, true);
                AddBox(boundaries, "SouthPerimeterWall", new Vector3(x, 2.5f, -59), new Vector3(12, 5, 1), Materials["Weathered_Concrete"], true, true);
            }
            AddBox(boundaries, "WestPerimeterWall", new Vector3(-59, 2.5f, 0), new Vector3(1, 5, 120), Materials["Weathered_Concrete"], true, true);
            AddBox(boundaries, "EastPerimeterWall", new Vector3(59, 2.5f, 0), new Vector3(1, 5, 120), Materials["Weathered_Concrete"], true, true);
            for (var x = 40; x <= 53; x += 2)
                AddBox(boundaries, "NorthFencePost", new Vector3(x, 1.4f, 59), new Vector3(0.35f, 2.8f, 0.35f), Materials["Rust_Metal"], true, true);
        }

        private void BuildGameplayPoints()
        {
            AddMarker(playerSpawn, "PlayerSpawnPoint", new Vector3(-50, 0.2f, -38), Materials["Warning_Yellow"]);
            var supplyLocations = new[] { new Vector3(-45, 0.2f, 7), new Vector3(-18, 0.2f, -43), new Vector3(30, 0.2f, -26), new Vector3(49, 0.2f, 9), new Vector3(31, 0.2f, 49) };
            for (var i = 0; i < supplyLocations.Length; i++) AddMarker(supplies, "SupplyPoint_" + (i + 1).ToString("00"), supplyLocations[i], Materials["Warning_Yellow"]);
            var medicalLocations = new[] { new Vector3(-50, 0.2f, 28), new Vector3(48, 0.2f, -28), new Vector3(-22, 0.2f, 43) };
            for (var i = 0; i < medicalLocations.Length; i++) AddMarker(medical, "MedicalKitPoint_" + (i + 1).ToString("00"), medicalLocations[i], Materials["Checkpoint_Red"]);
            var zombieLocations = new[] { new Vector3(-53, 0.2f, 35), new Vector3(-28, 0.2f, 53), new Vector3(30, 0.2f, 53), new Vector3(53, 0.2f, 30), new Vector3(53, 0.2f, -45), new Vector3(-50, 0.2f, -33) };
            for (var i = 0; i < zombieLocations.Length; i++) AddMarker(zombies, "ZombieSpawnPoint_" + (i + 1).ToString("00"), zombieLocations[i], Materials["Checkpoint_Red"]);
            AddMarker(escape, "EscapeGatePoint", new Vector3(47, 0.2f, 53), Materials["Warning_Yellow"]);
            CreateEscapeGate();
            AddMarker(ammo, "AmmoSpawnPoint_01", new Vector3(-30, 0.2f, -48), Materials["Warning_Yellow"]);
            AddMarker(ammo, "AmmoSpawnPoint_02", new Vector3(31, 0.2f, 32), Materials["Warning_Yellow"]);
            AddMarker(ammo, "AmmoSpawnPoint_03", new Vector3(-49, 0.2f, -4), Materials["Warning_Yellow"]);
        }

        private void CreateEscapeGate()
        {
            AddBox(escape, "GatePillar_Left", new Vector3(41.5f, 3, 56), new Vector3(1.2f, 6, 1.2f), Materials["Weathered_Concrete"], true, true);
            AddBox(escape, "GatePillar_Right", new Vector3(54.5f, 3, 56), new Vector3(1.2f, 6, 1.2f), Materials["Weathered_Concrete"], true, true);
            AddBox(escape, "EvacuationSign", new Vector3(48, 6.1f, 55.4f), new Vector3(12, 1.1f, 0.35f), Materials["Checkpoint_Red"], false, true);
            AddBox(escape, "GateArm", new Vector3(48, 1.3f, 57.3f), new Vector3(12, 0.25f, 0.35f), Materials["Warning_Yellow"], false, true).transform.localRotation = Quaternion.Euler(0, 0, -12);
            for (var i = 0; i < 5; i++)
                AddBox(escape, "GateWarningStripe", new Vector3(43.5f + i * 2.1f, 1.31f, 57.08f), new Vector3(0.55f, 0.27f, 0.07f), Materials["Roof_Dark"], false, true);
            var beacon = new GameObject("CheckpointBeacon");
            beacon.transform.SetParent(escape, false);
            beacon.transform.position = new Vector3(48, 8, 55.5f);
            var light = beacon.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.85f, 0.25f, 0.12f);
            light.intensity = 1.6f;
            light.range = 8;
            light.shadows = LightShadows.None;
        }

        private void AddMarker(Transform parent, string name, Vector3 position, Material color)
        {
            var marker = new GameObject(name);
            marker.transform.SetParent(parent, false);
            marker.transform.position = position;
            var visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            visual.name = "EditorMarker";
            visual.transform.SetParent(marker.transform, false);
            visual.transform.localPosition = new Vector3(0, 0.08f, 0);
            visual.transform.localScale = new Vector3(1.2f, 0.08f, 1.2f);
            visual.GetComponent<Renderer>().sharedMaterial = color;
            UnityEngine.Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.hideFlags = HideFlags.HideInHierarchy;
        }

        private void BuildLighting(Transform parent)
        {
            var lightObject = new GameObject("Sun_DustyAfternoon");
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.rotation = Quaternion.Euler(48, -32, 0);
            var sun = lightObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.87f, 0.68f);
            sun.intensity = 1.05f;
            sun.shadows = LightShadows.Hard;
            sun.shadowStrength = 0.65f;
            sun.shadowBias = 0.08f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.32f, 0.34f, 0.34f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.43f, 0.46f, 0.45f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 75;
            RenderSettings.fogEndDistance = 155;
            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                var sky = new Material(skyShader) { name = "Deadzone_Town_Sky" };
                sky.SetColor("_SkyTint", new Color(0.52f, 0.56f, 0.54f));
                sky.SetColor("_GroundColor", new Color(0.25f, 0.27f, 0.25f));
                var skyPath = MaterialFolder + "/Deadzone_Town_Sky.mat";
                var existing = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                if (existing == null) AssetDatabase.CreateAsset(sky, skyPath);
                else { existing.CopyPropertiesFromMaterial(sky); UnityEngine.Object.DestroyImmediate(sky); sky = existing; }
                RenderSettings.skybox = sky;
            }
        }

        private void BuildPreviewCamera(Transform parent)
        {
            var cameraObject = new GameObject("ScenePreviewCamera");
            cameraObject.transform.SetParent(parent, false);
            cameraObject.transform.position = new Vector3(84, 78, -104);
            cameraObject.transform.LookAt(new Vector3(0, 1, 0));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.fieldOfView = 48;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 220;
            camera.allowHDR = false;
            camera.allowMSAA = true;
        }

        private void BuildNavigation(Transform parent)
        {
            var surfaceObject = new GameObject("NavMeshSurface");
            surfaceObject.transform.SetParent(parent, false);
            var surface = surfaceObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~0;
            surface.ignoreNavMeshAgent = true;
            surface.ignoreNavMeshObstacle = true;
            surface.BuildNavMesh();

            NavMeshTriangleCount = NavMesh.CalculateTriangulation().indices.Length / 3;
            var markers = gameplay.GetComponentsInChildren<Transform>(true);
            var checkedMarkers = 0;
            foreach (var marker in markers)
            {
                if (!marker.name.StartsWith("SupplyPoint_") && !marker.name.StartsWith("MedicalKitPoint_") &&
                    !marker.name.StartsWith("ZombieSpawnPoint_") && marker.name != "EscapeGatePoint" && marker.name != "PlayerSpawnPoint") continue;
                NavMeshHit hit;
                if (!NavMesh.SamplePosition(marker.position, out hit, 3f, NavMesh.AllAreas))
                    Debug.LogWarning("PHASE2_NAV_UNREACHABLE " + marker.name + " at " + marker.position);
                else
                    checkedMarkers++;
            }
            Debug.Log("PHASE2_NAV_BAKED triangles=" + NavMeshTriangleCount + " gameplayMarkersReachable=" + checkedMarkers + " surface=PhysicsColliders");
        }

        private static Transform Group(Transform parent, string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }
    }
}
