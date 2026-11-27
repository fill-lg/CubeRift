using System;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;

namespace CubeRift
{
    public sealed class RiftRunController : MonoBehaviour
    {
        private enum Dimension { Overworld, Nether, End }

        [SerializeField] private GameFlow flow;
        [SerializeField] private Health playerHealth;
        [SerializeField] private WarriorController warrior;
        [SerializeField] private TargetLockController targetLock;
        [SerializeField] private ThirdPersonCameraRig cameraRig;
        [SerializeField] private PortalController portal;
        [SerializeField] private Health initialEnemy;
        [SerializeField] private Transform initialRoom;
        [SerializeField] private Transform initialDistant;
        [SerializeField] private NavMeshSurface navigation;
        [SerializeField] private Light sun;
        [SerializeField] private Material stoneSource;
        [SerializeField] private Material stoneDarkSource;
        [SerializeField] private Material floorASource;
        [SerializeField] private Material floorBSource;
        [SerializeField] private Material runeSource;
        [SerializeField] private Material crystalSource;

        private readonly List<Health> enemies = new List<Health>();
        private readonly List<Material> runtimeMaterials = new List<Material>();
        private Transform currentRoom;
        private Transform currentDistant;
        private PortalController currentPortal;
        private GameObject templateRoot;
        private GameObject enemyTemplate;
        private GameObject portalTemplate;
        private Mesh cubeMesh;
        private int runSeed;
        private bool transitioning;
        private Dimension dimension = Dimension.Overworld;

        public int Depth { get; private set; } = 1;
        public int RoomSeed { get; private set; }
        public string DimensionName => dimension.ToString().ToUpperInvariant();

        private void Awake()
        {
            currentRoom = initialRoom;
            currentDistant = initialDistant;
            currentPortal = portal;
            enemies.Add(initialEnemy);
            cubeMesh = initialRoom.GetComponentInChildren<MeshFilter>().sharedMesh;
            runSeed = ReadRunSeed();
            RoomSeed = SeedForDepth(Depth);
            CreateTemplates();

            enemies.Add(SpawnEnemy(new Vector3(2.8f, 0.08f, -1.1f), 1, currentRoom));
            currentPortal.Configure(playerHealth.transform, this);
            flow.SetRoomIdentity(Depth, DimensionName);
            flow.ConfigureEncounter(currentPortal, enemies);
            Debug.Log($"RUN READY seed={runSeed} room_seed={RoomSeed} dimension={DimensionName} enemies={enemies.Count}");
        }

        public void EnterPortal()
        {
            if (transitioning || flow.State != GameState.RiftOpen || currentPortal == null || !currentPortal.IsActive) return;
            transitioning = true;
            flow.PrepareTransition();
            targetLock.ClearTarget();

            foreach (Health enemy in enemies)
                if (enemy != null) enemy.gameObject.SetActive(false);
            if (currentRoom != null) currentRoom.gameObject.SetActive(false);
            if (currentDistant != null) currentDistant.gameObject.SetActive(false);
            if (currentPortal != null) currentPortal.gameObject.SetActive(false);

            CharacterController playerController = playerHealth.GetComponent<CharacterController>();
            playerController.enabled = false;
            playerHealth.transform.position = new Vector3(0f, 0.08f, 4f);
            playerHealth.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            navigation.RemoveData();
            foreach (Health enemy in enemies)
                if (enemy != null) Destroy(enemy.gameObject);
            if (currentRoom != null) Destroy(currentRoom.gameObject);
            if (currentDistant != null) Destroy(currentDistant.gameObject);
            if (currentPortal != null) Destroy(currentPortal.gameObject);
            enemies.Clear();
            ClearRuntimeMaterials();

            Depth++;
            RoomSeed = SeedForDepth(Depth);
            System.Random random = new System.Random(RoomSeed);
            dimension = (Dimension)random.Next(0, 3);
            Theme theme = Theme.For(dimension);
            BuildEnvironment(random, theme);
            ApplyLighting(theme);
            navigation.BuildNavMesh();
            BuildNextPortal();
            SpawnEncounter(random);

            flow.SetRoomIdentity(Depth, DimensionName);
            flow.ConfigureEncounter(currentPortal, enemies);
            targetLock.RefreshEnemies();
            warrior.ResetForNextRoom();
            playerHealth.Heal(25f);
            cameraRig.ResetView();
            playerController.enabled = true;
            transitioning = false;
            flow.BeginGeneratedRoom();
            Debug.Log($"ROOM ENTERED depth={Depth} dimension={DimensionName} room_seed={RoomSeed} enemies={enemies.Count}");
        }

        private int SeedForDepth(int depth) => unchecked(runSeed + depth * 7919);

        private static int ReadRunSeed()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-runSeed" && int.TryParse(args[i + 1], out int parsed)) return parsed;
            return unchecked((int)DateTime.UtcNow.Ticks) & 0x7fffffff;
        }

