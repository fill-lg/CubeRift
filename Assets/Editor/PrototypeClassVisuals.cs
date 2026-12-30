using CubeRift;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

public static class PrototypeClassVisuals
{
    public static HeroAppearance Apply(GameObject player, WarriorController warrior, VoxelActorAnimator animator)
    {
        Transform warriorVisual = player.transform.Find("VisualRoot");
        GameObject archer = Object.Instantiate(warriorVisual.gameObject, player.transform);
        archer.name = "ArcherVisual";
        GameObject mage = Object.Instantiate(warriorVisual.gameObject, player.transform);
        mage.name = "MageVisual";

        BuildArcher(archer.transform);
        BuildMage(mage.transform);

        HeroAppearance appearance = player.AddComponent<HeroAppearance>();
        Bind(appearance, "animator", animator);
        Bind(appearance, "warriorVisual", warriorVisual.gameObject);
        Bind(appearance, "archerVisual", archer);
        Bind(appearance, "mageVisual", mage);
        Bind(warrior, "appearance", appearance);
        Bind(warrior, "arrowMaterial", MakeMaterial("Arrow", Hex("D8B77A"), 0.1f, 0.3f));
        Bind(warrior, "magicMaterial", MakeMaterial("ArcaneBolt", Hex("A776FF"), 0.15f, 0.35f, 2.4f));
        return appearance;
    }

    public static GameObject CreateDemon(GameObject orc, Health playerHealth, EnemyArchetype archetype)
    {
        bool caster = archetype == EnemyArchetype.DemonCaster;
        GameObject demon = Object.Instantiate(orc);
        demon.name = caster ? "DemonCaster" : "DemonBrute";
        demon.transform.position = orc.transform.position;
        demon.transform.rotation = Quaternion.identity;
        Object.DestroyImmediate(demon.GetComponent<OrcBrain>());

        EnemyUnit unit = demon.GetComponent<EnemyUnit>();
        if (unit == null) unit = demon.AddComponent<EnemyUnit>();
        unit.Configure(archetype, caster ? "DEMON / RIFT CASTER" : "DEMON / RIFT BRUTE");
        Transform visual = demon.transform.Find("VisualRoot");
        Transform head = visual.Find("Head");
        Transform rightArm = visual.Find("RightArmPivot");

        Material skin = MakeMaterial(caster ? "VoidDemonSkin" : "DemonSkin",
            caster ? Hex("69528D") : Hex("A94742"), 0.05f, 0.25f);
        Material armor = MakeMaterial(caster ? "VoidDemonArmor" : "DemonArmor",
            caster ? Hex("29203F") : Hex("38232A"), 0.55f, 0.42f);
        Material trim = MakeMaterial(caster ? "VoidDemonTrim" : "DemonTrim",
            caster ? Hex("C185FF") : Hex("FF8752"), 0.4f, 0.4f, caster ? 1.5f : 0.8f);
        Recolor(visual, skin, armor, trim);

        for (int side = -1; side <= 1; side += 2)
        {
            GameObject horn = Cube($"DemonHorn_{side}", head, new Vector3(side * 0.3f, 0.31f, -0.04f),
                new Vector3(0.19f, 0.55f, 0.2f), trim);
            horn.transform.localRotation = Quaternion.Euler(-12f, 0f, side * -28f);
            GameObject hornTip = Cube($"DemonHornTip_{side}", head, new Vector3(side * 0.43f, 0.58f, -0.01f),
                new Vector3(0.13f, 0.3f, 0.14f), trim);
            hornTip.transform.localRotation = Quaternion.Euler(-8f, 0f, side * -45f);
        }

        if (caster)
        {
            Transform cleaver = rightArm.Find("OrcCleaver");
            if (cleaver != null) Object.DestroyImmediate(cleaver.gameObject);
            BuildCasterStaff(rightArm, armor, trim);
            BuildWings(visual, armor, trim);
        }
        else
        {
            demon.transform.localScale = Vector3.one * 1.18f;
            Transform cleaver = rightArm.Find("OrcCleaver");
            if (cleaver != null) cleaver.localScale = new Vector3(1.25f, 1.3f, 1.25f);
            Cube("BruteChestGuard", visual.Find("Torso"), new Vector3(0f, 0.04f, 0.36f),
                new Vector3(0.82f, 0.58f, 0.13f), armor);
            for (int side = -1; side <= 1; side += 2)
                Cube($"BrutePauldron_{side}", visual, new Vector3(side * 0.59f, 1.48f, 0f),
                    new Vector3(0.52f, 0.36f, 0.67f), armor);
        }

        VoxelActorAnimator animator = demon.GetComponent<VoxelActorAnimator>();
        animator.ConfigureClass(caster ? HeroClass.Mage : HeroClass.Warrior);
        DemonBrain brain = demon.AddComponent<DemonBrain>();
        Bind(brain, "playerHealth", playerHealth);
        Bind(brain, "animator", animator);
        Bind(brain, "visualRoot", visual);
        Bind(brain, "attackIndicator", demon.transform.Find("AttackWarning").gameObject);
        Bind(brain, "projectileMaterial", MakeMaterial("DemonFire", Hex("FF633C"), 0.1f, 0.3f, 2.8f));

        NavMeshAgent agent = demon.GetComponent<NavMeshAgent>();
        agent.radius = caster ? 0.42f : 0.5f;
        agent.height = caster ? 1.8f : 2.1f;
        return demon;
    }

