using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CubeRift
{
    public sealed class HudController : MonoBehaviour
    {
        private static HeroClass selectedClass = HeroClass.Warrior;

        [SerializeField] private GameFlow flow;
        [SerializeField] private WarriorController warrior;
        [SerializeField] private GameObject titleScreen;
        [SerializeField] private GameObject hudScreen;
        [SerializeField] private GameObject pauseScreen;
        [SerializeField] private GameObject resultsScreen;
        [SerializeField] private UnityEngine.UI.Image playerHealthFill;
        [SerializeField] private TMP_Text heroLabel;
        [SerializeField] private TMP_Text dodgeText;
        [SerializeField] private TMP_Text objectiveText;
        [SerializeField] private TMP_Text resultTitle;
        [SerializeField] private TMP_Text resultStats;
        [SerializeField] private TMP_Text classDescription;
        [SerializeField] private UnityEngine.UI.Button warriorButton;
        [SerializeField] private UnityEngine.UI.Button archerButton;
        [SerializeField] private UnityEngine.UI.Button mageButton;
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
            warriorButton.onClick.AddListener(() => SelectClass(HeroClass.Warrior));
            archerButton.onClick.AddListener(() => SelectClass(HeroClass.Archer));
            mageButton.onClick.AddListener(() => SelectClass(HeroClass.Mage));
            SelectClass(selectedClass, false);
        }

        private void Update()
        {
            if (flow == null) return;
            if (flow.State == GameState.Title)
            {
                Keyboard keyboard = Keyboard.current;
                if (keyboard != null)
                {
                    if (keyboard.digit1Key.wasPressedThisFrame) SelectClass(HeroClass.Warrior);
                    if (keyboard.digit2Key.wasPressedThisFrame) SelectClass(HeroClass.Archer);
                    if (keyboard.digit3Key.wasPressedThisFrame) SelectClass(HeroClass.Mage);
                }
            }

            playerHealthFill.fillAmount = flow.PlayerHealth.Current / flow.PlayerHealth.Maximum;
            heroLabel.text = HeroClassInfo.DisplayName(warrior.Class);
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

        public void SelectClass(HeroClass heroClass) => SelectClass(heroClass, true);

        private void SelectClass(HeroClass heroClass, bool announce)
        {
            selectedClass = heroClass;
            warrior.ConfigureClass(heroClass);
            classDescription.text = HeroClassInfo.Description(heroClass);
            RefreshClassButton(warriorButton, heroClass == HeroClass.Warrior);
            RefreshClassButton(archerButton, heroClass == HeroClass.Archer);
            RefreshClassButton(mageButton, heroClass == HeroClass.Mage);
            if (announce)
            {
                Debug.Log($"HERO CLASS: {heroClass}");
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(startButton.gameObject);
            }
        }

        private static void RefreshClassButton(Button button, bool selected)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = selected ? new Color(0.95f, 0.72f, 0.29f) : new Color(0.15f, 0.23f, 0.33f);
            colors.highlightedColor = selected ? new Color(1f, 0.84f, 0.47f) : new Color(0.21f, 0.34f, 0.46f);
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;
            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            if (label != null) label.color = selected ? new Color(0.06f, 0.1f, 0.18f) : Color.white;
        }

        public string QaTel() => $"class={warrior.Class} player_fill={playerHealthFill.fillAmount:0.00}";

        public void RefreshState(GameState state)
        {
            titleScreen.SetActive(state == GameState.Title);
            hudScreen.SetActive(state == GameState.Playing || state == GameState.Paused || state == GameState.RiftOpen || state == GameState.Transitioning);
            pauseScreen.SetActive(state == GameState.Paused);
            resultsScreen.SetActive(state == GameState.Victory || state == GameState.Defeat);

            Button selected = null;
            if (state == GameState.Title)
            {
                selected = startButton;
                SelectClass(selectedClass, false);
            }
            else if (state == GameState.Paused) selected = resumeButton;
            else if (state == GameState.Victory || state == GameState.Defeat)
            {
                selected = retryButton;
                resultTitle.text = state == GameState.Victory ? "RIFT OPENED" : "YOU FELL";
                resultTitle.color = state == GameState.Victory ? new Color(0.35f, 0.95f, 1f) : new Color(1f, 0.38f, 0.3f);
                resultStats.text = $"{warrior.Class.ToString().ToUpperInvariant()}     TIME  {flow.RunTime:0.0}s     STRIKES  {warrior.AttackCount}     DEPTH  {flow.RoomDepth}";
            }

            if (selected != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(selected.gameObject);
        }
    }
}
