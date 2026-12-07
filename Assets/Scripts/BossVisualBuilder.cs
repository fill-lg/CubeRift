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

            Transform head = visualRoot.Find("Head");
            if (head != null) BuildCrown(head, armor, trim, blade);

            BuildShoulders(decor, armor, trim, glow);

            Transform torso = visualRoot.Find("Torso");
            if (torso != null) BuildChestEmblem(torso, armor, trim, glow);

            Transform rightArm = visualRoot.Find("RightArmPivot");
            Transform cleaver = rightArm != null ? rightArm.Find("OrcCleaver") : null;
            if (cleaver != null) BuildGreatblade(cleaver, armor, trim, blade, glow);
        }

        private static void BuildCrown(Transform head, Material armor, Material trim, Material blade)
        {
            Transform crown = Pivot("RiftWardenCrown", head, Vector3.zero);
            Cube("CrownBand", crown, new Vector3(0f, 0.34f, 0f), new Vector3(0.72f, 0.14f, 0.64f), armor);
            Cube("CrownFront", crown, new Vector3(0f, 0.4f, 0.335f), new Vector3(0.58f, 0.2f, 0.08f), trim);

            for (int point = -2; point <= 2; point++)
            {
                int distance = Mathf.Abs(point);
                float height = distance == 0 ? 0.42f : distance == 1 ? 0.34f : 0.27f;
                float centerY = 0.5f + height * 0.5f;
                Cube($"CrownPoint_{point + 2}", crown, new Vector3(point * 0.15f, centerY, 0.26f),
                    new Vector3(0.11f, height, 0.12f), trim);
            }

            for (int side = -1; side <= 1; side += 2)
            {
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

    /// <summary>Owns only the runtime materials created for one decorated boss.</summary>
    internal sealed class BossVisualMaterialLifetime : MonoBehaviour
    {
        private Material[] materials;

        public void Configure(params Material[] ownedMaterials)
        {
            materials = ownedMaterials;
        }

        private void OnDestroy()
        {
            if (materials == null) return;
            for (int i = 0; i < materials.Length; i++)
                if (materials[i] != null) Destroy(materials[i]);
            materials = null;
        }
    }
}