    private static void BuildArcher(Transform root)
    {
        Remove(root, "RightArmPivot/WarriorSword");
        Remove(root, "WarriorCape");
        Remove(root, "HelmetPlume");
        Material cloth = MakeMaterial("ArcherCloth", Hex("355B48"), 0f, 0.25f);
        Material armor = MakeMaterial("ArcherLeather", Hex("674B38"), 0.05f, 0.3f);
        Material trim = MakeMaterial("ArcherTrim", Hex("B6D47A"), 0.2f, 0.38f);
        RecolorHero(root, cloth, armor, trim, Hex("8FE3A2"));

        Transform head = root.Find("Head");
        Cube("ArcherHoodTop", root, new Vector3(0f, 2.06f, -0.02f), new Vector3(0.72f, 0.28f, 0.7f), cloth);
        Cube("ArcherHoodBack", root, new Vector3(0f, 1.79f, -0.32f), new Vector3(0.68f, 0.55f, 0.14f), cloth);
        Cube("ArcherHoodL", root, new Vector3(-0.33f, 1.82f, 0f), new Vector3(0.13f, 0.48f, 0.58f), cloth);
        Cube("ArcherHoodR", root, new Vector3(0.33f, 1.82f, 0f), new Vector3(0.13f, 0.48f, 0.58f), cloth);
        Cube("ArcherQuiver", root, ArcherQuiver.Centre, ArcherQuiver.Size, armor)
            .transform.localRotation = ArcherQuiver.Inclination;
        for (int i = 0; i < 4; i++)
            Cube($"QuiverArrow_{i}", root, ArcherQuiver.Centre + ArcherQuiver.Inclination * ArcherQuiver.Slot(i),
                ArcherQuiver.Shaft, trim).transform.localRotation = ArcherQuiver.Inclination;

        Transform bow = Pivot("ArcherBow", root.Find("LeftArmPivot"), new Vector3(0f, -0.64f, 0.16f));
        Cube("BowGrip", bow, Vector3.zero, new Vector3(0.12f, 0.28f, 0.14f), armor);
        GameObject upper = Cube("BowUpper", bow, new Vector3(0f, 0.42f, 0f), new Vector3(0.11f, 0.62f, 0.12f), trim);
        upper.transform.localRotation = Quaternion.Euler(0f, 0f, -13f);
        GameObject lower = Cube("BowLower", bow, new Vector3(0f, -0.42f, 0f), new Vector3(0.11f, 0.62f, 0.12f), trim);
        lower.transform.localRotation = Quaternion.Euler(0f, 0f, 13f);
        Cube("BowString", bow, new Vector3(0f, 0f, -0.13f), new Vector3(0.025f, 1.18f, 0.025f),
            MakeMaterial("BowString", Hex("E7E1C5"), 0f, 0.2f));
    }

    private static void BuildMage(Transform root)
    {
        Remove(root, "RightArmPivot/WarriorSword");
        Remove(root, "WarriorCape");
        Remove(root, "HelmetPlume");
        Material robe = MakeMaterial("MageRobe", Hex("44366F"), 0f, 0.3f);
        Material armor = MakeMaterial("MageMantle", Hex("272B55"), 0.25f, 0.4f);
        Material trim = MakeMaterial("MageTrim", Hex("B788FF"), 0.2f, 0.4f, 1.3f);
        RecolorHero(root, robe, armor, trim, Hex("A776FF"));

        Cube("MageHoodTop", root, new Vector3(0f, 2.08f, -0.02f), new Vector3(0.72f, 0.3f, 0.7f), robe);
        Cube("MageHoodBack", root, new Vector3(0f, 1.78f, -0.33f), new Vector3(0.68f, 0.58f, 0.14f), robe);
        Cube("MageHoodL", root, new Vector3(-0.33f, 1.82f, 0f), new Vector3(0.13f, 0.5f, 0.58f), robe);
        Cube("MageHoodR", root, new Vector3(0.33f, 1.82f, 0f), new Vector3(0.13f, 0.5f, 0.58f), robe);
        Cube("MageRobeSkirt", root, new Vector3(0f, 0.65f, -0.02f), new Vector3(0.86f, 0.65f, 0.5f), robe);
        Cube("MageRobeTrim", root, new Vector3(0f, 0.35f, 0.25f), new Vector3(0.76f, 0.09f, 0.06f), trim);

        Transform staff = Pivot("MageStaff", root.Find("RightArmPivot"), new Vector3(0f, -0.62f, 0.1f));
        Cube("StaffShaft", staff, new Vector3(0f, -0.2f, 0f), new Vector3(0.12f, 1.85f, 0.12f), armor);
        Cube("StaffCrown", staff, new Vector3(0f, 0.77f, 0f), new Vector3(0.46f, 0.16f, 0.4f), trim);
        GameObject crystal = Cube("StaffCrystal", staff, new Vector3(0f, 1.02f, 0f), new Vector3(0.3f, 0.45f, 0.3f), trim);
        crystal.transform.localRotation = Quaternion.Euler(0f, 45f, 18f);
    }

