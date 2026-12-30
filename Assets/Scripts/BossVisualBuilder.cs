using UnityEngine;

namespace CubeRift
{
    /// <summary>Adds a dimension-themed Rift Warden silhouette to the existing DemonBrute rig.</summary>
    public static class BossVisualBuilder
    {
        private const string DecorRootName = "RiftWardenDecor";

        public static void Build(Transform visualRoot, string dimensionName)
        {
            if (visualRoot == null || visualRoot.Find(DecorRootName) != null) return;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogError("RIFT WARDEN VISUAL: no compatible Lit shader was found.", visualRoot);
                return;
            }

            Palette palette = Palette.ForDimension(dimensionName);
            Material armor = MakeMaterial(shader, palette.Name, "Armor", palette.Armor, 0.55f, 0.42f);
            Material trim = MakeMaterial(shader, palette.Name, "Trim", palette.Trim, 0.68f, 0.48f);
            Material blade = MakeMaterial(shader, palette.Name, "Blade", palette.Blade, 0.78f, 0.56f);
            Material glow = MakeMaterial(shader, palette.Name, "Crystal", palette.Accent, 0.15f, 0.38f, 1.55f);

            Transform decor = Pivot(DecorRootName, visualRoot, Vector3.zero);
            BossVisualMaterialLifetime lifetime = decor.gameObject.AddComponent<BossVisualMaterialLifetime>();
            lifetime.Configure(armor, trim, blade, glow);
            lifetime.BindPhases(visualRoot.GetComponentInParent<BossBrain>(true), glow, palette.Accent);

            if (palette.Name == "NETHER")
            {
                BuildFurnace(decor, visualRoot, armor, trim, blade, glow);
                return;
            }

            Transform head = visualRoot.Find("Head");
            if (head != null) BuildCrown(head, armor, trim, blade, glow);

            BuildShoulders(decor, armor, trim, glow);
            if (!GameSettings.Current.ReducedFlashes)
            {
                var shards = new Transform[12];
                for (int i = 0; i < shards.Length; i++)
                    shards[i] = Cube("ArrivalShard", decor, Vector3.zero, Vector3.zero,
                        i % 3 == 0 ? glow : trim).transform;
                decor.gameObject.AddComponent<WardenArrival>().Initialize(shards);
            }

            Transform torso = visualRoot.Find("Torso");
            if (torso != null) BuildChestEmblem(torso, armor, trim, glow);

            Transform rightArm = visualRoot.Find("RightArmPivot");
            Transform cleaver = rightArm != null ? rightArm.Find("OrcCleaver") : null;
            if (cleaver != null) BuildGreatblade(cleaver, armor, trim, blade, glow);
        }

        private static void BuildFurnace(Transform decor, Transform visual, Material armor,
            Material brass, Material edge, Material glow)
        {
            // A broad kiln with twin exhaust stacks and an iron hammer, distinct from the Warden.
            var head = visual.Find("Head");
            if (head != null)
            {
                Cube("Helm", head, Vector3.zero, new Vector3(1.07f,1.04f,1.14f), armor);
                Cube("Visor", head, new Vector3(0,.07f,.59f), new Vector3(.86f,.14f,.07f), glow);
                Cube("Brow", head, new Vector3(0,.29f,.55f), new Vector3(1.12f,.18f,.18f), brass);
                Cube("Jaw", head, new Vector3(0,-.25f,.59f), new Vector3(.88f,.34f,.15f), armor);
                for (int i = -1; i <= 1; ++i)
                    Cube("Vent", head, new Vector3(.18f*i,-.24f,.67f), new Vector3(.06f,.18f,.04f), brass);
            }
            Cube("Kiln",decor,new Vector3(0,1.18f,.18f),new Vector3(1.06f,.93f,.74f),armor);
            Cube("MoltenCore",decor,new Vector3(0,1.22f,.536f),new Vector3(.74f,.60f,.10f),glow);
            for (int i=-1; i<=1; ++i)
                Cube("Grate",decor,new Vector3(.21f*i,1.22f,.61f),new Vector3(.08f,.65f,.085f),armor);
            foreach (int side in new[] {-1,1})
            {
                var stack = Pivot("Chimney",decor,new Vector3(.75f*side,1.51f,-.35f));
                stack.localRotation = Quaternion.Euler(-8,0,-13*side);
                Cube("Shaft",stack,Vector3.up*.55f,new Vector3(.45f,1.26f,.48f),armor);
                Cube("Rim",stack,Vector3.up*1.1f,new Vector3(.55f,.17f,.56f),brass);
                Cube("Mouth",stack,Vector3.up*1.23f,new Vector3(.36f,.15f,.38f),glow);
                Cube("Shoulder",decor,new Vector3(side*.78f,1.55f,0),new Vector3(.81f,.54f,.92f),armor);
                Cube("HotSeam",decor,new Vector3(side*.78f,1.49f,0),new Vector3(.84f,.07f,.95f),glow);
                Cube("Guard",decor,new Vector3(side*.78f,1.84f,0),new Vector3(.72f,.13f,.82f),brass);
                Cube("Belt",decor,new Vector3(0,1.22f+.34f*side,.61f),new Vector3(.97f,.11f,.13f),brass);
            }
            var cleaver = visual.Find("RightArmPivot/OrcCleaver");
            if (cleaver == null) return;
            Cube("Hammer",cleaver,new Vector3(0,-.66f,0),new Vector3(.97f,.85f,.58f),armor);
            Cube("HammerBand",cleaver,new Vector3(0,-.66f,0),new Vector3(.16f,.92f,.65f),glow);
            foreach (int side in new[]{-1,1})
                Cube("Edge",cleaver,new Vector3(side*.49f,-.66f,0),new Vector3(.14f,.94f,.65f),edge);
        }

