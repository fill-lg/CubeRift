using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CubeRift
{
    /// <summary>Seeded, non-interactive voxel silhouettes surrounding the 27x27 combat arena.</summary>
    public static class DimensionBackdrop
    {
        private const int MaxRenderers = 96;

        private enum Dimension
        {
            Overworld,
            Nether,
            End
        }

        /// <summary>
        /// Creates a backdrop root under parent. Dimension names are case-insensitive.
        /// The root owns all cloned materials; destroying it also destroys those materials.
        /// </summary>
        public static Transform Build(Transform parent, string dimensionName, int seed,
            Material stoneSource, Material darkSource, Material runeSource)
        {
            if (stoneSource == null) throw new ArgumentNullException(nameof(stoneSource));
            if (darkSource == null) throw new ArgumentNullException(nameof(darkSource));
            if (runeSource == null) throw new ArgumentNullException(nameof(runeSource));

            Dimension dimension = ParseDimension(dimensionName);
            GameObject root = new GameObject($"Distant_{dimension}_{seed}");
            root.transform.SetParent(parent, false);

            DimensionBackdropLifetime lifetime = root.AddComponent<DimensionBackdropLifetime>();
            BackdropMaterials materials = CreateMaterials(dimension, stoneSource, darkSource, runeSource, lifetime);
            Builder builder = new Builder(root.transform, new System.Random(seed));

            switch (dimension)
            {
                case Dimension.Nether:
                    BuildNether(builder, materials);
                    break;
                case Dimension.End:
                    BuildEnd(builder, materials);
                    break;
                default:
                    BuildOverworld(builder, materials);
                    break;
            }

            return root.transform;
        }

        private static Dimension ParseDimension(string dimensionName)
        {
            if (string.Equals(dimensionName, "Nether", StringComparison.OrdinalIgnoreCase)) return Dimension.Nether;
            if (string.Equals(dimensionName, "End", StringComparison.OrdinalIgnoreCase)) return Dimension.End;
            return Dimension.Overworld;
        }

        private static BackdropMaterials CreateMaterials(Dimension dimension, Material stoneSource,
            Material darkSource, Material runeSource, DimensionBackdropLifetime lifetime)
        {
            BackdropMaterials materials = new BackdropMaterials();
            if (dimension == Dimension.Nether)
            {
                materials.Stone = Variant(stoneSource, "Nether_Basalt", Rgb("5B353D"), lifetime);
                materials.Dark = Variant(darkSource, "Nether_DeepBasalt", Rgb("241922"), lifetime);
                materials.Mid = Variant(darkSource, "Nether_MidSilhouette", Rgb("3E2831"), lifetime);
                materials.Far = Variant(darkSource, "Nether_FarSilhouette", Rgb("1B141C"), lifetime);
                materials.Accent = Variant(runeSource, "Nether_Lava", Rgb("F0843C"), lifetime, 0.48f);
                materials.Hot = Variant(runeSource, "Nether_Ember", Rgb("FFC066"), lifetime, 0.30f);
            }
            else if (dimension == Dimension.End)
            {
                materials.Stone = Variant(stoneSource, "End_Mineral", Rgb("675A7E"), lifetime);
                materials.Dark = Variant(darkSource, "End_VoidRock", Rgb("262038"), lifetime);
                materials.Mid = Variant(darkSource, "End_MidSilhouette", Rgb("473B5C"), lifetime);
                materials.Far = Variant(darkSource, "End_FarSilhouette", Rgb("1A1529"), lifetime);
                materials.Accent = Variant(runeSource, "End_Crystal", Rgb("A982D8"), lifetime, 0.38f);
                materials.Hot = Variant(runeSource, "End_Rune", Rgb("D6A4E5"), lifetime, 0.24f);
            }
            else
            {
                materials.Stone = Variant(stoneSource, "Overworld_CoolStone", Rgb("4A6472"), lifetime);
                materials.Dark = Variant(darkSource, "Overworld_DeepStone", Rgb("263848"), lifetime);
                materials.Mid = Variant(darkSource, "Overworld_MidSilhouette", Rgb("354C5E"), lifetime);
                materials.Far = Variant(darkSource, "Overworld_FarSilhouette", Rgb("1E2D40"), lifetime);
                materials.Accent = Variant(runeSource, "Overworld_Crystal", Rgb("5BB8C2"), lifetime, 0.32f);
                materials.Hot = Variant(runeSource, "Overworld_Amber", Rgb("D3A153"), lifetime, 0.22f);
            }
            return materials;
        }

        private static Material Variant(Material source, string name, Color color,
            DimensionBackdropLifetime lifetime, float emission = 0f)
        {
            Material material = new Material(source)
            {
                name = $"Backdrop_{name}"
            };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (emission > 0f)
            {
                material.EnableKeyword("_EMISSION");
                if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", color * emission);
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", Color.black);
            }
            lifetime.Own(material);
            return material;
        }

        private static void BuildOverworld(Builder b, BackdropMaterials m)
        {
            float phase = b.Range(0f, 360f);

            // Low-contrast skyline: broad, stepped ruins simplified by distance and fog.
            for (int i = 0; i < 10; i++)
            {
                Transform g = b.RingGroup($"FarRuin_{i}", phase + i * 36f + b.Range(-5f, 5f),
                    b.Range(56f, 68f), b.Range(-5f, 1f));
                float height = b.Range(5f, 12f);
                float width = b.Range(4f, 8f);
                b.Cube("Mass", g, new Vector3(0f, height * 0.5f, 0f),
                    new Vector3(width, height, b.Range(3f, 6f)), m.Far);
                b.Cube("Step", g, new Vector3(i % 2 == 0 ? width * 0.22f : -width * 0.28f, height + 0.8f, 0f),
                    new Vector3(width * 0.55f, 1.6f, 3.2f), m.Far);
            }

            // Mid-distance islands carry readable broken arches rather than noise.
            for (int i = 0; i < 6; i++)
            {
                Transform g = b.RingGroup($"RuinedIsland_{i}", phase + 17f + i * 60f + b.Range(-8f, 8f),
                    b.Range(32f, 42f), b.Range(-2f, 2f));
                b.Cube("Underside", g, new Vector3(0f, -1.1f, 0f), new Vector3(4.8f, 1.4f, 3.6f), m.Dark);
                b.Cube("Rock", g, new Vector3(0f, -0.35f, 0f), new Vector3(7.2f, 1.2f, 5.4f), m.Mid);
                b.Cube("UpperStep", g, new Vector3(0f, 0.35f, 0f), new Vector3(6.5f, 0.35f, 4.8f), m.Stone);
                b.Cube("RearCourse", g, new Vector3(0f, 0.72f, -1.35f), new Vector3(5.6f, 0.4f, 0.7f), m.Dark);

                float leftHeight = b.Range(3.2f, 5.8f);
                float rightHeight = leftHeight * b.Range(0.55f, 0.9f);
                b.Cube("LeftPier", g, new Vector3(-1.65f, 0.75f + leftHeight * 0.5f, 0f),
                    new Vector3(0.8f, leftHeight, 0.9f), m.Stone);
                b.Cube("RightPier", g, new Vector3(1.65f, 0.75f + rightHeight * 0.5f, 0f),
                    new Vector3(0.8f, rightHeight, 0.9f), m.Stone);
                b.Cube("BrokenLintel", g, new Vector3(-0.55f, 0.75f + leftHeight, 0f),
                    new Vector3(3.08f, 0.65f, 1.0f), m.Mid);
                b.Cube("LeftCap", g, new Vector3(-1.65f, 0.75f + leftHeight - 0.35f, 0f),
                    new Vector3(1.15f, 0.25f, 1.2f), m.Dark);
                b.Cube("RightCap", g, new Vector3(1.65f, 0.75f + rightHeight - 0.3f, 0f),
                    new Vector3(1.1f, 0.25f, 1.15f), m.Dark);
                b.Cube("FallenCourse", g, new Vector3(1.15f, 0.95f, 1.25f),
                    new Vector3(2.4f, 0.65f, 0.8f), m.Mid, Quaternion.Euler(0f, 18f, 0f));
                b.Cube("ColdCrystal", g, new Vector3(2.35f, 1.35f, -1.25f),
                    new Vector3(0.34f, 1.25f, 0.34f), m.Accent,
                    Quaternion.Euler(0f, 45f, i % 2 == 0 ? 10f : -10f), true, 0.11f, 7f);
            }

            // Two nearer gateways establish scale while remaining well outside the arena.
            for (int i = 0; i < 2; i++)
            {
                Transform g = b.RingGroup($"NearGateway_{i}", phase + 82f + i * 173f,
                    24f + i * 3f, -2.2f);
                b.Cube("Foundation", g, new Vector3(0f, 0f, 0f), new Vector3(7.2f, 1.1f, 4.2f), m.Dark);
                b.Cube("Left", g, new Vector3(-2f, 2.5f, 0f), new Vector3(1.15f, 5f, 1.3f), m.Mid);
                b.Cube("Right", g, new Vector3(2f, 1.85f, 0f), new Vector3(1.15f, 3.7f, 1.3f), m.Mid);
                b.Cube("Lintel", g, new Vector3(-0.55f, 5f, 0f), new Vector3(4.1f, 0.85f, 1.45f), m.Stone);
                b.Cube("AmberInlay", g, new Vector3(-2f, 2.8f, 0.68f),
                    new Vector3(0.22f, 0.85f, 0.08f), m.Hot, null, true, 0.035f, 0f);
            }
        }

        private static void BuildNether(Builder b, BackdropMaterials m)
        {
            float phase = b.Range(0f, 360f);

            for (int i = 0; i < 10; i++)
            {
                Transform g = b.RingGroup($"FarBasalt_{i}", phase + i * 36f + b.Range(-5f, 5f),
                    b.Range(55f, 68f), b.Range(-7f, -2f));
                float height = b.Range(8f, 17f);
                b.Cube("Mass", g, new Vector3(0f, height * 0.5f, 0f),
                    new Vector3(b.Range(4f, 7f), height, b.Range(3f, 6f)), m.Far);
                b.Cube("BasaltStep", g, new Vector3(i % 2 == 0 ? 2.1f : -2.1f, height * 0.7f, 0.4f),
                    new Vector3(2.4f, height * 0.65f, 3.1f), m.Far);
            }

            // Basalt organ-pipe clusters have a few restrained lava seams.
            for (int i = 0; i < 8; i++)
            {
                Transform g = b.RingGroup($"BasaltCluster_{i}", phase + 13f + i * 45f + b.Range(-7f, 7f),
                    b.Range(29f, 43f), b.Range(-5f, -1f));
                b.Cube("Foot", g, new Vector3(0f, 0f, 0f), new Vector3(7.4f, 1.4f, 5.6f), m.Dark);
                float tallest = 0f;
                for (int column = 0; column < 4; column++)
                {
                    float height = b.Range(4.5f, 11f);
                    tallest = Mathf.Max(tallest, height);
                    float x = column < 2 ? -2.1f : 1.8f;
                    float z = column % 2 == 0 ? -1.35f : 1.15f;
                    b.Cube($"Column_{column}", g, new Vector3(x, 0.7f + height * 0.5f, z),
                        new Vector3(column % 2 == 0 ? 1.45f : 1.1f, height, 1.35f),
                        column % 2 == 0 ? m.Mid : m.Stone);
                }
                b.Cube("LavaSeam", g, new Vector3(-1.34f, 0.9f + tallest * 0.34f, -1.34f),
                    new Vector3(0.12f, tallest * 0.62f, 0.32f), m.Accent);
            }

            // Sparse fortress silhouettes make architectural ensembles among the rock.
            for (int i = 0; i < 3; i++)
            {
                Transform g = b.RingGroup($"NetherFortress_{i}", phase + 48f + i * 119f,
                    37f + i * 4f, -2.5f + i);
                b.Cube("Foundation", g, new Vector3(0f, 0f, 0f), new Vector3(10f, 1.6f, 5.4f), m.Dark);
                b.Cube("LeftTower", g, new Vector3(-3.2f, 4f, 0f), new Vector3(2.1f, 8f, 2.4f), m.Mid);
                b.Cube("RightTower", g, new Vector3(3.2f, 3.1f, 0f), new Vector3(2.1f, 6.2f, 2.4f), m.Mid);
                b.Cube("Bridge", g, new Vector3(0f, 5.5f, 0f), new Vector3(5.2f, 1.1f, 1.6f), m.Stone);
                b.Cube("RearWall", g, new Vector3(0f, 2.1f, -1.5f), new Vector3(7.4f, 3.8f, 0.75f), m.Dark);
                b.Cube("LavaWindow", g, new Vector3(-3.2f, 4.3f, 1.23f),
                    new Vector3(0.45f, 1.4f, 0.08f), m.Hot);
            }

            // Mesh embers, not particle systems; all remain far from the combat focus.
            for (int i = 0; i < 6; i++)
            {
                Transform g = b.RingGroup($"DistantEmber_{i}", phase + 31f + i * 59f,
                    b.Range(31f, 48f), b.Range(3f, 10f));
                b.Cube("Ember", g, Vector3.zero, new Vector3(0.22f, 0.38f, 0.22f), m.Hot,
                    Quaternion.Euler(0f, 45f, 12f), true, 0.16f, 9f, true);
            }

            for (int i = 0; i < 2; i++)
            {
                Transform g = b.RingGroup($"NearLavaFall_{i}", phase + 96f + i * 167f,
                    25f + i * 3f, -3f);
                b.Cube("BasaltFace", g, new Vector3(0f, 3.2f, 0f), new Vector3(5.8f, 7.8f, 3.2f), m.Dark);
                b.Cube("LavaFall", g, new Vector3(0.8f, 2.7f, 1.63f),
                    new Vector3(0.7f, 6.2f, 0.08f), m.Accent, null, true, 0.025f, 0f, true);
            }
        }

        private static void BuildEnd(Builder b, BackdropMaterials m)
        {
            float phase = b.Range(0f, 360f);

            for (int i = 0; i < 10; i++)
            {
                Transform g = b.RingGroup($"FarVoidIsland_{i}", phase + i * 36f + b.Range(-6f, 6f),
                    b.Range(56f, 70f), b.Range(-1f, 8f));
                float height = b.Range(2.5f, 6f);
                b.Cube("Mass", g, new Vector3(0f, 0f, 0f),
                    new Vector3(b.Range(4f, 8f), height, b.Range(3f, 6f)), m.Far);
                b.Cube("Needle", g, new Vector3(i % 2 == 0 ? 1.4f : -1.4f, height * 0.75f, 0f),
                    new Vector3(1.1f, height * 1.5f, 1.2f), m.Far);
            }

            // Suspended islands leave large empty gaps; only selected crystals move.
            for (int i = 0; i < 7; i++)
            {
                Transform g = b.RingGroup($"CrystalIsland_{i}", phase + 15f + i * 51.4f + b.Range(-7f, 7f),
                    b.Range(31f, 45f), b.Range(0f, 8f));
                b.Cube("Underside", g, new Vector3(0f, -1.2f, 0f), new Vector3(3.8f, 2.1f, 3.4f), m.Dark);
                b.Cube("Rock", g, new Vector3(0f, -0.25f, 0f), new Vector3(6.4f, 1.1f, 5.1f), m.Mid);
                b.Cube("PaleCap", g, new Vector3(0f, 0.4f, 0f), new Vector3(5.8f, 0.3f, 4.5f), m.Stone);
                for (int crystal = 0; crystal < 3; crystal++)
                {
                    float height = b.Range(1.5f, 4.2f);
                    b.Cube($"Crystal_{crystal}", g,
                        new Vector3(-1.7f + crystal * 1.65f, 0.55f + height * 0.5f, crystal == 1 ? -0.8f : 0.5f),
                        new Vector3(0.55f - crystal * 0.07f, height, 0.55f - crystal * 0.07f),
                        crystal == 1 ? m.Hot : m.Accent,
                        Quaternion.Euler(crystal * 7f, 45f + crystal * 20f, (crystal - 1) * 11f),
                        crystal == 1, 0.12f, 6f);
                }
            }

            for (int i = 0; i < 4; i++)
            {
                Transform g = b.RingGroup($"EndMonoliths_{i}", phase + 44f + i * 91f,
                    39f + i * 3f, 2f + i * 1.5f);
                b.Cube("Base", g, new Vector3(0f, 0f, 0f), new Vector3(7.2f, 1.1f, 4.5f), m.Dark);
                b.Cube("Left", g, new Vector3(-2f, 3.3f, 0f), new Vector3(1.1f, 6.6f, 1.25f), m.Stone);
                b.Cube("Right", g, new Vector3(2f, 2.5f, 0f), new Vector3(1.1f, 5f, 1.25f), m.Mid);
                b.Cube("Crown", g, new Vector3(-0.6f, 6.4f, 0f), new Vector3(4.1f, 0.75f, 1.4f), m.Dark);
                b.Cube("Rune", g, new Vector3(-2f, 3.6f, 0.66f),
                    new Vector3(0.2f, 1.2f, 0.08f), m.Hot);
            }

            for (int i = 0; i < 8; i++)
            {
                Transform g = b.RingGroup($"DriftingShard_{i}", phase + 24f + i * 45f,
                    b.Range(34f, 55f), b.Range(4f, 15f));
                b.Cube("Shard", g, Vector3.zero,
                    new Vector3(0.32f, b.Range(0.8f, 1.6f), 0.32f), m.Accent,
                    Quaternion.Euler(12f, i * 31f, i % 2 == 0 ? 14f : -14f), true, 0.18f, 8f);
            }

            for (int i = 0; i < 2; i++)
            {
                Transform g = b.RingGroup($"NearVoidShards_{i}", phase + 103f + i * 161f,
                    25f + i * 3f, 2.5f + i * 2f);
                b.Cube("Rock", g, new Vector3(0f, 0f, 0f), new Vector3(4.6f, 1.2f, 3.4f), m.Dark);
                b.Cube("TallCrystal", g, new Vector3(-0.7f, 2.3f, 0f),
                    new Vector3(0.75f, 4.6f, 0.75f), m.Accent, Quaternion.Euler(8f, 45f, -9f));
                b.Cube("SmallCrystal", g, new Vector3(1.1f, 1.45f, 0.5f),
                    new Vector3(0.42f, 2.6f, 0.42f), m.Hot,
                    Quaternion.Euler(-8f, 25f, 12f), true, 0.1f, 5f);
            }
        }

        private static Color Rgb(string hex)
        {
            return ColorUtility.TryParseHtmlString("#" + hex, out Color color) ? color : Color.magenta;
        }

        private sealed class BackdropMaterials
        {
            public Material Stone;
            public Material Dark;
            public Material Mid;
            public Material Far;
            public Material Accent;
            public Material Hot;
        }

        private sealed class Builder
        {
            private readonly Transform root;
            private readonly System.Random random;
            private int rendererCount;

            public Builder(Transform root, System.Random random)
            {
                this.root = root;
                this.random = random;
            }

            public float Range(float minimum, float maximum)
            {
                return minimum + (float)random.NextDouble() * (maximum - minimum);
            }

            public Transform RingGroup(string name, float angleDegrees, float radius, float height)
            {
                GameObject group = new GameObject(name);
                group.transform.SetParent(root, false);
                float angle = angleDegrees * Mathf.Deg2Rad;
                group.transform.localPosition = new Vector3(Mathf.Sin(angle) * radius, height, Mathf.Cos(angle) * radius);
                group.transform.localRotation = Quaternion.Euler(0f, angleDegrees + 180f, 0f);
                return group.transform;
            }

            public GameObject Cube(string name, Transform parent, Vector3 position, Vector3 scale,
                Material material, Quaternion? rotation = null, bool ambient = false,
                float bob = 0.06f, float spin = 0f, bool flicker = false)
            {
                if (rendererCount >= MaxRenderers) return null;

                GameObject cube = new GameObject(name);
                cube.transform.SetParent(parent, false);
                cube.transform.localPosition = position;
                cube.transform.localScale = scale;
                if (rotation.HasValue) cube.transform.localRotation = rotation.Value;
                cube.AddComponent<MeshFilter>().sharedMesh = VoxelGeometry.ScaledCube(scale);

                MeshRenderer renderer = cube.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                rendererCount++;

                // RiftRunController excludes every AmbientVoxel from static batching.
                if (ambient) cube.AddComponent<AmbientVoxel>().Configure(bob, spin, flicker);
                return cube;
            }
        }
    }

    /// <summary>Owns only the cloned materials, never the source assets passed to Build.</summary>
    internal sealed class DimensionBackdropLifetime : MonoBehaviour
    {
        private readonly List<Material> ownedMaterials = new List<Material>();

        public void Own(Material material)
        {
            ownedMaterials.Add(material);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < ownedMaterials.Count; i++)
            {
                Material material = ownedMaterials[i];
                if (material == null) continue;
                if (Application.isPlaying) Destroy(material);
                else DestroyImmediate(material);
            }
            ownedMaterials.Clear();
        }
    }
}
