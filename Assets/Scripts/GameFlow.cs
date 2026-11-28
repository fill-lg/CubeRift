using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CubeRift
{
    public enum GameState { Title, Playing, Paused, Upgrade, RiftOpen, Transitioning, Victory, Defeat }

    public sealed class GameFlow : MonoBehaviour
    {
        public static GameFlow Instance { get; private set; }
        private static bool autoStart;

        [SerializeField] private Health playerHealth;
        [SerializeField] private Health orcHealth;
        [SerializeField] private PortalController portal;
        [SerializeField] private HudController hud;
        [SerializeField] private CinemachineCamera titleCamera;
        [SerializeField] private CinemachineCamera gameplayCamera;

        private readonly List<Health> enemies = new List<Health>();
        private RoomExitController roomExit;
        private GameState stateBeforePause = GameState.Playing;
        private bool opening;

        public GameState State { get; private set; } = GameState.Title;
        public float RunTime { get; private set; }
        public Health PlayerHealth => playerHealth;
        public Health OrcHealth => enemies.FirstOrDefault(enemy => enemy != null && !enemy.IsDead) ?? orcHealth;
        public int EnemiesRemaining => enemies.Count(enemy => enemy != null && !enemy.IsDead);
        public bool IsControllable => State == GameState.Playing || State == GameState.RiftOpen;
        public int RoomDepth { get; private set; } = 1;
        public int LocationDepth { get; private set; } = 1;
        public int RoomInLocation { get; private set; } = 1;
        public int RoomsInLocation { get; private set; } = 4;
        public bool IsFinalRoom => RoomInLocation >= RoomsInLocation;
        public string DimensionName { get; private set; } = "OVERWORLD";
        public HeroProgression Progression => playerHealth.GetComponent<WarriorController>().Progression;

        private void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 240;
            Instance = this;
            playerHealth.Died += OnPlayerDied;
        }

        private void Start()
        {
            if (enemies.Count == 0 && orcHealth != null) ConfigureEncounter(portal, null, new[] { orcHealth });
            if (autoStart)
            {
                autoStart = false;
                StartGame();
            }
            else SetState(GameState.Title);
        }

        private void Update()
        {
            if (IsControllable) RunTime += Time.deltaTime;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (IsControllable)
                {
                    stateBeforePause = State;
                    SetState(GameState.Paused);
                }
                else if (State == GameState.Paused) Resume();
            }

            if (keyboard.enterKey.wasPressedThisFrame)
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
            enemies.AddRange(nextEnemies.Where(enemy => enemy != null));
            foreach (Health enemy in enemies) enemy.Died += OnEnemyDied;
            portal = nextPortal;
            roomExit = nextExit;
            opening = false;
        }

        public void SetRoomIdentity(int depth, string dimension, int location, int room, int roomCount)
        {
            RoomDepth = depth;
            DimensionName = dimension;
            LocationDepth = location;
            RoomInLocation = room;
            RoomsInLocation = roomCount;
        }

        public void PrepareTransition() => SetState(GameState.Transitioning);
        public void BeginGeneratedRoom() => SetState(GameState.Playing);

        public void StartGame()
        {
            if (State != GameState.Title) return;
            RunTime = 0f;
            playerHealth.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            SetState(GameState.Playing);
            HeroClass heroClass = playerHealth.GetComponent<WarriorController>().Class;
            Debug.Log($"LEVEL START: class={heroClass} depth={RoomDepth} dimension={DimensionName} location={LocationDepth} room={RoomInLocation}/{RoomsInLocation} enemies={EnemiesRemaining}");
        }

        public void Resume()
        {
            if (State == GameState.Paused) SetState(stateBeforePause);
        }

        public void Restart()
        {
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
            if (IsControllable) SetState(GameState.Defeat);
        }

        private void OnEnemyDied(Health enemy)
        {
            if (State != GameState.Playing) return;
            int experience = 30;
            EnemyUnit unit = enemy.GetComponent<EnemyUnit>();
            if (unit != null)
            {
                switch (unit.Archetype)
                {
                    case EnemyArchetype.OrcBrute: experience = 45; break;
                    case EnemyArchetype.DemonCaster: experience = 35; break;
                    case EnemyArchetype.DemonBrute: experience = 50; break;
                }
                if (unit.IsElite) experience *= 2;
            }
            Progression.AddExperience(experience);
            Progression.RecordKill(experience);
            float killHealing = Progression.KillHealing;
            if (killHealing > 0f)
            {
                playerHealth.Heal(killHealing);
                Debug.Log($"RIFT SIPHON: target={enemy.name} heal={killHealing:0} player_hp={playerHealth.Current:0}");
            }
            Debug.Log($"ENEMY REWARD: target={enemy.name} xp={experience} remaining={EnemiesRemaining}");
            if (EnemiesRemaining == 0 && !opening) StartCoroutine(OpenRift());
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
            int roomBonus = 20 + (RoomDepth - 1) * 5;
            Progression.AddExperience(roomBonus);
            Progression.RecordRoomClear(roomBonus);
            Debug.Log($"ROOM REWARD: depth={RoomDepth} xp={roomBonus}");
            if (Progression.PendingChoices > 0)
            {
                Progression.PrepareDraft();
                SetState(GameState.Upgrade);
                yield break;
            }
            CompleteRoomClear();
        }

        public void ChooseUpgrade(int index)
        {
            if (State != GameState.Upgrade || Progression.Choose(index) == null) return;
            if (Progression.PendingChoices > 0)
            {
                Progression.PrepareDraft();
                SetState(GameState.Upgrade);
            }
            else CompleteRoomClear();
        }

        private void CompleteRoomClear()
        {
            gameplayCamera.GetComponent<ThirdPersonCameraRig>()?.ResetView();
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
        }

        private void SetState(GameState next)
        {
            State = next;
            bool frozen = next == GameState.Title || next == GameState.Paused || next == GameState.Upgrade || next == GameState.Victory || next == GameState.Defeat;
            Time.timeScale = frozen ? 0f : 1f;
            Cursor.visible = frozen;
            Cursor.lockState = frozen ? CursorLockMode.None : CursorLockMode.Locked;
            titleCamera.Priority = next == GameState.Title ? 30 : 0;
            gameplayCamera.Priority = next == GameState.Title ? 0 : 20;
            if (hud != null) hud.RefreshState(next);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
    }
}