        private void CreateTemplates()
        {
            templateRoot = new GameObject("RiftTemplates");
            templateRoot.SetActive(false);
            enemyTemplate = Instantiate(initialEnemy.gameObject, templateRoot.transform);
            enemyTemplate.name = "OrcTemplate";
            portalTemplate = Instantiate(currentPortal.gameObject, templateRoot.transform);
            portalTemplate.name = "RiftPortalTemplate";
        }

        private Health SpawnEnemy(Vector3 position, int index, Transform parent)
        {
            GameObject clone = Instantiate(enemyTemplate, parent);
            clone.name = index == 0 ? "Orc" : $"Orc_{index + 1}";
            clone.transform.position = position;
            clone.transform.rotation = Quaternion.identity;
            clone.SetActive(true);
            return clone.GetComponent<Health>();
        }

        private void BuildNextPortal()
        {
            GameObject clone = Instantiate(portalTemplate);
            clone.name = "RiftPortal";
            clone.transform.position = new Vector3(0f, 0f, -7.8f);
            clone.SetActive(true);
            currentPortal = clone.GetComponent<PortalController>();
            currentPortal.Configure(playerHealth.transform, this);
        }

        private void SpawnEncounter(System.Random random)
        {
            List<Vector3> points = new List<Vector3>
            {
                new Vector3(-2.7f, 0.08f, -1.3f), new Vector3(2.7f, 0.08f, -0.5f),
                new Vector3(-4.2f, 0.08f, 2.7f), new Vector3(4.2f, 0.08f, 2.7f)
            };
            for (int i = 0; i < points.Count; i++)
            {
                int other = random.Next(i, points.Count);
                (points[i], points[other]) = (points[other], points[i]);
            }
            int count = Math.Min(2 + (Depth - 1) / 3, points.Count);
            for (int i = 0; i < count; i++) enemies.Add(SpawnEnemy(points[i], i, currentRoom));
        }

        private void BuildEnvironment(System.Random random, Theme theme)
        {
            Material stone = Variant(stoneSource, theme.Stone);
            Material stoneDark = Variant(stoneDarkSource, theme.StoneDark);
            Material floorA = Variant(floorASource, theme.FloorA);
            Material floorB = Variant(floorBSource, theme.FloorB);
            Material rune = Variant(runeSource, theme.Rune);
            Material crystal = Variant(crystalSource, theme.Crystal);

            currentRoom = new GameObject($"Room_{dimension}_{Depth}_{RoomSeed}").transform;
            MakeCube("SolidFoundation", currentRoom, new Vector3(0f, -0.55f, 0f), new Vector3(20f, 1.1f, 20f), stoneDark, true);
            int runeAxis = random.Next(0, 2);
            int runeOffset = random.Next(2, 5);
            for (int x = -9; x <= 9; x++)
            for (int z = -9; z <= 9; z++)
            {
                bool isRune = runeAxis == 0
                    ? (Mathf.Abs(x) == runeOffset && Mathf.Abs(z) <= 5) || (Mathf.Abs(z) == runeOffset && Mathf.Abs(x) <= 5)
                    : Mathf.Abs(x + z) == runeOffset || Mathf.Abs(x - z) == runeOffset;
                MakeCube($"Tile_{x}_{z}", currentRoom, new Vector3(x, 0.015f, z), new Vector3(0.94f, 0.03f, 0.94f),
                    isRune ? rune : ((x + z) % 3 == 0 ? floorB : floorA), false);
            }

            MakeCube("Wall_N", currentRoom, new Vector3(0f, 1f, -10f), new Vector3(21f, 2f, 1f), stone, true);
            MakeCube("Wall_S", currentRoom, new Vector3(0f, 0.55f, 10f), new Vector3(21f, 1.1f, 1f), stone, true);
            MakeCube("Wall_W", currentRoom, new Vector3(-10f, 0.75f, 0f), new Vector3(1f, 1.5f, 21f), stone, true);
            MakeCube("Wall_E", currentRoom, new Vector3(10f, 0.75f, 0f), new Vector3(1f, 1.5f, 21f), stone, true);

            Vector3[][] layouts =
            {
                new[] { new Vector3(-7f, 0f, -7f), new Vector3(7f, 0f, -7f), new Vector3(-7f, 0f, 7f), new Vector3(7f, 0f, 7f) },
                new[] { new Vector3(-5.5f, 0f, -5.5f), new Vector3(5.5f, 0f, -5.5f), new Vector3(-6.5f, 0f, 3.5f), new Vector3(6.5f, 0f, 3.5f), new Vector3(-4f, 0f, -1f), new Vector3(4f, 0f, -1f) },
                new[] { new Vector3(-7f, 0f, -3.5f), new Vector3(7f, 0f, -3.5f), new Vector3(-5f, 0f, 6f), new Vector3(5f, 0f, 6f), new Vector3(-3.8f, 0f, -6f), new Vector3(3.8f, 0f, -6f) }
            };
            Vector3[] columns = layouts[random.Next(layouts.Length)];
            for (int i = 0; i < columns.Length; i++) BuildColumn(currentRoom, columns[i], i, stone, stoneDark, crystal);

            for (int i = 0; i < 7; i++)
                MakeCube($"BrokenWall_{i}", currentRoom, new Vector3(-8.9f + i * 1.1f, 2.25f + (i % 2) * 0.35f, -9.35f),
                    new Vector3(0.95f, 0.65f + (i % 2) * 0.7f, 0.65f), stone, false);

            currentDistant = new GameObject($"Distant_{dimension}_{Depth}").transform;
            int offset = random.Next(0, 12);
            for (int i = 0; i < 12; i++)
            {
                float angle = (i + offset) * Mathf.PI * 2f / 12f;
                MakeCube($"Distant_{i}", currentDistant,
                    new Vector3(Mathf.Cos(angle) * 28f, 4f + (i % 4) * 2f, Mathf.Sin(angle) * 28f),
                    new Vector3(4f + (i % 3), 1.5f, 4f + ((i + 1) % 3)), stoneDark, false);
            }
        }

