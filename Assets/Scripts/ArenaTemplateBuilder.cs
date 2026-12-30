using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace CubeRift
{
    public enum ArenaTemplateKind
    {
        Citadel,
        Crossroads,
        RingCourt,
        SplitGallery
    }

    /// <summary>
    /// Builds the arena floor, walls and cover. The caller owns all materials and
    /// provides the scenery seed. Only older checkpoints share it with enemy spawns.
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
                case ArenaTemplateKind.SplitGallery: return "SPLIT_GALLERY";
                default: throw new System.ArgumentOutOfRangeException("kind", kind, "Unknown arena template.");
            }
        }

        internal static void BuildFloor(Transform currentRoom, ArenaLayout layout, int runeAxis, int runeOffset,
            Material floorA, Material floorB, Material floorEdge, Material floorCenter, Material inlay, Material moss = null)
        {
            int end = 6 + layout.Extension / 2;
            for (int x = -end; x <= end; x++)
            for (int z = -6; z <= 6; z++)
            {
                bool isRune = runeAxis == 0
                    ? (Mathf.Abs(x) == runeOffset && Mathf.Abs(z) <= 3) || (Mathf.Abs(z) == runeOffset && Mathf.Abs(x) <= 3)
                    : Mathf.Abs(x + z) == runeOffset || Mathf.Abs(x - z) == runeOffset;
                Vector3 position = new Vector3(x * 2f, 0.015f + ((x + z) % 2 == 0 ? 0.005f : 0f), z * 2f);
                int ring = Mathf.Max(Mathf.Abs(x),Mathf.Abs(z));
                Material tile = ring >= 5 ? floorEdge : isRune ? floorB :
                    ring <= 2 || (x + z) % 3 == 0 ? floorCenter : floorA;
                // A local coordinate hash varies the joints without advancing the encounter RNG.
                uint joint = unchecked((uint)(x*73856093 ^ z*19349663));
                bool chipped = moss != null && ring >= 3 && joint%11 == 3;
                if (chipped)
                {
                    // Preserve the level top face and cut one step out of a corner.
                    float side = (x+z)%2==0 ? 1f : -1f;
                    MakeCube($"Tile_{x}_{z}", currentRoom, position + Vector3.left*(side*.15f),
                        new Vector3(1.656f,.035f,1.956f), tile, false);
                    MakeCube("TileLip", currentRoom, position + new Vector3(side*.828f,0,-.17f),
                        new Vector3(.3f,.035f,1.616f), tile, false);
                    float width = .29f+.07f*Mathf.Abs(z%4);
                    MakeCube("MossSeam",currentRoom,position + new Vector3(.88f*side,.012f,.88f),
                        new Vector3(width,.042f,.42f),moss,false).transform.localRotation = Quaternion.Euler(0,x*31,0);
                    if (z%3 != 0)
                        MakeCube("StoneChip",currentRoom,position + new Vector3(.79f*side,.065f,.8f),
                            new Vector3(.13f,.073f,.18f),floorEdge,false).transform.localRotation = Quaternion.Euler(0,19*x,7);
                }
                else MakeCube($"Tile_{x}_{z}", currentRoom, position, new Vector3(1.956f, .035f, 1.956f), tile, false);
                if (isRune && (moss == null || (ring >= 5 && (x+z)%3==0)))
                {
                    MakeCube($"TileInlayX_{x}_{z}", currentRoom, position + new Vector3(0f, 0.042f, 0f),
                        new Vector3(0.66f, 0.018f, 0.055f), inlay, false);
                    MakeCube($"TileInlayZ_{x}_{z}", currentRoom, position + new Vector3(0f, 0.044f, 0f),
                        new Vector3(0.055f, 0.018f, 0.66f), inlay, false);
                }
            }

            if (moss != null) return;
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
            ArenaLayout layout, Material stone, Material stoneDark, Material rune, Material crystal)
        {
            int extra = layout.Extension;
            float wing = 7.95f + extra*.5f;
            Vector3 northSize = new Vector3(11.1f+extra, 3.2f, 1f);
            MakeCube("Wall_N_L", currentRoom, new Vector3(-wing, 1.6f, -13f), northSize, stone, true);
            MakeCube("Wall_N_R", currentRoom, new Vector3(wing, 1.6f, -13f), northSize, stone, true);
            MakeCube("Wall_S", currentRoom, new Vector3(0f, .55f, 13f), new Vector3(layout.Width+2, 1.1f, 1f), stone, true);
            // Recess the side-wall ends at the north/south joints, retaining the original collision span.
            const float length = 26.84f;
            for (int s = -1; s <= 1; s += 2)
            {
                var wall = MakeCube(s < 0 ? "Wall_W" : "Wall_E", currentRoom, new Vector3(s*(13f+extra), .85f, 0f),
                    new Vector3(1f, 1.7f, length), stone, true);
                wall.GetComponent<BoxCollider>().size = new Vector3(1f, 1f, 27f/length);
            }
            BuildArchitecturalTrim(currentRoom, stone, stoneDark, rune, extra);
            int end = 6 + extra/2;
            for (int i = -end; i <= end; i++)
            {
                if (Mathf.Abs(i) < 2 || i == -5 || i == 4) continue;
                MakeCube($"NorthCap_{i}", currentRoom, new Vector3(i * 2f, 3.31f + (i % 2 == 0 ? .08f : 0f), -12.95f),
                    new Vector3(1.75f, 0.45f, 1.15f), i % 2 == 0 ? stoneDark : stone, false);
            }
            for (int side = -1; side <= 1; side += 2)
            for (int i = -5; i <= 5; i++)
                MakeCube($"SideCap_{side}_{i}", currentRoom, new Vector3(side * (12.95f+extra), 1.85f, i * 2.2f),
                    new Vector3(1.15f, 0.35f, 1.8f), stoneDark, false);

            BuildCover(kind, layout, currentRoom, stone, stoneDark, rune, crystal);

            for (int i = -extra/2; i < 12 + extra/2; i++)
            {
                float x = -11f + i * 2f;
                if (Mathf.Abs(x) < 2.5f) continue;
                float height = i==1 || i==10 ? .17f : .54f + Mathf.Abs(i%3)*.33f;
                MakeCube($"BrokenWall_{i}", currentRoom, new Vector3(x,3.14f+height*.5f,-12.49f),
                    new Vector3(1.3f,height,.63f), stone, false);
            }
        }

        private static void BuildArchitecturalTrim(Transform parent, Material stone, Material dark, Material rune, int extra)
        {
            int lastButtress = 4 * ((12 + extra) / 4);
            for (int x = -lastButtress; x <= lastButtress; x += 4)
            {
                if (Mathf.Abs(x) < 3) continue;
                MakeCube($"NorthButtress_{x}", parent, new Vector3(x, 1.45f, -12.35f), new Vector3(0.52f, 2.9f, 0.62f), dark, true);
                LowCover($"NorthButtressFoot_{x}", parent, new Vector3(x, 0.18f, -12.08f), new Vector3(0.92f, 0.36f, 1.08f), stone, .5f);
                MakeCube($"NorthButtressCap_{x}", parent, new Vector3(x, 2.95f, -12.08f), new Vector3(0.86f, 0.22f, 1.02f), stone, false);
            }
            for (int wing=-1; wing<=1; wing+=2)
                MakeCube("NorthWallBand", parent, new Vector3((7.7f+extra*.5f)*wing,2.72f,-12.43f),
                    new Vector3(10.6f+extra,.16f,.18f),dark,false);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int z = -9; z <= 9; z += 6)
                {
                    MakeCube($"SidePilaster_{side}_{z}", parent, new Vector3(side * (12.35f+extra), 0.78f, z), new Vector3(0.58f, 1.56f, 0.64f), dark, true);
                    MakeCube($"SidePilasterCap_{side}_{z}", parent, new Vector3(side * (12.12f+extra), 1.55f, z), new Vector3(1.02f, 0.18f, 0.94f), stone, true);
                }
                MakeCube($"ExitRune_{side}", parent, new Vector3(side * 2.12f, 2.15f, -11.88f), new Vector3(0.18f, 0.64f, 0.06f), rune, false);
            }
        }

        private static void BuildColumn(Transform parent, Vector3 position, int index, Material stone, Material stoneDark, Material crystal)
        {
            LowCover($"ColumnBase_{index}", parent, position + new Vector3(0f, 0.22f, 0f), new Vector3(1.75f, 0.44f, 1.75f), stoneDark, .69f);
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

        internal static void BuildRubble(Transform currentRoom, System.Random random, Material stone, Material dark,
            ArenaLayout layout, ArenaHazardSystem hazards, DestructibleArenaSystem caches)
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
                var size = new Vector3(.3f + (float)random.NextDouble()*.65f, .2f + (float)random.NextDouble()*.35f,
                    .35f + (float)random.NextDouble()*.7f);
                var rotation = Quaternion.Euler(0, random.Next(0,180), (float)random.NextDouble()*18f);
                // Spend the same draws even if a stone would obscure a warning or a pickup.
                if (layout.Expanded && Mathf.Abs(x) >= 8.5f) x += Mathf.Sign(x)*layout.Extension;
                var position = new Vector3(x,.12f,z);
                if (layout.Expanded)
                {
                    float reach = .5f*size.magnitude+.12f;
                    if (!hazards.Clear(position,reach) || !caches.Clear(position,reach) ||
                        !layout.Clear(position,reach) || Mathf.Abs(x)<2.5f && z<0) continue;
                }
                var rubble = MakeCube($"Rubble_{i}", currentRoom, position, size, i%3==0 ? dark : stone, false);
                rubble.transform.localRotation = rotation;
            }
        }

        private static void BuildCover(ArenaTemplateKind kind, ArenaLayout layout, Transform parent,
            Material stone, Material dark, Material trim, Material crystal)
        {
            switch (kind)
            {
                case ArenaTemplateKind.Citadel:
                    for (int i=0; i<layout.Main.Length; ++i)
                        BuildColumn(parent,layout.Main[i].Center,i,stone,dark,crystal);
                    break;
                case ArenaTemplateKind.Crossroads:
                    BuildCrossroads(parent,layout,stone,dark,trim,crystal);
                    break;
                case ArenaTemplateKind.RingCourt:
                    for (int i=0; i<layout.Main.Length; ++i)
                        BuildOuterColumn(parent,layout.Main[i].Center,i,stone,dark,crystal);
                    break;
                case ArenaTemplateKind.SplitGallery:
                    BuildGallery(parent,layout,stone,dark,trim);
                    break;
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(kind));
            }
            for (int i=0; i<layout.Rails.Length; ++i)
            {
                var rail = layout.Rails[i];
                BuildRingSegment(parent,i,rail.Center,new Vector3(rail.Width,.62f,rail.Depth),stone,dark,trim);
            }
        }

        internal static Vector3 GalleryGongMount => ArenaLayout.SplitGallery.Main[2].Center + new Vector3(-1.02f,.92f,.65f);

        private static void BuildGallery(Transform parent, ArenaLayout layout, Material stone, Material dark, Material trim)
        {
            for (int i=0; i<layout.Main.Length; i++)
            {
                Vector3 p = layout.Main[i].Center;
                float side = Mathf.Sign(p.x);
                LowCover($"GalleryWall_{i}",parent,p+Vector3.up*.83f,new Vector3(3.3f,1.52f,1f),stone,1.7f);
                MakeCube("Plinth",parent,p+Vector3.up*.13f,new Vector3(3.36f,.26f,1.04f),dark,false);
                MakeCube("Crown",parent,p+Vector3.up*1.6f,new Vector3(3.3f,.2f,1.04f),dark,false);
                for (int face=-1;face<=1;face+=2)
                {
                    MakeCube("Course",parent,p+new Vector3(0,.84f,.506f*face),
                        new Vector3(3.28f,.055f,.018f),dark,false);
                    MakeCube("Jamb",parent,p+new Vector3(1.43f*side,.84f,.51f*face),
                        new Vector3(.35f,1.48f,.05f),dark,false);
                    MakeCube("Pin",parent,p+new Vector3(1.43f*side,1.18f,.544f*face),
                        new Vector3(.19f,.32f,.048f),trim,false);
                    for (int j=0;j<2;j++)
                        MakeCube("Joint",parent,p+new Vector3(side*(.54f-j*1.04f),.54f+j*.64f,.505f*face),
                            new Vector3(.06f,.6f,.027f),dark,false);
                }
                MakeCube("Coping",parent,p+new Vector3(-1.06f*side,1.71f,0),
                    new Vector3(.56f,.048f,.98f),trim,false);
            }
        }

        private static void BuildCrossroads(Transform parent, ArenaLayout layout, Material stone, Material stoneDark, Material rune, Material crystal)
        {
            for (int i = 0; i < layout.Main.Length; i++)
            {
                Vector3 position = layout.Main[i].Center;
                float facing = position.z > 0f ? -1f : 1f;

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
            MakeCube("CrossroadsGuideNS", parent, new Vector3(0f, 0.080f, 0f),
                new Vector3(0.12f, 0.029f, 17f), rune, false);
            MakeCube("CrossroadsGuideEW", parent, new Vector3(0f, 0.084f, 0f),
                new Vector3(17f+2*layout.Extension, 0.025f, 0.12f), rune, false);
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -3.2f : 3.2f;
                float z = i < 2 ? -3.2f : 3.2f;
                GameObject guide = MakeCube($"CrossroadsDiagonal_{i}", parent, new Vector3(x, 0.086f, z),
                    new Vector3(0.1f, 0.025f, 2.6f), rune, false);
                guide.transform.localRotation = Quaternion.Euler(0f, x * z > 0f ? 45f : -45f, 0f);
            }
        }

        private static void BuildRingSegment(Transform parent, int index, Vector3 position, Vector3 bodyScale,
            Material stone, Material stoneDark, Material rune)
        {
            MakeCube($"RingSegmentBase_{index}", parent, position + new Vector3(0f, 0.08f, 0f),
                new Vector3(bodyScale.x+.06f, 0.16f, bodyScale.z+.06f), stoneDark, false);
            LowCover($"RingSegment_{index}", parent, position + new Vector3(0f, 0.39f, 0f),
                bodyScale, stone, .81f);
            MakeCube($"RingSegmentCap_{index}", parent, position + new Vector3(0f, 0.75f, 0f),
                new Vector3(bodyScale.x+.04f, 0.12f, bodyScale.z+.04f), stoneDark, false);
            bool horizontal = bodyScale.x > bodyScale.z;
            Vector3 face = horizontal ? Vector3.forward * Mathf.Sign(position.z) : Vector3.right * Mathf.Sign(position.x);
            MakeCube($"RingSegmentInlay_{index}", parent, position + face*.35f + Vector3.up*.42f,
                horizontal ? new Vector3(.38f,.19f,.04f) : new Vector3(.04f,.19f,.38f), rune, false);
        }

        private static void BuildOuterColumn(Transform parent, Vector3 position, int index,
            Material stone, Material stoneDark, Material crystal)
        {
            LowCover($"RingColumnBase_{index}", parent, position + new Vector3(0f, 0.18f, 0f),
                new Vector3(1.4f, 0.36f, 1.4f), stoneDark, .58f);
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
            MakeCube($"RingColumnCoping_{index}",parent,position+Vector3.up*3.1f,
                new Vector3(.91f,.19f,.91f),stone,false);
        }

        // One solid footprint up to the cap, with no lip or step between mesh pieces.
        // The agent's climb allowance is larger than these bases. Exclude their tops
        // from the room bake without putting an invisible wall in the path of arrows.
        internal static void LowCover(string name, Transform parent, Vector3 position, Vector3 scale,
            Material material, float height)
        {
            var go = MakeCube(name, parent, position, scale, material, true);
            var box = go.GetComponent<BoxCollider>();
            box.size = new Vector3(1f, height / scale.y, 1f);
            box.center = Vector3.up * ((height * .5f - go.transform.position.y) / scale.y);
            var area = go.AddComponent<NavMeshModifier>();
            area.overrideArea = true;
            area.area = NavMesh.GetAreaFromName("Not Walkable");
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