    private static void BuildCasterStaff(Transform arm, Material armor, Material glow)
    {
        Transform staff = Pivot("DemonStaff", arm, new Vector3(0f, -0.62f, 0.1f));
        Cube("DemonStaffShaft", staff, new Vector3(0f, -0.18f, 0f), new Vector3(0.14f, 1.75f, 0.14f), armor);
        Cube("DemonStaffHead", staff, new Vector3(0f, 0.75f, 0f), new Vector3(0.55f, 0.2f, 0.42f), armor);
        GameObject crystal = Cube("DemonStaffCrystal", staff, new Vector3(0f, 1.02f, 0f), new Vector3(0.34f, 0.44f, 0.34f), glow);
        crystal.transform.localRotation = Quaternion.Euler(12f, 45f, 20f);
    }

    private static void BuildWings(Transform root, Material armor, Material glow)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            Transform wing = Pivot($"DemonWing_{side}", root, new Vector3(side * 0.4f, 1.4f, -0.34f));
            wing.localRotation = Quaternion.Euler(0f, side * 18f, side * -16f);
            Cube("WingBone", wing, new Vector3(side * 0.35f, 0.18f, 0f), new Vector3(0.75f, 0.13f, 0.15f), glow)
                .transform.localRotation = Quaternion.Euler(0f, 0f, side * 24f);
            Cube("WingUpper", wing, new Vector3(side * 0.56f, -0.05f, 0f), new Vector3(0.55f, 0.65f, 0.09f), armor)
                .transform.localRotation = Quaternion.Euler(0f, 0f, side * -22f);
            Cube("WingLower", wing, new Vector3(side * 0.37f, -0.48f, 0f), new Vector3(0.4f, 0.55f, 0.09f), armor)
                .transform.localRotation = Quaternion.Euler(0f, 0f, side * 18f);
        }
    }

    private static void RecolorHero(Transform root, Material cloth, Material armor, Material trim, Color glowColor)
    {
        Material glow = MakeMaterial(root.name + "Glow", glowColor, 0.1f, 0.35f, 1.8f);
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            string source = renderer.sharedMaterial != null ? renderer.sharedMaterial.name : "";
            if (source.Contains("Indigo")) renderer.sharedMaterial = cloth;
            else if (source.Contains("WarriorTrim")) renderer.sharedMaterial = trim;
            else if (source.Contains("WarriorRune")) renderer.sharedMaterial = glow;
            else if (source.Contains("Steel") || source.Contains("WarriorPlate") || source.Contains("ArmorDark") || source.Contains("Leather"))
                renderer.sharedMaterial = armor;
        }
    }

    private static void Recolor(Transform root, Material skin, Material armor, Material trim)
    {
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            string source = renderer.sharedMaterial != null ? renderer.sharedMaterial.name : "";
            if (source.Contains("OrcSkin")) renderer.sharedMaterial = skin;
            else if (source.Contains("OrcTrim") || source.Contains("OrcEyeGlow")) renderer.sharedMaterial = trim;
            else if (source.Contains("Moss") || source.Contains("Leather") || source.Contains("OrcPlate") || source.Contains("ArmorDark"))
                renderer.sharedMaterial = armor;
        }
    }

    private static void Remove(Transform root, string path)
    {
        Transform child = root.Find(path);
        if (child != null) Object.DestroyImmediate(child.gameObject);
    }

    private static Transform Pivot(string name, Transform parent, Vector3 position)
    {
        Transform transform = new GameObject(name).transform;
        transform.SetParent(parent, false);
        transform.localPosition = position;
        return transform;
    }

    private static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    private static Material MakeMaterial(string name, Color color, float metallic, float smoothness, float emission = 0f)
    {
        string path = $"Assets/Art/Materials/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        if (emission > 0f)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * emission);
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void Bind(Component target, string field, Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(field);
        if (property == null) throw new System.Exception($"Missing field {target.GetType().Name}.{field}");
        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Color Hex(string value) => ColorUtility.TryParseHtmlString("#" + value, out Color color) ? color : Color.magenta;
}