        private static void BuildCrown(Transform head, Material armor, Material trim, Material blade, Material glow)
        {
            Transform crown = Pivot("RiftWardenCrown", head, Vector3.zero);
            // These are normalised head coordinates. The original skin reaches
            // z=.5, so a flush face plate would disappear inside the base rig.
            Cube("Helm", crown, Vector3.zero, new Vector3(1.055f,1.035f,1.11f), armor);
            Cube("CrownBand", crown, new Vector3(0,.44f,0), new Vector3(1.1f,.14f,1.14f), trim);
            Cube("Nasal", crown, new Vector3(0,.06f,.59f), new Vector3(.105f,.76f,.13f), trim);
            Cube("BrowGem", crown, new Vector3(0,.42f,.68f), new Vector3(.16f,.16f,.07f), glow)
                .transform.localRotation = Quaternion.Euler(0,0,45);
            Cube("LowerMask", crown, new Vector3(0,-.32f,.54f), new Vector3(.67f,.33f,.12f), armor);
            Cube("Chin", crown, new Vector3(0,-.47f,.58f), new Vector3(.63f,.07f,.10f), trim);

            for (int point = -2; point <= 2; point++)
            {
                int distance = Mathf.Abs(point);
                float height = distance == 0 ? 0.42f : distance == 1 ? 0.34f : 0.27f;
                float centerY = 0.5f + height * 0.5f;
                Cube($"CrownPoint_{point + 2}", crown, new Vector3(point * .19f, centerY, .4f),
                    new Vector3(.115f, height, .14f), trim);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                Cube("Eye", crown, new Vector3(side*.255f,.067f,.583f), new Vector3(.26f,.11f,.052f), glow)
                    .transform.localRotation = Quaternion.Euler(0,0,side*10f);
                Cube("Brow", crown, new Vector3(side*.26f,.224f,.576f), new Vector3(.46f,.09f,.12f), blade)
                    .transform.localRotation = Quaternion.Euler(0,0,side*13f);
                Cube("Cheek", crown, new Vector3(side*.43f,-.21f,.54f), new Vector3(.16f,.47f,.17f), blade);
                Cube("Inset", crown, new Vector3(side*.162f,-.29f,.607f), new Vector3(.05f,.17f,.032f), trim);
                GameObject hornBase = Cube($"WardenHornBase_{side}", crown,
                    new Vector3(side * 0.4f, 0.28f, -0.05f), new Vector3(0.24f, 0.4f, 0.26f), trim);
                hornBase.transform.localRotation = Quaternion.Euler(-8f, 0f, side * -28f);
                GameObject hornMiddle = Cube($"WardenHornMiddle_{side}", crown,
                    new Vector3(side * 0.57f, 0.55f, -0.04f), new Vector3(0.19f, 0.38f, 0.2f), trim);
                hornMiddle.transform.localRotation = Quaternion.Euler(-6f, 0f, side * -48f);
                GameObject hornTip = Cube($"WardenHornTip_{side}", crown,
                    new Vector3(side * 0.72f, 0.77f, -0.02f), new Vector3(0.13f, 0.3f, 0.14f), blade);
                hornTip.transform.localRotation = Quaternion.Euler(-4f, 0f, side * -62f);
            }
        }

