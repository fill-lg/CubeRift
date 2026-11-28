using CubeRift;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static class PrototypeVisualUpgrade
{
    private static readonly Color Cyan = Hex("59E1E8");
    private static readonly Color Violet = Hex("9B62E8");

    public static void Apply(GameObject player, GameObject orc, PortalController portal)
    {
        player.transform.position = new Vector3(0f, 0.08f, 6f);
        EnhanceActor(player, false);
        EnhanceActor(orc, true);
        EnhancePortal(portal);
        EnhanceRendering();
    }

    private static void EnhanceActor(GameObject actor, bool orc)
    {
        Transform visual = actor.transform.Find("VisualRoot");
        Transform torso = visual.Find("Torso");
        Transform head = visual.Find("Head");
        Transform leftArm = visual.Find("LeftArmPivot");
        Transform rightArm = visual.Find("RightArmPivot");
        Transform leftLeg = visual.Find("LeftLegPivot");
        Transform rightLeg = visual.Find("RightLegPivot");

        Material dark = MakeMaterial("ArmorDark", Hex("172238"), 0.45f, 0.4f);
        Material trim = MakeMaterial(orc ? "OrcTrim" : "WarriorTrim", orc ? Hex("C47B43") : Hex("E8B84E"), 0.65f, 0.48f);
        Material plate = MakeMaterial(orc ? "OrcPlate" : "WarriorPlate", orc ? Hex("3B3037") : Hex("698CA8"), 0.55f, 0.5f);
        Material glow = MakeMaterial(orc ? "OrcEyeGlow" : "WarriorRune", orc ? Hex("FF6B3D") : Hex("65DFF2"), 0f, 0.3f, 2.2f);
        Material leather = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Leather.mat");

        Cube("Breastplate", torso, new Vector3(0f, 0.04f, 0.25f), new Vector3(0.66f, 0.5f, 0.12f), plate);
        Cube("ChestTrimTop", torso, new Vector3(0f, 0.27f, 0.325f), new Vector3(0.58f, 0.07f, 0.04f), trim);
        Cube("ChestEmblem", torso, new Vector3(0f, 0.04f, 0.33f), new Vector3(0.16f, 0.2f, 0.045f), glow);
        Cube("WaistGuard", visual, new Vector3(0f, 0.73f, 0.16f), new Vector3(0.56f, 0.25f, 0.22f), plate);
        Cube("BeltBuckle", visual, new Vector3(0f, 0.82f, 0.255f), new Vector3(0.18f, 0.14f, 0.07f), trim);

        for (int side = -1; side <= 1; side += 2)
        {
            Transform arm = side < 0 ? leftArm : rightArm;
            Transform leg = side < 0 ? leftLeg : rightLeg;
            Cube($"Pauldron_{side}", visual, new Vector3(side * 0.5f, 1.43f, 0f), new Vector3(0.42f, 0.24f, 0.58f), plate);
            Cube($"PauldronTrim_{side}", visual, new Vector3(side * 0.5f, 1.55f, 0f), new Vector3(0.45f, 0.06f, 0.6f), trim);
            Cube($"Bracer_{side}", arm, new Vector3(0f, -0.48f, 0f), new Vector3(0.31f, 0.28f, 0.35f), plate);
            Cube($"Glove_{side}", arm, new Vector3(0f, -0.68f, 0.02f), new Vector3(0.28f, 0.18f, 0.3f), dark);
            Cube($"Knee_{side}", leg, new Vector3(0f, -0.3f, 0.2f), new Vector3(0.32f, 0.22f, 0.12f), plate);
            Cube($"Boot_{side}", leg, new Vector3(0f, -0.67f, 0.06f), new Vector3(0.36f, 0.24f, 0.46f), dark);
        }

        if (!orc)
        {
            Cube("HelmetBrow", head, new Vector3(0f, 0.18f, 0.31f), new Vector3(0.66f, 0.13f, 0.12f), plate);
            Cube("HelmetNose", head, new Vector3(0f, -0.02f, 0.34f), new Vector3(0.09f, 0.35f, 0.09f), trim);
            Cube("HelmetCheekL", head, new Vector3(-0.27f, -0.16f, 0.18f), new Vector3(0.12f, 0.3f, 0.3f), plate);
            Cube("HelmetCheekR", head, new Vector3(0.27f, -0.16f, 0.18f), new Vector3(0.12f, 0.3f, 0.3f), plate);
            Cube("HelmetPlume", visual, new Vector3(0f, 2.25f, -0.04f), new Vector3(0.16f, 0.42f, 0.48f), trim);
            GameObject cape = Cube("WarriorCape", visual, new Vector3(0f, 1.05f, -0.31f), new Vector3(0.7f, 1.12f, 0.08f), MakeMaterial("Cape", Hex("243A70"), 0f, 0.2f));
            cape.transform.localRotation = Quaternion.Euler(-7f, 0f, 0f);
        }
        else
        {
            Material tusk = MakeMaterial("Tusk", Hex("E9DDBA"), 0f, 0.25f);
            Cube("OrcJaw", head, new Vector3(0f, -0.25f, 0.12f), new Vector3(0.52f, 0.2f, 0.48f), head.GetComponent<Renderer>().sharedMaterial);
            Cube("OrcNose", head, new Vector3(0f, -0.05f, 0.36f), new Vector3(0.2f, 0.18f, 0.18f), head.GetComponent<Renderer>().sharedMaterial);
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject tuskObject = Cube($"OrcTusk_{side}", head, new Vector3(side * 0.2f, -0.23f, 0.39f), new Vector3(0.1f, 0.28f, 0.1f), tusk);
                tuskObject.transform.localRotation = Quaternion.Euler(-18f, 0f, side * -12f);
                GameObject ear = Cube($"OrcEar_{side}", head, new Vector3(side * 0.4f, 0.02f, 0f), new Vector3(0.28f, 0.13f, 0.22f), head.GetComponent<Renderer>().sharedMaterial);
                ear.transform.localRotation = Quaternion.Euler(0f, 0f, side * 18f);
                for (int spike = 0; spike < 2; spike++)
                {
                    GameObject spikeObject = Cube($"ShoulderSpike_{side}_{spike}", visual,
                        new Vector3(side * (0.44f + spike * 0.13f), 1.67f, -0.1f + spike * 0.2f), new Vector3(0.12f, 0.32f, 0.12f), trim);
                    spikeObject.transform.localRotation = Quaternion.Euler(0f, 0f, side * -22f);
                }
            }
            GameObject strap = Cube("OrcChestStrap", torso, new Vector3(0f, 0f, 0.335f), new Vector3(0.16f, 0.74f, 0.07f), leather);
            strap.transform.localRotation = Quaternion.Euler(0f, 0f, -28f);
        }

        Transform weapon = rightArm.Find(orc ? "OrcCleaver" : "WarriorSword");
        Cube("WeaponTip", weapon, new Vector3(0f, -1.08f, 0f), new Vector3(orc ? 0.34f : 0.13f, 0.2f, 0.1f), trim);
        Cube("BladeFuller", weapon, new Vector3(0f, -0.52f, 0.075f), new Vector3(0.055f, 0.82f, 0.025f), dark);
        TrailRenderer trail = weapon.gameObject.AddComponent<TrailRenderer>();
        trail.time = 0.16f;
        trail.minVertexDistance = 0.025f;
        trail.widthCurve = AnimationCurve.EaseInOut(0f, orc ? 0.2f : 0.14f, 1f, 0f);
        trail.colorGradient = Gradient(orc ? Hex("FF7952") : Hex("FFE28A"));
        trail.sharedMaterial = MakeParticleMaterial(orc ? "OrcTrail" : "WarriorTrail", orc ? Hex("FF7952") : Hex("FFE28A"));
        trail.emitting = false;

        VoxelActorAnimator animator = actor.GetComponent<VoxelActorAnimator>();
        Bind(animator, "torso", torso);
        Bind(animator, "head", head);
        Bind(animator, "weaponTrail", trail);
    }

    private static void EnhancePortal(PortalController portal)
    {
        Transform root = portal.transform;
        root.position = new Vector3(0f, 0f, -11.1f);
        Transform outer = root.Find("Ring");
        for (int i = outer.childCount - 1; i >= 0; i--) Object.DestroyImmediate(outer.GetChild(i).gameObject);
        outer.localPosition = new Vector3(0f, 2.05f, 0f);

        Material stone = MakeMaterial("PortalStone", Hex("30344F"), 0.35f, 0.42f);
        Material metal = MakeMaterial("PortalMetal", Hex("7F8DAD"), 0.75f, 0.55f);
        Material rune = MakeMaterial("PortalRune", Violet, 0.1f, 0.35f, 2.5f);
        for (int i = 0; i < 24; i++)
        {
            float angle = i * Mathf.PI * 2f / 24f;
            GameObject block = Cube($"OuterStone_{i}", outer, new Vector3(Mathf.Cos(angle) * 1.65f, Mathf.Sin(angle) * 1.65f, 0f),
                new Vector3(i % 3 == 0 ? 0.52f : 0.43f, 0.43f, 0.55f), i % 3 == 0 ? metal : stone);
            block.transform.localRotation = Quaternion.Euler(0f, 0f, -angle * Mathf.Rad2Deg);
            if (i % 3 == 0)
                Cube($"OuterRune_{i}", block.transform, new Vector3(0f, 0f, 0.53f), new Vector3(0.22f, 0.22f, 0.08f), rune);
        }

        Transform inner = Pivot("InnerRing", root, new Vector3(0f, 2.05f, 0.04f));
        for (int i = 0; i < 32; i++)
        {
            float angle = i * Mathf.PI * 2f / 32f;
            GameObject block = Cube($"InnerRune_{i}", inner, new Vector3(Mathf.Cos(angle) * 1.31f, Mathf.Sin(angle) * 1.31f, 0f),
                new Vector3(0.13f, 0.28f, 0.16f), rune);
            block.transform.localRotation = Quaternion.Euler(0f, 0f, -angle * Mathf.Rad2Deg);
        }

        Transform runes = Pivot("OrbitRunes", root, new Vector3(0f, 2.05f, 0f));
        for (int i = 0; i < 10; i++)
        {
            float angle = i * Mathf.PI * 2f / 10f;
            GameObject block = Cube($"OrbitRune_{i}", runes, new Vector3(Mathf.Cos(angle) * 2.02f, Mathf.Sin(angle) * 2.02f, 0f),
                new Vector3(0.18f, 0.32f, 0.14f), i % 2 == 0 ? rune : metal);
            block.transform.localRotation = Quaternion.Euler(0f, 0f, -angle * Mathf.Rad2Deg);
        }

        GameObject oldGlow = root.Find("RiftGlow")?.gameObject;
        if (oldGlow != null) Object.DestroyImmediate(oldGlow);
        GameObject surface = GameObject.CreatePrimitive(PrimitiveType.Quad);
        surface.name = "RiftSurface";
        surface.transform.SetParent(root, false);
        surface.transform.localPosition = new Vector3(0f, 2.05f, 0.09f);
        surface.transform.localScale = new Vector3(2.58f, 2.58f, 1f);
        Object.DestroyImmediate(surface.GetComponent<Collider>());
        surface.GetComponent<Renderer>().sharedMaterial = MakePortalMaterial();
        surface.SetActive(false);

        Cube("PortalStepBottom", root, new Vector3(0f, 0.12f, 0.3f), new Vector3(4.8f, 0.24f, 2.3f), stone);
        Cube("PortalStepTop", root, new Vector3(0f, 0.32f, 0.15f), new Vector3(3.8f, 0.2f, 1.6f), metal);
        for (int side = -1; side <= 1; side += 2)
            Cube($"PortalFoot_{side}", root, new Vector3(side * 1.55f, 0.62f, 0f), new Vector3(0.85f, 1.15f, 1.05f), stone);

        Light light = root.Find("RiftLight").GetComponent<Light>();
        light.transform.localPosition = new Vector3(0f, 2.05f, 1.2f);
        light.color = Cyan;
        light.intensity = 7f;
        light.range = 12f;
        light.enabled = false;

        Material particleMaterial = MakeParticleMaterial("PortalParticles", Cyan);
        ParticleSystem burst = MakeParticles(root, "ActivationBurst", particleMaterial, false);
        ParticleSystem ambient = MakeParticles(root, "AmbientRiftParticles", particleMaterial, true);
        Bind(portal, "ring", outer);
        Bind(portal, "innerRing", inner);
        Bind(portal, "runeRing", runes);
        Bind(portal, "glow", surface);
        Bind(portal, "portalLight", light);
        Bind(portal, "activationBurst", burst);
        Bind(portal, "ambientParticles", ambient);
    }

    private static ParticleSystem MakeParticles(Transform parent, string name, Material material, bool ambient)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 2.05f, 0.35f);
        ParticleSystem particles = go.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particles.main;
        main.duration = ambient ? 2f : 0.9f;
        main.loop = ambient;
        main.playOnAwake = false;
        main.startLifetime = ambient ? new ParticleSystem.MinMaxCurve(0.8f, 1.5f) : new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
        main.startSpeed = ambient ? new ParticleSystem.MinMaxCurve(0.15f, 0.55f) : new ParticleSystem.MinMaxCurve(2.5f, 5.5f);
        main.startSize = ambient ? new ParticleSystem.MinMaxCurve(0.05f, 0.14f) : new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
        main.startColor = new ParticleSystem.MinMaxGradient(Cyan, Violet);
        main.maxParticles = ambient ? 90 : 120;
        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = ambient ? 28f : 0f;
        if (!ambient) emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 80) });
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ambient ? ParticleSystemShapeType.Circle : ParticleSystemShapeType.Sphere;
        shape.radius = ambient ? 1.15f : 0.45f;
        ParticleSystem.ColorOverLifetimeModule color = particles.colorOverLifetime;
        color.enabled = true;
        color.color = FadeGradient();
        ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        return particles;
    }

    private static void EnhanceRendering()
    {
        Volume volume = Object.FindFirstObjectByType<Volume>();
        if (volume != null && volume.sharedProfile != null)
        {
            VolumeProfile profile = volume.sharedProfile;
            if (!profile.TryGet(out Tonemapping tone)) tone = profile.Add<Tonemapping>();
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.Neutral;
            if (!profile.TryGet(out Bloom bloom)) bloom = profile.Add<Bloom>();
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.48f;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.9f;
            if (!profile.TryGet(out ColorAdjustments color)) color = profile.Add<ColorAdjustments>();
            color.postExposure.overrideState = true;
            color.postExposure.value = 0.12f;
            color.contrast.overrideState = true;
            color.contrast.value = 9f;
            color.saturation.overrideState = true;
            color.saturation.value = 10f;
            if (!profile.TryGet(out Vignette vignette)) vignette = profile.Add<Vignette>();
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.16f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.35f;
            EditorUtility.SetDirty(profile);
        }

        UniversalRenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (pipeline != null)
        {
            SerializedObject serialized = new SerializedObject(pipeline);
            serialized.FindProperty("m_MSAA").intValue = 4;
            serialized.FindProperty("m_ShadowDistance").floatValue = 65f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
        }
    }

    private static Material MakePortalMaterial()
    {
        const string path = "Assets/Art/Materials/PortalSurface.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("CubeRift/PortalRift"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_ColorA", Hex("240750"));
        material.SetColor("_ColorB", Cyan);
        material.SetFloat("_Speed", 1.15f);
        material.SetFloat("_Intensity", 2.4f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material MakeParticleMaterial(string name, Color color)
    {
        string path = $"Assets/Art/Materials/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 2f);
        material.SetFloat("_ZWrite", 0f);
        material.SetInt("_SrcBlend", (int)BlendMode.One);
        material.SetInt("_DstBlend", (int)BlendMode.One);
        material.SetColor("_BaseColor", color);
        material.renderQueue = 3000;
        EditorUtility.SetDirty(material);
        return material;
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

    private static Gradient Gradient(Color color)
    {
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(color, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
        return gradient;
    }

    private static Gradient FadeGradient()
    {
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
        return gradient;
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

    private static void Bind(Component target, string field, Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        serialized.FindProperty(field).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Color Hex(string value) => ColorUtility.TryParseHtmlString("#" + value, out Color color) ? color : Color.magenta;
}
