using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>Builds original lightweight skinned characters and reusable procedural animation clips.</summary>
public static class DeadzoneRiggedCharacterBuilder
{
    private const string AnimationFolder = "Assets/Deadzone/Animations";
    private const string MaterialFolder = "Assets/Deadzone/Materials/Phase7Characters";
    private const string PlayerPath = "Assets/Deadzone/Prefabs/Player/Player.prefab";
    private const string ZombiePath = "Assets/Deadzone/Prefabs/Zombies/Zombie.prefab";
    private static readonly string[] BoneNames = { "Root", "Hips", "Spine", "Head", "Arm_L", "Arm_R", "Forearm_L", "Forearm_R", "Leg_L", "Leg_R", "Shin_L", "Shin_R", "Hand_L", "Hand_R", "Foot_L", "Foot_R" };

    public static GameObject[] BuildAll()
    {
        EnsureAssetFolder(AnimationFolder);
        EnsureAssetFolder(MaterialFolder);
        EnsureAssetFolder("Assets/Deadzone/Models/Generated");
        EnsureAssetFolder("Assets/Deadzone/Prefabs/Player");
        EnsureAssetFolder("Assets/Deadzone/Prefabs/Zombies");

        if (!AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath))
            throw new FileNotFoundException("The existing functional player prefab is required for Phase 7 setup.", PlayerPath);
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(ZombiePath))
            throw new FileNotFoundException("The existing functional base zombie prefab is required for Phase 7 setup.", ZombiePath);

        var playerController = BuildPlayerController();
        var zombieController = BuildZombieController();
        var playerPalette = MakePalette("Survivor", new[] { new Color(.25f,.33f,.20f), new Color(.48f,.33f,.23f), new Color(.15f,.19f,.17f), new Color(.12f,.10f,.075f), new Color(.20f,.25f,.17f) });
        BuildPrefab(PlayerPath, "ReplaceableSurvivorModel", false, 0, playerPalette, playerController);

        var variants = new GameObject[3];
        var zombiePalettes = new[]
        {
            new[] { new Color(.20f,.24f,.19f), new Color(.42f,.48f,.34f), new Color(.18f,.18f,.16f), new Color(.12f,.10f,.08f), new Color(.34f,.15f,.12f) },
            new[] { new Color(.26f,.19f,.18f), new Color(.49f,.37f,.32f), new Color(.16f,.14f,.14f), new Color(.12f,.10f,.09f), new Color(.31f,.12f,.10f) },
            new[] { new Color(.20f,.21f,.25f), new Color(.57f,.53f,.42f), new Color(.19f,.17f,.16f), new Color(.12f,.10f,.08f), new Color(.39f,.18f,.12f) }
        };
        var names = new[] { "Standard", "Damaged", "Heavy" };
        for (var i = 0; i < variants.Length; i++)
        {
            var path = i == 0 ? ZombiePath : "Assets/Deadzone/Prefabs/Zombies/Zombie_" + names[i] + ".prefab";
            BuildPrefab(path, "ReplaceableZombieModel", true, i, MakePalette("Zombie_" + names[i], zombiePalettes[i]), zombieController);
            variants[i] = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        ValidateGeneratedAssets(variants);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("PHASE7_RIGS_BUILT player=skinned-low-poly playerClips=Idle,Walk,Run,Jump,Land,Death zombieVariations=3 zombieClips=Idle,Chase,Attack rootMotion=false");
        return variants;
    }

    private static void ValidateGeneratedAssets(GameObject[] variants)
    {
        var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath);
        var playerModel = player != null ? player.transform.Find("ReplaceableSurvivorModel") : null;
        var playerSkin = playerModel != null ? playerModel.GetComponent<SkinnedMeshRenderer>() : null;
        var playerAnimator = playerModel != null ? playerModel.GetComponent<Animator>() : null;
        if (playerSkin == null || playerSkin.sharedMesh == null || playerSkin.sharedMesh.bindposes.Length < 14 ||
            playerSkin.sharedMesh.boneWeights.Length != playerSkin.sharedMesh.vertexCount || playerAnimator == null || playerAnimator.runtimeAnimatorController == null || playerAnimator.avatar == null || !playerAnimator.avatar.isHuman)
            throw new System.InvalidOperationException("Generated survivor prefab is missing a weighted mesh, rig bindings or Animator Controller.");
        if (variants == null || variants.Length != 3) throw new System.InvalidOperationException("Expected three zombie appearance prefabs.");
        for (var i = 0; i < variants.Length; i++)
        {
            var model = variants[i] != null ? variants[i].transform.Find("ReplaceableZombieModel") : null;
            var skin = model != null ? model.GetComponent<SkinnedMeshRenderer>() : null;
            var animator = model != null ? model.GetComponent<Animator>() : null;
            if (skin == null || skin.sharedMesh == null || skin.sharedMesh.bindposes.Length < 14 ||
                skin.sharedMesh.boneWeights.Length != skin.sharedMesh.vertexCount || animator == null || animator.runtimeAnimatorController == null || animator.avatar == null || !animator.avatar.isHuman ||
                variants[i].GetComponent<ZombieController>() == null || variants[i].GetComponent<UnityEngine.AI.NavMeshAgent>() == null)
                throw new System.InvalidOperationException("Generated zombie variation " + i + " is missing its skinned mesh, controller or NavMeshAgent.");
        }
        foreach (var clipName in new[] { "Survivor_Idle", "Survivor_Walk", "Survivor_Run", "Survivor_Jump", "Survivor_Land", "Survivor_Death", "Zombie_Idle", "Zombie_Chase", "Zombie_Attack" })
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimationFolder + "/" + clipName + ".anim") == null)
                throw new System.InvalidOperationException("Missing generated animation clip: " + clipName);
        Debug.Log("PHASE7_CHARACTER_ASSET_CHECKS_OK player=weightedSkinnedRig+Animator zombieVariations=3 animationClips=9 navMeshAgentPerVariant=true");
    }

    private static void BuildPrefab(string path, string modelName, bool zombie, int variation, Material[] palette, AnimatorController controller)
    {
        EnsureAssetFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(path))
        {
            if (!zombie || path == ZombiePath)
                throw new FileNotFoundException("Required functional base prefab was not found; no blank prefab was created.", path);

            var source = AssetDatabase.LoadAssetAtPath<GameObject>(ZombiePath);
            if (!source)
                throw new FileNotFoundException("Cannot create a zombie variation because the functional base zombie prefab is missing.", ZombiePath);
            ValidateFunctionalZombie(source, ZombiePath);
            if (!AssetDatabase.CopyAsset(ZombiePath, path))
                throw new System.InvalidOperationException("Unity could not clone the base zombie prefab to " + path + ".");
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        var root = PrefabUtility.LoadPrefabContents(path);
        if (root == null) throw new System.InvalidOperationException("Prefab exists but Unity could not open it: " + path);
        try
        {
            if (zombie) ValidateFunctionalZombie(root, path);
            var old = root.transform.Find(modelName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var model = new GameObject(modelName);
            model.transform.SetParent(root.transform, false);
            model.transform.localScale = Vector3.one * .9f;
            if (zombie && variation == 2) model.transform.localScale = new Vector3(1.01f, .97f, 1.01f);
            if (zombie) model.transform.localRotation = Quaternion.Euler(variation == 2 ? 13f : 8f, 0f, 0f);

            var rig = new GameObject("Rig").transform;
            rig.SetParent(model.transform, false);
            var bones = MakeRig(rig);
            var assetName = zombie ? "Zombie_" + new[] { "Standard", "Damaged", "Heavy" }[variation] : "Survivor";
            var mesh = BuildSkinnedMesh(zombie, variation, palette, bones, assetName);
            var renderer = model.gameObject.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = mesh;
            renderer.sharedMaterials = palette;
            renderer.rootBone = bones[0];
            renderer.bones = bones;
            renderer.localBounds = new Bounds(new Vector3(0f, .95f, 0f), new Vector3(1.35f, 2.2f, 1.15f));
            var animator = model.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.avatar = BuildHumanoidAvatar(model, assetName);
            animator.applyRootMotion = false;
            if (zombie)
            {
                var ai = root.GetComponent<ZombieController>();
                var animation = root.GetComponent<ZombieAnimation>();
                if (animation == null) animation = root.AddComponent<ZombieAnimation>();
                animation.Configure(ai, animator, null, null, null, null);
            }
            else
            {
                var movement = root.GetComponent<PlayerController>();
                var animation = root.GetComponent<PlayerAnimation>();
                if (animation == null) animation = root.AddComponent<PlayerAnimation>();
                animation.Configure(movement, animator, null, null, null, null);
            }
            var savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            if (savedPrefab == null) throw new System.InvalidOperationException("Unity failed to save generated prefab: " + path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void ValidateFunctionalZombie(GameObject prefab, string path)
    {
        if (prefab.GetComponent<ZombieController>() == null || prefab.GetComponent<UnityEngine.AI.NavMeshAgent>() == null ||
            prefab.GetComponentInChildren<Collider>(true) == null)
            throw new System.InvalidOperationException("Zombie prefab must retain its ZombieController, NavMeshAgent and collider before visual replacement: " + path);
    }

    private static Transform[] MakeRig(Transform rig)
    {
        var bones = new Transform[BoneNames.Length];
        bones[0] = rig;
        bones[1] = Bone("Hips", rig, new Vector3(0f,.78f,0f));
        bones[2] = Bone("Spine", bones[1], new Vector3(0f,.30f,0f));
        bones[3] = Bone("Head", bones[2], new Vector3(0f,.60f,0f));
        bones[4] = Bone("Arm_L", bones[2], new Vector3(-.28f,.36f,0f));
        bones[5] = Bone("Arm_R", bones[2], new Vector3(.28f,.36f,0f));
        bones[6] = Bone("Forearm_L", bones[4], new Vector3(0f,-.30f,0f));
        bones[7] = Bone("Forearm_R", bones[5], new Vector3(0f,-.30f,0f));
        bones[8] = Bone("Leg_L", bones[1], new Vector3(-.16f,-.02f,0f));
        bones[9] = Bone("Leg_R", bones[1], new Vector3(.16f,-.02f,0f));
        bones[10] = Bone("Shin_L", bones[8], new Vector3(0f,-.34f,0f));
        bones[11] = Bone("Shin_R", bones[9], new Vector3(0f,-.34f,0f));
        bones[12] = Bone("Hand_L", bones[6], new Vector3(0f,-.20f,0f));
        bones[13] = Bone("Hand_R", bones[7], new Vector3(0f,-.20f,0f));
        bones[14] = Bone("Foot_L", bones[10], new Vector3(0f,-.28f,.05f));
        bones[15] = Bone("Foot_R", bones[11], new Vector3(0f,-.28f,.05f));
        return bones;
    }

    private static Transform Bone(string name, Transform parent, Vector3 position)
    {
        var bone = new GameObject(name).transform;
        bone.SetParent(parent, false);
        bone.localPosition = position;
        return bone;
    }

    private static Mesh BuildSkinnedMesh(bool zombie, int variation, Material[] palette, Transform[] bones, string assetName)
    {
        var data = new LowPolyMeshData(palette.Length);
        var skin = zombie ? 1 : 1;
        var torso = zombie ? 0 : 0;
        var pants = 2;
        var boots = 3;
        var pack = 4;
        data.Tapered(new Vector3(0f,.80f,0f), new Vector3(0f,1.39f,0f), .20f,.30f,.14f,.18f,1,torso);
        data.Ellipsoid(new Vector3(0f,1.53f,0f), new Vector3(.14f,.17f,.13f), .35f,.16f,1,skin);
        data.Ellipsoid(new Vector3(0f,1.78f,.02f), new Vector3(.17f,.22f,.16f), .36f,.18f,3,skin);
        data.Tapered(new Vector3(-.30f,1.12f,0f), new Vector3(-.30f,1.39f,0f), .075f,.115f,.07f,.10f,4,zombie?1:0);
        data.Tapered(new Vector3(.30f,1.12f,0f), new Vector3(.30f,1.39f,0f), .075f,.115f,.07f,.10f,5,zombie?1:0);
        data.Tapered(new Vector3(-.30f,.90f,.015f), new Vector3(-.30f,1.12f,.015f), .065f,.08f,.06f,.075f,6,zombie?1:0);
        data.Tapered(new Vector3(.30f,.90f,.015f), new Vector3(.30f,1.12f,.015f), .065f,.08f,.06f,.075f,7,zombie?1:0);
        data.Ellipsoid(new Vector3(-.30f,.86f,.035f), new Vector3(.085f,.095f,.075f), .35f,.12f,12,skin);
        data.Ellipsoid(new Vector3(.30f,.86f,.035f), new Vector3(.085f,.095f,.075f), .35f,.12f,13,skin);
        data.Tapered(new Vector3(-.16f,.41f,0f), new Vector3(-.16f,.75f,0f), .08f,.125f,.075f,.105f,8,pants);
        data.Tapered(new Vector3(.16f,.41f,0f), new Vector3(.16f,.75f,0f), .08f,.125f,.075f,.105f,9,pants);
        data.Tapered(new Vector3(-.16f,.08f,0f), new Vector3(-.16f,.41f,0f), .075f,.08f,.07f,.075f,10,pants);
        data.Tapered(new Vector3(.16f,.08f,0f), new Vector3(.16f,.41f,0f), .075f,.08f,.07f,.075f,11,pants);
        data.Box(new Vector3(-.16f,.07f,.075f), new Vector3(.13f,.14f,.28f),14,boots);
        data.Box(new Vector3(.16f,.07f,.075f), new Vector3(.13f,.14f,.28f),15,boots);
        if (!zombie)
        {
            data.Box(new Vector3(0f,1.12f,-.23f), new Vector3(.38f,.48f,.22f),2,pack);
            data.Tapered(new Vector3(0f,1.10f,.17f), new Vector3(0f,1.35f,.17f), .18f,.20f,.07f,.075f,2,pack);
            data.Box(new Vector3(-.20f,.54f,0f), new Vector3(.08f,.22f,.13f),8,pack);
            data.Box(new Vector3(.20f,.54f,0f), new Vector3(.08f,.22f,.13f),9,pack);
        }
        else
        {
            var shoulder = variation == 2 ? .37f : .30f;
            data.Ellipsoid(new Vector3(shoulder,1.35f,-.01f), new Vector3(variation==2?.20f:.12f,.14f,.12f), .30f,.16f,2,torso);
            data.Ellipsoid(new Vector3(-shoulder,1.35f,-.01f), new Vector3(variation==2?.20f:.12f,.14f,.12f), .30f,.16f,2,torso);
            data.Box(new Vector3(.05f,1.23f,.18f), new Vector3(.18f,.08f,.035f),2,4);
        }
        var mesh = data.ToMesh(zombie ? "ZombieLowPolySkin" : "SurvivorLowPolySkin");
        var weights = new BoneWeight[mesh.vertexCount];
        for (var i = 0; i < weights.Length; i++) weights[i] = data.Weights[i];
        mesh.boneWeights = weights;
        var bindposes = new Matrix4x4[bones.Length];
        for (var i = 0; i < bones.Length; i++) bindposes[i] = bones[i].worldToLocalMatrix;
        mesh.bindposes = bindposes;
        var meshPath = "Assets/Deadzone/Models/Generated/" + assetName + "_SkinnedMesh.asset";
        var existingMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (existingMesh != null)
        {
            // Keep the existing asset GUID so any already-saved prefab references remain valid.
            EditorUtility.CopySerialized(mesh, existingMesh);
            EditorUtility.SetDirty(existingMesh);
            Object.DestroyImmediate(mesh);
            return existingMesh;
        }
        AssetDatabase.CreateAsset(mesh, meshPath);
        return AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
    }

    private static Material[] MakePalette(string prefix, Color[] colors)
    {
        var names = new[] { "Cloth", "Skin", "Trousers", "Boots", "PackAndTrim" };
        var result = new Material[colors.Length];
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        for (var i = 0; i < colors.Length; i++)
        {
            var path = MaterialFolder + "/" + prefix + "_" + names[i] + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = prefix + "_" + names[i] };
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = colors[i];
            result[i] = material;
        }
        return result;
    }

    private static Avatar BuildHumanoidAvatar(GameObject model, string assetName)
    {
        var human = new[]
        {
            Human("Hips","Hips"), Human("Spine","Spine"), Human("Head","Head"),
            Human("LeftUpperArm","Arm_L"), Human("LeftLowerArm","Forearm_L"), Human("LeftHand","Hand_L"),
            Human("RightUpperArm","Arm_R"), Human("RightLowerArm","Forearm_R"), Human("RightHand","Hand_R"),
            Human("LeftUpperLeg","Leg_L"), Human("LeftLowerLeg","Shin_L"), Human("LeftFoot","Foot_L"),
            Human("RightUpperLeg","Leg_R"), Human("RightLowerLeg","Shin_R"), Human("RightFoot","Foot_R")
        };
        var transforms = model.GetComponentsInChildren<Transform>(true);
        var skeleton = new SkeletonBone[transforms.Length];
        for (var i = 0; i < transforms.Length; i++)
        {
            skeleton[i] = new SkeletonBone
            {
                name = transforms[i].name,
                position = transforms[i].localPosition,
                rotation = transforms[i].localRotation,
                scale = transforms[i].localScale
            };
        }
        var description = new HumanDescription
        {
            human = human,
            skeleton = skeleton,
            upperArmTwist = .5f,
            lowerArmTwist = .5f,
            upperLegTwist = .5f,
            lowerLegTwist = .5f,
            armStretch = .05f,
            legStretch = .05f,
            feetSpacing = .05f,
            hasTranslationDoF = false
        };
        var avatar = AvatarBuilder.BuildHumanAvatar(model, description);
        if (avatar == null || !avatar.isValid || !avatar.isHuman)
            throw new System.InvalidOperationException("Unity could not validate the generated Humanoid Avatar for " + assetName + ". Check bone proportions and mappings.");
        var path = "Assets/Deadzone/Models/Generated/" + assetName + "_HumanoidAvatar.asset";
        var existingAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(path);
        if (existingAvatar != null)
        {
            // The generated skeleton layout is stable; reuse the persisted valid avatar and its GUID.
            Object.DestroyImmediate(avatar);
            return existingAvatar;
        }
        avatar.name = assetName + " Humanoid Avatar";
        AssetDatabase.CreateAsset(avatar, path);
        return AssetDatabase.LoadAssetAtPath<Avatar>(path);
    }

    private static HumanBone Human(string humanName, string boneName)
    {
        return new HumanBone
        {
            humanName = humanName,
            boneName = boneName,
            limit = new HumanLimit { useDefaultValues = true }
        };
    }

    private static AnimatorController BuildPlayerController()
    {
        var path = AnimationFolder + "/Survivor_Animator.controller";
        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (existing != null) return existing;
        var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        AddParameters(controller, true);
        var idle = SaveClip("Survivor_Idle", true, new Dictionary<string,float>());
        var walk = SaveClip("Survivor_Walk", true, Cycle(.48f, .55f, .42f));
        var run = SaveClip("Survivor_Run", true, Cycle(.82f, .9f, .72f));
        var jump = SaveClip("Survivor_Jump", false, new Dictionary<string,float>{{"Arm_L",-45f},{"Arm_R",-45f},{"Leg_L",18f},{"Leg_R",-18f}});
        var land = SaveClip("Survivor_Land", false, new Dictionary<string,float>{{"Hips",16f},{"Spine",-10f}});
        var death = SaveClip("Survivor_Death", false, new Dictionary<string,float>{{"Hips",78f},{"Spine",-35f},{"Arm_L",-64f},{"Arm_R",64f}});
        var sm = controller.layers[0].stateMachine;
        var locomotion = controller.CreateBlendTreeInController("Locomotion", out var tree, 0);
        tree.blendType = BlendTreeType.Simple1D; tree.blendParameter = "Speed"; tree.useAutomaticThresholds = false;
        tree.AddChild(idle, 0f); tree.AddChild(walk, 3.2f); tree.AddChild(run, 5.6f);
        locomotion.motion = tree; sm.defaultState = locomotion;
        var jumpState = sm.AddState("Jump"); jumpState.motion = jump;
        var landState = sm.AddState("Land"); landState.motion = land;
        var deathState = sm.AddState("Death"); deathState.motion = death;
        var startJump = locomotion.AddTransition(jumpState); startJump.hasExitTime = false; startJump.AddCondition(AnimatorConditionMode.If,0f,"Jump");
        var finishJump = jumpState.AddTransition(landState); finishJump.hasExitTime = false; finishJump.AddCondition(AnimatorConditionMode.If,0f,"IsGrounded");
        var finishLand = landState.AddTransition(locomotion); finishLand.hasExitTime = true; finishLand.exitTime = .82f; finishLand.duration = .1f;
        var die = sm.AddAnyStateTransition(deathState); die.hasExitTime = false; die.duration = .15f; die.AddCondition(AnimatorConditionMode.If,0f,"IsDead");
        return controller;
    }

    private static AnimatorController BuildZombieController()
    {
        var path = AnimationFolder + "/Zombie_Animator.controller";
        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (existing != null) return existing;
        var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        AddParameters(controller, false);
        var idle = SaveClip("Zombie_Idle", true, new Dictionary<string,float>{{"Spine",-3f},{"Arm_L",-7f},{"Arm_R",-9f}});
        var chase = SaveClip("Zombie_Chase", true, Cycle(.7f,.55f,.58f));
        var attack = SaveClip("Zombie_Attack", true, new Dictionary<string,float>{{"Arm_L",-48f},{"Arm_R",-60f},{"Spine",-18f}}, 1.5f);
        var sm = controller.layers[0].stateMachine;
        var idleState = sm.AddState("Idle"); idleState.motion = idle; sm.defaultState = idleState;
        var chaseState = sm.AddState("Chase"); chaseState.motion = chase;
        var attackState = sm.AddState("Attack"); attackState.motion = attack;
        var idleToChase = idleState.AddTransition(chaseState); idleToChase.hasExitTime = false; idleToChase.AddCondition(AnimatorConditionMode.Greater,.1f,"Speed");
        var chaseToIdle = chaseState.AddTransition(idleState); chaseToIdle.hasExitTime = false; chaseToIdle.AddCondition(AnimatorConditionMode.Less,.1f,"Speed");
        var chaseToAttack = chaseState.AddTransition(attackState); chaseToAttack.hasExitTime = false; chaseToAttack.AddCondition(AnimatorConditionMode.If,0f,"Attacking");
        var attackToChase = attackState.AddTransition(chaseState); attackToChase.hasExitTime = false; attackToChase.AddCondition(AnimatorConditionMode.IfNot,0f,"Attacking");
        return controller;
    }

    private static void AddParameters(AnimatorController controller, bool player)
    {
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        if (player)
        {
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsSprinting", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("IsDead", AnimatorControllerParameterType.Bool);
        }
        else controller.AddParameter("Attacking", AnimatorControllerParameterType.Bool);
    }

    private static Dictionary<string,float> Cycle(float leftArm, float rightArm, float legs)
    {
        return new Dictionary<string,float>{{"Arm_L",leftArm},{"Arm_R",rightArm},{"Forearm_L",leftArm*.45f},{"Forearm_R",rightArm*.45f},{"Leg_L",-legs},{"Leg_R",legs},{"Shin_L",legs*.35f},{"Shin_R",-legs*.35f}};
    }

    private static AnimationClip SaveClip(string name, bool loop, Dictionary<string,float> poses, float loopDuration = 0f)
    {
        var file = AnimationFolder + "/" + name + ".anim";
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(file);
        if (existing != null) return existing;
        var clip = new AnimationClip { name=name, frameRate=30f };
        var duration = loop ? (loopDuration > 0f ? loopDuration : 1f) : .55f;
        foreach (var bone in BoneNames)
        {
            var amount = poses.TryGetValue(bone, out var angle) ? angle : 0f;
            var path = "Rig/" + bone;
            var curve = loop
                ? new AnimationCurve(new Keyframe(0f,0f),new Keyframe(duration*.25f,amount),new Keyframe(duration*.5f,0f),new Keyframe(duration*.75f,-amount),new Keyframe(duration,0f))
                : new AnimationCurve(new Keyframe(0f,0f),new Keyframe(duration*.42f,amount),new Keyframe(duration,0f));
            var binding = EditorCurveBinding.FloatCurve(path,typeof(Transform),"localEulerAnglesRaw.x");
            AnimationUtility.SetEditorCurve(clip,binding,curve);
        }
        clip.wrapMode = loop ? WrapMode.Loop : WrapMode.Once;
        AssetDatabase.CreateAsset(clip,file);
        return AssetDatabase.LoadAssetAtPath<AnimationClip>(file);
    }

    private sealed class LowPolyMeshData
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<BoneWeight> weights = new List<BoneWeight>();
        private readonly List<int>[] triangles;
        public BoneWeight[] Weights => weights.ToArray();
        public LowPolyMeshData(int materialCount) { triangles = new List<int>[materialCount]; for(var i=0;i<materialCount;i++) triangles[i]=new List<int>(); }

        public void Ellipsoid(Vector3 center, Vector3 radius, float rx, float ry, int bone, int material)
        {
            const int sides=8; const int rings=4;
            var start=vertices.Count;
            for(var ring=0;ring<=rings;ring++)
            {
                var latitude=-Mathf.PI*.5f+Mathf.PI*ring/rings;
                for(var side=0;side<sides;side++)
                {
                    var longitude=Mathf.PI*2f*side/sides;
                    var p=new Vector3(Mathf.Cos(latitude)*Mathf.Cos(longitude)*radius.x,Mathf.Sin(latitude)*radius.y,Mathf.Cos(latitude)*Mathf.Sin(longitude)*radius.z)+center;
                    AddVertex(p,bone);
                }
            }
            for(var ring=0;ring<rings;ring++) for(var side=0;side<sides;side++)
            {
                var a=start+ring*sides+side; var b=start+ring*sides+(side+1)%sides; var c=a+sides; var d=b+sides;
                AddQuad(material,a,b,d,c);
            }
        }

        public void Tapered(Vector3 bottom, Vector3 top, float bottomX, float topX, float bottomZ, float topZ, int bone, int material)
        {
            const int sides=8; var start=vertices.Count;
            for(var ring=0;ring<2;ring++) for(var side=0;side<sides;side++)
            {
                var angle=Mathf.PI*2f*side/sides; var isTop=ring==1;
                var center=isTop?top:bottom; var rx=isTop?topX:bottomX; var rz=isTop?topZ:bottomZ;
                AddVertex(center+new Vector3(Mathf.Cos(angle)*rx,0f,Mathf.Sin(angle)*rz),bone);
            }
            for(var side=0;side<sides;side++) AddQuad(material,start+side,start+(side+1)%sides,start+sides+(side+1)%sides,start+sides+side);
            AddFan(material,start,sides,false,bottom); AddFan(material,start+sides,sides,true,top);
        }

        public void Box(Vector3 center, Vector3 size, int bone, int material)
        {
            var h=size*.5f; var start=vertices.Count;
            var points=new[]{center+new Vector3(-h.x,-h.y,-h.z),center+new Vector3(h.x,-h.y,-h.z),center+new Vector3(h.x,h.y,-h.z),center+new Vector3(-h.x,h.y,-h.z),center+new Vector3(-h.x,-h.y,h.z),center+new Vector3(h.x,-h.y,h.z),center+new Vector3(h.x,h.y,h.z),center+new Vector3(-h.x,h.y,h.z)};
            foreach(var point in points) AddVertex(point,bone);
            AddQuad(material,start,start+1,start+2,start+3); AddQuad(material,start+5,start+4,start+7,start+6);
            AddQuad(material,start+4,start,start+3,start+7); AddQuad(material,start+1,start+5,start+6,start+2);
            AddQuad(material,start+3,start+2,start+6,start+7); AddQuad(material,start+4,start+5,start+1,start);
        }

        private void AddVertex(Vector3 position, int bone)
        {
            vertices.Add(position);
            weights.Add(new BoneWeight { boneIndex0=bone, weight0=1f });
        }
        private void AddQuad(int material,int a,int b,int c,int d) { triangles[material].Add(a);triangles[material].Add(c);triangles[material].Add(b);triangles[material].Add(a);triangles[material].Add(d);triangles[material].Add(c); }
        private void AddFan(int material,int start,int sides,bool reverse,Vector3 capCenter)
        {
            var center=vertices.Count; AddVertex(capCenter,weights[start].boneIndex0);
            for(var i=0;i<sides;i++) { var next=(i+1)%sides; if(reverse) { triangles[material].Add(center);triangles[material].Add(start+next);triangles[material].Add(start+i); } else { triangles[material].Add(center);triangles[material].Add(start+i);triangles[material].Add(start+next); } }
        }
        public Mesh ToMesh(string name)
        {
            var mesh=new Mesh { name=name, indexFormat=vertices.Count>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(vertices); mesh.subMeshCount=triangles.Length;
            for(var i=0;i<triangles.Length;i++) mesh.SetTriangles(triangles[i],i);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }
    }

    private static void EnsureAssetFolder(string assetPath)
    {
        assetPath = assetPath.Replace('\\', '/').TrimEnd('/');
        if (AssetDatabase.IsValidFolder(assetPath)) return;
        var parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
        var folderName = Path.GetFileName(assetPath);
        if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(folderName))
            throw new System.ArgumentException("Invalid Unity asset folder path: " + assetPath);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureAssetFolder(parent);
        if (!AssetDatabase.IsValidFolder(assetPath)) AssetDatabase.CreateFolder(parent, folderName);
        if (!AssetDatabase.IsValidFolder(assetPath))
            throw new System.InvalidOperationException("Unity could not create asset directory: " + assetPath);
    }
}
