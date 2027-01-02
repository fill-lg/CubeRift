using System;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using static CubeRift.ArenaTemplateBuilder;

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
        [SerializeField] private Health initialShieldSupport;
        [SerializeField] private Health initialFlanker;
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
        [SerializeField] private EnemyArchetypeDefinition[] enemyDefinitions;

        private readonly List<Health> enemies = new List<Health>();
        private readonly List<Material> runtimeMaterials = new List<Material>();
        private Transform currentRoom;
        private ArenaLayout roomLayout;
        private Transform currentDistant;
        private PortalController currentPortal;
        private RoomExitController currentExit;
        private GameObject templateRoot;
        private GameObject enemyTemplate;
        private GameObject demonCasterTemplate;
        private GameObject demonBruteTemplate;
        private GameObject shieldSupportTemplate;
        private GameObject flankerTemplate;
        private EnemySpecialCoordinator specialCoordinator;
        private DestructibleArenaSystem destructibleArena;
        private ArenaHazardSystem arenaHazards;
        private bool supportAssigned;
        private bool flankerAssigned;
        private GameObject portalTemplate;
        private int runSeed;
        private int mapSeed;
        private bool transitioning;
        private Dimension dimension = Dimension.Overworld;
        private int sanctuaryRechargeLocation;
        private readonly HashSet<Mesh> roomBatches = new HashSet<Mesh>();
        private Material sceneryMaterial;
        private UnityEngine.AI.NavMeshData runtimeNavigation;
        private int staticEnvironmentRenderers;
        private int dynamicEnvironmentRenderers;
        private LocationMapGraph mapGraph;
        private RoomRouteType selectedMapRoute = RoomRouteType.Battle;
        private string selectedMapNodeId;

        public int Depth { get; private set; } = 1;
        public int LocationDepth { get; private set; } = 1;
        public int RoomInLocation { get; private set; } = 1;
        public int RoomsInLocation { get; private set; } = 4;
        public int RoomSeed { get; private set; }
        private bool planned;
        private RoomPlan roomPlan;
        public ArenaTemplateKind ArenaTemplate => roomPlan.Arena;
        public string ArenaTemplateName => ArenaTemplateBuilder.Name(ArenaTemplate);
        public bool IsFinalRoom => RoomInLocation >= RoomsInLocation;
        public string DimensionName => dimension.ToString().ToUpperInvariant();
        public RoomRouteType CurrentRoute { get; private set; } = RoomRouteType.Battle;
        public float CurrentRouteReward => RoomRouteOption.RewardMultiplier(CurrentRoute);
        public bool SanctuaryAvailable { get; private set; } = true;
        public LocationMapGraph MapGraph => mapGraph;
        public RoomRouteType SelectedMapRoute { get => selectedMapRoute; set => selectedMapRoute = value; }
        public string SelectedMapNodeId { get => selectedMapNodeId; set => selectedMapNodeId = value; }

        internal SquadKind PreviewSquad(RoomRouteType route)
        {
            if (!planned || IsFinalRoom) return SquadKind.Patrol;
            return RoomPlan.Choose(SeedForDepth(Depth+1),RoomInLocation+1,RoomsInLocation,
                LocationDepth,route,ArenaTemplate,roomPlan.Squad).Squad;
        }

        private void PlanRoom(RunSaveData saved = null)
        {
            if (!planned) roomPlan = new RoomPlan(ArenaTemplateBuilder.Select(RoomSeed),SquadKind.Patrol);
            else if (saved != null) roomPlan = new RoomPlan((ArenaTemplateKind)saved.ArenaId,(SquadKind)saved.SquadId);
            else roomPlan = RoomPlan.Choose(RoomSeed,RoomInLocation,RoomsInLocation,LocationDepth,CurrentRoute,ArenaTemplate,roomPlan.Squad);
            Debug.Log($"ROOM PLAN seed={RoomSeed} revision={(planned ? 1 : 0)} arena={ArenaTemplateName} squad={roomPlan.Squad} route={CurrentRoute}");
        }

        private System.Random EncounterRandom(System.Random scenery) =>
            planned ? new System.Random(RoomSeed ^ 0x561034) : scenery;

        public bool SelectRoute(RoomRouteType route)
        {
            if (route == RoomRouteType.Recovery)
            {
                if (!SanctuaryAvailable)
                {
                    Debug.Log($"SANCTUARY rejected location={LocationDepth} depth={Depth} reason=charge_spent");
                    return false;
                }
                if (flow == null || (flow.State != GameState.RouteChoice && !flow.MapAwaitingSelection))
                {
                    Debug.Log($"SANCTUARY rejected location={LocationDepth} depth={Depth} reason=invalid_state state={(flow != null ? flow.State.ToString() : "no_flow")}");
                    return false;
                }
                SanctuaryAvailable = false;
                Debug.Log($"SANCTUARY spent location={LocationDepth} depth={Depth} applies_to_depth={Depth + 1}");
            }

            CurrentRoute = route;
            Debug.Log($"ROUTE SELECTED: route={route} reward_multiplier={CurrentRouteReward:0.00} applies_to_depth={Depth + 1}");
            return true;
        }

        public void RechargeSanctuaryAfterBoss()
        {
            if (sanctuaryRechargeLocation == LocationDepth)
            {
                Debug.Log($"SANCTUARY rejected location={LocationDepth} depth={Depth} reason=boss_recharge_already_applied");
                return;
            }

            sanctuaryRechargeLocation = LocationDepth;
            SanctuaryAvailable = true;
            Debug.Log($"SANCTUARY recharged location={LocationDepth} depth={Depth} available=1");
        }

        private readonly List<Light> torchLights = new List<Light>(4);

        private void ApplyLightBudget()
        {
            bool fast = GameSettings.Current.GraphicsQuality == GraphicsPreset.Performance;
            if (sun != null) sun.shadows = fast ? LightShadows.Hard : LightShadows.Soft;
            foreach (var torch in torchLights)
                if (torch != null) torch.enabled = !fast;
        }

        private void Awake()
        {
            GameSettings.Changed += ApplyLightBudget;
            runSeed = ReadRunSeed();
            if (HasCommandLineFlag("-bossStart")) RoomInLocation = RoomsInLocation;
            var checkpoint = GameFlow.PendingResume;
            if (checkpoint != null) RestoreRoom(checkpoint);
            RoomSeed = SeedForDepth(Depth);
            planned = checkpoint == null || checkpoint.PlanVersion == 1;
            PlanRoom(checkpoint);
            InitializeMapGraph(checkpoint?.MapSeed);
            if (checkpoint != null)
            {
                mapGraph.RestorePosition(checkpoint.CurrentMapNode, checkpoint.VisitedMapNodes);
                selectedMapNodeId = checkpoint.NextNode;
                selectedMapRoute = CurrentRoute;
            }
            CreateTemplates();

            // Older checkpoints predate the layered map. Reconstruct the
            // occupied column from the room index, including an open exit.
            int column = RoomInLocation - 1;
            if (checkpoint?.Stage == GameState.RiftOpen && !IsFinalRoom) column++;
            if ((int)mapGraph.CurrentNode.Position.x != column)
            {
                string id = column == RoomsInLocation - 1 ? "boss" : $"r{column + 1}_{CurrentRoute}";
                mapGraph.RestorePosition(id, new List<string>());
            }
            if (initialEnemy != null) initialEnemy.gameObject.SetActive(false);
            if (initialDemonCaster != null) initialDemonCaster.gameObject.SetActive(false);
            if (initialDemonBrute != null) initialDemonBrute.gameObject.SetActive(false);
            if (initialShieldSupport != null) initialShieldSupport.gameObject.SetActive(false);
            if (initialFlanker != null) initialFlanker.gameObject.SetActive(false);
            if (initialRoom != null) initialRoom.gameObject.SetActive(false);
            if (initialDistant != null) initialDistant.gameObject.SetActive(false);
            if (portal != null) portal.gameObject.SetActive(false);
            if (initialEnemy != null) Destroy(initialEnemy.gameObject);
            if (initialDemonCaster != null) Destroy(initialDemonCaster.gameObject);
            if (initialDemonBrute != null) Destroy(initialDemonBrute.gameObject);
            if (initialShieldSupport != null) Destroy(initialShieldSupport.gameObject);
            if (initialFlanker != null) Destroy(initialFlanker.gameObject);
            if (initialRoom != null) Destroy(initialRoom.gameObject);
            if (initialDistant != null) Destroy(initialDistant.gameObject);
            if (portal != null) Destroy(portal.gameObject);

            System.Random random = new System.Random(RoomSeed);
            Theme theme = Theme.For(dimension);
            VoxelGeometry.BeginRoom();
            BuildEnvironment(random, theme);
            BuildExitOrPortal();
            VoxelGeometry.FinishRoomBuild();
            ApplyLighting(theme);
            navigation.RemoveData();
            BuildNavigation();
            if (checkpoint == null || checkpoint.Stage == GameState.Playing) SpawnEncounter(EncounterRandom(random));

            flow.SetRoomIdentity(Depth, DimensionName, LocationDepth, RoomInLocation, RoomsInLocation);
            flow.ConfigureEncounter(currentPortal, currentExit, enemies);
            targetLock.RefreshEnemies();
            Debug.Log($"RUN READY seed={runSeed} room_seed={RoomSeed} dimension={DimensionName} location={LocationDepth} room={RoomInLocation}/{RoomsInLocation} arena={ArenaTemplateName} enemies={enemies.Count}");
            Debug.Log($"SANCTUARY available location={LocationDepth} depth={Depth} source=run_start");
        }

        public void PrepareQaSquad()
        {
            flow.ConfigureEncounter(currentPortal, currentExit, new Health[0]);
            foreach (Health enemy in enemies)
                if (enemy != null) Destroy(enemy.gameObject);
            enemies.Clear();
            supportAssigned = true;
            flankerAssigned = true;
            if (specialCoordinator == null) specialCoordinator = currentRoom.gameObject.AddComponent<EnemySpecialCoordinator>();
            System.Random random = new System.Random(RoomSeed);
            enemies.Add(SpawnEnemy(new Vector3(-4.5f, 0.08f, -3f), 0, 3, random, EnemyArchetype.ShieldSupport));
            enemies.Add(SpawnEnemy(new Vector3(4.5f, 0.08f, -1.5f), 1, 3, random, EnemyArchetype.Flanker));
            enemies.Add(SpawnEnemy(new Vector3(0f, 0.08f, -6f), 2, 3, random, EnemyArchetype.OrcGuard));
            flow.ConfigureEncounter(currentPortal, currentExit, enemies);
            targetLock.RefreshEnemies();
            Debug.Log("SQUAD QA READY: deterministic Support+Flanker+Orc encounter; combat remains realtime");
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

            riskSeal = null;
            market = null;
            RoomEvent = null;
            Chief = null;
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
            DropItem.ClearRoom();
            HeroAbilityEffect.ClearRoom();
            CombatProjectile.ClearRoom(runtimeMaterials);
            ReleaseRoomBatches();
            ClearRuntimeMaterials();

            Depth++;
            if (portalTravel)
            {
                LocationDepth++;
                RoomInLocation = 1;
                RoomsInLocation = Mathf.Min(8, 3 + LocationDepth);
                CurrentRoute = RoomRouteType.Battle;
                InitializeMapGraph(SeedForDepth(Depth));
                int nextDimension = planned
                    ? new System.Random(SeedForDepth(Depth) ^ 0x791D67).Next(3)
                    : UnityEngine.Random.Range(0, 3);
                if (nextDimension == (int)dimension) nextDimension = (nextDimension + 1) % 3;
                dimension = (Dimension)nextDimension;
            }
            else
            {
                RoomInLocation++;
                if (!string.IsNullOrEmpty(selectedMapNodeId))
                {
                    CurrentRoute = selectedMapRoute;
                    selectedMapNodeId = null;
                }
            }

            RoomSeed = SeedForDepth(Depth);
            PlanRoom();
            System.Random random = new System.Random(RoomSeed);
            Theme theme = Theme.For(dimension);
            System.Diagnostics.Stopwatch generationWatch = System.Diagnostics.Stopwatch.StartNew();
            VoxelGeometry.BeginRoom();
            BuildEnvironment(random, theme);
            long environmentMs = generationWatch.ElapsedMilliseconds;
            BuildExitOrPortal();
            VoxelGeometry.FinishRoomBuild();
            ApplyLighting(theme);
            long exitAndLightingMs = generationWatch.ElapsedMilliseconds - environmentMs;
            BuildNavigation();
            long navigationMs = generationWatch.ElapsedMilliseconds - environmentMs - exitAndLightingMs;
            SpawnEncounter(EncounterRandom(random));
            long spawnMs = generationWatch.ElapsedMilliseconds - environmentMs - exitAndLightingMs - navigationMs;
            Debug.Log($"ROOM PROFILE environment_ms={environmentMs} exit_lighting_ms={exitAndLightingMs} navigation_ms={navigationMs} spawn_ms={spawnMs} total_ms={generationWatch.ElapsedMilliseconds}");

            flow.SetRoomIdentity(Depth, DimensionName, LocationDepth, RoomInLocation, RoomsInLocation);
            flow.ConfigureEncounter(currentPortal, currentExit, enemies);
            targetLock.RefreshEnemies();
            warrior.ResetForNextRoom();
            playerHealth.Heal(portalTravel ? 30f : RoomRouteOption.EntryHealing);
            cameraRig.ResetView();
            playerController.enabled = true;
            transitioning = false;
            flow.BeginGeneratedRoom();
            Debug.Log($"ROOM ENTERED depth={Depth} dimension={DimensionName} location={LocationDepth} room={RoomInLocation}/{RoomsInLocation} final={(IsFinalRoom ? 1 : 0)} room_seed={RoomSeed} arena={ArenaTemplateName} enemies={enemies.Count}");
        }

        private int SeedForDepth(int depth) => unchecked(runSeed + depth * 7919 + LocationDepth * 104729);

        private void InitializeMapGraph(int? seed = null)
        {
            mapSeed = seed ?? RoomSeed;
            mapGraph = new LocationMapGraph(mapSeed, LocationDepth, RoomsInLocation);
            selectedMapRoute = RoomRouteType.Battle;
            selectedMapNodeId = null;
            Debug.Log($"MAP GRAPH INIT: location={LocationDepth} rooms={RoomsInLocation} seed={mapSeed} nodes={mapGraph.NodeCount}");
        }

        private static int ReadRunSeed()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-runSeed" && int.TryParse(args[i + 1], out int parsed)) return parsed;
            return unchecked((int)DateTime.UtcNow.Ticks) & 0x7fffffff;
        }

        private static bool HasCommandLineFlag(string flag)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i] == flag) return true;
            return false;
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
            shieldSupportTemplate = Instantiate(initialShieldSupport.gameObject, templateRoot.transform);
            shieldSupportTemplate.name = "ShieldSupportTemplate";
            shieldSupportTemplate.SetActive(false);
            flankerTemplate = Instantiate(initialFlanker.gameObject, templateRoot.transform);
            flankerTemplate.name = "FlankerTemplate";
            flankerTemplate.SetActive(false);
            portalTemplate = Instantiate(portal.gameObject, templateRoot.transform);
            portalTemplate.name = "RiftPortalTemplate";
            portalTemplate.SetActive(false);
        }

        private EnemyArchetype ChooseArchetype(System.Random random, int index, int encounterCount)
        {
            if (Depth >= 2 && encounterCount >= 3)
            {
                if (!supportAssigned && index == 0)
                {
                    supportAssigned = true;
                    return EnemyArchetype.ShieldSupport;
                }
                if (Depth >= 3 && !flankerAssigned && index == 1)
                {
                    flankerAssigned = true;
                    return EnemyArchetype.Flanker;
                }
            }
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

        private EnemyArchetypeStats StatsFor(EnemyArchetype kind)
        {
            if (enemyDefinitions != null)
            {
                for (int i = 0; i < enemyDefinitions.Length; i++)
                {
                    EnemyArchetypeDefinition definition = enemyDefinitions[i];
                    if (definition == null || definition.Archetype != kind) continue;
                    return definition.Stats;
                }
            }
            return EnemyArchetypeStats.DefaultFor(kind);
        }

        private Health SpawnEnemy(Vector3 position, int index, int encounterCount, System.Random random, EnemyArchetype? forcedKind = null, bool chieftain = false)
        {
            EnemyArchetype kind = forcedKind ?? ChooseArchetype(random, index, encounterCount);
            EnemyArchetypeStats stats = StatsFor(kind);
            GameObject source = kind == EnemyArchetype.DemonCaster ? demonCasterTemplate :
                kind == EnemyArchetype.DemonBrute ? demonBruteTemplate :
                kind == EnemyArchetype.ShieldSupport ? shieldSupportTemplate :
                kind == EnemyArchetype.Flanker ? flankerTemplate : enemyTemplate;
            GameObject clone = Instantiate(source, currentRoom);
            clone.name = index == 0 ? stats.ObjectName : $"{stats.ObjectName}_{index + 1}";
            clone.transform.position = position;
            clone.transform.rotation = Quaternion.identity;
            clone.transform.localScale *= stats.VisualScale;

            float healthMultiplier = (1f + (Depth - 1) * 0.12f + (LocationDepth - 1) * 0.08f) *
                (CurrentRoute == RoomRouteType.Recovery ? 0.8f : 1f);
            float damage = (stats.AttackDamage + (LocationDepth - 1) * 2f + (RoomInLocation - 1)) *
                (1f + (Depth - 1) * 0.025f) * (CurrentRoute == RoomRouteType.Recovery ? 0.75f : 1f);
            float speed = Mathf.Min(stats.MaximumMoveSpeed, stats.MoveSpeed + (Depth - 1) * 0.06f);
            float windup = Mathf.Max(0.58f, stats.WindupDuration - (Depth - 1) * 0.025f);

            EnemyUnit unit = clone.GetComponent<EnemyUnit>();
            unit.ArenaHalfWidth = roomLayout.Width*.5f;
            unit.Configure(kind, stats.DisplayName);
            if (kind == EnemyArchetype.OrcGuard || kind == EnemyArchetype.OrcBrute ||
                kind == EnemyArchetype.DemonCaster || kind == EnemyArchetype.DemonBrute)
            {
                VoxelGeometry.FitAttachments(clone.transform.Find("VisualRoot/Head"));
                VoxelGeometry.FitAttachments(clone.transform.Find("VisualRoot/Torso"));
            }
            Health health = clone.GetComponent<Health>();
            health.ConfigureMaximum(Mathf.Round(stats.MaximumHealth * healthMultiplier));
            if (kind == EnemyArchetype.DemonCaster || kind == EnemyArchetype.DemonBrute)
            {
                var brain = clone.GetComponent<DemonBrain>();
                brain.ConfigureDifficulty(damage, speed, windup);
                if (kind == EnemyArchetype.DemonBrute)
                {
                    unit.FitBruteWeapon();
                    CreateSwingWarning();
                    brain.ConfigureWarning(swingMaterial);
                }
            }
            else if (kind == EnemyArchetype.ShieldSupport)
                clone.GetComponent<ShieldSupportBrain>().Configure(playerHealth, clone.GetComponent<VoxelActorAnimator>(),
                    clone.transform.Find("VisualRoot"), clone.transform.Find("AttackWarning").gameObject,
                    Variant(crystalSource, new Color(0.2f, 0.9f, 0.85f), 1.8f), damage, speed, windup, specialCoordinator);
            else if (kind == EnemyArchetype.Flanker)
                clone.GetComponent<FlankerBrain>().Configure(playerHealth, clone.GetComponent<VoxelActorAnimator>(),
                    clone.transform.Find("VisualRoot"), clone.transform.Find("AttackWarning").gameObject,
                    Variant(runeSource, new Color(1f, 0.25f, 0.16f), 1.6f), damage, speed, windup, specialCoordinator);
            else
            {
                var brain = clone.GetComponent<OrcBrain>();
                brain.ConfigureDifficulty(damage, speed, windup);
                CreateSwingWarning();
                brain.ConfigureWarning(swingMaterial);
            }
            float eliteChance = Mathf.Min(0.35f, 0.04f + Depth * 0.025f);
            // Sanctuary promises one weakened opponent, even at high depth.
            bool elite = CurrentRoute == RoomRouteType.Elite ||
                (CurrentRoute == RoomRouteType.Battle && Depth >= 2 && random.NextDouble() < eliteChance);
            if (elite) unit.PromoteToElite();
            if (chieftain)
            {
                clone.name = "AshChieftain";
                clone.transform.localScale *= 1.14f;
                unit.IsChieftain = true;
                health.ConfigureMaximum(Mathf.Round(health.Maximum * 1.32f));
                Chief = clone.AddComponent<AshChieftain>();
                Chief.Build(Variant(stoneSource, new Color(.15f,.08f,.18f)),
                    Variant(runeSource,new Color(1f,.14f,.045f),.95f),unit.EliteMaterial);
            }
            clone.SetActive(true);
            Debug.Log($"ENEMY SPAWN: kind={kind} name={clone.name} elite={(elite ? 1 : 0)} hp={health.Maximum:0} damage={(elite ? damage * 1.25f : damage):0.0}");
            return health;
        }

        private Health SpawnBoss()
        {
            GameObject clone = Instantiate(demonBruteTemplate, currentRoom);
            bool colossus = dimension == Dimension.Nether;
            bool serpent = dimension == Dimension.End;
            clone.name = serpent ? "VoidSerpent" : colossus ? "InfernalColossus" : "RiftWarden";
            clone.transform.position = new Vector3(0f, 0.08f, -3.5f);
            clone.transform.rotation = Quaternion.identity;
            if (serpent) clone.transform.localScale = Vector3.one;
            else clone.transform.localScale *= colossus ? 1.54f : 1.32f;

            DemonBrain ordinaryBrain = clone.GetComponent<DemonBrain>();
            if (ordinaryBrain != null)
            {
                ordinaryBrain.enabled = false;
                Destroy(ordinaryBrain);
            }

            EnemyUnit unit = clone.GetComponent<EnemyUnit>();
            unit.Configure(EnemyArchetype.DemonBrute, serpent ? "VOID SERPENT" : colossus ? "INFERNAL COLOSSUS" : "RIFT WARDEN");
            unit.IsSerpent = serpent;
            unit.IsColossus = colossus;
            Health health = clone.GetComponent<Health>();
            health.ConfigureMaximum(RoomRouteOption.BossHealth(CurrentRoute, Depth, LocationDepth));

            Transform visualRoot = clone.transform.Find("VisualRoot");
            Transform warning = clone.transform.Find("AttackWarning");
            VoxelActorAnimator actorAnimator = clone.GetComponentInChildren<VoxelActorAnimator>(true);
            if (serpent)
            {
                // Reuse the encounter and health components, remove the biped from the active rig.
                actorAnimator.enabled = false;
                actorAnimator = null;
                visualRoot.gameObject.SetActive(false);
                visualRoot.name = "UnusedBiped";
                visualRoot = RiftMarket.Joint(clone.transform,"VisualRoot",Vector3.zero);
            }
            BossBrain boss = clone.AddComponent<BossBrain>();
            float damage = 24f + (Depth - 1) * 0.8f + (LocationDepth - 1) * 2f;
            float speed = Mathf.Min(3.8f, 3.2f + (Depth - 1) * 0.03f);
            Material projectile = Variant(runeSource, Theme.For(dimension).Rune, 1.8f);
            CombatProjectile.Prepare(ProjectileStyle.Fire, projectile, 16, false);
            boss.Configure(playerHealth, actorAnimator, visualRoot, warning != null ? warning.gameObject : null,
                projectile, damage, speed, Depth);
            if (!serpent)
            {
                CreateSwingWarning();
                boss.ConfigureWarning(swingMaterial);
                BossVisualBuilder.Build(visualRoot, DimensionName);
            }
            else
            {
                var lane = new Material(Resources.Load<Shader>("SerpentLane"));
                runtimeMaterials.Add(lane);
                boss.ConfigureSerpent(new VoidSerpent(clone.transform,visualRoot,currentRoom,lane,
                    Variant(stoneDarkSource,new Color32(39,27,73,255)),
                    Variant(stoneSource,new Color32(94,71,164,255)),
                    Variant(runeSource,new Color32(178,106,255,255),.36f),
                    Variant(crystalSource,new Color32(99,250,242,255),1.2f),
                    Variant(floorASource,new Color32(244,228,198,255),.1f)));
            }
            if (colossus)
                boss.ConfigureEruption(new InfernalEruption(currentRoom,
                    Variant(runeSource,new Color(1f,.22f,.01f),1.25f),
                    Variant(crystalSource,new Color(1f,.68f,.13f),.8f),
                    Variant(stoneSource,new Color(.18f,.075f,.10f)),swingMaterial));
            clone.SetActive(true);
            Debug.Log($"BOSS SPAWN: name={clone.name} dimension={DimensionName} location={LocationDepth} depth={Depth} hp={health.Maximum:0} damage={damage:0.0} speed={speed:0.00}");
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
            currentPortal.Landmark = landmark;
            if (dimension == Dimension.End) currentPortal.UseOrbit();
            currentExit = null;
        }

        private RiftMarket market;
        internal MarketStation NearbyStation =>
            market != null && (RoomEvent == null || RoomEvent.State != RiftEvent.Stage.Running)
                ? market.NearestStation : MarketStation.None;
        internal AshChieftain Chief { get; private set; }
        internal RiftEvent RoomEvent { get; private set; }
        internal OldGong Gong { get; private set; }

        internal void ShowMarket()
        {
            if (market != null || currentRoom == null) return;
            var root = new GameObject("RiftMarket");
            root.transform.SetParent(currentRoom,false);
            market = root.AddComponent<RiftMarket>();
            var ink = Variant(stoneSource, new Color(.09f,.12f,.20f));
            var gold = Variant(runeSource, new Color(1f,.58f,.12f),.65f);
            var mint = Variant(crystalSource, new Color(.32f,1f,.88f),1.2f);
            bool camp = RoomInLocation == RoomsInLocation - 1;
            if (RoomInLocation == 2 || camp)
            {
                RoomEvent = root.AddComponent<RiftEvent>();
                RoomEvent.Build(flow, camp, ink, gold, camp
                    ? Variant(runeSource, new Color(1f,.22f,.035f),1.2f) : mint);
            }
            market.Build(flow, playerHealth.transform, ink,
                Variant(stoneSource, new Color(.12f,.48f,.5f)), gold, mint,
                RoomInLocation == 1 ? Variant(runeSource,new Color(.95f,.14f,.34f),.8f) : null);
        }

        private GameObject riskSeal;
        internal void BeginRisk(int tier)
        {
            Debug.Log($"INSTABILITY active tier={tier} depth={Depth} reward={flow.Record.RiskGold}");
            Material violet = Variant(runeSource,new Color(.74f,.22f,1f),.95f);
            if (tier == 2 || tier == 5)
            {
                foreach (Health enemy in enemies)
                {
                    if (enemy == null || !enemy.AddShield(Mathf.Ceil(enemy.Maximum*.25f),30f)) continue;
                    enemy.GetComponent<EnemyUnit>()?.ShowShield(violet);
                    if (RunSaveSystem.IsQaIsolated)
                        Debug.Log($"FRACTURE ward target={enemy.name} shield={enemy.CurrentShield:0} max={enemy.Maximum:0}");
                }
            }
            var mount = RiftMarket.Joint(currentRoom,"RiftFracture",Vector3.zero);
            RiftShardMesh effects = null;
            if (sceneryMaterial != null)
            {
                var shards = new Mesh { name = "AnimatedRift" };
                roomBatches.Add(shards);
                effects = new RiftShardMesh(mount,sceneryMaterial,shards);
            }
            mount.gameObject.AddComponent<RiftFracture>().Initialize(flow,tier,roomLayout.Width,enemies,violet,
                tier < 3 ? null : Variant(runeSource,new Color(1f,.65f,.27f),1.05f),effects);
        }

        internal void ShowRisk(bool enabled)
        {
            if (enabled && riskSeal == null && currentExit != null)
            {
                var seal = RiftMarket.Joint(currentExit.transform,"UnstableSeal",new Vector3(0,2.4f,.55f));
                riskSeal = seal.gameObject;
                var violet = Variant(crystalSource,new Color(.83f,.22f,1f),1.2f);
                var core = Variant(runeSource,new Color(1f,.72f,.94f),.8f);
                seal.localRotation = Quaternion.Euler(0,0,45);
                foreach (var side in new[]{-1,1})
                {
                    RiftMarket.Part(seal,"Seal",Vector3.right*.52f*side,new Vector3(.105f,1.14f,.12f),violet);
                    RiftMarket.Part(seal,"Seal",Vector3.up*.52f*side,new Vector3(.96f,.105f,.12f),violet);
                    RiftMarket.Part(seal,"Shard",new Vector3(.87f*side,-.87f*side,0),Vector3.one*.2f,violet);
                }
                RiftMarket.Part(seal,"Core",Vector3.zero,Vector3.one*.48f,core);
            }
            if (riskSeal != null) riskSeal.SetActive(enabled);
        }

        private static readonly Vector3 ExitPoint = new Vector3(0,0,-11.25f);
        private Material rootBark, rootMoss;
        private WorldLandmark landmark;
        private void BuildRoomExit()
        {
            GameObject root = new GameObject("RoomExit");
            root.transform.position = ExitPoint;
            bool grove = dimension == Dimension.Overworld;
            Material stone = Variant(stoneSource, Theme.For(dimension).Stone);
            Material dark = Variant(stoneDarkSource, Theme.For(dimension).StoneDark);
            bool orbit = dimension == Dimension.End;
            Material glowMaterial = Variant(crystalSource, Theme.For(dimension).Rune, grove ? 1.15f : .89f);

            MakeCube("ExitPillarL", root.transform, new Vector3(-2.1f, 1.65f, 0f), new Vector3(0.75f, 3.3f, 0.85f), stone, true);
            MakeCube("ExitPillarR", root.transform, new Vector3(2.1f, 1.65f, 0f), new Vector3(0.75f, 3.3f, 0.85f), stone, true);
            var lintel = MakeCube("ExitLintel", root.transform, new Vector3(0f, 3.45f, 0f), new Vector3(4.95f, 0.55f, 1.05f), dark, true);
            // Keep the doorway collider unchanged, with the arc taking the place of the crossbar.
            if (orbit) lintel.GetComponent<Renderer>().enabled = false;
            GameObject gate = new GameObject("ExitGate");
            gate.transform.SetParent(root.transform, false);
            // The original collision volume completes its full 3.25 m stroke.
            var slab = gate.AddComponent<BoxCollider>();
            slab.center = new Vector3(0f,1.45f,0f);
            slab.size = new Vector3(3.5f,2.9f,.32f);
            var grille = RiftMarket.Joint(gate.transform,"Grille",Vector3.zero);
            MakeCube("GateSlab", grille, slab.center, slab.size, dark, false);
            if (orbit)
            {
                var seal = RiftMarket.Joint(grille,"MoonSeal",new Vector3(0,1.58f,.28f));
                seal.localRotation = Quaternion.Euler(0,0,45);
                MakeCube("Stone",seal,Vector3.zero,new Vector3(1.46f,1.46f,.17f),stone,false);
                MakeCube("Edge",seal,Vector3.forward*.14f,new Vector3(1f,1f,.14f),glowMaterial,false);
                MakeCube("Socket",seal,Vector3.forward*.24f,new Vector3(.74f,.74f,.1f),dark,false);
                MakeCube("Centre",seal,Vector3.forward*.32f,new Vector3(.26f,.26f,.12f),glowMaterial,false);
            }
            else
                for (int i = -3; i <= 3; i++)
                {
                    MakeCube($"GateBar_{i}",grille,new Vector3(i*.48f,1.45f,.2f),
                        new Vector3(grove ? .43f : .39f,2.75f,.12f),grove ? rootBark : stone,false);
                    if (!grove)
                        MakeCube("Slit",grille,new Vector3(i*.48f,1.26f,.28f),
                            new Vector3(.116f,1.9f-.24f*Mathf.Abs(i),.06f),glowMaterial,false);
                }
            if (grove)
            {
                foreach (float y in new[] {.4f,2.45f})
                    MakeCube("Strap",grille,new Vector3(0,y,.28f),new Vector3(3.45f,.18f,.09f),dark,false);
                var seal = RiftMarket.Joint(grille,"Seal",new Vector3(0,1.56f,.71f));
                seal.localRotation=Quaternion.Euler(0,0,45);
                MakeCube("Border",seal,Vector3.zero,new Vector3(.82f,.82f,.09f),glowMaterial,false);
                MakeCube("Inset",seal,Vector3.forward*.06f,new Vector3(.65f,.65f,.1f),dark,false);
                MakeCube("Core",seal,Vector3.forward*.14f,new Vector3(.28f,.28f,.08f),glowMaterial,false);
            }
            var readyGlow = MakeCube("ExitReady",root.transform, new Vector3(0f,grove ? 3.15f : 3.45f,.58f),
                new Vector3(3.7f,.12f,.08f),glowMaterial,false);
            Light exitLight = MakePointLight("ExitLight", root.transform, new Vector3(0f, 2.1f, 1f), Theme.For(dimension).Rune, 2.2f, 7f);

            currentExit = root.AddComponent<RoomExitController>();
            currentExit.Configure(playerHealth.transform, this);
            currentExit.Landmark = landmark;
            if (orbit)
            {
                readyGlow.transform.localPosition = new Vector3(0,.08f,.48f);
                readyGlow.transform.localScale = new Vector3(3.21f,.09f,.26f);
            }
            if (grove) currentExit.BindingRoots = OvergrownCourt.Bindings(root.transform,rootBark,rootMoss);
            currentExit.ConfigureVisuals(gate.transform, readyGlow, exitLight, grille);
            readyGlow.SetActive(false);
            if (grove)
            {
                exitLight.transform.localPosition = new Vector3(0,3.55f,2.4f);
                exitLight.intensity = 4.2f;
            }
            exitLight.enabled = grove;
            currentPortal = null;
        }

        private void SpawnEncounter(System.Random random)
        {
            supportAssigned = false;
            flankerAssigned = false;
            specialCoordinator = null;
            if (IsFinalRoom)
            {
                enemies.Add(SpawnBoss());
                return;
            }

            specialCoordinator = currentRoom.gameObject.AddComponent<EnemySpecialCoordinator>();

            var points = new Vector3[RoomPlan.Capacity];
            for (int i=0; i<points.Length; ++i) points[i] = roomPlan.Patrol(i,planned);
            // The first Ring Court keeps its two reference positions. Old saves consume exactly
            // the former scene stream, including its shuffle before rolling the elite chance.
            bool opening = planned && Depth == 1;
            if (opening && ArenaTemplate == ArenaTemplateKind.RingCourt)
                (points[1],points[2]) = (points[2],points[1]);
            for (int i = 0; !opening && roomPlan.Squad == SquadKind.Patrol && i < points.Length; i++)
            {
                int other = random.Next(i, points.Length);
                (points[i], points[other]) = (points[other], points[i]);
            }
            int count = RoomRouteOption.SquadSize(CurrentRoute, RoomInLocation, LocationDepth);
            for (int i = 0; i < count; i++)
            {
                bool leader = CurrentRoute == RoomRouteType.Elite && i == count - 1;
                bool formation = roomPlan.Squad != SquadKind.Patrol;
                Vector3 position = leader ? RoomPlan.Front
                    : formation ? roomPlan.Position(i,count,RoomSeed) : points[i];
                EnemyArchetype? kind = leader ? EnemyArchetype.OrcBrute
                    : formation ? roomPlan.Fighter(i,count,dimension != Dimension.Overworld) : null;
                enemies.Add(SpawnEnemy(position,i,count,random,kind,leader));
            }
            if (CurrentRoute == RoomRouteType.Battle && ArenaTemplate == ArenaTemplateKind.SplitGallery &&
                (roomPlan.Squad == SquadKind.Pincer || roomPlan.Squad == SquadKind.Convoy) &&
                !enemies[0].GetComponent<EnemyUnit>().IsElite)
            {
                var mount = new GameObject("OldGong");
                mount.transform.SetParent(currentRoom,false);
                Gong = mount.AddComponent<OldGong>();
                Gong.Build(playerHealth,enemies[0],ArenaTemplateBuilder.GalleryGongMount,
                    Variant(stoneDarkSource,new Color32(73,45,43,255)),
                    Variant(runeSource,new Color32(242,167,60,255),.23f),
                    Variant(stoneSource,new Color32(169,81,35,255)),
                    Variant(runeSource,new Color32(255,215,104,255),1.25f));
                if (Gong.Dash) enemies[0].GetComponent<FlankerBrain>().DelayFirstDash();
            }
            Debug.Log($"ROUTE ENCOUNTER: route={CurrentRoute} enemies={count} reward_multiplier={CurrentRouteReward:0.00}");
        }

        private void BuildEnvironment(System.Random random, Theme theme)
        {
            Material stone = Variant(stoneSource, theme.Stone);
            Material stoneDark = Variant(stoneDarkSource, theme.StoneDark);
            Material floorA = Variant(floorASource, theme.FloorA);
            Material floorB = Variant(floorBSource, theme.FloorB);
            Material floorEdge = Variant(floorASource, Color.Lerp(theme.FloorA,theme.StoneDark,.35f));
            Material floorCenter = Variant(floorBSource, Color.Lerp(theme.FloorA,theme.FloorB,.48f));
            Material rune = Variant(runeSource, theme.Rune, 0.32f);
            Material inlay = Variant(stoneSource, Color.Lerp(theme.FloorB, theme.Rune, .38f), .045f);
            ArenaSparks.SetTheme(rune, Color.Lerp(theme.Crystal, Color.white, 0.33f));
            Material crystal = Variant(crystalSource, theme.Crystal, 1.25f);
            Material flame = Variant(runeSource, theme.Rune, 1.35f);

            torchLights.Clear();
            Gong = null;
            currentRoom = new GameObject($"Room_{dimension}_L{LocationDepth}_R{RoomInLocation}_{RoomSeed}").transform;
            int runeAxis = random.Next(0,2);
            int runeOffset = random.Next(2,5);
            var layout = ArenaLayout.Choose(ArenaTemplate,planned && !IsFinalRoom,random);
            roomLayout = layout;
            if (cameraRig != null) cameraRig.FrameRoom(layout);
            int extra = layout.Extension;
            MakeCube("SolidFoundation", currentRoom, new Vector3(0f, -.65f, 0f),
                new Vector3(layout.Width+2, 1.3f, 27f), stoneDark, true);
            bool grove = dimension == Dimension.Overworld;
            rootBark = grove ? Variant(stoneDarkSource,new Color32(142,78,43,255)) : null;
            rootMoss = grove ? Variant(floorBSource,new Color32(111,157,63,255)) : null;
            var trim = grove ? Variant(stoneSource,new Color32(203,173,124,255)) : stone;
            bool furnace = dimension == Dimension.Nether;
            if (!grove)
                trim = Variant(stoneSource, furnace ? new Color32(194,109,66,255) : new Color32(201,210,239,255));
            foreach (var tile in new[] {floorA,floorB,floorEdge,floorCenter})
                tile.SetFloat("_Smoothness",furnace ? .04f : .07f);
            if (grove)
            {
                if (!IsFinalRoom)
                    OvergrownCourt.Arch(currentRoom,ExitPoint,stone,stoneDark,trim,rootBark,rootMoss,
                        Variant(floorASource,theme.Foliage),flame);
                if (ArenaTemplate == ArenaTemplateKind.RingCourt)
                    OvergrownCourt.RingDetails(currentRoom,layout,rootBark,rootMoss,trim);
            }
            var accent = grove ? rootMoss : Variant(crystalSource,
                furnace ? new Color32(255,123,40,255) : new Color32(113,225,249,255), .9f);
            landmark = WorldLandmark.Build(currentRoom,DimensionName,ExitPoint,stone,stoneDark,
                grove ? rootMoss : trim,accent,IsFinalRoom,extra);
            ArenaTemplateBuilder.BuildFloor(currentRoom, layout, runeAxis, runeOffset, floorA, floorB, floorEdge, floorCenter,
                inlay,grove ? rootMoss : stoneDark);
            ArenaTemplateBuilder.BuildWallsAndCover(ArenaTemplate, currentRoom, layout, stone, stoneDark,
                trim, grove ? stoneDark : trim);

            // The gate stands forward of the north wall. Fill the pocket behind
            // both posts all the way to the wall, including the portal rooms.
            // Open exits trigger on approach, before the player reaches this backstop.
            var backstop = new GameObject("ExitBackstop").AddComponent<BoxCollider>();
            backstop.transform.SetParent(currentRoom, false);
            backstop.center = ExitPoint + new Vector3(0f, 1.5f, -1.25f);
            backstop.size = new Vector3(5f, 3.5f, 2f);

            BuildTorch(currentRoom, new Vector3(-4.5f, 0f, -12.1f), stoneDark, flame, theme.Rune);
            BuildTorch(currentRoom, new Vector3(4.5f, 0f, -12.1f), stoneDark, flame, theme.Rune);
            BuildTorch(currentRoom, new Vector3(-12.1f-extra, 0f, -3f), stoneDark, flame, theme.Rune);
            BuildTorch(currentRoom, new Vector3(12.1f+extra, 0f, -3f), stoneDark, flame, theme.Rune);
            BuildBiomeDetails(extra, theme, stone, stoneDark, crystal);
            if (!IsFinalRoom)
            {
                var cluster = Variant(crystalSource,new Color32(255,154,49,255),.4f);
                destructibleArena = DestructibleArenaSystem.Build(currentRoom,DimensionName,RoomSeed,stoneDark,cluster,layout);
            }
            else destructibleArena = null;
            arenaHazards = IsFinalRoom ? null : ArenaHazardSystem.Build(currentRoom, DimensionName, RoomSeed,
                playerHealth, rune, layout, destructibleArena, roomPlan);

            ArenaTemplateBuilder.BuildRubble(currentRoom,random,stone,stoneDark,layout,arenaHazards,destructibleArena);
            currentDistant = DimensionBackdrop.Build(null, DimensionName, RoomSeed, stone, stoneDark, rune);

            staticEnvironmentRenderers = 0;
            dynamicEnvironmentRenderers = 0;
            BatchStaticEnvironment(currentRoom);
            BatchStaticEnvironment(currentDistant);

            // The entire perimeter is already one combined mesh. Room cleanup
            // releases both native buffers along with the ordinary static batches.
            var sceneryShader = Resources.Load<Shader>("RiftScenery");
            if (sceneryShader != null && sceneryShader.isSupported)
            {
                var scenery = sceneryMaterial = new Material(sceneryShader);
                runtimeMaterials.Add(scenery);
                roomBatches.Add(new RiftScenery(RoomSeed).Build(currentDistant,DimensionName,scenery,extra,ArenaTemplate));
            }
        }

        private void BatchStaticEnvironment(Transform root)
        {
            UnityEngine.Profiling.Profiler.BeginSample("RiftRun.StaticBatch");
            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>();
            List<GameObject> batchObjects = new List<GameObject>(renderers.Length);
            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer renderer = renderers[i];
                if (renderer.GetComponentInParent<AmbientVoxel>() != null ||
                    renderer.GetComponentInParent<WorldLandmark>() != null ||
                    renderer.GetComponentInParent<DestructibleArenaSystem>() != null ||
                    renderer.GetComponentInParent<DestructibleProp>() != null ||
                    renderer.GetComponentInParent<ArenaHazardSystem>() != null)
                {
                    dynamicEnvironmentRenderers++;
                    continue;
                }
                batchObjects.Add(renderer.gameObject);
                staticEnvironmentRenderers++;
            }
            // Static batching creates native meshes separate from the source meshes.
            // Track only filters whose meshes Unity actually replaced during this call.
            var filters = new MeshFilter[batchObjects.Count];
            var inputs = new HashSet<Mesh>();
            for (int i = 0; i < filters.Length; ++i)
            {
                filters[i] = batchObjects[i].GetComponent<MeshFilter>();
                if (filters[i] != null) inputs.Add(filters[i].sharedMesh);
            }
            if (!VoxelGeometry.InspectSurfaces) StaticBatchingUtility.Combine(batchObjects.ToArray(), root.gameObject);
            foreach (var filter in filters)
            {
                if (filter == null) continue;
                var mesh = filter.sharedMesh;
                if (mesh != null && !inputs.Contains(mesh)) roomBatches.Add(mesh);
            }
            UnityEngine.Profiling.Profiler.EndSample();
        }

        private void BuildTorch(Transform parent, Vector3 position, Material dark, Material flame, Color lightColor)
        {
            LowCover("TorchBase", parent, position + new Vector3(0f, 0.25f, 0f), new Vector3(0.75f, 0.5f, 0.75f), dark, .5f);
            MakeCube("TorchStem", parent, position + new Vector3(0f, 0.95f, 0f), new Vector3(0.18f, 1.25f, 0.18f), dark, true);
            MakeCube("TorchBowl", parent, position + new Vector3(0f, 1.55f, 0f), new Vector3(0.65f, 0.22f, 0.65f), dark, true);
            Light light = MakePointLight("TorchLight", parent, position + new Vector3(0f, 2f, 0f), lightColor, 2.4f, 7f);
            torchLights.Add(light);
            GameObject flameObject = MakeCube("TorchFlame", parent, position + new Vector3(0f, 1.95f, 0f), new Vector3(0.36f, 0.72f, 0.36f), flame, false);
            flameObject.AddComponent<AmbientVoxel>().Configure(0.05f, 35f, true, light);
        }

        private void BuildBiomeDetails(int extra, Theme theme, Material stone, Material dark, Material crystal)
        {
            Material foliage = Variant(floorBSource, theme.Foliage);
            Material stems = Variant(stoneDarkSource, theme.Stem);
            Material flowers = Variant(runeSource, theme.Rune, 0.25f);
            for (int i = 0; i < 14; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float z = -10f + (i / 2) * 3.1f;
                Vector3 p = new Vector3(side * (11.2f + extra + (i % 3) * 0.35f), 0f, z);
                if (dimension == Dimension.Overworld)
                {
                    MakeCube($"PlantStem_{i}", currentRoom, p + new Vector3(0f, 0.32f, 0f), new Vector3(0.12f, 0.64f, 0.12f), stems, false);
                    MakeCube($"MossPatch_{i}", currentRoom, p + new Vector3(0f, 0.055f, 0f), new Vector3(1.1f, 0.045f, 0.85f), foliage, false);
                    for (int leaf = 0; leaf < 3; leaf++)
                    {
                        float leafAngle = i * 37f + leaf * 120f;
                        Vector3 offset = Quaternion.Euler(0f, leafAngle, 0f) * new Vector3(0.2f, 0f, 0f);
                        GameObject leafObject = MakeCube($"PlantLeaf_{i}_{leaf}", currentRoom,
                            p + offset + new Vector3(0f, 0.55f + leaf * 0.18f, 0f),
                            new Vector3(0.62f - leaf * 0.1f, 0.16f, 0.32f), foliage, false);
                        leafObject.transform.localRotation = Quaternion.Euler(0f, leafAngle, leaf % 2 == 0 ? 8f : -8f);
                    }
                    if (i % 3 == 0)
                        MakeCube($"PlantFlower_{i}", currentRoom, p + new Vector3(0f, 1.16f, 0f), new Vector3(0.22f, 0.22f, 0.22f), flowers, false);
                }
                else if (dimension == Dimension.Nether)
                {
                    MakeCube($"Basalt_{i}", currentRoom, p + new Vector3(0f, 0.7f + (i % 3) * 0.25f, 0f),
                        new Vector3(0.65f, 1.4f + (i % 3) * 0.5f, 0.65f), stone, false);
                    MakeCube($"Lava_{i}", currentRoom, new Vector3(side * (12.02f+extra), .065f, z),
                        new Vector3(.44f, .042f, 2.3f), crystal, false);
                    for (int j=-1;j<=1;j++)
                        MakeCube("VentBar", currentRoom, new Vector3(side*(12.02f+extra),.109f,z+j*.58f),
                            new Vector3(.6f,.054f,.13f), dark, false);
                }
                else
                {
                    GameObject shard = MakeCube($"EndShard_{i}", currentRoom, p + new Vector3(0f, 1f + (i % 3) * 0.35f, 0f),
                        new Vector3(0.55f, 2f + (i % 3) * 0.7f, 0.55f), crystal, false);
                    shard.GetComponent<MeshFilter>().sharedMesh = VoxelGeometry.Crystal;
                    shard.transform.localRotation = Quaternion.Euler((i % 2) * 12f, i * 23f, side * 12f);
                    if (i % 2 == 0) shard.AddComponent<AmbientVoxel>().Configure(0.14f, 8f, false);
                }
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
            sceneryMaterial = null;
        }

        private void ReleaseRoomBatches()
        {
            foreach (var mesh in roomBatches)
                if (mesh != null) Destroy(mesh);
            roomBatches.Clear();
        }

        private void BuildNavigation()
        {
            // RemoveData detaches the surface without releasing its generated data.
            // Never take ownership of the initial scene asset.
            var previous = navigation.navMeshData;
            navigation.BuildNavMesh();
            if (navigation.navMeshData == previous) return;
            if (runtimeNavigation != null) Destroy(runtimeNavigation);
            runtimeNavigation = navigation.navMeshData;
        }

        private Material swingMaterial;

        private void CreateSwingWarning()
        {
            if (swingMaterial != null) return;
            var shader = Resources.Load<Shader>("MeleeWarning");
            if (shader == null || !shader.isSupported) return;
            swingMaterial = new Material(shader);
        }

        private Material sky;
        private Texture2D canopy;
        private void OnDestroy()
        {
            GameSettings.Changed -= ApplyLightBudget;
            ClearRuntimeMaterials();
            ReleaseRoomBatches();
            VoxelGeometry.ReleaseRooms();
            if (runtimeNavigation != null) Destroy(runtimeNavigation);
            if (sky != null) Destroy(sky);
            if (canopy != null) Destroy(canopy);
            AbilitySigil.ReleaseMaterial();
            VolleyPlan.ReleaseMaterial();
            if (swingMaterial != null) Destroy(swingMaterial);
        }

        private void ApplyLighting(Theme theme)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(theme.Ambient, Color.white, 0.17f);
            RenderSettings.ambientEquatorColor = theme.Ambient * 0.92f;
            RenderSettings.ambientGroundColor = Color.Lerp(theme.StoneDark, theme.Ambient, 0.48f);
            if (sky == null)
            {
                var shader = Resources.Load<Shader>("RiftHorizon");
                if (shader != null && shader.isSupported)
                {
                    sky = new Material(shader);
                    RenderSettings.skybox = sky;
                }
            }
            if (sky != null)
            {
                bool day = dimension == Dimension.Overworld;
                bool lava = dimension == Dimension.Nether;
                sky.SetColor("_Sky", day ? new Color(.065f,.47f,.78f) :
                    lava ? new Color(.18f,.065f,.15f) : new Color(.10f,.075f,.265f));
                sky.SetColor("_Haze", day ? new Color(.54f,.795f,.91f) :
                    lava ? new Color(.92f,.355f,.185f) : new Color(.565f,.33f,.79f));
                sky.SetColor("_Deep", day ? new Color(.18f,.38f,.54f) : theme.Fog);
                sky.SetColor("_Rim", day ? theme.Sun : theme.Rune);
                sky.SetFloat("_Biome", (int)dimension);
            }
            RenderSettings.fog = true;
            RenderSettings.fogColor = theme.Fog;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = theme.FogDensity;
            if (sun == null) return;
            ApplyLightBudget();
            sun.color = theme.Sun;
            sun.intensity = theme.SunIntensity;
            sun.transform.rotation = Quaternion.Euler(theme.SunPitch, theme.SunYaw, 0f);
            if (dimension == Dimension.Overworld && canopy == null) canopy = OvergrownCourt.Canopy(sun);
            sun.cookie = dimension == Dimension.Overworld ? canopy : null;
        }

        /// <summary>Captures the full active-run state for saving.</summary>
        public RunSaveData CaptureRunSaveData()
        {
            if (playerHealth == null || warrior == null || flow == null) return null;

            var data = new RunSaveData
            {
                Hero = warrior.Class,
                Stage = flow.State,
                Elapsed = flow.RunTime,
                MapSeed = mapSeed,
                NextNode = selectedMapNodeId,
                Sanctuary = SanctuaryAvailable,
                Depth = Depth,
                LocationDepth = LocationDepth,
                RoomInLocation = RoomInLocation,
                RoomsInLocation = RoomsInLocation,
                RunSeed = runSeed,
                PlanVersion = planned ? 1 : 0,
                ArenaId = (int)roomPlan.Arena,
                SquadId = (int)roomPlan.Squad,
                Dimension = DimensionName,
                PlayerHP = playerHealth.Current,
                PlayerMaxHP = playerHealth.Maximum,
                PlayerLevel = warrior.Progression.CurrentLevel,
                PlayerXP = warrior.Progression.CurrentExperience,
                PendingChoices = warrior.Progression.PendingChoices,
                SecondaryVariant = warrior.SecondaryAbilityVariant,
                CurrentRoute = (int)CurrentRoute,
                CurrentMapNode = mapGraph != null && mapGraph.CurrentNode != null ? mapGraph.CurrentNode.Id : null,
            };

            flow.Record.SaveTo(data, warrior.AttackCount);
            warrior.Progression.SaveProgress(data);
            if (warrior.Progression.Relics != null)
            {
                if (flow.State == GameState.RelicDraft && warrior.Progression.Relics.CurrentDraft != null)
                    foreach (var card in warrior.Progression.Relics.CurrentDraft)
                        data.OfferedRelics.Add(card.Id.ToString());
                foreach (var relic in warrior.Progression.Relics.ActiveRelics)
                    data.ActiveRelics.Add(relic.Id.ToString());
            }

            if (mapGraph != null)
            {
                foreach (var node in mapGraph.Nodes)
                {
                    if (node.Visited) data.VisitedMapNodes.Add(node.Id);
                }
            }

            return data;
        }

        private void RestoreRoom(RunSaveData data)
        {
            runSeed = data.RunSeed;
            dimension = (Dimension)System.Enum.Parse(typeof(Dimension), data.Dimension, true);
            Depth = data.Depth;
            LocationDepth = data.LocationDepth;
            RoomInLocation = data.RoomInLocation;
            RoomsInLocation = data.RoomsInLocation;
            CurrentRoute = (RoomRouteType)data.CurrentRoute;
            SanctuaryAvailable = data.Sanctuary;
        }

        internal void RestoreHero(RunSaveData data)
        {
            warrior.RestoreSecondaryVariant(data.SecondaryVariant);
            warrior.Progression.RestoreProgress(data);
            playerHealth.RestoreSavedHealth(data.PlayerMaxHP, data.PlayerHP);
        }

        public string QaTel()
        {
            string ambientMotion = "ambient_sample=None";
            if (currentRoom != null)
            {
                AmbientVoxel[] ambientVoxels = currentRoom.GetComponentsInChildren<AmbientVoxel>();
                if (ambientVoxels.Length > 0)
                {
                    Transform sample = ambientVoxels[0].transform;
                    ambientMotion = $"ambient_sample={sample.name} ambient_y={sample.localPosition.y:0.000} ambient_yaw={sample.localEulerAngles.y:0.00}";
                }
            }
            return $"depth={Depth} dimension={DimensionName} location={LocationDepth} room={RoomInLocation}/{RoomsInLocation} final={(IsFinalRoom ? 1 : 0)} room_seed={RoomSeed} arena={ArenaTemplateName} route={CurrentRoute} route_reward={CurrentRouteReward:0.00} sanctuary_available={(SanctuaryAvailable ? 1 : 0)} enemies={flow.EnemiesRemaining} portal={(currentPortal != null && currentPortal.IsActive ? 1 : 0)} exit={(currentExit != null && currentExit.IsActive ? 1 : 0)} batch_static={staticEnvironmentRenderers} batch_dynamic={dynamicEnvironmentRenderers} {ambientMotion} {(specialCoordinator != null ? specialCoordinator.QaTel() : "special_owner=None")} {(destructibleArena != null ? destructibleArena.QaTel() : "props=none")} {(arenaHazards != null ? arenaHazards.QaTel() : "hazards=none")} {(cameraRig != null ? cameraRig.QaTel() : "camera=None")} {(mapGraph != null ? mapGraph.QaTel() : "map=None")} drop_active={DropSystem.QaTel()}";
        }

        private sealed class Theme
        {
            public Color Stone, StoneDark, FloorA, FloorB, Rune, Crystal, Ambient, Sun, Fog, Foliage, Stem;
            public float SunIntensity, SunPitch, SunYaw, FogDensity;

            public static Theme For(Dimension dimension)
            {
                if (dimension == Dimension.Nether) return new Theme
                {
                    Stone = Rgb("595363"), StoneDark = Rgb("282837"), FloorA = Rgb("504D56"), FloorB = Rgb("625E62"),
                    Rune = Rgb("FF9A3D"), Crystal = Rgb("FF5538"), Ambient = Rgb("91A4CA"), Sun = Rgb("FFD7AE"), SunIntensity = 1.12f,
                    Fog = Rgb("351D28"), FogDensity = 0.013f, SunPitch = 38f, SunYaw = -28f,
                    Foliage = Rgb("5B3237"), Stem = Rgb("221820")
                };
                if (dimension == Dimension.End) return new Theme
                {
                    Stone = Rgb("8077A0"), StoneDark = Rgb("2D274D"), FloorA = Rgb("928DA5"), FloorB = Rgb("ADA7C0"),
                    Rune = Rgb("85DAFC"), Crystal = Rgb("9365DB"), Ambient = Rgb("9682B8"), Sun = Rgb("BBE2FF"), SunIntensity = 1.14f,
                    Fog = Rgb("59416E"), FogDensity = 0.016f, SunPitch = 48f, SunYaw = 31f,
                    Foliage = Rgb("8C78B9"), Stem = Rgb("27223D")
                };
                return new Theme
                {
                    Stone = Rgb("788382"), StoneDark = Rgb("35485A"), FloorA = Rgb("79887D"), FloorB = Rgb("8A9180"),
                    Rune = Rgb("FFC060"), Crystal = Rgb("21BACB"), Ambient = Rgb("82ADD4"), Sun = Rgb("FFDE9F"), SunIntensity = 2.27f,
                    Fog = Rgb("8AC4D7"), FogDensity = .0148f, SunPitch = 52f, SunYaw = -123f,
                    Foliage = Rgb("38955C"), Stem = Rgb("63462F")
                };
            }

            private static Color Rgb(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out Color color) ? color : Color.magenta;
        }
    }
}