        private void BuildColumn(Transform parent, Vector3 position, int index, Material stone, Material stoneDark, Material crystal)
        {
            MakeCube($"ColumnBase_{index}", parent, position + new Vector3(0f, 0.25f, 0f), new Vector3(1.6f, 0.5f, 1.6f), stoneDark, true);
            MakeCube($"Column_{index}", parent, position + new Vector3(0f, 1.65f, 0f), new Vector3(0.9f, 2.8f, 0.9f), stone, true);
            MakeCube($"ColumnCap_{index}", parent, position + new Vector3(0f, 3.05f, 0f), new Vector3(1.35f, 0.35f, 1.35f), stoneDark, true);
            MakeCube($"Crystal_{index}", parent, position + new Vector3(0f, 3.75f, 0f), new Vector3(0.65f, 1.1f, 0.65f), crystal, false)
                .transform.localRotation = Quaternion.Euler(0f, 45f, 12f);
        }

        private GameObject MakeCube(string name, Transform parent, Vector3 position, Vector3 scale, Material material, bool collider)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = cubeMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (collider) go.AddComponent<BoxCollider>();
            return go;
        }

        private Material Variant(Material source, Color color)
        {
            Material material = new Material(source);
            material.SetColor("_BaseColor", color);
            runtimeMaterials.Add(material);
            return material;
        }

        private void ClearRuntimeMaterials()
        {
            foreach (Material material in runtimeMaterials)
                if (material != null) Destroy(material);
            runtimeMaterials.Clear();
        }

        private void ApplyLighting(Theme theme)
        {
            RenderSettings.ambientLight = theme.Ambient;
            if (sun == null) return;
            sun.color = theme.Sun;
            sun.intensity = theme.SunIntensity;
        }

        public string QaTel() => $"depth={Depth} dimension={DimensionName} room_seed={RoomSeed} enemies={flow.EnemiesRemaining} portal={(currentPortal != null && currentPortal.IsActive ? 1 : 0)}";

        private sealed class Theme
        {
            public Color Stone, StoneDark, FloorA, FloorB, Rune, Crystal, Ambient, Sun;
            public float SunIntensity;

            public static Theme For(Dimension dimension)
            {
                if (dimension == Dimension.Nether) return new Theme
                {
                    Stone = Rgb("673B42"), StoneDark = Rgb("281B29"), FloorA = Rgb("61342F"), FloorB = Rgb("874435"),
                    Rune = Rgb("FF9A3D"), Crystal = Rgb("FF5538"), Ambient = Rgb("9B625E"), Sun = Rgb("FFB078"), SunIntensity = 1.05f
                };
                if (dimension == Dimension.End) return new Theme
                {
                    Stone = Rgb("62557E"), StoneDark = Rgb("27223D"), FloorA = Rgb("AAA58B"), FloorB = Rgb("D0CAA3"),
                    Rune = Rgb("D484E8"), Crystal = Rgb("B987FF"), Ambient = Rgb("9185B0"), Sun = Rgb("DDD2FF"), SunIntensity = 1.1f
                };
                return new Theme
                {
                    Stone = Rgb("50647A"), StoneDark = Rgb("29394E"), FloorA = Rgb("527D50"), FloorB = Rgb("6E9656"),
                    Rune = Rgb("F2B84B"), Crystal = Rgb("59E1E8"), Ambient = Rgb("87AABD"), Sun = Rgb("FFF1D2"), SunIntensity = 1.25f
                };
            }

            private static Color Rgb(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out Color color) ? color : Color.magenta;
        }
    }
}