        private static void BuildShoulders(Transform parent, Material armor, Material trim, Material glow)
        {
            Transform shoulders = Pivot("RiftWardenShoulders", parent, Vector3.zero);
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject mainPlate = Cube($"WardenPauldron_{side}", shoulders,
                    new Vector3(side * 0.63f, 1.54f, -0.02f), new Vector3(0.64f, 0.24f, 0.74f), armor);
                mainPlate.transform.localRotation = Quaternion.Euler(0f, 0f, side * -6f);
                Cube($"PauldronCap_{side}", shoulders, new Vector3(side * 0.63f, 1.69f, -0.02f),
                    new Vector3(0.54f, 0.12f, 0.64f), trim);
                GameObject outerPlate = Cube($"PauldronOuter_{side}", shoulders,
                    new Vector3(side * 0.93f, 1.43f, -0.02f), new Vector3(0.16f, 0.42f, 0.56f), armor);
                outerPlate.transform.localRotation = Quaternion.Euler(0f, 0f, side * -10f);
                Cube($"PauldronFront_{side}", shoulders, new Vector3(side * 0.62f, 1.48f, 0.39f),
                    new Vector3(0.46f, 0.26f, 0.12f), trim);
                Cube("Seal", shoulders, new Vector3(side*.62f,1.48f,.456f), new Vector3(.19f,.19f,.045f), armor)
                    .transform.localRotation = Quaternion.Euler(0,0,45);
                Cube("SealCore", shoulders, new Vector3(side*.62f,1.48f,.482f), new Vector3(.095f,.095f,.045f), glow)
                    .transform.localRotation = Quaternion.Euler(0,0,45);

                GameObject crystal = Cube($"ShoulderCrystal_{side}", shoulders,
                    new Vector3(side * 0.68f, 1.98f, 0f), new Vector3(0.18f, 0.34f, 0.18f), glow);
                crystal.transform.localRotation = Quaternion.Euler(12f, 45f, side * 16f);
            }
        }

        private static void BuildChestEmblem(Transform torso, Material armor, Material trim, Material glow)
        {
            Transform emblem = Pivot("RiftWardenEmblem", torso, Vector3.zero);
            Cube("EmblemBackplate", emblem, new Vector3(0f, 0.04f, 0.46f), new Vector3(0.52f, 0.5f, 0.09f), armor);
            Cube("EmblemTop", emblem, new Vector3(0f, 0.28f, 0.52f), new Vector3(0.42f, 0.07f, 0.06f), trim);
            Cube("EmblemBottom", emblem, new Vector3(0f, -0.2f, 0.52f), new Vector3(0.42f, 0.07f, 0.06f), trim);
            for (int side = -1; side <= 1; side += 2)
                Cube($"EmblemSide_{side}", emblem, new Vector3(side * 0.24f, 0.04f, 0.52f),
                    new Vector3(0.07f, 0.42f, 0.06f), trim);

            GameObject core = Cube("EmblemCrystal", emblem, new Vector3(0f, 0.04f, 0.55f),
                new Vector3(0.2f, 0.3f, 0.12f), glow);
            core.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        private static void BuildGreatblade(Transform cleaver, Material armor, Material trim, Material blade, Material glow)
        {
            Transform weapon = Pivot("RiftWardenGreatblade", cleaver, Vector3.zero);
            Cube("WardenGuard", weapon, Vector3.zero, new Vector3(0.72f, 0.18f, 0.3f), trim);
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject guardEnd = Cube($"GuardEnd_{side}", weapon, new Vector3(side * 0.36f, 0.04f, 0f),
                    new Vector3(0.16f, 0.26f, 0.24f), armor);
                guardEnd.transform.localRotation = Quaternion.Euler(0f, 0f, side * 12f);
                Cube($"BladeEdge_{side}", weapon, new Vector3(side * 0.2f, -0.64f, 0f),
                    new Vector3(0.08f, 1.08f, 0.2f), trim);
            }

            Cube("WardenBlade", weapon, new Vector3(0f, -0.62f, 0f), new Vector3(0.42f, 1.14f, 0.18f), blade);
            Cube("BladeShoulder", weapon, new Vector3(0f, -0.12f, 0f), new Vector3(0.5f, 0.28f, 0.22f), armor);
            Cube("WardenBladeTip", weapon, new Vector3(0f, -1.24f, 0f), new Vector3(0.26f, 0.22f, 0.15f), blade);
            Cube("BladeRune", weapon, new Vector3(0f, -0.58f, 0.11f), new Vector3(0.07f, 0.82f, 0.035f), glow);
        }

        private static Material MakeMaterial(Shader shader, string dimension, string suffix, Color color,
            float metallic, float smoothness, float emission = 0f)
        {
            Material material = new Material(shader)
            {
                name = $"RiftWarden_{dimension}_{suffix}_Runtime"
            };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            if (emission > 0f && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * emission);
            }
            return material;
        }

        private static Transform Pivot(string name, Transform parent, Vector3 localPosition)
        {
            Transform pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = localPosition;
            return pivot;
        }

        private static GameObject Cube(string name, Transform parent, Vector3 localPosition, Vector3 scale, Material material)
        {
            GameObject cube = new GameObject(name);
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = localPosition;
            cube.transform.localScale = scale;
            cube.AddComponent<MeshFilter>().sharedMesh = VoxelGeometry.Cube;
            cube.AddComponent<MeshRenderer>().sharedMaterial = material;
            return cube;
        }

        private static Color Hex(string value, Color fallback)
        {
            return ColorUtility.TryParseHtmlString("#" + value, out Color color) ? color : fallback;
        }

        private struct Palette
        {
            public string Name;
            public Color Armor;
            public Color Trim;
            public Color Blade;
            public Color Accent;

            public static Palette ForDimension(string dimensionName)
            {
                Color safeFallback = new Color(0.2f, 0.32f, 0.4f);
                if (string.Equals(dimensionName, "NETHER", System.StringComparison.OrdinalIgnoreCase))
                {
                    return new Palette
                    {
                        Name = "NETHER",
                        Armor = Hex("321F27", safeFallback),
                        Trim = Hex("D06A37", safeFallback),
                        Blade = Hex("E2B58F", safeFallback),
                        Accent = Hex("FF7045", safeFallback)
                    };
                }
                if (string.Equals(dimensionName, "END", System.StringComparison.OrdinalIgnoreCase))
                {
                    return new Palette
                    {
                        Name = "END",
                        Armor = Hex("211D3B", safeFallback),
                        Trim = Hex("8A78D8", safeFallback),
                        Blade = Hex("B8C7DE", safeFallback),
                        Accent = Hex("6FE3D1", safeFallback)
                    };
                }
                return new Palette
                {
                    Name = "OVERWORLD",
                    Armor = Hex("172A3A", safeFallback),
                    Trim = Hex("D6A94E", safeFallback),
                    Blade = Hex("A9C3CD", safeFallback),
                    Accent = Hex("59E1E8", safeFallback)
                };
            }
        }
    }

    // A short spiral of the Warden's own armour colours. Never delays input or attacks.
    internal sealed class WardenArrival : MonoBehaviour
    {
        private Transform[] shards;
        private float age;
        public void Initialize(Transform[] parts) => shards = parts;

        private void Update()
        {
            if (GameFlow.Instance == null || GameFlow.Instance.State != GameState.Playing) return;
            age += Time.deltaTime;
            if (age >= 1.05f || GameSettings.Current.ReducedFlashes)
            {
                foreach (var part in shards) Destroy(part.gameObject);
                Destroy(this);
                return;
            }
            for (int i = 0; i < shards.Length; ++i)
            {
                float t = Mathf.Clamp01((age - .045f * (i % 4)) / .91f);
                float turn = i * Mathf.PI / 6f + t * 1.75f;
                float r = Mathf.Lerp(1.65f,.45f,t*t);
                var part = shards[i];
                part.localPosition = new Vector3(Mathf.Cos(turn)*r, .22f + t * (2.1f + .23f*(i%3)), Mathf.Sin(turn)*r);
                part.localRotation = Quaternion.Euler(12, -turn*Mathf.Rad2Deg, 24f + 32f*t);
                part.localScale = new Vector3(.075f,.31f,.075f)*Mathf.Sin(Mathf.PI*t);
            }
        }
    }

    /// <summary>Owns only the runtime materials created for one decorated boss.</summary>
    internal sealed class BossVisualMaterialLifetime : MonoBehaviour
    {
        private Material[] materials;
        private Material crystal;
        private BossBrain boss;
        private Color from, to;
        private float transition;

        internal void BindPhases(BossBrain owner, Material accent, Color initial)
        {
            boss = owner;
            crystal = accent;
            from = to = initial;
            if (boss != null) boss.PhaseChanged += Recolor;
            enabled = false;
        }

        private void Recolor(int phase)
        {
            from = Color.Lerp(from, to, transition);
            to = boss.IsColossus
                ? (phase == 2 ? new Color32(255,154,60,255) : new Color32(255,203,87,255))
                : (phase == 2 ? new Color32(187,116,255,255) : new Color32(255,102,64,255));
            transition = 0f;
            enabled = true;
        }

        private void Update()
        {
            transition = Mathf.Min(1f, transition + Time.deltaTime * 2f);
            Color color = Color.Lerp(from, to, Mathf.SmoothStep(0f, 1f, transition));
            crystal.SetColor("_BaseColor", color);
            crystal.SetColor("_EmissionColor", color * 1.55f);
            if (transition >= 1f) enabled = false;
        }

        public void Configure(params Material[] ownedMaterials)
        {
            materials = ownedMaterials;
        }

        private void OnDestroy()
        {
            if (boss != null) boss.PhaseChanged -= Recolor;
            if (materials == null) return;
            for (int i = 0; i < materials.Length; i++)
                if (materials[i] != null) Destroy(materials[i]);
            materials = null;
        }
    }
}
