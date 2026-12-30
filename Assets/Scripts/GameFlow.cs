using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CubeRift
{
    public enum GameState { Title, Playing, Paused, Upgrade, RelicDraft, Map, RouteChoice, RiftOpen, Transitioning, Victory, Defeat }

    public sealed class GameFlow : MonoBehaviour
    {
        public static GameFlow Instance { get; private set; }
        private static bool autoStart;
        internal static RunSaveData PendingResume { get; private set; }

        public void ContinueRun()
        {
            if (State != GameState.Title || PendingResume != null) return;
            PendingResume = RunSaveSystem.LoadRun();
            if (PendingResume == null) return;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void ResumeCheckpoint(RunSaveData data)
        {
            hud.SelectClass(data.Hero);
            playerHealth.transform.rotation = Quaternion.Euler(0f,180f,0f);
            cameraRig?.ResetView();
            run.RestoreHero(data);
            Record.RestoreFrom(data);
            RunTime = data.Elapsed;
            opening = data.Stage != GameState.Playing;
            if (data.Stage == GameState.Playing) StartEncounter();
            else if (data.Stage == GameState.RiftOpen) CompleteRoomClear();
            else if (Progression.PendingChoices > 0)
            {
                Progression.PrepareDraft();
                SetState(GameState.Upgrade);
            }
            else ContinueAfterUpgrades(data.Stage == GameState.RelicDraft ? data : null);
            Debug.Log($"RUN RESUMED: stage={State} depth={RoomDepth} {warrior.QaTel()}");
        }

        [SerializeField] private Health playerHealth;
        [SerializeField] private Health orcHealth;
        [SerializeField] private PortalController portal;
        [SerializeField] private HudController hud;
        [SerializeField] private CinemachineCamera titleCamera;
        [SerializeField] private CinemachineCamera gameplayCamera;
        [SerializeField] private MapView mapView;

        private readonly List<Health> enemies = new List<Health>();
        private WarriorController warrior;
        private RiftRunController run;
        private ThirdPersonCameraRig cameraRig;
        private RoomExitController roomExit;
        private GameState stateBeforePause = GameState.Playing;
        private bool opening;
        private bool mapAwaitingSelection;
        private GameState beforeMap;
        private int mapFrame;

        public GameState State { get; private set; } = GameState.Title;
        public float RunTime { get; private set; }
        internal RunRecord Record { get; } = new RunRecord();
        internal bool CanChooseRisk => State == GameState.RiftOpen && RoomInLocation + 1 < RoomsInLocation;
        internal bool RiskQueued => Record.RiskDepth == RoomDepth + 1;
        internal bool RiskActive => State == GameState.Playing && Record.RiskDepth == RoomDepth && !IsFinalRoom;
        internal int ActiveRisk => RiskActive ? Record.NextRisk : 0;
        internal int RiskPayout { get; private set; }
        internal int BossSparks { get; private set; }
        public Health PlayerHealth => playerHealth;
        internal Vector3 GateDirection
        {
            get
            {
                if (roomExit == null || !roomExit.IsActive) return Vector3.zero;
                Vector3 delta = roomExit.transform.position - playerHealth.transform.position;
                delta.y = 0f;
                return delta;
            }
        }
        public Health OrcHealth
        {
            get
            {
                foreach (Health enemy in enemies)
                    if (enemy != null && !enemy.IsDead) return enemy;
                return orcHealth;
            }
        }
        public int EnemiesRemaining
        {
            get
            {
                int remaining = 0;
                foreach (Health enemy in enemies)
                    if (enemy != null && !enemy.IsDead) remaining++;
                return remaining;
            }
        }
        public bool IsControllable => State == GameState.Playing || State == GameState.RiftOpen;
        public int RoomDepth { get; private set; } = 1;
        public int LocationDepth { get; private set; } = 1;
        public int RoomInLocation { get; private set; } = 1;
        public int RoomsInLocation { get; private set; } = 4;
        public bool IsFinalRoom => RoomInLocation >= RoomsInLocation;
        public string DimensionName { get; private set; } = "OVERWORLD";
        public HeroProgression Progression => warrior.Progression;
        public RoomRouteOption[] CurrentRouteDraft { get; private set; }
        public RoomRouteType CurrentRoute => run != null ? run.CurrentRoute : RoomRouteType.Battle;
        public bool SanctuaryAvailable => run != null && run.SanctuaryAvailable;
        internal SquadKind PreviewSquad(RoomRouteType route) =>
            run != null ? run.PreviewSquad(route) : SquadKind.Patrol;
        public bool MapAwaitingSelection => mapAwaitingSelection;

        public event Action<GameState> StateChanged;
        public event Action<Health> EnemyDied;

        private void Awake()
        {
            Instance = this;
            warrior = playerHealth.GetComponent<WarriorController>();
            run = FindAnyObjectByType<RiftRunController>();
            cameraRig = gameplayCamera.GetComponent<ThirdPersonCameraRig>();
            playerHealth.Died += OnPlayerDied;
            Health.HeroHit += Record.RecordHit;
        }

        private void Start()
        {
            if (mapView == null && hud != null) mapView = hud.gameObject.AddComponent<MapView>();
            if (PendingResume != null)
            {
                var checkpoint = PendingResume;
                PendingResume = null;
                ResumeCheckpoint(checkpoint);
                return;
            }
            if (enemies.Count == 0 && orcHealth != null) ConfigureEncounter(portal, null, new[] { orcHealth });
            if (autoStart)
            {
                autoStart = false;
                StartGame();
            }
            else SetState(GameState.Title);
        }

        internal AshChieftain Chief => run != null ? run.Chief : null;
        internal OldGong Gong => run != null ? run.Gong : null;
        internal RiftEvent RoomEvent => run != null ? run.RoomEvent : null;

        internal void SaveRoomEvent()
        {
            if (State == GameState.RiftOpen)
                RunSaveSystem.SaveRun(run.CaptureRunSaveData());
        }

        internal bool ConfirmOffering { get; private set; }
        internal MarketStation NearbyStation =>
            State == GameState.RiftOpen && run != null && !playerHealth.IsDead && !hud.SettingsOwnInput
                ? run.NearbyStation : MarketStation.None;

        private void Update()
        {
            // Enter and R belong to the overlay until the frame after it closes.
            if (hud != null && hud.SettingsOwnInput)
            {
                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                    hud.CloseSettingsOverlay();
                return;
            }
            if (IsControllable) RunTime += Time.deltaTime;
            if (State == GameState.RiftOpen && !playerHealth.IsDead && RoomEvent != null)
                RoomEvent.Tick(Time.deltaTime, Keyboard.current);
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (IsControllable && !playerHealth.IsDead)
            {
                MarketStation station = NearbyStation;
                string result = null;
                if (CanChooseRisk && PlayControls.Pressed(PlayKey.Risk))
                {
                    ConfirmOffering = false;
                    Record.ToggleRisk(RoomDepth+1);
                    run.ShowRisk(RiskQueued);
                    SaveRoomEvent();
                    Debug.Log($"INSTABILITY queued={RiskQueued} target={Record.RiskDepth}");
                }
                else if (State == GameState.Playing && Gong != null && PlayControls.Pressed(PlayKey.Runes))
                    Gong.TryStrike();
                else if (PlayControls.Pressed(PlayKey.Drink)) result = Progression.Drink(playerHealth);
                else if (station == MarketStation.Merchant && (PlayControls.Pressed(PlayKey.Buy) || PlayControls.Pressed(PlayKey.Vitality)))
                    result = Progression.Trade(PlayControls.Pressed(PlayKey.Buy));
                else if (station == MarketStation.Forge && PlayControls.Pressed(PlayKey.Forge))
                    result = Progression.Forge(RoomDepth);
                else if (State == GameState.RiftOpen && RoomInLocation == 1 && Progression.LastAltarDepth < RoomDepth)
                {
                    if (PlayControls.Pressed(PlayKey.Altar))
                    {
                        ConfirmOffering = true;
                        hud.ShowTrade("confirm");
                    }
                    else if (ConfirmOffering && keyboard.nKey.wasPressedThisFrame) result = "declined";
                    else if (ConfirmOffering && keyboard.yKey.wasPressedThisFrame)
                        result = Progression.Offer(RoomDepth, playerHealth);
                }
                if (result != null)
                {
                    ConfirmOffering = false;
                    if (State == GameState.RiftOpen && (result == "offered" || result == "forged" || result == "bought" || result == "vitality" || result == "healed"))
                        RunSaveSystem.SaveRun(run.CaptureRunSaveData());
                    hud.ShowTrade(result);
                    Debug.Log($"TRADE {result} gold={Progression.Gold} potions={Progression.Potions} hp={playerHealth.Current}");
                }
            }

            if (State == GameState.Map)
            {
                if (Time.frameCount == mapFrame) return;
                if (keyboard.escapeKey.wasPressedThisFrame || PlayControls.Pressed(PlayKey.Map))
                    CloseMap();
                else if (mapAwaitingSelection)
                {
                    if (keyboard.digit1Key.wasPressedThisFrame) ChooseRoute(0);
                    else if (keyboard.digit2Key.wasPressedThisFrame) ChooseRoute(1);
                    else if (keyboard.digit3Key.wasPressedThisFrame) ChooseRoute(2);
                }
                return;
            }
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (IsControllable)
                {
                    stateBeforePause = State;
                    SetState(GameState.Paused);
                }
                else if (State == GameState.Paused) Resume();
            }

            if (PlayControls.Pressed(PlayKey.Map) && (IsControllable || State == GameState.RouteChoice))
            {
                OpenMap(State == GameState.RouteChoice);
                return;
            }

            // The UI input module submits the focused button. A second action here
            // could start a new run while Continue is still loading the saved one.
            if (keyboard.enterKey.wasPressedThisFrame && PendingResume == null &&
                (hud == null || !hud.HasMenuSelection))
            {
                if (State == GameState.Title) StartGame();
                else if (State == GameState.Paused) Resume();
                else if (State == GameState.Victory || State == GameState.Defeat) Restart();
            }

            if (keyboard.rKey.wasPressedThisFrame &&
                (State == GameState.Victory || State == GameState.Defeat || State == GameState.Paused)) Restart();
        }

        public void ConfigureEncounter(PortalController nextPortal, RoomExitController nextExit, IEnumerable<Health> nextEnemies)
        {
            foreach (Health enemy in enemies)
                if (enemy != null) enemy.Died -= OnEnemyDied;
            enemies.Clear();
            foreach (Health enemy in nextEnemies)
                if (enemy != null && enemy.GetComponent<EnemyUnit>() != null) enemies.Add(enemy);
            foreach (Health enemy in enemies) enemy.Died += OnEnemyDied;
            portal = nextPortal;
            roomExit = nextExit;
            opening = false;
        }

        // A separate stream keeps critical hits independent of loot, routes and particles.
        internal int CombatSeed => run != null ? run.RoomSeed : RoomDepth;
        private System.Random criticalRolls;
        internal bool RollCritical() => criticalRolls != null && criticalRolls.NextDouble() < Progression.CriticalPercent / 100.0;

        public void SetRoomIdentity(int depth, string dimension, int location, int room, int roomCount)
        {
            criticalRolls = new System.Random((run != null ? run.RoomSeed : depth) ^ 0x43524954);
            RiskPayout = 0;
            RoomDepth = depth;
            DimensionName = dimension;
            LocationDepth = location;
            RoomInLocation = room;
            RoomsInLocation = roomCount;
        }

        public void PrepareTransition() => SetState(GameState.Transitioning);
        private void StartEncounter()
        {
            SetState(GameState.Playing);
            if (RiskActive) run.BeginRisk(ActiveRisk);
        }

        public void BeginGeneratedRoom()
        {
            // Loading a mid-fight checkpoint must not cool the rift a second time.
            if (RoomInLocation > 1 && !IsFinalRoom) Record.EnterOrdinaryRoom();
            StartEncounter();
            RunSaveSystem.SaveRun(run?.CaptureRunSaveData());
        }

        public void StartGame()
        {
            if (State != GameState.Title) return;
            RunTime = 0f;
            Progression.BeginRun();
            warrior.PreviewOutfit(HeroMetaProgression.Equipped(warrior.Class));
            playerHealth.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            RunSaveSystem.DeleteRun();
            SetState(GameState.Playing);
            HeroClass heroClass = warrior.Class;
            Debug.Log($"LEVEL START: class={heroClass} secondary={warrior.SecondaryAbilityName} secondary_variant={warrior.SecondaryAbilityVariant} depth={RoomDepth} dimension={DimensionName} location={LocationDepth} room={RoomInLocation}/{RoomsInLocation} enemies={EnemiesRemaining}");
        }

        public void Resume()
        {
            if (State == GameState.Paused) SetState(stateBeforePause);
        }

        public void Restart()
        {
            RunSaveSystem.DeleteRun();
            autoStart = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ReturnToTitle()
        {
            autoStart = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnPlayerDied(Health deadHealth)
        {
            if (IsControllable)
            {
                RunSaveSystem.DeleteRun();
                SetState(GameState.Defeat);
            }
        }

        private void OnEnemyDied(Health enemy)
        {
            BossBrain boss = enemy.GetComponent<BossBrain>();
            if (boss != null && run != null) run.RechargeSanctuaryAfterBoss();
            if (State != GameState.Playing) return;
            Record.CountKill(boss != null);
            EnemyDied?.Invoke(enemy);
            int experience = 30;
            if (boss != null)
            {
                BossSparks = HeroMetaProgression.PayBoss(Record.RunId, LocationDepth, CurrentRoute);
                experience = 300 + (RoomDepth - 1) * 25;
                float recovery = playerHealth.Maximum * 0.25f;
                playerHealth.Heal(recovery);
                Debug.Log($"BOSS REWARD: xp={experience} heal={recovery:0} player_hp={playerHealth.Current:0}");
            }
            EnemyUnit unit = enemy.GetComponent<EnemyUnit>();
            if (boss == null && unit != null)
            {
                switch (unit.Archetype)
                {
                    case EnemyArchetype.OrcBrute: experience = 45; break;
                    case EnemyArchetype.DemonCaster: experience = 35; break;
                    case EnemyArchetype.DemonBrute: experience = 50; break;
                    case EnemyArchetype.ShieldSupport: experience = 40; break;
                    case EnemyArchetype.Flanker: experience = 35; break;
                }
                if (unit.IsElite) experience *= 2;
            }
            int gold = boss != null ? 40 : unit != null && unit.IsElite ? 16 : 8;
            if (unit != null && unit.IsChieftain)
            {
                gold = AshChieftain.Bounty;
                Debug.Log($"CHIEFTAIN defeated bounty={gold}");
            }
            Progression.Relics.OnKill();
            Progression.AwardGold(gold + Progression.Relics.KillGold);
            experience = ScaleRoomReward(experience);
            float xpBonus = warrior != null ? warrior.ConsumeXPBonus() : 1f;
            experience = Mathf.Max(1, Mathf.RoundToInt(experience * xpBonus));
            int rankXP = experience;
            experience = Progression.Relics.KillXP(experience);
            Progression.AddExperience(experience);
            Progression.RecordKill(rankXP);
            float killHealing = Progression.KillHealing;
            if (killHealing > 0f)
            {
                playerHealth.Heal(killHealing);
                Debug.Log($"RIFT SIPHON: target={enemy.name} heal={killHealing:0} player_hp={playerHealth.Current:0}");
            }
            Debug.Log($"ENEMY REWARD: target={enemy.name} xp={experience} remaining={EnemiesRemaining}");
            bool isElite = unit != null && unit.IsElite;
            Vector3 dropPosition = enemy.transform.position;
            DropSystem.TryDrop(dropPosition, isElite, playerHealth);
            if (EnemiesRemaining == 0 && !opening) StartCoroutine(OpenRift());
        }

        private int ScaleRoomReward(int baseReward)
        {
            float multiplier = run != null ? run.CurrentRouteReward : 1f;
            return Mathf.Max(1, Mathf.RoundToInt(baseReward * multiplier));
        }

        private IEnumerator OpenRift()
        {
            opening = true;
            yield return new WaitForSeconds(0.8f);
            if (State != GameState.Playing)
            {
                opening = false;
                yield break;
            }
            int prize = Record.RiskGold;
            if (Record.FinishRisk(RoomDepth))
            {
                int before = Progression.Gold;
                Progression.AwardGold(prize);
                RiskPayout = Progression.Gold - before;
                Debug.Log($"INSTABILITY cleared depth={RoomDepth} reward={RiskPayout} gold={Progression.Gold} charge={Record.Charge}");
            }
            int roomBonus = ScaleRoomReward(20 + (RoomDepth - 1) * 5);
            Progression.AddExperience(roomBonus);
            Progression.RecordRoomClear(roomBonus);
            Debug.Log($"ROOM REWARD: depth={RoomDepth} xp={roomBonus}");
            if (Progression.PendingChoices > 0)
            {
                Progression.PrepareDraft();
                SetState(GameState.Upgrade);
                yield break;
            }
            ContinueAfterUpgrades();
        }

        public void ChooseUpgrade(int index)
        {
            if (State != GameState.Upgrade || Progression.Choose(index) == null) return;
            if (Progression.PendingChoices > 0)
            {
                Progression.PrepareDraft();
                SetState(GameState.Upgrade);
            }
            else ContinueAfterUpgrades();
        }

        private void ContinueAfterUpgrades(RunSaveData savedDraft = null)
        {
            if (IsFinalRoom)
            {
                if (Progression.Relics.PrepareDraft(RoomDepth, CombatSeed, savedDraft))
                {
                    SetState(GameState.RelicDraft);
                    return;
                }
                CompleteRoomClear();
                return;
            }
            CurrentRouteDraft = RoomRouteOption.Draft(SanctuaryAvailable);
            SetState(GameState.RouteChoice);
            Debug.Log($"ROUTE DRAFT: current={CurrentRoute} next_depth={RoomDepth + 1} options=Battle|Elite|Recovery sanctuary_available={(SanctuaryAvailable ? 1 : 0)}");
        }

        private bool OpenMap(bool choose)
        {
            if (mapView == null || run == null || run.MapGraph == null) return false;
            beforeMap = choose ? GameState.RouteChoice : State;
            mapAwaitingSelection = choose;
            mapFrame = Time.frameCount;
            SetState(GameState.Map);
            mapView.Show(hud.MapRoot, run.MapGraph, this, choose, CloseMap);
            Debug.Log($"MAP OPENED: choose={choose} {run.MapGraph.QaTel()}");
            return true;
        }

        private void CloseMap()
        {
            if (State != GameState.Map) return;
            mapAwaitingSelection = false;
            mapView.Hide();
            SetState(beforeMap);
        }

        public void ChooseRelic(int index)
        {
            if (State != GameState.RelicDraft) return;
            var selected = Progression.Relics.Choose(index);
            if (selected == null) return;
            Record.Discover(selected.Id);
            ContinueAfterUpgrades();
        }

        public void ChooseRoute(int index)
        {
            if ((State != GameState.RouteChoice && !mapAwaitingSelection) || CurrentRouteDraft == null || index < 0 || index >= CurrentRouteDraft.Length || run == null) return;
            RoomRouteOption selected = CurrentRouteDraft[index];
            if (selected == null) return;
            if (selected.Type == RoomRouteType.Recovery && !selected.IsAvailable)
            {
                Debug.Log($"SANCTUARY rejected location={LocationDepth} depth={RoomDepth} reason=card_unavailable");
                return;
            }
            var graph = run.MapGraph;
            var target = graph?.Next(selected.Type);
            if (graph != null && !graph.CurrentNode.CanTravelTo(target)) return;
            if (!run.SelectRoute(selected.Type)) return;
            if (target != null)
            {
                graph.TryMoveTo(target.Id);
                run.SelectedMapRoute = selected.Type;
                run.SelectedMapNodeId = target.Id;
                Debug.Log($"MAP CHOSEN: {graph.QaTel()} route={selected.Type}");
            }
            mapAwaitingSelection = false;
            mapView?.Hide();
            if (selected.Type == RoomRouteType.Recovery)
            {
                float healing = playerHealth.Maximum * (RoomRouteOption.SanctuaryHealingPercent / 100f);
                playerHealth.Heal(healing);
                Debug.Log($"ROUTE RECOVERY: heal={healing:0.0} player_hp={playerHealth.Current:0.0}/{playerHealth.Maximum:0}");
            }
            CurrentRouteDraft = null;
            CompleteRoomClear();
        }

        private void CompleteRoomClear()
        {
            cameraRig?.ResetView();
            if (IsFinalRoom && portal != null)
            {
                portal.Activate();
                Debug.Log($"RIFT OPENED: location={LocationDepth} room={RoomInLocation}/{RoomsInLocation} enter the dimension portal");
            }
            else if (roomExit != null)
            {
                roomExit.Activate();
                Debug.Log($"EXIT OPENED: location={LocationDepth} room={RoomInLocation}/{RoomsInLocation} reach the gate");
            }
            SetState(GameState.RiftOpen);
            run.ShowMarket();
            if (CanChooseRisk) run.ShowRisk(RiskQueued);
            if (RiskPayout > 0) hud.ShowTrade("risk");
        }

        internal int CollectTreasury()
        {
            if (State != GameState.RiftOpen || RoomInLocation != 2 || Progression.LastChestDepth >= RoomDepth) return 0;
            int award = Progression.ClaimChest(RoomDepth);
            RunSaveSystem.SaveRun(run.CaptureRunSaveData());
            hud.ShowChestReward(award, Progression.Gold);
            Debug.Log($"TREASURE claimed depth={RoomDepth} gold={Progression.Gold} award={award}");
            return award;
        }

        private void SetState(GameState next)
        {
            HitStop.Cancel();
            ConfirmOffering = false;
            State = next;
            if (next == GameState.Upgrade || next == GameState.RelicDraft ||
                next == GameState.RouteChoice || next == GameState.RiftOpen ||
                (next == GameState.Map && mapAwaitingSelection && opening))
                RunSaveSystem.SaveRun(run?.CaptureRunSaveData());
            bool frozen = next == GameState.Title || next == GameState.Paused || next == GameState.Upgrade || next == GameState.RelicDraft || next == GameState.Map || next == GameState.RouteChoice || next == GameState.Victory || next == GameState.Defeat;
            Time.timeScale = frozen ? 0f : 1f;
            Cursor.visible = frozen;
            Cursor.lockState = frozen ? CursorLockMode.None : CursorLockMode.Locked;
            if (next == GameState.Title)
            {
                // Leave the gameplay camera and the player's spawn point untouched.
                Vector3 p = playerHealth.transform.position;
                titleCamera.transform.position = p + new Vector3(2.26f,2.18f,6.42f);
                titleCamera.transform.LookAt(p + new Vector3(-.39f,1.14f,.13f));
                FitTitleCamera();
            }
            titleCamera.Priority = next == GameState.Title ? 30 : 0;
            gameplayCamera.Priority = next == GameState.Title ? 0 : 20;
            if (hud != null) hud.RefreshState(next);
            StateChanged?.Invoke(next);
        }

        internal void FitTitleCamera()
        {
            // Reserve enough room between the title cards to turn the full silhouette.
            if (titleCamera == null) return;
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            titleCamera.Lens.FieldOfView = 35f * Mathf.Clamp(1.63f / aspect, 1f, 1.24f);
        }

        private void OnDestroy()
        {
            Health.HeroHit -= Record.RecordHit;
            if (playerHealth != null) playerHealth.Died -= OnPlayerDied;
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
    }
}
