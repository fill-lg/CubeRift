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
        [SerializeField] private Health initialDemonCaster;
        [SerializeField] private Health initialDemonBrute;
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
        private RoomExitController currentExit;
        private GameObject templateRoot;
        private GameObject enemyTemplate;
        private GameObject demonCasterTemplate;
        private GameObject demonBruteTemplate;
        private GameObject portalTemplate;
        private int runSeed;
        private bool transitioning;
        private Dimension dimension = Dimension.Overworld;

        public int Depth { get; private set; } = 1;
        public int LocationDepth { get; private set; } = 1;
        public int RoomInLocation { get; private set; } = 1;
        public int RoomsInLocation { get; private set; } = 4;
        public int RoomSeed { get; private set; }
        public bool IsFinalRoom => RoomInLocation >= RoomsInLocation;
        public string DimensionName => dimension.ToString().ToUpperInvariant();

        private void Awake()
        {
            runSeed = ReadRunSeed();
            RoomSeed = SeedForDepth(Depth);
            CreateTemplates();

            if (initialEnemy != null) initialEnemy.gameObject.SetActive(false);
            if (initialDemonCaster != null) initialDemonCaster.gameObject.SetActive(false);
            if (initialDemonBrute != null) initialDemonBrute.gameObject.SetActive(false);
            if (initialRoom != null) initialRoom.gameObject.SetActive(false);
            if (initialDistant != null) initialDistant.gameObject.SetActive(false);
            if (portal != null) portal.gameObject.SetActive(false);
            if (initialEnemy != null) Destroy(initialEnemy.gameObject);
            if (initialDemonCaster != null) Destroy(initialDemonCaster.gameObject);
            if (initialDemonBrute != null) Destroy(initialDemonBrute.gameObject);
            if (initialRoom != null) Destroy(initialRoom.gameObject);
            if (initialDistant != null) Destroy(initialDistant.gameObject);
            if (portal != null) Destroy(portal.gameObject);

            System.Random random = new System.Random(RoomSeed);
            Theme theme = Theme.For(dimension);
            BuildEnvironment(random, theme);
            BuildExitOrPortal();
            ApplyLighting(theme);
            navigation.RemoveData();
            navigation.BuildNavMesh();
            SpawnEncounter(random);

            flow.SetRoomIdentity(Depth, DimensionName, LocationDepth, RoomInLocation, RoomsInLocation);
            flow.ConfigureEncounter(currentPortal, currentExit, enemies);
            targetLock.RefreshEnemies();
            Debug.Log($"RUN READY seed={runSeed} room_seed={RoomSeed} dimension={DimensionName} location={LocationDepth} room={RoomInLocation}/{RoomsInLocation} enemies={enemies.Count}");
        }

        public void EnterExit()
        {
            if (IsFinalRoom || currentExit == null || !currentExit.IsActive) return;
            BeginTransition(false);
        }

        public void EnterPortal()
        {
            if (!IsFinalRoom || currentPortal == null || !currentPortal.IsActive) return;
            BeginTransition(true);
        }

        private void BeginTransition(bool portalTravel)
        {
            if (transitioning || flow.State != GameState.RiftOpen) return;
            transitioning = true;
            flow.PrepareTransition();
            targetLock.ClearTarget();

            if (currentRoom != null) currentRoom.gameObject.SetActive(false);
            if (currentDistant != null) currentDistant.gameObject.SetActive(false);
            if (currentPortal != null) currentPortal.gameObject.SetActive(false);
            if (currentExit != null) currentExit.gameObject.SetActive(false);

            CharacterController playerController = playerHealth.GetComponent<CharacterController>();
            playerController.enabled = false;
            playerHealth.transform.position = new Vector3(0f, 0.08f, 6f);
            playerHealth.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            navigation.RemoveData();
            if (currentRoom != null) Destroy(currentRoom.gameObject);
            if (currentDistant != null) Destroy(currentDistant.gameObject);
            if (currentPortal != null) Destroy(currentPortal.gameObject);
            if (currentExit != null) Destroy(currentExit.gameObject);
            enemies.Clear();
            ClearRuntimeMaterials();

            Depth++;
            if (portalTravel)
            {
                LocationDepth++;
                RoomInLocation = 1;
                RoomsInLocation = Mathf.Min(8, 3 + LocationDepth);
                int nextDimension = UnityEngine.Random.Range(0, 3);
                if (nextDimension == (int)dimension) nextDimension = (nextDimension + 1) % 3;
                dimension = (Dimension)nextDimension;
            }
            else RoomInLocation++;

            RoomSeed = SeedForDepth(Depth);
            System.Random random = new System.Random(RoomSeed);
            Theme theme = Theme.For(dimension);
            BuildEnvironment(random, theme);
            BuildExitOrPortal();
            ApplyLighting(theme);
            navigation.BuildNavMesh();
            SpawnEncounter(random);

            flow.SetRoomIdentity(Depth, DimensionName, LocationDepth, RoomInLocation, RoomsInLocation);
            flow.ConfigureEncounter(currentPortal, currentExit, enemies);
            targetLock.RefreshEnemies();
            warrior.ResetForNextRoom();
            playerHealth.Heal(portalTravel ? 30f : 15f);
            cameraRig.ResetView();
            playerController.enabled = true;
            transitioning = false;
            flow.BeginGeneratedRoom();
            Debug.Log($"ROOM ENTERED depth={Depth} dimension={DimensionName} location={LocationDepth} room={RoomInLocation}/{RoomsInLocation} final={(IsFinalRoom ? 1 : 0)} room_seed={RoomSeed} enemies={enemies.Count}");
        }

        private int SeedForDepth(int depth) => unchecked(runSeed + depth * 7919 + LocationDepth * 104729);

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
            enemyTemplate.SetActive(false);
            demonCasterTemplate = Instantiate(initialDemonCaster.gameObject, templateRoot.transform);
            demonCasterTemplate.name = "DemonCasterTemplate";
            demonCasterTemplate.SetActive(false);
            demonBruteTemplate = Instantiate(initialDemonBrute.gameObject, templateRoot.transform);
            demonBruteTemplate.name = "DemonBruteTemplate";
            demonBruteTemplate.SetActive(false);
            portalTemplate = Instantiate(portal.gameObject, templateRoot.transform);
            portalTemplate.name = "RiftPortalTemplate";
            portalTemplate.SetActive(false);
        }

        private EnemyArchetype ChooseArchetype(System.Random random, int index, int encounterCount)
        {
            bool last = index == encounterCount - 1;
            if (dimension == Dimension.Overworld)
            {
                if (last && (RoomInLocation >= 3 || LocationDepth > 1)) return EnemyArchetype.DemonCaster;
                if (last && RoomInLocation % 2 == 0) return EnemyArchetype.OrcBrute;
                return EnemyArchetype.OrcGuard;
            }
            if (dimension == Dimension.Nether)
            {
                if (index == 0) return EnemyArchetype.DemonCaster;
                if (index == 1) return EnemyArchetype.DemonBrute;
                return random.Next(0, 3) == 0 ? EnemyArchetype.OrcBrute : EnemyArchetype.DemonCaster;
            }
            if (index == 0) return EnemyArchetype.DemonCaster;
            if (index == 1 || index % 3 == 2) return EnemyArchetype.DemonBrute;
            return random.Next(0, 4) == 0 ? EnemyArchetype.OrcBrute : EnemyArchetype.DemonCaster;
        }

        private Health SpawnEnemy(Vector3 position, int index, int encounterCount, System.Random random)
        {
            EnemyArchetype kind = ChooseArchetype(random, index, encounterCount);
            GameObject source = kind == EnemyArchetype.DemonCaster ? demonCasterTemplate :
                kind == EnemyArchetype.DemonBrute ? demonBruteTemplate : enemyTemplate;
            GameObject clone = Instantiate(source, currentRoom);
            string baseName = kind == EnemyArchetype.DemonCaster ? "DemonCaster" :
                kind == EnemyArchetype.DemonBrute ? "DemonBrute" :
                kind == EnemyArchetype.OrcBrute ? "Orc_Brute" : "Orc";
            clone.name = index == 0 ? baseName : $"{baseName}_{index + 1}";
            clone.transform.position = position;
            clone.transform.rotation = Quaternion.identity;
            if (kind == EnemyArchetype.OrcBrute) clone.transform.localScale *= 1.12f;

            float baseHealth = kind == EnemyArchetype.DemonBrute ? 180f :
                kind == EnemyArchetype.OrcBrute ? 140f : kind == EnemyArchetype.DemonCaster ? 85f : 100f;
            float baseDamage = kind == EnemyArchetype.DemonBrute ? 28f :
                kind == EnemyArchetype.OrcBrute ? 25f : kind == EnemyArchetype.DemonCaster ? 16f : 20f;
            float baseSpeed = kind == EnemyArchetype.DemonBrute ? 2.65f :
                kind == EnemyArchetype.OrcBrute ? 3f : kind == EnemyArchetype.DemonCaster ? 3.8f : 3.4f;
            float baseWindup = kind == EnemyArchetype.DemonBrute ? 1.15f :
                kind == EnemyArchetype.DemonCaster ? 1.05f : kind == EnemyArchetype.OrcBrute ? 1f : 0.85f;
            float healthMultiplier = 1f + (Depth - 1) * 0.12f + (LocationDepth - 1) * 0.08f;
            float damage = (baseDamage + (LocationDepth - 1) * 2f + (RoomInLocation - 1)) *
                (1f + (Depth - 1) * 0.025f);
            float speed = Mathf.Min(kind == EnemyArchetype.DemonBrute ? 3.5f : 4.4f, baseSpeed + (Depth - 1) * 0.06f);
            float windup = Mathf.Max(0.58f, baseWindup - (Depth - 1) * 0.025f);

            EnemyUnit unit = clone.GetComponent<EnemyUnit>();
            string title = kind == EnemyArchetype.DemonCaster ? "DEMON / RIFT CASTER" :
                kind == EnemyArchetype.DemonBrute ? "DEMON / RIFT BRUTE" :
                kind == EnemyArchetype.OrcBrute ? "ORC / BRUTE" : "ORC / RUIN GUARD";
            unit.Configure(kind, title);
            Health health = clone.GetComponent<Health>();
            health.ConfigureMaximum(Mathf.Round(baseHealth * healthMultiplier));
            if (kind == EnemyArchetype.DemonCaster || kind == EnemyArchetype.DemonBrute)
                clone.GetComponent<DemonBrain>().ConfigureDifficulty(damage, speed, windup);
            else clone.GetComponent<OrcBrain>().ConfigureDifficulty(damage, speed, windup);
            float eliteChance = Mathf.Min(0.35f, 0.04f + Depth * 0.025f);
            bool guaranteedElite = IsFinalRoom && Depth >= 3 && index == 0;
            bool elite = guaranteedElite || (Depth >= 2 && random.NextDouble() < eliteChance);
            if (elite) unit.PromoteToElite();
            clone.SetActive(true);
            Debug.Log($"ENEMY SPAWN: kind={kind} name={clone.name} elite={(elite ? 1 : 0)} hp={health.Maximum:0} damage={(elite ? damage * 1.25f : damage):0.0}");
            return health;
        }

        private void BuildExitOrPortal()
        {
            if (IsFinalRoom) BuildNextPortal();
            else BuildRoomExit();
        }

        private void BuildNextPortal()
        {
            GameObject clone = Instantiate(portalTemplate);
            clone.name = "RiftPortal";
            clone.transform.position = new Vector3(0f, 0f, -11.1f);
            clone.SetActive(true);
            currentPortal = clone.GetComponent<PortalController>();
            currentPortal.Configure(playerHealth.transform, this);
            currentExit = null;
        }

        private void BuildRoomExit()
        {
            GameObject root = new GameObject("RoomExit");
            root.transform.position = new Vector3(0f, 0f, -11.25f);
            Material stone = Variant(stoneSource, Theme.For(dimension).Stone);
            Material dark = Variant(stoneDarkSource, Theme.For(dimension).StoneDark);
            Material glowMaterial = Variant(crystalSource, Theme.For(dimension).Rune, 2.2f);

            MakeCube("ExitPillarL", root.transform, new Vector3(-2.1f, 1.65f, 0f), new Vector3(0.75f, 3.3f, 0.85f), stone, true);
            MakeCube("ExitPillarR", root.transform, new Vector3(2.1f, 1.65f, 0f), new Vector3(0.75f, 3.3f, 0.85f), stone, true);
            MakeCube("ExitLintel", root.transform, new Vector3(0f, 3.45f, 0f), new Vector3(4.95f, 0.55f, 1.05f), dark, true);
            MakeCube("ExitLintelTrim", root.transform, new Vector3(0f, 3.82f, 0f), new Vector3(5.35f, 0.18f, 1.2f), glowMaterial, false);
            GameObject gate = new GameObject("ExitGate");
            gate.transform.SetParent(root.transform, false);
            MakeCube("GateSlab", gate.transform, new Vector3(0f, 1.45f, 0f), new Vector3(3.5f, 2.9f, 0.32f), dark, true);
            for (int i = -3; i <= 3; i++)
                MakeCube($"GateBar_{i}", gate.transform, new Vector3(i * 0.48f, 1.45f, 0.2f), new Vector3(0.11f, 2.75f, 0.12f), stone, false);
            GameObject readyGlow = MakeCube("ExitReady", root.transform, new Vector3(0f, 3.45f, 0.58f), new Vector3(3.7f, 0.12f, 0.08f), glowMaterial, false);
            Light exitLight = MakePointLight("ExitLight", root.transform, new Vector3(0f, 2.1f, 1f), Theme.For(dimension).Rune, 2.2f, 7f);

            currentExit = root.AddComponent<RoomExitController>();
            currentExit.Configure(playerHealth.transform, this);
            currentExit.ConfigureVisuals(gate.transform, readyGlow, exitLight);
            readyGlow.SetActive(false);
            exitLight.enabled = false;
            currentPortal = null;
        }

        private void SpawnEncounter(System.Random random)
        {
            List<Vector3> points = new List<Vector3>
            {
                new Vector3(-3.5f, 0.08f, -2.5f), new Vector3(3.5f, 0.08f, -2.5f),
                new Vector3(-7f, 0.08f, 1f), new Vector3(7f, 0.08f, 1f),
                new Vector3(-4.5f, 0.08f, -7f), new Vector3(4.5f, 0.08f, -7f),
                new Vector3(-8f, 0.08f, 6f), new Vector3(8f, 0.08f, 6f)
            };
            for (int i = 0; i < points.Count; i++)
            {
                int other = random.Next(i, points.Count);
                (points[i], points[other]) = (points[other], points[i]);
            }
            int count = Mathf.Min(6, 2 + (RoomInLocation - 1) / 2 + (LocationDepth - 1) / 2);
            for (int i = 0; i < count; i++) enemies.Add(SpawnEnemy(points[i], i, count, random));
        }

        private void BuildEnvironment(System.Random random, Theme theme)
        {
            Material stone = Variant(stoneSource, theme.Stone);
            Material stoneDark = Variant(stoneDarkSource, theme.StoneDark);
            Material floorA = Variant(floorASource, theme.FloorA);
            Material floorB = Variant(floorBSource, theme.FloorB);
            Material rune = Variant(runeSource, theme.Rune, 0.7f);
            Material crystal = Variant(crystalSource, theme.Crystal, 1.8f);

            currentRoom = new GameObject($"Room_{dimension}_L{LocationDepth}_R{RoomInLocation}_{RoomSeed}").transform;
            MakeCube("SolidFoundation", currentRoom, new Vector3(0f, -0.65f, 0f), new Vector3(27f, 1.3f, 27f), stoneDark, true);
            int runeAxis = random.Next(0, 2);
            int runeOffset = random.Next(2, 5);
            for (int x = -6; x <= 6; x++)
            for (int z = -6; z <= 6; z++)
            {
                bool isRune = runeAxis == 0
                    ? (Mathf.Abs(x) == runeOffset && Mathf.Abs(z) <= 3) || (Mathf.Abs(z) == runeOffset && Mathf.Abs(x) <= 3)
                    : Mathf.Abs(x + z) == runeOffset || Mathf.Abs(x - z) == runeOffset;
                Vector3 position = new Vector3(x * 2f, 0.015f + ((x + z) % 2 == 0 ? 0.005f : 0f), z * 2f);
                MakeCube($"Tile_{x}_{z}", currentRoom, position, new Vector3(1.92f, 0.035f, 1.92f),
                    isRune ? rune : ((x + z) % 3 == 0 ? floorB : floorA), false);
            }

            for (int i = 0; i < 24; i++)
            {
                float angle = i * Mathf.PI * 2f / 24f;
                GameObject mark = MakeCube($"ArenaRune_{i}", currentRoom,
                    new Vector3(Mathf.Cos(angle) * 4.25f, 0.065f, Mathf.Sin(angle) * 4.25f),
                    new Vector3(0.11f, 0.045f, 0.62f), rune, false);
                mark.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
            }

            MakeCube("Wall_N_L", currentRoom, new Vector3(-7.95f, 1.6f, -13f), new Vector3(11.1f, 3.2f, 1f), stone, true);
            MakeCube("Wall_N_R", currentRoom, new Vector3(7.95f, 1.6f, -13f), new Vector3(11.1f, 3.2f, 1f), stone, true);
            MakeCube("Wall_S", currentRoom, new Vector3(0f, 0.55f, 13f), new Vector3(27f, 1.1f, 1f), stone, true);
            MakeCube("Wall_W", currentRoom, new Vector3(-13f, 0.85f, 0f), new Vector3(1f, 1.7f, 27f), stone, true);
            MakeCube("Wall_E", currentRoom, new Vector3(13f, 0.85f, 0f), new Vector3(1f, 1.7f, 27f), stone, true);
            for (int i = -6; i <= 6; i++)
            {
                if (Mathf.Abs(i) < 2) continue;
                MakeCube($"NorthCap_{i}", currentRoom, new Vector3(i * 2f, 3.35f + (i % 2 == 0 ? 0.2f : 0f), -12.95f),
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
            Vector3[] columns = layouts[random.Next(layouts.Length)];
            for (int i = 0; i < columns.Length; i++) BuildColumn(currentRoom, columns[i], i, stone, stoneDark, crystal);

            for (int i = 0; i < 12; i++)
            {
                float x = -11f + i * 2f;
                if (Mathf.Abs(x) < 2.5f) continue;
                MakeCube($"BrokenWall_{i}", currentRoom, new Vector3(x, 3.75f + (i % 3) * 0.25f, -12.35f),
                    new Vector3(1.3f, 0.55f + (i % 2) * 0.65f, 0.6f), stone, false);
            }

            BuildTorch(currentRoom, new Vector3(-4.5f, 0f, -12.1f), stoneDark, crystal, theme.Rune);
            BuildTorch(currentRoom, new Vector3(4.5f, 0f, -12.1f), stoneDark, crystal, theme.Rune);
            BuildTorch(currentRoom, new Vector3(-12.1f, 0f, -3f), stoneDark, crystal, theme.Rune);
            BuildTorch(currentRoom, new Vector3(12.1f, 0f, -3f), stoneDark, crystal, theme.Rune);
            BuildBiomeDetails(random, theme, stone, stoneDark, crystal);
            BuildRubble(random, stone, stoneDark);

            currentDistant = new GameObject($"Distant_{dimension}_{Depth}").transform;
            int offset = random.Next(0, 16);
            for (int i = 0; i < 16; i++)
            {
                float angle = (i + offset) * Mathf.PI * 2f / 16f;
                GameObject island = MakeCube($"Distant_{i}", currentDistant,
                    new Vector3(Mathf.Cos(angle) * (32f + i % 3 * 4f), 3f + (i % 5) * 2.2f, Mathf.Sin(angle) * (32f + i % 3 * 4f)),
                    new Vector3(4f + (i % 3), 1.2f + (i % 2), 4f + ((i + 1) % 3)), stoneDark, false);
                island.transform.localRotation = Quaternion.Euler(0f, random.Next(0, 90), 0f);
                if (i % 3 == 0)
                {
                    GameObject shard = MakeCube($"DistantCrystal_{i}", island.transform, new Vector3(0f, 1.1f, 0f),
                        new Vector3(0.35f, 1.2f, 0.35f), crystal, false);
                    shard.AddComponent<AmbientVoxel>().Configure(0.18f, 12f, false);
                }
            }
        }

        private void BuildColumn(Transform parent, Vector3 position, int index, Material stone, Material stoneDark, Material crystal)
        {
            MakeCube($"ColumnBase_{index}", parent, position + new Vector3(0f, 0.22f, 0f), new Vector3(1.75f, 0.44f, 1.75f), stoneDark, true);
            MakeCube($"ColumnFoot_{index}", parent, position + new Vector3(0f, 0.55f, 0f), new Vector3(1.35f, 0.28f, 1.35f), stone, true);
            MakeCube($"Column_{index}", parent, position + new Vector3(0f, 1.85f, 0f), new Vector3(0.85f, 2.55f, 0.85f), stone, true);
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

        private void BuildTorch(Transform parent, Vector3 position, Material dark, Material flame, Color lightColor)
        {
            MakeCube("TorchBase", parent, position + new Vector3(0f, 0.25f, 0f), new Vector3(0.75f, 0.5f, 0.75f), dark, true);
            MakeCube("TorchStem", parent, position + new Vector3(0f, 0.95f, 0f), new Vector3(0.18f, 1.25f, 0.18f), dark, false);
            MakeCube("TorchBowl", parent, position + new Vector3(0f, 1.55f, 0f), new Vector3(0.65f, 0.22f, 0.65f), dark, false);
            Light light = MakePointLight("TorchLight", parent, position + new Vector3(0f, 2f, 0f), lightColor, 2.4f, 7f);
            GameObject flameObject = MakeCube("TorchFlame", parent, position + new Vector3(0f, 1.95f, 0f), new Vector3(0.36f, 0.72f, 0.36f), flame, false);
            flameObject.AddComponent<AmbientVoxel>().Configure(0.05f, 35f, true, light);
        }

        private void BuildBiomeDetails(System.Random random, Theme theme, Material stone, Material dark, Material crystal)
        {
            for (int i = 0; i < 14; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float z = -10f + (i / 2) * 3.1f;
                Vector3 p = new Vector3(side * (11.2f + (i % 3) * 0.35f), 0f, z);
                if (dimension == Dimension.Overworld)
                {
                    MakeCube($"PlantStem_{i}", currentRoom, p + new Vector3(0f, 0.35f, 0f), new Vector3(0.15f, 0.7f, 0.15f), dark, false);
                    MakeCube($"PlantLeaf_{i}", currentRoom, p + new Vector3(0f, 0.85f, 0f), new Vector3(0.75f, 0.45f, 0.75f), crystal, false);
                    if (i % 3 == 0) MakeCube($"PlantFlower_{i}", currentRoom, p + new Vector3(0f, 1.18f, 0f), new Vector3(0.25f, 0.25f, 0.25f), crystal, false);
                }
                else if (dimension == Dimension.Nether)
                {
                    MakeCube($"Basalt_{i}", currentRoom, p + new Vector3(0f, 0.7f + (i % 3) * 0.25f, 0f),
                        new Vector3(0.65f, 1.4f + (i % 3) * 0.5f, 0.65f), stone, false);
                    MakeCube($"Lava_{i}", currentRoom, new Vector3(side * 11.8f, 0.06f, z), new Vector3(1.15f, 0.06f, 2.3f), crystal, false);
                }
                else
                {
                    GameObject shard = MakeCube($"EndShard_{i}", currentRoom, p + new Vector3(0f, 1f + (i % 3) * 0.35f, 0f),
                        new Vector3(0.55f, 2f + (i % 3) * 0.7f, 0.55f), crystal, false);
                    shard.transform.localRotation = Quaternion.Euler((i % 2) * 12f, i * 23f, side * 12f);
                    if (i % 2 == 0) shard.AddComponent<AmbientVoxel>().Configure(0.14f, 8f, false);
                }
            }
        }

        private void BuildRubble(System.Random random, Material stone, Material dark)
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

        private static Light MakePointLight(string name, Transform parent, Vector3 position, Color color, float intensity, float range)
        {
            GameObject lightObject = new GameObject(name);
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.localPosition = position;
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            return light;
        }

        private GameObject MakeCube(string name, Transform parent, Vector3 position, Vector3 scale, Material material, bool collider)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = VoxelGeometry.Cube;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (collider) go.AddComponent<BoxCollider>();
            return go;
        }

        private Material Variant(Material source, Color color, float emission = -1f)
        {
            Material material = new Material(source);
            material.SetColor("_BaseColor", color);
            if (emission >= 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * emission);
            }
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
            RenderSettings.fog = true;
            RenderSettings.fogColor = theme.Fog;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = theme.FogDensity;
            if (sun == null) return;
            sun.color = theme.Sun;
            sun.intensity = theme.SunIntensity;
            sun.transform.rotation = Quaternion.Euler(theme.SunPitch, theme.SunYaw, 0f);
        }

        public string QaTel() =>
            $"depth={Depth} dimension={DimensionName} location={LocationDepth} room={RoomInLocation}/{RoomsInLocation} final={(IsFinalRoom ? 1 : 0)} room_seed={RoomSeed} enemies={flow.EnemiesRemaining} portal={(currentPortal != null && currentPortal.IsActive ? 1 : 0)} exit={(currentExit != null && currentExit.IsActive ? 1 : 0)}";

        private sealed class Theme
        {
            public Color Stone, StoneDark, FloorA, FloorB, Rune, Crystal, Ambient, Sun, Fog;
            public float SunIntensity, SunPitch, SunYaw, FogDensity;

            public static Theme For(Dimension dimension)
            {
                if (dimension == Dimension.Nether) return new Theme
                {
                    Stone = Rgb("673B42"), StoneDark = Rgb("281B29"), FloorA = Rgb("61342F"), FloorB = Rgb("874435"),
                    Rune = Rgb("FF9A3D"), Crystal = Rgb("FF5538"), Ambient = Rgb("9B625E"), Sun = Rgb("FFB078"), SunIntensity = 1.05f,
                    Fog = Rgb("351D28"), FogDensity = 0.007f, SunPitch = 38f, SunYaw = -28f
                };
                if (dimension == Dimension.End) return new Theme
                {
                    Stone = Rgb("62557E"), StoneDark = Rgb("27223D"), FloorA = Rgb("AAA58B"), FloorB = Rgb("D0CAA3"),
                    Rune = Rgb("D484E8"), Crystal = Rgb("B987FF"), Ambient = Rgb("9185B0"), Sun = Rgb("DDD2FF"), SunIntensity = 1.1f,
                    Fog = Rgb("211B36"), FogDensity = 0.005f, SunPitch = 54f, SunYaw = 24f
                };
                return new Theme
                {
                    Stone = Rgb("50647A"), StoneDark = Rgb("29394E"), FloorA = Rgb("527D50"), FloorB = Rgb("6E9656"),
                    Rune = Rgb("F2B84B"), Crystal = Rgb("59E1E8"), Ambient = Rgb("87AABD"), Sun = Rgb("FFF1D2"), SunIntensity = 1.25f,
                    Fog = Rgb("A4CAD5"), FogDensity = 0.0035f, SunPitch = 48f, SunYaw = -32f
                };
            }

            private static Color Rgb(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out Color color) ? color : Color.magenta;
        }
    }
}
