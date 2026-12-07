using UnityEngine;

namespace CubeRift
{
    public enum ArenaTemplateKind
    {
        Citadel,
        Crossroads,
        RingCourt
    }

    /// <summary>
    /// Additional arena architecture. The existing Citadel columns remain in RiftRunController;
    /// these layouts only add local geometry and never alter combat, hazards, or navigation systems.
    /// </summary>
    public static class ArenaTemplateBuilder
    {
        public static ArenaTemplateKind Select(int roomSeed)
        {
            // Unsigned conversion avoids Math.Abs(int.MinValue) and gives all three templates
            // an equal share of the integer seed space (apart from the unavoidable one-seed remainder).
            return (ArenaTemplateKind)(unchecked((uint)roomSeed) % 3u);
        }

        public static string Name(ArenaTemplateKind kind)
        {
            switch (kind)
            {
                case ArenaTemplateKind.Citadel: return "CITADEL";
                case ArenaTemplateKind.Crossroads: return "CROSSROADS";
                case ArenaTemplateKind.RingCourt: return "RING_COURT";
                default: throw new System.ArgumentOutOfRangeException("kind", kind, "Unknown arena template.");
            }
        }

        public static void Build(ArenaTemplateKind kind, Transform parent, Material stone, Material stoneDark, Material rune, Material crystal)
        {
            switch (kind)
            {
                case ArenaTemplateKind.Citadel:
                    return;
                case ArenaTemplateKind.Crossroads:
                    BuildCrossroads(parent, stone, stoneDark, rune, crystal);
                    return;
                case ArenaTemplateKind.RingCourt:
                    BuildRingCourt(parent, stone, stoneDark, rune, crystal);
                    return;
                default:
                    throw new System.ArgumentOutOfRangeException("kind", kind, "Unknown arena template.");
            }
        }

        private static void BuildCrossroads(Transform parent, Material stone, Material stoneDark, Material rune, Material crystal)
        {
            // Four compact covers leave the x = -2.4..2.4 route completely open.
            // Their footprints also remain more than 1.7 m from every enemy spawn.
            Vector2[] covers =
            {
                new Vector2(-6f, -4.4f), new Vector2(6f, -4.4f),
                new Vector2(-6f, 3.7f), new Vector2(6f, 3.7f)
            };

            for (int i = 0; i < covers.Length; i++)
            {
                Vector2 point = covers[i];
                Vector3 position = new Vector3(point.x, 0f, point.y);
                float facing = point.y > 0f ? -1f : 1f;

                MakeCube($"CrossroadsBase_{i}", parent, position + new Vector3(0f, 0.09f, 0f),
                    new Vector3(2.2f, 0.18f, 1.4f), stoneDark, false);
                MakeCube($"CrossroadsCover_{i}", parent, position + new Vector3(0f, 0.77f, 0f),
                    new Vector3(2.2f, 1.32f, 1.4f), stone, true);
                MakeCube($"CrossroadsCap_{i}", parent, position + new Vector3(0f, 1.49f, 0f),
                    new Vector3(2.2f, 0.16f, 1.4f), stoneDark, false);
                MakeCube($"CrossroadsRune_{i}", parent, position + new Vector3(0f, 0.88f, facing * 0.715f),
                    new Vector3(0.68f, 0.44f, 0.035f), rune, false);
                MakeCube($"CrossroadsTopInlay_{i}", parent, position + new Vector3(0f, 1.585f, 0f),
                    new Vector3(1.25f, 0.025f, 0.12f), rune, false);

                GameObject shard = MakeCube($"CrossroadsCrystal_{i}", parent, position + new Vector3(0f, 1.98f, 0f),
                    new Vector3(0.36f, 0.78f, 0.36f), crystal, false);
                shard.transform.localRotation = Quaternion.Euler(0f, 45f, 10f);
                GameObject smallShard = MakeCube($"CrossroadsCrystalSmall_{i}", parent,
                    position + new Vector3(i % 2 == 0 ? -0.58f : 0.58f, 1.79f, 0.18f),
                    new Vector3(0.22f, 0.48f, 0.22f), crystal, false);
                smallShard.transform.localRotation = Quaternion.Euler(8f, 20f, -14f);
            }

            // Flush, non-colliding markings make a cross with diagonal quadrant branches.
            MakeCube("CrossroadsGuideNS", parent, new Vector3(0f, 0.082f, 0f),
                new Vector3(0.12f, 0.025f, 17f), rune, false);
            MakeCube("CrossroadsGuideEW", parent, new Vector3(0f, 0.084f, 0f),
                new Vector3(17f, 0.025f, 0.12f), rune, false);
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -3.2f : 3.2f;
                float z = i < 2 ? -3.2f : 3.2f;
                GameObject guide = MakeCube($"CrossroadsDiagonal_{i}", parent, new Vector3(x, 0.086f, z),
                    new Vector3(0.1f, 0.025f, 2.6f), rune, false);
                guide.transform.localRotation = Quaternion.Euler(0f, x * z > 0f ? 45f : -45f, 0f);
            }
        }

