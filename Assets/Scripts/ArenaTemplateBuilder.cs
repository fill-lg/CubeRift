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
    /// Builds the arena floor, walls and cover. The caller owns all materials and
    /// provides the seeded random stream used later for rubble and enemy spawns.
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

        internal static void BuildFloor(Transform currentRoom, System.Random random,
            Material floorA, Material floorB, Material floorEdge, Material floorCenter, Material inlay)
        {
            int runeAxis = random.Next(0, 2);
            int runeOffset = random.Next(2, 5);
            for (int x = -6; x <= 6; x++)
            for (int z = -6; z <= 6; z++)
            {
                bool isRune = runeAxis == 0
                    ? (Mathf.Abs(x) == runeOffset && Mathf.Abs(z) <= 3) || (Mathf.Abs(z) == runeOffset && Mathf.Abs(x) <= 3)
                    : Mathf.Abs(x + z) == runeOffset || Mathf.Abs(x - z) == runeOffset;
                Vector3 position = new Vector3(x * 2f, 0.015f + ((x + z) % 2 == 0 ? 0.005f : 0f), z * 2f);
                int ring = Mathf.Max(Mathf.Abs(x),Mathf.Abs(z));
                Material tile = ring >= 5 ? floorEdge : isRune ? floorB :
                    ring <= 2 || (x + z) % 3 == 0 ? floorCenter : floorA;
                MakeCube($"Tile_{x}_{z}", currentRoom, position, new Vector3(1.956f, .035f, 1.956f), tile, false);
                if (isRune)
                {
                    MakeCube($"TileInlayX_{x}_{z}", currentRoom, position + new Vector3(0f, 0.042f, 0f),
                        new Vector3(0.66f, 0.018f, 0.055f), inlay, false);
                    MakeCube($"TileInlayZ_{x}_{z}", currentRoom, position + new Vector3(0f, 0.044f, 0f),
                        new Vector3(0.055f, 0.018f, 0.66f), inlay, false);
                }
            }

            for (int i = 0; i < 24; i++)
            {
                float angle = i * Mathf.PI * 2f / 24f;
                GameObject mark = MakeCube($"ArenaRune_{i}", currentRoom,
                    new Vector3(Mathf.Cos(angle) * 4.25f, 0.065f, Mathf.Sin(angle) * 4.25f),
                    new Vector3(0.075f, 0.025f, 0.48f), inlay, false);
                mark.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
            }
        }

        internal static void BuildWallsAndCover(ArenaTemplateKind kind, Transform currentRoom,
            System.Random random, Material stone, Material stoneDark, Material rune, Material crystal)
        {
            MakeCube("Wall_N_L", currentRoom, new Vector3(-7.95f, 1.6f, -13f), new Vector3(11.1f, 3.2f, 1f), stone, true);
            MakeCube("Wall_N_R", currentRoom, new Vector3(7.95f, 1.6f, -13f), new Vector3(11.1f, 3.2f, 1f), stone, true);
            MakeCube("Wall_S", currentRoom, new Vector3(0f, 0.55f, 13f), new Vector3(27f, 1.1f, 1f), stone, true);
            MakeCube("Wall_W", currentRoom, new Vector3(-13f, 0.85f, 0f), new Vector3(1f, 1.7f, 27f), stone, true);
            MakeCube("Wall_E", currentRoom, new Vector3(13f, 0.85f, 0f), new Vector3(1f, 1.7f, 27f), stone, true);
            BuildArchitecturalTrim(currentRoom, stone, stoneDark, rune);
            for (int i = -6; i <= 6; i++)
            {
                if (Mathf.Abs(i) < 2) continue;
                MakeCube($"NorthCap_{i}", currentRoom, new Vector3(i * 2f, 3.31f + (i % 2 == 0 ? .08f : 0f), -12.95f),
                    new Vector3(1.75f, 0.45f, 1.15f), i % 2 == 0 ? stoneDark : stone, false);
            }
            for (int side = -1; side <= 1; side += 2)
            for (int i = -5; i <= 5; i++)
                MakeCube($"SideCap_{side}_{i}", currentRoom, new Vector3(side * 12.95f, 1.85f, i * 2.2f),
                    new Vector3(1.15f, 0.35f, 1.8f), stoneDark, false);

            Vector3[][] layouts =
            {
                new[] { new Vector3(-10f, 0f, -9f), new Vector3(10f, 0f, -9f), new Vector3(-10f, 0f, 8f), new Vector3(10f, 0f, 8f) },
                new[] { new Vector3(-8f, 0f, -7f), new Vector3(8f, 0f, -7f), new Vector3(-10f, 0f, 5f), new Vector3(10f, 0f, 5f), new Vector3(-6f, 0f, 1f), new Vector3(6f, 0f, 1f) },
                new[] { new Vector3(-10f, 0f, -4f), new Vector3(10f, 0f, -4f), new Vector3(-7f, 0f, 8f), new Vector3(7f, 0f, 8f), new Vector3(-6f, 0f, -9f), new Vector3(6f, 0f, -9f) }
            };
            if (kind == ArenaTemplateKind.Citadel)
            {
                Vector3[] columns = layouts[random.Next(layouts.Length)];
                for (int i = 0; i < columns.Length; i++) BuildColumn(currentRoom, columns[i], i, stone, stoneDark, crystal);
            }
            else Build(kind, currentRoom, stone, stoneDark, rune, crystal);

            for (int i = 0; i < 12; i++)
            {
                float x = -11f + i * 2f;
                if (Mathf.Abs(x) < 2.5f) continue;
                float height = .54f + (i%3)*.33f;
                MakeCube($"BrokenWall_{i}", currentRoom, new Vector3(x,3.14f+height*.5f,-12.49f),
                    new Vector3(1.3f,height,.63f), stone, false);
            }
        }

        private static void BuildArchitecturalTrim(Transform parent, Material stone, Material dark, Material rune)
        {
            for (int x = -12; x <= 12; x += 4)
            {
                if (Mathf.Abs(x) < 3) continue;
                MakeCube($"NorthButtress_{x}", parent, new Vector3(x, 1.45f, -12.35f), new Vector3(0.52f, 2.9f, 0.62f), dark, false);
                MakeCube($"NorthButtressFoot_{x}", parent, new Vector3(x, 0.18f, -12.08f), new Vector3(0.92f, 0.36f, 1.08f), stone, false);
                MakeCube($"NorthButtressCap_{x}", parent, new Vector3(x, 2.95f, -12.08f), new Vector3(0.86f, 0.22f, 1.02f), stone, false);
            }
            for (int wing=-1; wing<=1; wing+=2)
                MakeCube("NorthWallBand", parent, new Vector3(7.7f*wing,2.72f,-12.43f),
                    new Vector3(10.6f,.16f,.18f),dark,false);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int z = -9; z <= 9; z += 6)
                {
                    MakeCube($"SidePilaster_{side}_{z}", parent, new Vector3(side * 12.35f, 0.78f, z), new Vector3(0.58f, 1.56f, 0.64f), dark, false);
                    MakeCube($"SidePilasterCap_{side}_{z}", parent, new Vector3(side * 12.12f, 1.55f, z), new Vector3(1.02f, 0.18f, 0.94f), stone, false);
                }
                MakeCube($"ExitRune_{side}", parent, new Vector3(side * 2.12f, 2.15f, -11.88f), new Vector3(0.18f, 0.64f, 0.06f), rune, false);
            }
        }

        private static void BuildColumn(Transform parent, Vector3 position, int index, Material stone, Material stoneDark, Material crystal)
        {
            MakeCube($"ColumnBase_{index}", parent, position + new Vector3(0f, 0.22f, 0f), new Vector3(1.75f, 0.44f, 1.75f), stoneDark, true);
            MakeCube($"ColumnFoot_{index}", parent, position + new Vector3(0f, 0.55f, 0f), new Vector3(1.35f, 0.28f, 1.35f), stone, true);
            MakeCube($"Column_{index}", parent, position + new Vector3(0f, 1.85f, 0f), new Vector3(0.85f, 2.55f, 0.85f), stone, true);
            for (int edge = -1; edge <= 1; edge += 2)
                MakeCube($"ColumnEdge_{index}_{edge}", parent, position + new Vector3(edge * 0.39f, 1.85f, 0.43f),
                    new Vector3(0.1f, 2.2f, 0.1f), stoneDark, false);
            MakeCube($"ColumnRune_{index}", parent, position + new Vector3(0f, 2.05f, 0.46f),
                new Vector3(0.18f, 0.48f, 0.055f), crystal, false);
            for (int band = 0; band < 3; band++)
                MakeCube($"ColumnBand_{index}_{band}", parent, position + new Vector3(0f, 1.05f + band * 0.8f, 0f),
                    new Vector3(1.02f, 0.13f, 1.02f), stoneDark, false);
            MakeCube($"ColumnCap_{index}", parent, position + new Vector3(0f, 3.2f, 0f), new Vector3(1.45f, 0.35f, 1.45f), stoneDark, true);
            GameObject shard = MakeCube($"Crystal_{index}", parent, position + new Vector3(0f, 3.95f, 0f), new Vector3(0.58f, 1.15f, 0.58f), crystal, false);
            shard.transform.localRotation = Quaternion.Euler(0f, 45f, 12f);
            shard.AddComponent<AmbientVoxel>().Configure(0.09f, 20f, false);
            GameObject shardSmall = MakeCube($"CrystalSmall_{index}", parent, position + new Vector3(0.55f, 3.55f, 0.2f), new Vector3(0.28f, 0.7f, 0.28f), crystal, false);
            shardSmall.transform.localRotation = Quaternion.Euler(8f, 20f, -20f);
        }

        internal static void BuildRubble(Transform currentRoom, System.Random random, Material stone, Material dark)
        {
            for (int i = 0; i < 24; i++)
            {
                float x = (float)(random.NextDouble() * 24.0 - 12.0);
                float z = (float)(random.NextDouble() * 24.0 - 12.0);
                if (Mathf.Abs(x) < 8.5f && Mathf.Abs(z) < 8.5f)
                {
                    if (random.Next(0, 2) == 0) x = Mathf.Sign(x == 0f ? 1f : x) * 10.5f;
                    else z = Mathf.Sign(z == 0f ? 1f : z) * 10.5f;
                }
                GameObject rubble = MakeCube($"Rubble_{i}", currentRoom, new Vector3(x, 0.12f, z),
                    new Vector3(0.3f + (float)random.NextDouble() * 0.65f, 0.2f + (float)random.NextDouble() * 0.35f,
                        0.35f + (float)random.NextDouble() * 0.7f), i % 3 == 0 ? dark : stone, false);
                rubble.transform.localRotation = Quaternion.Euler(0f, random.Next(0, 180), (float)random.NextDouble() * 18f);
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

        internal static GameObject MakeCube(string name, Transform parent, Vector3 position, Vector3 scale,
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
