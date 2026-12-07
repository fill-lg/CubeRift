using System;
using System.Collections.Generic;
using CubeRift;
using TMPro;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class BuildPrototype
{
    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
    private static readonly Color Ink = Hex("101A2D");
    private static readonly Color Cyan = Hex("59E1E8");
    private static readonly Color Amber = Hex("F2B84B");
    private static readonly Color Coral = Hex("F06455");

    public static void Rebuild()
    {
        Debug.Log("PROTOTYPE " + Make());
    }

    public static string Make()
    {
        Materials.Clear();
        CreateMaterials();
        HeroClassDefinition[] heroDefinitions = GameDataSetup.EnsureHeroDefinitions();
        EnemyArchetypeDefinition[] enemyDefinitions = GameDataSetup.EnsureEnemyDefinitions();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EnsureFolder("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");

        BuildLighting();
        BuildRoom();
        PortalController portal = BuildPortal();
        BuildNavigation();

        GameObject player = BuildActor("Player", new Vector3(0f, 0.08f, 4f), false,
            Materials["Indigo"], Materials["Steel"], Materials["Skin"], Materials["Amber"], out VoxelActorAnimator playerAnimator);
        player.tag = "Player";
        player.transform.rotation = Quaternion.identity;
        CharacterController controller = player.AddComponent<CharacterController>();
        controller.center = new Vector3(0f, 0.9f, 0f);
        controller.height = 1.8f;
        controller.radius = 0.38f;
        controller.skinWidth = 0.04f;
        controller.stepOffset = 0.3f;
        Health playerHealth = player.AddComponent<Health>();
        WarriorController warrior = player.AddComponent<WarriorController>();
        GameDataSetup.AssignReferences(warrior, "classDefinitions", heroDefinitions);

        GameObject orc = BuildActor("Orc", new Vector3(0f, 0.08f, -2.5f), true,
            Materials["Moss"], Materials["Leather"], Materials["OrcSkin"], Materials["Coral"], out VoxelActorAnimator orcAnimator);
        orc.transform.rotation = Quaternion.identity;
        NavMeshAgent agent = orc.AddComponent<NavMeshAgent>();
        agent.speed = 3.4f;
        agent.angularSpeed = 540f;
        agent.acceleration = 18f;
        agent.radius = 0.42f;
        agent.height = 1.8f;
        agent.stoppingDistance = 0.2f;
        CapsuleCollider orcCollider = orc.AddComponent<CapsuleCollider>();
        orcCollider.center = new Vector3(0f, 0.9f, 0f);
        orcCollider.height = 1.8f;
        orcCollider.radius = 0.42f;
        Health orcHealth = orc.AddComponent<Health>();
        GameObject indicator = Cube("AttackWarning", orc.transform, new Vector3(0f, 0.035f, 0.7f),
            new Vector3(2.5f, 0.025f, 2.5f), Materials["Warning"], false, PrimitiveType.Cylinder);
        OrcBrain brain = orc.AddComponent<OrcBrain>();
        Bind(brain, "playerHealth", playerHealth);
        Bind(brain, "animator", orcAnimator);
        Bind(brain, "visualRoot", orc.transform.Find("VisualRoot"));
        Bind(brain, "attackIndicator", indicator);

        TargetLockController targetLock = player.AddComponent<TargetLockController>();
        EnemyTargetDisplay targetDisplay = BuildTargetDisplay(orc.transform, orcHealth, targetLock);
        BuildCameras(player.transform, out CinemachineCamera titleCamera, out CinemachineCamera gameplayCamera,
            out ThirdPersonCameraRig cameraRig, out Camera mainCamera);
        Bind(cameraRig, "targetLock", targetLock);
        Bind(warrior, "cameraTransform", mainCamera.transform);
        Bind(warrior, "animator", playerAnimator);
        Bind(warrior, "enemyHealth", orcHealth);
        Bind(warrior, "targetLock", targetLock);

        GameObject systems = new GameObject("GameFlow");
        GameFlow flow = systems.AddComponent<GameFlow>();
        HudController hud = BuildUi(flow, warrior, out Canvas canvas);
        Bind(flow, "playerHealth", playerHealth);
        Bind(flow, "orcHealth", orcHealth);
        Bind(flow, "portal", portal);
        Bind(flow, "hud", hud);
        Bind(flow, "titleCamera", titleCamera);
        Bind(flow, "gameplayCamera", gameplayCamera);
        Bind(hud, "flow", flow);

        RiftRunController run = new GameObject("RiftRun").AddComponent<RiftRunController>();
        GameDataSetup.AssignReferences(run, "enemyDefinitions", enemyDefinitions);
        Bind(run, "flow", flow);
        Bind(run, "playerHealth", playerHealth);
        Bind(run, "warrior", warrior);
        Bind(run, "targetLock", targetLock);
        Bind(run, "cameraRig", cameraRig);
        Bind(run, "portal", portal);
        Bind(run, "initialEnemy", orcHealth);
        Bind(run, "initialRoom", GameObject.Find("Room_OvergrownRuins").transform);
        Bind(run, "initialDistant", GameObject.Find("DistantFloatingBlocks").transform);
        Bind(run, "navigation", Object.FindFirstObjectByType<NavMeshSurface>());
        Bind(run, "sun", GameObject.Find("Sun").GetComponent<Light>());
        Bind(run, "stoneSource", Materials["Stone"]);
        Bind(run, "stoneDarkSource", Materials["StoneDark"]);
        Bind(run, "floorASource", Materials["Moss"]);
        Bind(run, "floorBSource", Materials["MossLight"]);
        Bind(run, "runeSource", Materials["Amber"]);
        Bind(run, "crystalSource", Materials["Cyan"]);
        Bind(portal, "player", player.transform);
        Bind(portal, "run", run);
        PrototypeVisualUpgrade.Apply(player, orc, portal);
        orc.GetComponent<EnemyUnit>().Configure(EnemyArchetype.OrcGuard, "ORC / RUIN GUARD");
        PrototypeClassVisuals.Apply(player, warrior, playerAnimator);
        GameObject demonCaster = PrototypeClassVisuals.CreateDemon(orc, playerHealth, EnemyArchetype.DemonCaster);
        GameObject demonBrute = PrototypeClassVisuals.CreateDemon(orc, playerHealth, EnemyArchetype.DemonBrute);
        Bind(run, "initialDemonCaster", demonCaster.GetComponent<Health>());
        Bind(run, "initialDemonBrute", demonBrute.GetComponent<Health>());
        GameObject shieldSupport = SquadEncounterSetup.CreateSpecialist(demonCaster, playerHealth, EnemyArchetype.ShieldSupport);
        GameObject flanker = SquadEncounterSetup.CreateSpecialist(orc, playerHealth, EnemyArchetype.Flanker);
        Bind(run, "initialShieldSupport", shieldSupport.GetComponent<Health>());
        Bind(run, "initialFlanker", flanker.GetComponent<Health>());
        orc.SetActive(false);
        demonCaster.SetActive(false);
        demonBrute.SetActive(false);
        shieldSupport.SetActive(false);
        flanker.SetActive(false);

        GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        eventSystem.transform.SetParent(canvas.transform.parent, false);

        EnvironmentArtSetup.Apply();
        UpgradeIconSetup.Apply();
        DimensionAudioSetup.Apply();
        BossEncounterSetup.Apply();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return $"MADE Main.unity roots={scene.rootCount} player={player.transform.position} orc={orc.transform.position} nav={agent.isOnNavMesh}";
    }

    private static void CreateMaterials()
    {
        Materials["Moss"] = MakeMaterial("Moss", Hex("527D50"));
        Materials["MossLight"] = MakeMaterial("MossLight", Hex("6E9656"));
        Materials["Stone"] = MakeMaterial("Stone", Hex("50647A"));
        Materials["StoneDark"] = MakeMaterial("StoneDark", Hex("29394E"));
        Materials["Amber"] = MakeMaterial("Amber", Amber, 0.25f);
        Materials["Cyan"] = MakeMaterial("Cyan", Cyan, 1.8f);
        Materials["Violet"] = MakeMaterial("Violet", Hex("69508E"), 0.15f);
        Materials["Indigo"] = MakeMaterial("Indigo", Hex("344E89"));
        Materials["Steel"] = MakeMaterial("Steel", Hex("A7C5D5"));
        Materials["Skin"] = MakeMaterial("Skin", Hex("E8B98E"));
        Materials["OrcSkin"] = MakeMaterial("OrcSkin", Hex("7DAA58"));
        Materials["Leather"] = MakeMaterial("Leather", Hex("593F3A"));
        Materials["Coral"] = MakeMaterial("Coral", Coral, 0.35f);
        Materials["Warning"] = MakeMaterial("Warning", Hex("F25B4F"), 1.5f);
        Materials["Eye"] = MakeMaterial("Eye", Hex("E8FCFF"), 0.8f);
    }

    private static Material MakeMaterial(string name, Color color, float emission = 0f)
    {
        EnsureFolder("Assets/Art/Materials");
        Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", 0.22f);
        if (emission > 0f)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * emission);
        }
        AssetDatabase.CreateAsset(material, $"Assets/Art/Materials/{name}.mat");
        return material;
    }

    private static void BuildLighting()
    {
        GameObject sunObject = new GameObject("Sun");
        Light sun = sunObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = Hex("FFF1D2");
        sun.intensity = 1.25f;
        sun.shadows = LightShadows.Soft;
        sunObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Hex("87AABD");
        // URP must see fog in the saved scene or it strips FOG_EXP2 from player builds.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.0035f;

        GameObject volumeObject = new GameObject("PostProcessing");
        Volume volume = volumeObject.AddComponent<Volume>();
        volume.isGlobal = true;
        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, "Assets/Art/MainVolume.asset");
        Tonemapping tone = profile.Add<Tonemapping>();
        tone.mode.overrideState = true;
        tone.mode.value = TonemappingMode.Neutral;
        Bloom bloom = profile.Add<Bloom>();
        bloom.intensity.overrideState = true;
        bloom.intensity.value = 0.28f;
        bloom.threshold.overrideState = true;
        bloom.threshold.value = 1.1f;
        volume.sharedProfile = profile;
    }

    private static void BuildRoom()
    {
        Transform room = new GameObject("Room_OvergrownRuins").transform;
        Cube("SolidFoundation", room, new Vector3(0f, -0.55f, 0f), new Vector3(20f, 1.1f, 20f), Materials["StoneDark"], true);
        for (int x = -9; x <= 9; x++)
        for (int z = -9; z <= 9; z++)
        {
            bool rune = (Mathf.Abs(x) == 3 && Mathf.Abs(z) <= 5) || (Mathf.Abs(z) == 3 && Mathf.Abs(x) <= 5);
            Material tile = rune ? Materials["Amber"] : ((x + z) % 3 == 0 ? Materials["MossLight"] : Materials["Moss"]);
            Cube($"Tile_{x}_{z}", room, new Vector3(x, 0.015f, z), new Vector3(0.94f, 0.03f, 0.94f), tile, false);
        }

        Cube("Wall_N", room, new Vector3(0f, 1f, -10f), new Vector3(21f, 2f, 1f), Materials["Stone"], true);
        Cube("Wall_S", room, new Vector3(0f, 0.55f, 10f), new Vector3(21f, 1.1f, 1f), Materials["Stone"], true);
        Cube("Wall_W", room, new Vector3(-10f, 0.75f, 0f), new Vector3(1f, 1.5f, 21f), Materials["Stone"], true);
        Cube("Wall_E", room, new Vector3(10f, 0.75f, 0f), new Vector3(1f, 1.5f, 21f), Materials["Stone"], true);

        Vector3[] columns = { new Vector3(-7f, 0f, -7f), new Vector3(7f, 0f, -7f), new Vector3(-7f, 0f, 7f), new Vector3(7f, 0f, 7f) };
        for (int i = 0; i < columns.Length; i++)
        {
            Vector3 p = columns[i];
            Cube($"ColumnBase_{i}", room, p + new Vector3(0f, 0.25f, 0f), new Vector3(1.6f, 0.5f, 1.6f), Materials["StoneDark"], true);
            Cube($"Column_{i}", room, p + new Vector3(0f, 1.65f, 0f), new Vector3(0.9f, 2.8f, 0.9f), Materials["Stone"], true);
            Cube($"ColumnCap_{i}", room, p + new Vector3(0f, 3.05f, 0f), new Vector3(1.35f, 0.35f, 1.35f), Materials["StoneDark"], true);
            Cube($"Crystal_{i}", room, p + new Vector3(0f, 3.75f, 0f), new Vector3(0.65f, 1.1f, 0.65f), Materials["Cyan"], false).transform.localRotation = Quaternion.Euler(0f, 45f, 12f);
        }

        for (int i = 0; i < 7; i++)
        {
            Cube($"BrokenWall_{i}", room, new Vector3(-8.9f + i * 1.1f, 2.25f + (i % 2) * 0.35f, -9.35f),
                new Vector3(0.95f, 0.65f + (i % 2) * 0.7f, 0.65f), Materials["Stone"], false);
        }

        Transform distant = new GameObject("DistantFloatingBlocks").transform;
        for (int i = 0; i < 12; i++)
        {
            float angle = i * Mathf.PI * 2f / 12f;
            Cube($"Distant_{i}", distant, new Vector3(Mathf.Cos(angle) * 28f, 4f + (i % 4) * 2f, Mathf.Sin(angle) * 28f),
                new Vector3(4f + (i % 3), 1.5f, 4f + ((i + 1) % 3)), Materials["StoneDark"], false);
        }
    }

    private static PortalController BuildPortal()
    {
        GameObject root = new GameObject("RiftPortal");
        root.transform.position = new Vector3(0f, 0f, -7.8f);
        Transform ring = new GameObject("Ring").transform;
        ring.SetParent(root.transform, false);
        ring.localPosition = new Vector3(0f, 1.8f, 0f);
        for (int i = 0; i < 20; i++)
        {
            float angle = i * Mathf.PI * 2f / 20f;
            Cube($"RiftBlock_{i}", ring, new Vector3(Mathf.Cos(angle) * 1.45f, Mathf.Sin(angle) * 1.45f, 0f),
                new Vector3(0.42f, 0.42f, 0.42f), Materials["Violet"], false).transform.localRotation = Quaternion.Euler(0f, 0f, -angle * Mathf.Rad2Deg);
        }
        GameObject glow = Cube("RiftGlow", root.transform, new Vector3(0f, 1.8f, 0.08f),
            new Vector3(1.85f, 2.5f, 0.08f), Materials["Cyan"], false);
        glow.SetActive(false);
        GameObject lightObject = new GameObject("RiftLight");
        lightObject.transform.SetParent(root.transform, false);
        lightObject.transform.localPosition = new Vector3(0f, 1.8f, 1f);
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = Cyan;
        light.intensity = 4f;
        light.range = 8f;
        light.enabled = false;
        PortalController portal = root.AddComponent<PortalController>();
        Bind(portal, "ring", ring);
        Bind(portal, "glow", glow);
        Bind(portal, "portalLight", light);
        return portal;
    }

    private static void BuildNavigation()
    {
        GameObject navigation = new GameObject("Navigation");
        NavMeshSurface surface = navigation.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = 1;
        surface.BuildNavMesh();
        if (surface.navMeshData != null && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(surface.navMeshData)))
            AssetDatabase.CreateAsset(surface.navMeshData, "Assets/Scenes/Main-NavMesh.asset");
    }

    private static GameObject BuildActor(string name, Vector3 position, bool orc, Material body, Material armor,
        Material skin, Material weapon, out VoxelActorAnimator actorAnimator)
    {
        GameObject root = new GameObject(name);
        if (orc) root.layer = EnemyUnit.CollisionLayer;
        root.transform.position = position;
        Transform visual = new GameObject("VisualRoot").transform;
        visual.SetParent(root.transform, false);

        Cube("Torso", visual, new Vector3(0f, 1.12f, 0f), new Vector3(0.76f, 0.68f, 0.42f), body, false);
        Cube("Belt", visual, new Vector3(0f, 0.8f, 0f), new Vector3(0.8f, 0.15f, 0.45f), armor, false);
        Cube("Head", visual, new Vector3(0f, 1.76f, 0f), new Vector3(0.58f, 0.56f, 0.56f), skin, false);
        Cube("EyeL", visual, new Vector3(-0.14f, 1.8f, 0.292f), new Vector3(0.1f, 0.09f, 0.035f), Materials["Eye"], false);
        Cube("EyeR", visual, new Vector3(0.14f, 1.8f, 0.292f), new Vector3(0.1f, 0.09f, 0.035f), Materials["Eye"], false);
        if (orc)
        {
            Cube("Brow", visual, new Vector3(0f, 1.91f, 0.31f), new Vector3(0.52f, 0.1f, 0.08f), armor, false);
            Cube("ShoulderL", visual, new Vector3(-0.5f, 1.35f, 0f), new Vector3(0.38f, 0.3f, 0.55f), armor, false);
        }
        else Cube("Helmet", visual, new Vector3(0f, 2.02f, 0f), new Vector3(0.64f, 0.15f, 0.62f), armor, false);

        Transform leftArm = Pivot("LeftArmPivot", visual, new Vector3(-0.5f, 1.4f, 0f));
        Transform rightArm = Pivot("RightArmPivot", visual, new Vector3(0.5f, 1.4f, 0f));
        Cube("LeftArm", leftArm, new Vector3(0f, -0.32f, 0f), new Vector3(0.24f, 0.64f, 0.28f), body, false);
        Cube("RightArm", rightArm, new Vector3(0f, -0.32f, 0f), new Vector3(0.24f, 0.64f, 0.28f), body, false);
        Transform leftLeg = Pivot("LeftLegPivot", visual, new Vector3(-0.21f, 0.78f, 0f));
        Transform rightLeg = Pivot("RightLegPivot", visual, new Vector3(0.21f, 0.78f, 0f));
        Cube("LeftLeg", leftLeg, new Vector3(0f, -0.38f, 0f), new Vector3(0.3f, 0.76f, 0.34f), armor, false);
        Cube("RightLeg", rightLeg, new Vector3(0f, -0.38f, 0f), new Vector3(0.3f, 0.76f, 0.34f), armor, false);
        Transform sword = Pivot(orc ? "OrcCleaver" : "WarriorSword", rightArm, new Vector3(0f, -0.64f, 0.1f));
        Cube("Blade", sword, new Vector3(0f, -0.5f, 0f), new Vector3(orc ? 0.3f : 0.16f, 1.05f, 0.12f), weapon, false);
        Cube("Guard", sword, new Vector3(0f, 0f, 0f), new Vector3(0.48f, 0.12f, 0.18f), armor, false);

        actorAnimator = root.AddComponent<VoxelActorAnimator>();
        Bind(actorAnimator, "visualRoot", visual);
        Bind(actorAnimator, "leftArm", leftArm);
        Bind(actorAnimator, "rightArm", rightArm);
        Bind(actorAnimator, "leftLeg", leftLeg);
        Bind(actorAnimator, "rightLeg", rightLeg);
        return root;
    }

    private static void BuildCameras(Transform player, out CinemachineCamera title, out CinemachineCamera gameplay,
        out ThirdPersonCameraRig rig, out Camera camera)
    {
        GameObject cameraObject = new GameObject("MainCamera", typeof(Camera), typeof(AudioListener), typeof(CinemachineBrain));
        cameraObject.tag = "MainCamera";
        camera = cameraObject.GetComponent<Camera>();
        camera.fieldOfView = 60f;
        camera.nearClipPlane = 0.08f;
        camera.farClipPlane = 140f;
        UniversalAdditionalCameraData cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
        cameraData.renderPostProcessing = true;

        GameObject titleObject = new GameObject("CM_Title");
        titleObject.transform.position = new Vector3(5.5f, 3.7f, 12.5f);
        titleObject.transform.LookAt(new Vector3(0f, 1.15f, 6f));
        title = titleObject.AddComponent<CinemachineCamera>();
        title.Priority = 30;
        title.Lens.FieldOfView = 52f;

        GameObject gameplayObject = new GameObject("CM_Gameplay");
        gameplay = gameplayObject.AddComponent<CinemachineCamera>();
        gameplay.Target.TrackingTarget = player;
        gameplay.Target.LookAtTarget = player;
        gameplay.Lens.FieldOfView = 60f;
        gameplay.Priority = 0;
        CinemachineOrbitalFollow orbital = gameplayObject.AddComponent<CinemachineOrbitalFollow>();
        orbital.Radius = 7.2f;
        orbital.TargetOffset = new Vector3(0f, 1.35f, 0f);
        orbital.HorizontalAxis.Value = 180f;
        orbital.VerticalAxis.Value = 20f;
        orbital.HorizontalAxis.Recentering.Enabled = false;
        orbital.VerticalAxis.Recentering.Enabled = false;
        orbital.TrackerSettings.PositionDamping = new Vector3(0.15f, 0.2f, 0.15f);
        CinemachineRotationComposer composer = gameplayObject.AddComponent<CinemachineRotationComposer>();
        composer.TargetOffset = new Vector3(0f, 1.05f, 0f);
        composer.Damping = new Vector2(0.12f, 0.12f);
        CinemachineDeoccluder deoccluder = gameplayObject.AddComponent<CinemachineDeoccluder>();
        deoccluder.CollideAgainst = 1;
        deoccluder.TransparentLayers = 1 << EnemyUnit.CollisionLayer;
        deoccluder.IgnoreTag = "Player";
        deoccluder.AvoidObstacles.Enabled = true;
        deoccluder.AvoidObstacles.CameraRadius = 0.3f;
        deoccluder.AvoidObstacles.Strategy = CinemachineDeoccluder.ObstacleAvoidance.ResolutionStrategy.PullCameraForward;
        deoccluder.AvoidObstacles.MaximumEffort = 6;
        deoccluder.AvoidObstacles.Damping = 0.2f;
        deoccluder.AvoidObstacles.DampingWhenOccluded = 0.1f;
        rig = gameplayObject.AddComponent<ThirdPersonCameraRig>();
        Bind(rig, "orbital", orbital);
        Bind(rig, "deoccluder", deoccluder);
    }

    private static EnemyTargetDisplay BuildTargetDisplay(Transform enemy, Health health, TargetLockController targetLock)
    {
        GameObject canvasObject = new GameObject("TargetCanvas", typeof(RectTransform), typeof(Canvas));
        canvasObject.transform.SetParent(enemy, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(360f, 112f);
        canvasRect.localPosition = new Vector3(0f, 2.65f, 0f);
        canvasRect.localScale = Vector3.one * 0.0045f;

        GameObject frame = MakePanel("TargetFrame", canvasObject.transform, new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(360f, 112f), new Color(0.035f, 0.065f, 0.12f, 0.94f));
        TMP_Text nameText = MakeText("TargetName", frame.transform, "ORC / RUIN GUARD", 24, Color.white,
            new Vector2(0.5f, 1f), new Vector2(0f, -7f), new Vector2(340f, 34f), FontStyles.Bold);
        Image healthFill = MakeBar("TargetHealth", frame.transform, new Vector2(0f, -7f), new Vector2(320f, 22f), Coral,
            new Vector2(0.5f, 0.5f));
        TMP_Text healthText = MakeText("TargetHealthText", frame.transform, "100 / 100", 18, Hex("D6E3EC"),
            new Vector2(0.5f, 0f), new Vector2(0f, 5f), new Vector2(340f, 26f));

        EnemyTargetDisplay display = canvasObject.AddComponent<EnemyTargetDisplay>();
        Bind(display, "targetLock", targetLock);
        Bind(display, "health", health);
        Bind(display, "displayRoot", frame);
        Bind(display, "healthFill", healthFill);
        Bind(display, "healthText", healthText);
        Bind(display, "nameText", nameText);
        frame.SetActive(false);
        return display;
    }

    public static void ApplyMetaProgressionUi()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
        GameObject canvas = GameObject.Find("GameUI");
        if (canvas == null) throw new InvalidOperationException("GameUI not found");
        Transform classCard = canvas.transform.Find("TitleScreen/ClassCard");
        if (classCard == null) throw new InvalidOperationException("ClassCard not found");
        classCard.GetComponent<RectTransform>().sizeDelta = new Vector2(830f, 620f);
        Transform oldText = classCard.Find("ClassMetaText");
        if (oldText != null) Object.DestroyImmediate(oldText.gameObject);
        Transform oldBar = classCard.Find("ClassMetaXpBack");
        if (oldBar != null) Object.DestroyImmediate(oldBar.gameObject);
        Transform hint = classCard.Find("ClassHint");
        if (hint != null) Place(hint.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(38f, -535f), new Vector2(752f, 48f));
        TMP_Text metaText = MakeText("ClassMetaText", classCard, "RIFT RANK 1  -  0 / 80 META XP", 19, Hex("F2D48A"),
            new Vector2(0f, 1f), new Vector2(38f, -355f), new Vector2(752f, 132f));
        Image metaFill = MakeBar("ClassMetaXp", classCard, new Vector2(38f, -500f), new Vector2(752f, 12f), Cyan);
        HudController controller = Object.FindObjectsByType<HudController>(FindObjectsInactive.Include, FindObjectsSortMode.None)[0];
        Bind(controller, "classMetaText", metaText);
        Bind(controller, "classMetaFill", metaFill);
        Transform resultStats = canvas.transform.Find("ResultsScreen/ResultCard/ResultStats");
        if (resultStats != null) resultStats.GetComponent<RectTransform>().sizeDelta = new Vector2(540f, 110f);
        Transform retry = canvas.transform.Find("ResultsScreen/ResultCard/RetryButton");
        if (retry != null) Place(retry.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0f, -285f), new Vector2(400f, 70f));
        Transform resultsMenu = canvas.transform.Find("ResultsScreen/ResultCard/ResultsMenuButton");
        if (resultsMenu != null) Place(resultsMenu.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0f, -365f), new Vector2(400f, 62f));
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log("META UI PATCH SAVED: class rank, XP bar, perk descriptions and result progression");
    }

    private static HudController BuildUi(GameFlow flow, WarriorController warrior, out Canvas canvas)
    {
        UpgradeIconCatalog upgradeIconCatalog = UpgradeIconSetup.EnsureCatalog();
        GameObject canvasObject = new GameObject("GameUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject title = FullRect("TitleScreen", canvasObject.transform);
        MakeImage("TitleShade", title.transform, new Color(0.025f, 0.045f, 0.09f, 0.28f), true);
        GameObject titleCard = MakePanel("TitleCard", title.transform, new Vector2(0f, 0.5f), new Vector2(76f, 0f), new Vector2(520f, 650f), new Color(0.035f, 0.065f, 0.12f, 0.94f));
        MakeText("Eyebrow", titleCard.transform, "A VOXEL ROGUELIKE", 24, Cyan, new Vector2(0f, 1f), new Vector2(46f, -46f), new Vector2(430f, 42f));
        MakeText("GameName", titleCard.transform, "CUBE\nRIFT", 82, Color.white, new Vector2(0f, 1f), new Vector2(42f, -100f), new Vector2(440f, 210f), FontStyles.Bold);
        MakeText("Tagline", titleCard.transform, "CLEAR THE ROOMS. CROSS THE RIFT.\nHOW DEEP CAN YOU GO?", 22, Hex("B7C9D8"), new Vector2(0f, 1f), new Vector2(46f, -320f), new Vector2(440f, 80f));
        Button start = MakeButton("StartButton", titleCard.transform, "START", new Vector2(0f, 1f), new Vector2(46f, -438f), new Vector2(420f, 72f), true);
        Button quit = MakeButton("QuitButton", titleCard.transform, "QUIT", new Vector2(0f, 1f), new Vector2(46f, -528f), new Vector2(420f, 62f), false);

        GameObject classCard = MakePanel("ClassCard", title.transform, new Vector2(1f, 0.5f), new Vector2(-76f, 24f),
            new Vector2(830f, 620f), new Color(0.035f, 0.065f, 0.12f, 0.94f));
        MakeText("ClassTitle", classCard.transform, "CHOOSE YOUR HERO", 31, Cyan,
            new Vector2(0f, 1f), new Vector2(34f, -30f), new Vector2(760f, 52f), FontStyles.Bold);
        Button warriorButton = MakeButton("WarriorClassButton", classCard.transform, "1  WARRIOR",
            new Vector2(0f, 1f), new Vector2(34f, -105f), new Vector2(240f, 76f), false);
        Button archerButton = MakeButton("ArcherClassButton", classCard.transform, "2  ARCHER",
            new Vector2(0f, 1f), new Vector2(295f, -105f), new Vector2(240f, 76f), false);
        Button mageButton = MakeButton("MageClassButton", classCard.transform, "3  MAGE",
            new Vector2(0f, 1f), new Vector2(556f, -105f), new Vector2(240f, 76f), false);
        TMP_Text classDescription = MakeText("ClassDescription", classCard.transform, HeroClassInfo.Description(HeroClass.Warrior), 23,
            Hex("D6E3EC"), new Vector2(0f, 1f), new Vector2(38f, -225f), new Vector2(752f, 116f));
        TMP_Text classMetaText = MakeText("ClassMetaText", classCard.transform, "RIFT RANK 1  -  0 / 80 META XP", 19, Hex("F2D48A"),
            new Vector2(0f, 1f), new Vector2(38f, -355f), new Vector2(752f, 132f));
        Image classMetaFill = MakeBar("ClassMetaXp", classCard.transform, new Vector2(38f, -500f), new Vector2(752f, 12f), Cyan);
        MakeText("ClassHint", classCard.transform, "PRESS 1 / 2 / 3 OR CLICK A CLASS  -  YOUR CHOICE IS KEPT ON RESTART", 18,
            Hex("91A9BC"), new Vector2(0f, 1f), new Vector2(38f, -535f), new Vector2(752f, 48f));

        MakePanel("ControlsPlate", title.transform, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(1400f, 84f), new Color(0.025f, 0.045f, 0.09f, 0.82f));
        MakeText("Controls", title.transform, "WASD - MOVE     MOUSE - CAMERA     LMB - ATTACK     RMB - ABILITY     E - SECOND SKILL\nSPACE - DODGE     Q / MMB - TARGET     ESC - PAUSE     F9 - FPS", 20, Color.white,
            new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(1360f, 72f));

        GameObject hud = FullRect("HudScreen", canvasObject.transform);
        GameObject playerPlate = MakePanel("PlayerStatus", hud.transform, new Vector2(0f, 1f), new Vector2(30f, -30f), new Vector2(400f, 248f), new Color(0.035f, 0.065f, 0.12f, 0.88f));
        TMP_Text heroLabel = MakeText("HeroLabel", playerPlate.transform, "WARRIOR  -  LV 1", 21, Color.white, new Vector2(0f, 1f), new Vector2(20f, -12f), new Vector2(360f, 32f), FontStyles.Bold);
        Image playerFill = MakeBar("PlayerHealth", playerPlate.transform, new Vector2(20f, -52f), new Vector2(360f, 24f), Cyan);
        TextMeshProUGUI dodge = MakeText("Dodge", playerPlate.transform, "SPACE  DODGE READY", 17, Hex("D6E3EC"), new Vector2(0f, 1f), new Vector2(20f, -82f), new Vector2(360f, 24f));
        TextMeshProUGUI abilityText = MakeText("AbilityText", playerPlate.transform, "RMB  WHIRLWIND READY", 16, Hex("D6E3EC"), new Vector2(0f, 1f), new Vector2(20f, -107f), new Vector2(360f, 24f));
        Image abilityFill = MakeBar("AbilityCooldown", playerPlate.transform, new Vector2(20f, -132f), new Vector2(360f, 7f), Hex("B58CF2"));
        TextMeshProUGUI secondaryAbilityText = MakeText("SecondaryAbilityText", playerPlate.transform, "E  SHIELD CHARGE READY", 16, Hex("D6E3EC"), new Vector2(0f, 1f), new Vector2(20f, -149f), new Vector2(360f, 24f));
        Image secondaryAbilityFill = MakeBar("SecondaryAbilityCooldown", playerPlate.transform, new Vector2(20f, -174f), new Vector2(360f, 7f), Hex("59E1C8"));
        Image experienceFill = MakeBar("Experience", playerPlate.transform, new Vector2(20f, -191f), new Vector2(360f, 13f), Amber);
        TextMeshProUGUI experienceText = MakeText("ExperienceText", playerPlate.transform, "XP  0 / 60", 16, Hex("D6E3EC"), new Vector2(0f, 1f), new Vector2(20f, -210f), new Vector2(360f, 24f));
        MakePanel("ObjectivePlate", hud.transform, new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(800f, 88f), new Color(0.025f, 0.045f, 0.09f, 0.76f));
        TextMeshProUGUI objective = MakeText("Objective", hud.transform, "DEFEAT THE ORCS", 22, Color.white, new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(760f, 76f), FontStyles.Bold);

        GameObject pause = FullRect("PauseScreen", canvasObject.transform);
        MakeImage("PauseShade", pause.transform, new Color(0.02f, 0.03f, 0.06f, 0.74f), true);
        GameObject pauseCard = MakePanel("PauseCard", pause.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(500f, 500f), new Color(0.035f, 0.065f, 0.12f, 0.97f));
        MakeText("PauseTitle", pauseCard.transform, "PAUSED", 52, Color.white, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(420f, 80f), FontStyles.Bold);
        Button resume = MakeButton("ResumeButton", pauseCard.transform, "RESUME", new Vector2(0.5f, 1f), new Vector2(0f, -155f), new Vector2(360f, 66f), true);
        Button restart = MakeButton("RestartButton", pauseCard.transform, "RESTART", new Vector2(0.5f, 1f), new Vector2(0f, -240f), new Vector2(360f, 62f), false);
        Button pauseMenu = MakeButton("PauseMenuButton", pauseCard.transform, "MENU", new Vector2(0.5f, 1f), new Vector2(0f, -320f), new Vector2(360f, 62f), false);

        GameObject results = FullRect("ResultsScreen", canvasObject.transform);
        MakeImage("ResultsShade", results.transform, new Color(0.02f, 0.03f, 0.06f, 0.66f), true);
        GameObject resultCard = MakePanel("ResultCard", results.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 500f), new Color(0.035f, 0.065f, 0.12f, 0.97f));
        TextMeshProUGUI resultTitle = MakeText("ResultTitle", resultCard.transform, "RIFT OPENED", 50, Cyan, new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(540f, 84f), FontStyles.Bold);
        TextMeshProUGUI resultStats = MakeText("ResultStats", resultCard.transform, "TIME  0s     STRIKES  0", 22, Hex("D6E3EC"), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(540f, 110f));
        Button retry = MakeButton("RetryButton", resultCard.transform, "PLAY AGAIN", new Vector2(0.5f, 1f), new Vector2(0f, -285f), new Vector2(400f, 70f), true);
        Button resultsMenu = MakeButton("ResultsMenuButton", resultCard.transform, "MENU", new Vector2(0.5f, 1f), new Vector2(0f, -365f), new Vector2(400f, 62f), false);

        GameObject upgrade = FullRect("UpgradeScreen", canvasObject.transform);
        MakeImage("UpgradeShade", upgrade.transform, new Color(0.02f, 0.03f, 0.06f, 0.8f), true);
        GameObject upgradeCard = MakePanel("UpgradeCard", upgrade.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1540f, 690f), new Color(0.035f, 0.065f, 0.12f, 0.98f));
        MakeText("UpgradeTitle", upgradeCard.transform, "CHOOSE AN UPGRADE", 46, Amber, new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(1450f, 72f), FontStyles.Bold);
        TMP_Text upgradeSubtitle = MakeText("UpgradeSubtitle", upgradeCard.transform, "WARRIOR  -  LEVEL 2", 24, Hex("D6E3EC"), new Vector2(0.5f, 1f), new Vector2(0f, -126f), new Vector2(1450f, 50f));
        Button upgrade0 = MakeButton("UpgradeButton0", upgradeCard.transform, "1  UPGRADE", new Vector2(0.5f, 0.5f), new Vector2(-490f, -20f), UpgradeCardView.CardSize, false);
        Button upgrade1 = MakeButton("UpgradeButton1", upgradeCard.transform, "2  UPGRADE", new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), UpgradeCardView.CardSize, false);
        Button upgrade2 = MakeButton("UpgradeButton2", upgradeCard.transform, "3  UPGRADE", new Vector2(0.5f, 0.5f), new Vector2(490f, -20f), UpgradeCardView.CardSize, false);
        UpgradeCardView.CreateOrUpdate(upgrade0, 1);
        UpgradeCardView.CreateOrUpdate(upgrade1, 2);
        UpgradeCardView.CreateOrUpdate(upgrade2, 3);
        MakeText("UpgradeHint", upgradeCard.transform, "PRESS 1 / 2 / 3 OR CLICK  -  THE EXIT OPENS AFTER YOUR CHOICE", 20, Hex("91A9BC"), new Vector2(0.5f, 0f), new Vector2(0f, 38f), new Vector2(1450f, 42f));

        GameObject hudControllerObject = new GameObject("HudController");
        HudController controller = hudControllerObject.AddComponent<HudController>();
        hudControllerObject.AddComponent<FpsCounter>();
        Bind(controller, "flow", flow);
        Bind(controller, "warrior", warrior);
        Bind(controller, "titleScreen", title);
        Bind(controller, "hudScreen", hud);
        Bind(controller, "pauseScreen", pause);
        Bind(controller, "resultsScreen", results);
        Bind(controller, "upgradeScreen", upgrade);
        Bind(controller, "playerHealthFill", playerFill);
        Bind(controller, "experienceFill", experienceFill);
        Bind(controller, "abilityFill", abilityFill);
        Bind(controller, "secondaryAbilityFill", secondaryAbilityFill);
        Bind(controller, "classMetaFill", classMetaFill);
        Bind(controller, "heroLabel", heroLabel);
        Bind(controller, "dodgeText", dodge);
        Bind(controller, "abilityText", abilityText);
        Bind(controller, "secondaryAbilityText", secondaryAbilityText);
        Bind(controller, "experienceText", experienceText);
        Bind(controller, "objectiveText", objective);
        Bind(controller, "resultTitle", resultTitle);
        Bind(controller, "resultStats", resultStats);
        Bind(controller, "classDescription", classDescription);
        Bind(controller, "classMetaText", classMetaText);
        Bind(controller, "upgradeSubtitle", upgradeSubtitle);
        Bind(controller, "upgradeIconCatalog", upgradeIconCatalog);
        Bind(controller, "warriorButton", warriorButton);
        Bind(controller, "archerButton", archerButton);
        Bind(controller, "mageButton", mageButton);
        Bind(controller, "startButton", start);
        Bind(controller, "quitButton", quit);
        Bind(controller, "resumeButton", resume);
        Bind(controller, "restartButton", restart);
        Bind(controller, "pauseMenuButton", pauseMenu);
        Bind(controller, "retryButton", retry);
        Bind(controller, "resultsMenuButton", resultsMenu);
        Bind(controller, "upgradeButton0", upgrade0);
        Bind(controller, "upgradeButton1", upgrade1);
        Bind(controller, "upgradeButton2", upgrade2);
        return controller;
    }

    private static GameObject FullRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return go;
    }

    private static GameObject MakePanel(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), anchor, position, size);
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return go;
    }

    private static Image MakeImage(string name, Transform parent, Color color, bool stretch)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        if (stretch)
        {
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI MakeText(string name, Transform parent, string text, float size, Color color,
        Vector2 anchor, Vector2 position, Vector2 dimensions, FontStyles style = FontStyles.Normal)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), anchor, position, dimensions);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.fontStyle = style;
        tmp.alignment = anchor.x == 0f ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Image MakeBar(string name, Transform parent, Vector2 position, Vector2 size, Color color,
        Vector2? anchor = null)
    {
        GameObject back = MakePanel(name + "Back", parent, anchor ?? new Vector2(0f, 1f), position, size, Hex("162438"));
        GameObject fillObject = new GameObject(name + "Fill", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(back.transform, false);
        RectTransform rect = fillObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        Image fill = fillObject.GetComponent<Image>();
        fill.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        fill.color = color;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        fill.fillAmount = 1f;
        fill.raycastTarget = false;
        return fill;
    }

    private static Button MakeButton(string name, Transform parent, string label, Vector2 anchor, Vector2 position, Vector2 size, bool primary)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), anchor, position, size);
        Image image = go.GetComponent<Image>();
        image.color = Color.white;
        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = primary ? Amber : Hex("263B55");
        colors.highlightedColor = primary ? Hex("FFD778") : Hex("365675");
        colors.pressedColor = primary ? Hex("D99932") : Hex("1A2A40");
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = Hex("152033");
        colors.fadeDuration = 0.12f;
        button.colors = colors;
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.Automatic;
        button.navigation = navigation;
        MakeText(name + "Label", go.transform, label, 25, primary ? Ink : Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(20f, 8f), FontStyles.Bold);
        return button;
    }

    private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(anchor.x, anchor.y);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    private static Transform Pivot(string name, Transform parent, Vector3 localPosition)
    {
        Transform pivot = new GameObject(name).transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = localPosition;
        return pivot;
    }

    private static GameObject Cube(string name, Transform parent, Vector3 localPosition, Vector3 scale,
        Material material, bool collider, PrimitiveType type = PrimitiveType.Cube)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        if (!collider)
        {
            Collider existing = go.GetComponent<Collider>();
            if (existing != null) Object.DestroyImmediate(existing);
        }
        return go;
    }

    private static void Bind(Component target, string field, Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(field);
        if (property == null) throw new Exception($"Missing field {target.GetType().Name}.{field}");
        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Color Hex(string value) => ColorUtility.TryParseHtmlString("#" + value, out Color color) ? color : Color.magenta;

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
