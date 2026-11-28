using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CubeRift
{
    public sealed class HudController : MonoBehaviour
    {
        [SerializeField] private GameFlow flow;
        [SerializeField] private WarriorController warrior;
        [SerializeField] private GameObject titleScreen;
        [SerializeField] private GameObject hudScreen;
        [SerializeField] private GameObject pauseScreen;
        [SerializeField] private GameObject resultsScreen;
        [SerializeField] private UnityEngine.UI.Image playerHealthFill;
        [SerializeField] private TMP_Text dodgeText;
        [SerializeField] private TMP_Text objectiveText;
        [SerializeField] private TMP_Text resultTitle;
        [SerializeField] private TMP_Text resultStats;
        [SerializeField] private UnityEngine.UI.Button startButton;
        [SerializeField] private UnityEngine.UI.Button quitButton;
        [SerializeField] private UnityEngine.UI.Button resumeButton;
        [SerializeField] private UnityEngine.UI.Button restartButton;
        [SerializeField] private UnityEngine.UI.Button pauseMenuButton;
        [SerializeField] private UnityEngine.UI.Button retryButton;
        [SerializeField] private UnityEngine.UI.Button resultsMenuButton;

        private void Awake()
        {
            startButton.onClick.AddListener(flow.StartGame);
            quitButton.onClick.AddListener(flow.QuitGame);
            resumeButton.onClick.AddListener(flow.Resume);
            restartButton.onClick.AddListener(flow.Restart);
            pauseMenuButton.onClick.AddListener(flow.ReturnToTitle);
            retryButton.onClick.AddListener(flow.Restart);
            resultsMenuButton.onClick.AddListener(flow.ReturnToTitle);
        }

        private void Update()
        {
            if (flow == null) return;
            playerHealthFill.fillAmount = flow.PlayerHealth.Current / flow.PlayerHealth.Maximum;
            dodgeText.text = warrior.DodgeCooldown <= 0f ? "SPACE  DODGE READY" : $"DODGE  {warrior.DodgeCooldown:0.0}s";
            string room = $"{flow.DimensionName}  -  LOCATION {flow.LocationDepth}  -  ROOM {flow.RoomInLocation}/{flow.RoomsInLocation}";
            string objective;
            if (flow.State == GameState.RiftOpen)
                objective = flow.IsFinalRoom ? "RIFT OPEN  -  ENTER THE PORTAL" : "EXIT OPEN  -  REACH THE GATE";
            else if (flow.State == GameState.Transitioning)
                objective = flow.IsFinalRoom ? "ENTERING THE NEXT DIMENSION..." : "ENTERING THE NEXT ROOM...";
            else objective = $"ENEMIES  {flow.EnemiesRemaining}";
            objectiveText.text = $"{room}\n{objective}";
        }

        public string QaTel() => $"player_fill={playerHealthFill.fillAmount:0.00}";

        public void RefreshState(GameState state)
        {
            titleScreen.SetActive(state == GameState.Title);
            hudScreen.SetActive(state == GameState.Playing || state == GameState.Paused || state == GameState.RiftOpen || state == GameState.Transitioning);
            pauseScreen.SetActive(state == GameState.Paused);
            resultsScreen.SetActive(state == GameState.Victory || state == GameState.Defeat);

            UnityEngine.UI.Button selected = null;
            if (state == GameState.Title) selected = startButton;
            else if (state == GameState.Paused) selected = resumeButton;
            else if (state == GameState.Victory || state == GameState.Defeat)
            {
                selected = retryButton;
                resultTitle.text = state == GameState.Victory ? "RIFT OPENED" : "YOU FELL";
                resultTitle.color = state == GameState.Victory ? new Color(0.35f, 0.95f, 1f) : new Color(1f, 0.38f, 0.3f);
                resultStats.text = $"TIME  {flow.RunTime:0.0}s     STRIKES  {warrior.AttackCount}     DEPTH  {flow.RoomDepth}";
            }

            if (selected != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(selected.gameObject);
        }
    }
}