        private static void BuildRingCourt(Transform parent, Material stone, Material stoneDark, Material rune, Material crystal)
        {
            // An orthogonal broken ring: two segments per side, with wide cardinal entrances.
            // South/north inner edges leave the central x corridor untouched; east/west gaps
            // preserve the other two entrances. All low segments can simply be walked around.
            int index = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int lane = -1; lane <= 1; lane += 2)
                {
                    Vector3 horizontal = new Vector3(lane * 4.2f, 0f, side * 4.7f);
                    BuildRingSegment(parent, index++, horizontal, new Vector3(2f, 0.62f, 0.7f), stone, stoneDark, rune);

                    Vector3 vertical = new Vector3(side * 5.8f, 0f, lane * 3.8f);
                    BuildRingSegment(parent, index++, vertical, new Vector3(0.7f, 0.62f, 1.8f), stone, stoneDark, rune);
                }
            }

            // Four small crystals punctuate the ring without adding collision to spawn areas.
            index = 0;
            for (int side = -1; side <= 1; side += 2)
            for (int lane = -1; lane <= 1; lane += 2)
            {
                GameObject shard = MakeCube($"RingCourtCrystal_{index++}", parent,
                    new Vector3(lane * 4.2f, 1.18f, side * 4.7f),
                    new Vector3(0.28f, 0.64f, 0.28f), crystal, false);
                shard.transform.localRotation = Quaternion.Euler(0f, 45f, side * lane * 9f);
            }

            // Radial floor inlays point through all four entrances; none has a collider.
            for (int side = -1; side <= 1; side += 2)
            {
                MakeCube($"RingCourtInnerNS_{side}", parent, new Vector3(0f, 0.082f, side * 2.25f),
                    new Vector3(0.11f, 0.025f, 2.6f), rune, false);
                MakeCube($"RingCourtOuterNS_{side}", parent, new Vector3(0f, 0.084f, side * 7.6f),
                    new Vector3(0.11f, 0.025f, 3f), rune, false);
                MakeCube($"RingCourtInnerEW_{side}", parent, new Vector3(side * 2.6f, 0.086f, 0f),
                    new Vector3(3f, 0.025f, 0.11f), rune, false);
                MakeCube($"RingCourtOuterEW_{side}", parent, new Vector3(side * 8.2f, 0.088f, 0f),
                    new Vector3(3f, 0.025f, 0.11f), rune, false);
            }

            BuildOuterColumn(parent, new Vector3(-10.4f, 0f, -8.6f), 0, stone, stoneDark, crystal);
            BuildOuterColumn(parent, new Vector3(10.4f, 0f, -8.6f), 1, stone, stoneDark, crystal);
            BuildOuterColumn(parent, new Vector3(-10.4f, 0f, 8.6f), 2, stone, stoneDark, crystal);
            BuildOuterColumn(parent, new Vector3(10.4f, 0f, 8.6f), 3, stone, stoneDark, crystal);
        }

        private static void BuildRingSegment(Transform parent, int index, Vector3 position, Vector3 bodyScale,
            Material stone, Material stoneDark, Material rune)
        {
            MakeCube($"RingSegmentBase_{index}", parent, position + new Vector3(0f, 0.08f, 0f),
                new Vector3(bodyScale.x, 0.16f, bodyScale.z), stoneDark, false);
            MakeCube($"RingSegment_{index}", parent, position + new Vector3(0f, 0.39f, 0f),
                bodyScale, stone, true);
            MakeCube($"RingSegmentCap_{index}", parent, position + new Vector3(0f, 0.75f, 0f),
                new Vector3(bodyScale.x, 0.12f, bodyScale.z), stoneDark, false);
            MakeCube($"RingSegmentInlay_{index}", parent, position + new Vector3(0f, 0.822f, 0f),
                bodyScale.x > bodyScale.z
                    ? new Vector3(bodyScale.x * 0.65f, 0.025f, 0.1f)
                    : new Vector3(0.1f, 0.025f, bodyScale.z * 0.65f), rune, false);
        }

        private static void BuildOuterColumn(Transform parent, Vector3 position, int index,
            Material stone, Material stoneDark, Material crystal)
        {
            MakeCube($"RingColumnBase_{index}", parent, position + new Vector3(0f, 0.18f, 0f),
                new Vector3(1.4f, 0.36f, 1.4f), stoneDark, true);
            MakeCube($"RingColumnFoot_{index}", parent, position + new Vector3(0f, 0.47f, 0f),
                new Vector3(1.1f, 0.22f, 1.1f), stone, true);
            MakeCube($"RingColumn_{index}", parent, position + new Vector3(0f, 1.65f, 0f),
                new Vector3(0.68f, 2.2f, 0.68f), stone, true);
            MakeCube($"RingColumnBandLow_{index}", parent, position + new Vector3(0f, 1.15f, 0f),
                new Vector3(0.82f, 0.12f, 0.82f), stoneDark, false);
            MakeCube($"RingColumnBandHigh_{index}", parent, position + new Vector3(0f, 2.15f, 0f),
                new Vector3(0.82f, 0.12f, 0.82f), stoneDark, false);
            MakeCube($"RingColumnCap_{index}", parent, position + new Vector3(0f, 2.86f, 0f),
                new Vector3(1.2f, 0.3f, 1.2f), stoneDark, true);
            GameObject shard = MakeCube($"RingColumnCrystal_{index}", parent, position + new Vector3(0f, 3.45f, 0f),
                new Vector3(0.42f, 0.9f, 0.42f), crystal, false);
            shard.transform.localRotation = Quaternion.Euler(0f, 45f, index % 2 == 0 ? 10f : -10f);
        }

        private static GameObject MakeCube(string name, Transform parent, Vector3 position, Vector3 scale,
            Material material, bool collider)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = VoxelGeometry.ScaledCube(scale);
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (collider) go.AddComponent<BoxCollider>();
            return go;
        }
    }
}
