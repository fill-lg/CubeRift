using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CubeRift
{
    public sealed partial class HudController : MonoBehaviour
    {
        private static HeroClass selectedClass = HeroClass.Warrior;

        [SerializeField] private GameFlow flow;
        [SerializeField] private WarriorController warrior;
        [SerializeField] private GameObject titleScreen;
        [SerializeField] private GameObject hudScreen;
        [SerializeField] private GameObject pauseScreen;
        [SerializeField] private GameObject resultsScreen;
        [SerializeField] private GameObject upgradeScreen;
        [SerializeField] private UnityEngine.UI.Image playerHealthFill;
        [SerializeField] private UnityEngine.UI.Image experienceFill;
        [SerializeField] private UnityEngine.UI.Image abilityFill;
        [SerializeField] private UnityEngine.UI.Image secondaryAbilityFill;
        [SerializeField] private UnityEngine.UI.Image classMetaFill;
        [SerializeField] private TMP_Text heroLabel;
        [SerializeField] private TMP_Text dodgeText;
        [SerializeField] private TMP_Text abilityText;
        [SerializeField] private TMP_Text secondaryAbilityText;
        [SerializeField] private TMP_Text experienceText;
        [SerializeField] private TMP_Text objectiveText;
        [SerializeField] private TMP_Text resultTitle;
        [SerializeField] private TMP_Text resultStats;
        [SerializeField] private TMP_Text classDescription;
        [SerializeField] private TMP_Text classMetaText;
        [SerializeField] private TMP_Text upgradeSubtitle;
        [SerializeField] private UpgradeIconCatalog upgradeIconCatalog;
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
        [SerializeField] private UnityEngine.UI.Button upgradeButton0;
        [SerializeField] private UnityEngine.UI.Button upgradeButton1;
        [SerializeField] private UnityEngine.UI.Button upgradeButton2;

        private Button[] upgradeButtons;
        private UpgradeCardView[] upgradeCards;
        private UnityEngine.UI.Button secondaryDefaultButton;
        private UnityEngine.UI.Button secondaryAlternateButton;
        private RunChoicePanelController routeChoicePanel;
        private RunChoicePanelController relicChoicePanel;
        private ChoiceIllustrations illustrations;
        private ChoiceIllustrations Illustrations => illustrations ??= new ChoiceIllustrations();
        private SettingsPanelController settingsPanel;
        private TMP_FontAsset cyrillicFont;
        private CombatNumbers combatNumbers;
        private float nextHudRefresh;
        internal Transform MapRoot => titleScreen.transform.parent;
        private Button continueButton;

        private void CreateContinueButton()
        {
            if (GameFlow.PendingResume != null || !RunSaveSystem.SaveExists() || RunSaveSystem.LoadRun() == null) return;
            RectTransform rect = startButton.GetComponent<RectTransform>();
            float width = (rect.sizeDelta.x - 16f) / 2f;
            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
            continueButton = CloneButton(startButton, "ContinueButton",
                rect.anchoredPosition + new Vector2(width + 16f, 0), width);
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(flow.ContinueRun);
            foreach (Button button in new[] { startButton, continueButton })
            {
                var label = button.GetComponentInChildren<TMP_Text>();
                label.rectTransform.sizeDelta = new Vector2(width - 12f, label.rectTransform.sizeDelta.y);
                label.enableAutoSizing = true;
                label.fontSizeMin = 12f;
                label.fontSizeMax = 24f;
            }
        }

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
            upgradeButtons = new[] { upgradeButton0, upgradeButton1, upgradeButton2 };
            upgradeCards = new UpgradeCardView[upgradeButtons.Length];
            if (upgradeIconCatalog == null)
                upgradeIconCatalog = Resources.Load<UpgradeIconCatalog>(UpgradeIconCatalog.ResourcePath);
            for (int i = 0; i < upgradeButtons.Length; i++)
            {
                int index = i;
                upgradeCards[i] = upgradeButtons[i].GetComponent<UpgradeCardView>();
                upgradeButtons[i].onClick.AddListener(() => flow.ChooseUpgrade(index));
            }
            GameObject routeObject = new GameObject("RouteChoice");
            routeObject.transform.SetParent(transform, false);
            routeChoicePanel = routeObject.AddComponent<RunChoicePanelController>();
            routeChoicePanel.Build(titleScreen.transform.parent, upgradeScreen);
            routeChoicePanel.Selected += flow.ChooseRoute;
            GameObject relicObject = new GameObject("RelicChoice");
            relicObject.transform.SetParent(transform, false);
            relicChoicePanel = relicObject.AddComponent<RunChoicePanelController>();
            relicChoicePanel.Build(titleScreen.transform.parent, upgradeScreen);
            relicChoicePanel.Selected += flow.ChooseRelic;
            settingsPanel = titleScreen.transform.parent.GetComponentInChildren<SettingsPanelController>(true);
            if (settingsPanel != null)
            {
                CreateSettingsButtons();
                settingsPanel.Closed += OnSettingsClosed;
                settingsPanel.ApplyBindings(FindAnyObjectByType<ThirdPersonCameraRig>(), FindAnyObjectByType<DimensionAudioController>());
            }
            else Debug.LogWarning("SETTINGS UI: SettingsPanelController missing from GameUI");
            CreateSecondaryVariantButtons();
            CreateContinueButton();
            cyrillicFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF - Fallback");
            if (cyrillicFont != null)
                foreach (TMP_Text text in titleScreen.transform.parent.GetComponentsInChildren<TMP_Text>(true)) text.font = cyrillicFont;
            BuildStatus();
            BuildTitle();
            dodgeNotice = Caption(hudScreen.transform, "DodgeNotice");
            Style(dodgeNotice, 0, 0, 450, 42, 27, Mint, TextAlignmentOptions.Center);
            dodgeNotice.rectTransform.anchorMin = dodgeNotice.rectTransform.anchorMax = new Vector2(.5f,.77f);
            dodgeNotice.rectTransform.pivot = Vector2.one * .5f;
            dodgeNotice.enabled = false;
            combatNumbers = CombatNumbers.Create(hudScreen.transform, heroLabel.font);
            LockMarker.Create(combatNumbers.transform, warrior.GetComponent<TargetLockController>());
            BindStaticLocalization();
            SelectClass(selectedClass, false);
        }

        private void OnEnable() => Localization.Changed += OnLanguageChanged;
        private void OnDisable()
        {
            Localization.Changed -= OnLanguageChanged;
            if (settingsPanel != null) settingsPanel.Closed -= OnSettingsClosed;
        }

        private void OnLanguageChanged()
        {
            if (warrior == null || flow == null) return;
            BindStaticLocalization();
            if (flow.State == GameState.Title) SelectClass(selectedClass, false);
            if (flow.State == GameState.Upgrade) RefreshDraft();
            else if (flow.State == GameState.RouteChoice) RefreshRouteDraft();
            else if (flow.State == GameState.RelicDraft) RefreshRelicDraft();
            else if (flow.State == GameState.Victory || flow.State == GameState.Defeat) RefreshResults(flow.State);
            RefreshHud();
        }

        internal bool HasMenuSelection
        {
            get
            {
                if (EventSystem.current == null) return false;
                var selected = EventSystem.current.currentSelectedGameObject;
                return selected != null && selected.activeInHierarchy && selected.TryGetComponent<Button>(out _);
            }
        }

        internal bool ReadingKey => settingsPanel != null && settingsPanel.ReadingKey;
        private int settingsClosedFrame = -1;
        public bool SettingsOwnInput => (settingsPanel != null && settingsPanel.IsVisible)
            || settingsClosedFrame == Time.frameCount;

        public bool CloseSettingsOverlay()
        {
            if (settingsPanel == null || !settingsPanel.IsVisible) return false;
            settingsPanel.Back();
            return true;
        }

        private void CreateSecondaryVariantButtons()
        {
            secondaryDefaultButton = CloneButton(warriorButton, "SecondaryDefaultButton", new Vector2(34f, -488f), 368f);
            secondaryAlternateButton = CloneButton(warriorButton, "SecondaryAlternateButton", new Vector2(428f, -488f), 368f);
            ConfigureSecondaryButton(secondaryDefaultButton, 0);
            ConfigureSecondaryButton(secondaryAlternateButton, 1);

            RectTransform experienceBack = titleScreen.transform.Find("ClassCard/ClassMetaXpBack") as RectTransform;
            if (experienceBack != null) experienceBack.anchoredPosition = new Vector2(38f, -523f);
            RectTransform hint = titleScreen.transform.Find("ClassCard/ClassHint") as RectTransform;
            if (hint != null) hint.anchoredPosition = new Vector2(38f, -578f);
        }

        private void ConfigureSecondaryButton(UnityEngine.UI.Button button, int variant)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => SelectSecondaryVariant(variant));
            RectTransform rect = button.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, 52f);
            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            if (label == null) return;
            label.rectTransform.sizeDelta = new Vector2(rect.sizeDelta.x - 20f, 46f);
            label.fontSize = 16f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private void CreateSettingsButtons()
        {
            RectTransform quitRect = quitButton.GetComponent<RectTransform>();
            quitRect.sizeDelta = new Vector2(202f, quitRect.sizeDelta.y);
            TMP_Text quitLabel = quitButton.GetComponentInChildren<TMP_Text>();
            if (quitLabel != null)
                quitLabel.rectTransform.sizeDelta = new Vector2(174f, quitLabel.rectTransform.sizeDelta.y);
            Button titleSettings = CloneButton(quitButton, "TitleSettingsButton", new Vector2(264f, -528f), 202f);
            titleSettings.onClick.RemoveAllListeners();
            titleSettings.onClick.AddListener(ShowSettings);
            BindText(titleSettings.transform, "QuitButtonLabel", "menu.settings");

            var menuRect = (RectTransform)pauseMenuButton.transform;
            Button pauseSettings = CloneButton(pauseMenuButton, "PauseSettingsButton", menuRect.anchoredPosition, menuRect.sizeDelta.x);
            menuRect.anchoredPosition = new Vector2(menuRect.anchoredPosition.x, -400f);
            pauseSettings.transform.SetSiblingIndex(menuRect.GetSiblingIndex());
            Button[] order = {resumeButton, restartButton, pauseSettings, pauseMenuButton};
            for (int i = 0; i < order.Length; ++i)
            {
                order[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = order[(i + order.Length - 1) % order.Length],
                    selectOnDown = order[(i + 1) % order.Length]
                };
            }
            pauseSettings.onClick.RemoveAllListeners();
            pauseSettings.onClick.AddListener(ShowSettings);
            BindText(pauseSettings.transform, "PauseMenuButtonLabel", "pause.settings");
        }

        private void ShowSettings()
        {
            Button primary = flow.State == GameState.Paused ? resumeButton :
                continueButton != null ? continueButton : startButton;
            settingsPanel.Show(primary);
            if (flow.State == GameState.Paused) hudScreen.SetActive(false);
            titleScreen.SetActive(false);
            pauseScreen.SetActive(false);
        }

        private void OnSettingsClosed()
        {
            settingsClosedFrame = Time.frameCount;
            if (flow.State == GameState.Paused)
            {
                hudScreen.SetActive(true);
                RefreshHud();
            }
            titleScreen.SetActive(flow.State == GameState.Title);
            pauseScreen.SetActive(flow.State == GameState.Paused);
        }

        private static Button CloneButton(Button source, string name, Vector2 position, float width)
        {
            Button clone = Instantiate(source, source.transform.parent, false);
            clone.name = name;
            RectTransform rect = clone.GetComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
            TMP_Text label = clone.GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.rectTransform.sizeDelta = new Vector2(width - 28f, label.rectTransform.sizeDelta.y);
            return clone;
        }

        private void BindStaticLocalization()
        {
            BindText(titleScreen.transform, "TitleCard/Eyebrow", "menu.eyebrow");
            BindText(titleScreen.transform, "TitleCard/Tagline", "menu.tagline");
            BindText(titleScreen.transform, "TitleCard/StartButton/StartButtonLabel", continueButton != null ? "menu.new" : "menu.start");
            if (continueButton != null)
                continueButton.GetComponentInChildren<TMP_Text>().text = Localization.T("menu.continue");
            BindText(titleScreen.transform, "TitleCard/QuitButton/QuitButtonLabel", "menu.quit");
            BindText(titleScreen.transform, "ClassCard/ClassTitle", "menu.choose_hero");
            BindText(titleScreen.transform, "ClassCard/ClassHint", "menu.class_hint");
            BindText(titleScreen.transform, "Controls", "menu.controls");
            BindText(pauseScreen.transform, "PauseCard/PauseTitle", "pause.title");
            BindText(pauseScreen.transform, "PauseCard/ResumeButton/ResumeButtonLabel", "pause.resume");
            BindText(pauseScreen.transform, "PauseCard/RestartButton/RestartButtonLabel", "pause.restart");
            BindText(pauseScreen.transform, "PauseCard/PauseMenuButton/PauseMenuButtonLabel", "pause.menu");
            BindText(resultsScreen.transform, "ResultCard/RetryButton/RetryButtonLabel", "results.retry");
            BindText(resultsScreen.transform, "ResultCard/ResultsMenuButton/ResultsMenuButtonLabel", "results.menu");
            BindText(upgradeScreen.transform, "UpgradeCard/UpgradeTitle", "upgrade.title");
            BindText(upgradeScreen.transform, "UpgradeCard/UpgradeHint", "upgrade.hint");
        }

        private void BindText(Transform root, string path, string key)
        {
            Transform target = root.Find(path);
            if (target == null) { Debug.LogWarning($"LOCALIZATION BIND MISSING: {root.name}/{path}"); return; }
            TMP_Text text = target.GetComponent<TMP_Text>();
            if (text == null) return;
            LocalizedText localized = text.GetComponent<LocalizedText>();
            if (localized == null) localized = text.gameObject.AddComponent<LocalizedText>();
            localized.CyrillicFont = cyrillicFont;
            localized.Key = key;
        }

        private void Update()
        {
            if (flow == null) return;
            if (SettingsOwnInput) return;
            Keyboard keyboard = Keyboard.current;
            if (flow.State == GameState.Title) UpdatePreview();
            if (flow.State == GameState.Title && keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) SelectClass(HeroClass.Warrior);
                if (keyboard.digit2Key.wasPressedThisFrame) SelectClass(HeroClass.Archer);
                if (keyboard.digit3Key.wasPressedThisFrame) SelectClass(HeroClass.Mage);
                if (keyboard.digit4Key.wasPressedThisFrame) SelectSecondaryVariant(0);
                if (keyboard.digit5Key.wasPressedThisFrame) SelectSecondaryVariant(1);
            }
            else if (flow.State == GameState.Upgrade && keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) flow.ChooseUpgrade(0);
                if (keyboard.digit2Key.wasPressedThisFrame) flow.ChooseUpgrade(1);
                if (keyboard.digit3Key.wasPressedThisFrame) flow.ChooseUpgrade(2);
            }
            else if (flow.State == GameState.RouteChoice && keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) flow.ChooseRoute(0);
                if (keyboard.digit2Key.wasPressedThisFrame) flow.ChooseRoute(1);
                if (keyboard.digit3Key.wasPressedThisFrame) flow.ChooseRoute(2);
            }
            else if (flow.State == GameState.RelicDraft && keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) flow.ChooseRelic(0);
                if (keyboard.digit2Key.wasPressedThisFrame) flow.ChooseRelic(1);
                if (keyboard.digit3Key.wasPressedThisFrame) flow.ChooseRelic(2);
            }
            if (flow.State == GameState.Title) return;
            if (hudScreen.activeInHierarchy) UpdateBars();
            if (Time.unscaledTime < nextHudRefresh) return;
            nextHudRefresh = Time.unscaledTime + 0.1f;
            RefreshHud();
        }

        private Image healthEcho;
        private TMP_Text points, dodgeNotice, rankLabel, potions;
        private Image dodgeFill;
        private const float SkillWidth = 278f;
        private Canvas skillCanvas;
        private float skillPixels = SkillWidth;
        private RectTransform gateArrow;
        private Camera hudCamera;
        private TMP_Text[] skillStates;
        private TMP_Text[] skillKeys;
        private Image[] keyPlates;
        private Sprite barSprite;
        private Texture2D barTexture;
        private float echoDelay;
        private static readonly Color Ink = new Color32(13, 23, 38, 237);
        private static readonly Color Track = new Color32(51, 65, 87, 255);
        private static readonly Color Mint = new Color32(98, 231, 210, 255);
        private static readonly Color Gold = new Color32(255, 202, 105, 255);

        private static void Place(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
        }

        private static Image Panel(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;
            image.raycastTarget = false;
            Place(image.rectTransform,x,y,w,h);
            return image;
        }

        private static void Style(TMP_Text t, float x, float y, float w, float h, float size, Color tint,
            TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
        {
            Place(t.rectTransform,x,y,w,h);
            t.margin = Vector4.zero;
            t.color = tint;
            t.fontStyle = FontStyles.Bold;
            t.alignment = alignment;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true;
            t.fontSizeMax = size;
            t.fontSizeMin = 14;
            t.raycastTarget = false;
        }

        private TMP_Text Caption(Transform parent, string name)
        {
            var t = new GameObject(name,typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.transform.SetParent(parent,false);
            t.font = heroLabel.font;
            return t;
        }

        private void Bar(Image fill, float x, float y, float width, float height, Color tint)
        {
            var back = fill.transform.parent.GetComponent<Image>();
            Place(back.rectTransform,x,y,width,height);
            back.color = Track;
            back.sprite = null;
            // A plain square guarantees that a full bar extends to both edges of its track.
            fill.sprite = barSprite;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.color = tint;
        }

        private TMP_Text wallet, tradeTitle;
        private GameObject shop;
        private float noticeUntil;

        internal void ShowTrade(string result)
        {
            bool ru = Localization.CurrentLanguage == Localization.Russian;
            tradeTitle.text = result switch
            {
                "risk" => ru ? $"РАЗЛОМ  +{flow.RiskPayout} ЗОЛОТА" : $"RIFT  +{flow.RiskPayout} GOLD",
                "confirm" => ru ? "ПРОКЛЯТЫЙ АЛТАРЬ" : "CURSED ALTAR",
                "declined" => ru ? "СДЕЛКА ОТМЕНЕНА" : "OFFER DECLINED",
                "rich" => ru ? "КОШЕЛЁК ПОЛОН" : "PURSE FULL",
                "weak" => ru ? "НЕ ХВАТАЕТ HP" : "NOT ENOUGH HP",
                "offered" => ru ? "АЛТАРЬ  +15 ЗОЛОТА" : "ALTAR  +15 GOLD",
                "forged" => ru ? "УРОН  +18%" : "DAMAGE  +18%",
                "spent" => ru ? "КУЗНИЦА ОСТЫЛА" : "FORGE COOLED",
                "poor" => ru ? "НЕ ХВАТАЕТ ЗОЛОТА" : "NOT ENOUGH GOLD",
                "full" => ru ? "СУМКА ПОЛНА" : "BAG FULL",
                "empty" => ru ? "НЕТ ЗЕЛИЙ" : "NO POTIONS",
                "healthy" => ru ? "ЗДОРОВЬЕ ПОЛНОЕ" : "FULL HEALTH",
                "healed" => ru ? "ЗЕЛЬЕ ВЫПИТО" : "POTION USED",
                "bought" => ru ? "ЗЕЛЬЕ В СУМКЕ" : "POTION STORED",
                _ => ru ? "ЗДОРОВЬЕ  +15" : "MAX HP  +15"
            };
            noticeUntil = Time.time + 1.25f;
            RefreshHud();
        }

        private TMP_Text offers;

        private Image eventCard, eventLine;
        private TMP_Text eventTitle, eventAction, eventStatus;
        private Image[] eventPips;

        private void BuildEventCard()
        {
            eventCard = Panel(hudScreen.transform,"RoomEvent",0,28,508,99,Ink);
            var rect = eventCard.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,1f);
            rect.anchoredPosition = new Vector2(0,-28);
            eventTitle = Caption(rect,"Title");
            Style(eventTitle,22,10,280,31,23,Mint);
            eventStatus = Caption(rect,"Value");
            Style(eventStatus,318,10,168,31,23,Gold,TextAlignmentOptions.MidlineRight);
            eventAction = Caption(rect,"Action");
            Style(eventAction,22,44,464,36,21,Color.white);
            eventLine = Panel(rect,"Time",0,93,508,6,Mint);
            eventLine.sprite = barSprite;
            eventLine.type = Image.Type.Filled;
            eventLine.fillMethod = Image.FillMethod.Horizontal;
            eventLine.fillOrigin = 0;
            eventPips = new Image[3];
            for (int i=0; i<3; ++i)
            {
                var pip = eventPips[i] = Panel(rect,"Rune",247+i*32,16,15,15,Track);
                pip.rectTransform.localRotation = Quaternion.Euler(0,0,-45);
            }
            eventCard.gameObject.SetActive(false);
        }

        private void RefreshEvent(bool ru)
        {
            var chief = flow.Chief;
            if (flow.State == GameState.Playing && chief != null && !chief.Life.IsDead)
            {
                eventCard.gameObject.SetActive(true);
                foreach (var pip in eventPips) pip.gameObject.SetActive(false);
                var hp = chief.Life;
                eventTitle.text = Localization.T("enemy.ash_chieftain");
                string value = $"{Mathf.CeilToInt(hp.Current)} / {Mathf.CeilToInt(hp.Maximum)}";
                eventStatus.text = hp.CurrentShield > 0
                    ? $"{value}  +{Mathf.CeilToInt(hp.CurrentShield)} {Localization.T("enemy.shield")}" : value;
                eventLine.fillAmount = hp.Current / hp.Maximum;
                eventLine.color = new Color32(255,123,74,255);
                eventAction.text = chief.Attacking
                    ? (ru ? "Разлом! Уходите с полосы" : "Fault line! Sidestep the wave")
                    : (ru ? $"За победу   +{AshChieftain.Bounty} золота" : $"Bounty   +{AshChieftain.Bounty} gold");
                return;
            }
            RiftEvent e = flow.RoomEvent;
            bool show = flow.State == GameState.RiftOpen && e != null && e.Visible;
            eventCard.gameObject.SetActive(show);
            if (!show) return;
            bool running = e.State == RiftEvent.Stage.Running;
            Color tint = running && e.Remaining < 3f ? new Color32(255,136,101,255) : Mint;
            eventLine.color = tint;
            eventLine.fillAmount = running ? e.Remaining/RiftEvent.Seconds : 1f;
            for (int i=0; i<eventPips.Length; i++)
            {
                eventPips[i].gameObject.SetActive(running);
                eventPips[i].color = i < e.Count ? Gold : Track;
            }
            switch (e.State)
            {
                case RiftEvent.Stage.Ready:
                case RiftEvent.Stage.Expired:
                    bool expired = e.State == RiftEvent.Stage.Expired;
                    eventTitle.text = expired ? (ru ? "ВРЕМЯ ВЫШЛО" : "TIME IS UP") : (ru ? "БЕГ ЗА РУНАМИ" : "RUNE RUSH");
                    eventStatus.text = ru ? $"+{HeroProgression.CacheReward} ЗОЛОТА" : $"+{HeroProgression.CacheReward} GOLD";
                    eventAction.text = ru ? $"[{PlayControls.Name(PlayKey.Runes)}] Собрать 3 руны за {RiftEvent.Seconds} сек." :
                        $"[{PlayControls.Name(PlayKey.Runes)}] Collect 3 runes in {RiftEvent.Seconds} seconds";
                    break;
                case RiftEvent.Stage.Running:
                    eventTitle.text = ru ? $"РУНЫ    {e.Count} / 3" : $"RUNES    {e.Count} / 3";
                    eventStatus.text = ru ? $"{e.Remaining:0.0} СЕК." : $"{e.Remaining:0.0} SEC";
                    eventAction.text = ru ? "Пробегите сквозь бирюзовые руны" : "Run through the turquoise runes";
                    break;
                case RiftEvent.Stage.Unlocked:
                    eventTitle.text = ru ? "ТАЙНИК ОТКРЫТ" : "CACHE UNLOCKED";
                    eventStatus.text = "3 / 3";
                    eventAction.text = ru ? "Заберите золото перед воротами" : "Collect the gold in front of the gate";
                    break;
                case RiftEvent.Stage.Claimed:
                    eventTitle.text = ru ? "ТАЙНИК" : "CACHE";
                    eventStatus.text = ru ? $"+{e.Award} ЗОЛОТА" : $"+{e.Award} GOLD";
                    eventAction.text = ru ? "Руны погасли. Путь свободен" : "The runes fade. The way is clear";
                    break;
                case RiftEvent.Stage.Camp:
                    eventTitle.text = ru ? "ЛАГЕРЬ" : "CAMP";
                    eventStatus.text = ru ? "ОДИН ВЫБОР" : "CHOOSE ONE";
                    eventAction.text = !e.NearCamp ? (ru ? "Подойдите к костру у ворот" : "Approach the fire by the gate") :
                        e.Notice > 0 ? (e.Brewed ? (ru ? "Сумка полна" : "Bag full") : (ru ? "Здоровье полное" : "Full health")) :
                        (ru ? $"[{PlayControls.Name(PlayKey.Heal)}] Лечение 30%    [{PlayControls.Name(PlayKey.Brew)}] Зелье +1" : $"[{PlayControls.Name(PlayKey.Heal)}] Heal 30%    [{PlayControls.Name(PlayKey.Brew)}] Brew 1 potion");
                    break;
                case RiftEvent.Stage.Rested:
                    eventTitle.text = ru ? "ОТДЫХ ЗАВЕРШЁН" : "REST COMPLETE";
                    eventStatus.text = e.Brewed ? (ru ? "+1 ЗЕЛЬЕ" : "+1 POTION") : (ru ? "ЛЕЧЕНИЕ" : "HEALED");
                    eventAction.text = ru ? "Впереди бой с боссом" : "Boss fight ahead";
                    break;
            }
        }

        private void BuildStatus()
        {
            var plate = heroLabel.transform.parent.GetComponent<Image>();
            plate.color = Ink;
            var root = plate.rectTransform;
            Place(root,28,28,404,245);
            accentLine = Panel(root,"Crest",0,0,5,245,Gold);
            CreatePortraits(root);
            barTexture = new Texture2D(2,2,TextureFormat.RGBA32,false);
            barTexture.SetPixels(new [] {Color.white,Color.white,Color.white,Color.white});
            barTexture.Apply(false,true);
            barSprite = Sprite.Create(barTexture,new Rect(0,0,2,2),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            Style(heroLabel,106,9,164,32,21,Color.white);
            rankLabel = Label(root,"Rank",309,65,75,27,16,Mist,TextAlignmentOptions.MidlineRight);
            points = Caption(root,"HitPoints");
            Style(points,266,10,118,32,20,Mint,TextAlignmentOptions.MidlineRight);
            Bar(playerHealthFill,106,46,278,15,Mint);
            healthEcho = Instantiate(playerHealthFill,playerHealthFill.transform.parent);
            healthEcho.name = "DamageEcho";
            healthEcho.color = new Color32(255,146,101,255);
            healthEcho.transform.SetAsFirstSibling();
            for (int i=1;i<10;i++)
                Panel(playerHealthFill.transform.parent,"Notch",27.8f*i,0,1.65f,15,Ink);
            var bag = Panel(root,"Pouch",0,250,404,40,Ink);
            wallet = Caption(bag.transform,"Wallet");
            Glyph(bag.transform,35,20,3.8f,Gold,"..###..",".#+###.","#++####","#+##+##","###+###",".####..","..###..");
            Style(wallet,60,3,138,34,19,Gold);
            Panel(bag.transform,"Divide",194,9,2,22,Track);
            Glyph(bag.transform,224,20,3.8f,Coral,"..+++..","...#...","..+.#..",".+...#.",".+####.",".#####.","..###..");
            potions = Label(bag.transform,"Potions",248,3,146,34,18,Color.white);
            var vendor = Panel(root,"Vendor",0,295,404,128,Ink);
            shop = vendor.gameObject;
            tradeTitle = Caption(vendor.transform,"Merchant");
            Style(tradeTitle,16,6,372,31,20,Mint,TextAlignmentOptions.Center);
            offers = Caption(vendor.transform,"Offers");
            Style(offers,20,40,364,78,20,Color.white);
            Style(experienceText,106,65,106,27,16,Gold);
            Bar(experienceFill,215,76,88,5,Gold);
            Panel(root,"Divider",20,98,364,2,Track);

            TMP_Text[] skills = {dodgeText,abilityText,secondaryAbilityText};
            skillStates = new TMP_Text[3];
            skillKeys = new TMP_Text[3];
            keyPlates = new Image[3];
            for (int i=0;i<3;i++)
            {
                float y = 108 + i*44;
                keyPlates[i] = Panel(root,"KeyPlate",22,y,71,29,Track);
                skillKeys[i] = Caption(root,"Binding");
                Style(skillKeys[i],22,y,71,29,15,Color.white,TextAlignmentOptions.Midline);
                Style(skills[i],106,y,201,29,19,Color.white);
                var light = readyMarks[i] = Panel(root,"Ready",368,y+10,11,11,Mint);
                light.rectTransform.localRotation = Quaternion.Euler(0,0,45);
                skillStates[i] = Caption(root,"Readiness");
                Style(skillStates[i],311,y,73,29,18,Gold,TextAlignmentOptions.MidlineRight);
            }
            skillCanvas = abilityFill.GetComponentInParent<Canvas>(true).rootCanvas;
            var back = Panel(root,"DodgeTrack",106,138,SkillWidth,4,Track);
            dodgeFill = Panel(back.transform,"DodgeFill",0,0,SkillWidth,4,Gold);
            Bar(dodgeFill,106,138,SkillWidth,4,Gold);
            Bar(abilityFill,106,182,SkillWidth,4,Violet);
            Bar(secondaryAbilityFill,106,226,SkillWidth,4,Mint);

            BuildEventCard();
            BuildChestCard();
            BuildRiskPanel();
            var footer = hudScreen.transform.Find("ObjectivePlate").GetComponent<Image>();
            footer.color = Ink;
            footer.rectTransform.sizeDelta = new Vector2(684,86);
            gateArrow = Panel(footer.transform,"GateArrow",0,0,42,42,Slate).rectTransform;
            gateArrow.pivot = Vector2.one*.5f;
            gateArrow.anchoredPosition = new Vector2(41,-43);
            Glyph(gateArrow,21,21,4,Gold,"...+...","..+++..",".+###+.","###.###","...#...","...#...","...#...");
            gateArrow.gameObject.SetActive(false);
            objectiveText.rectTransform.sizeDelta = new Vector2(654,74);
            objectiveText.enableAutoSizing = true;
            objectiveText.fontSizeMax = 21;
            objectiveText.fontSizeMin = 14;
            objectiveText.alignment = TextAlignmentOptions.Center;
        }

        private void Skill(int i, TMP_Text title, string name, string key, float cooldown, bool ru)
        {
            bool ready = cooldown <= 0f;
            title.text = name;
            skillKeys[i].text = key;
            keyPlates[i].color = ready ? Track : new Color32(33,44,63,255);
            readyMarks[i].enabled = ready;
            skillStates[i].text = ready ? "" : Mathf.Max(.1f,cooldown).ToString("0.0") + (ru ? " с" : " s");
            var line = i == 0 ? dodgeFill : i == 1 ? abilityFill : secondaryAbilityFill;
            line.transform.parent.gameObject.SetActive(!ready);
        }

        private void UpdateBars()
        {
            AnimateChestCard();
            dodgeNotice.enabled = HitStop.Slowed;
            if (dodgeNotice.enabled) dodgeNotice.text = Localization.CurrentLanguage == Localization.Russian ? "ТОЧНОЕ УКЛОНЕНИЕ" : "PERFECT DODGE";
            float ratio = flow.PlayerHealth.Current / flow.PlayerHealth.Maximum;
            if (ratio < playerHealthFill.fillAmount) echoDelay = .22f;
            playerHealthFill.fillAmount = ratio;
            playerHealthFill.color = ratio <= .25f ? new Color32(255,121,96,255) : Mint;
            if (healthEcho.fillAmount < ratio) healthEcho.fillAmount = ratio;
            if (echoDelay > 0) echoDelay -= Time.deltaTime;
            else healthEcho.fillAmount = Mathf.MoveTowards(healthEcho.fillAmount,ratio,Time.deltaTime*.8f);
            if (gateArrow.gameObject.activeSelf)
            {
                if (hudCamera == null) hudCamera = Camera.main;
                if (hudCamera != null)
                {
                    Vector3 facing = hudCamera.transform.forward;
                    facing.y = 0f;
                    float angle = Vector3.SignedAngle(facing,flow.GateDirection,Vector3.up);
                    gateArrow.localRotation = Quaternion.Euler(0,0,-angle);
                }
            }
            UpdateCooldown(dodgeFill, warrior.DodgeCooldown, warrior.DodgeCooldownDuration);
            UpdateCooldown(abilityFill, warrior.AbilityCooldown, warrior.AbilityCooldownDuration);
            UpdateCooldown(secondaryAbilityFill, warrior.SecondaryAbilityCooldown, warrior.SecondaryAbilityCooldownDuration);
        }

        // Tiny changes to Image.fillAmount rebuild UI geometry. Move the edge
        // in screen pixels and reserve the last pixel for an actually ready skill.
        private void UpdateCooldown(Image bar, float remaining, float duration)
        {
            float fill = 1f;
            if (remaining > 0f && duration > 0f)
            {
                float progress = 1f - Mathf.Clamp01(remaining / duration);
                fill = Mathf.Floor(progress * skillPixels) / skillPixels;
            }
            if (bar.fillAmount != fill) bar.fillAmount = fill;
        }

        private void OnDestroy()
        {
            foreach (var sprite in portraits)
                if (sprite != null) Destroy(sprite);
            if (portraitAtlas != null) Destroy(portraitAtlas);
            illustrations?.Dispose();
            ReleaseTitle();
            if (barSprite != null) Destroy(barSprite);
            if (barTexture != null) Destroy(barTexture);
        }

        private void LateUpdate()
        {
            if (eventCard != null && eventCard.gameObject.activeInHierarchy)
                EnemyTargetDisplay.ReserveOverlay(eventCard.rectTransform);
        }

        private void RefreshHud()
        {
            if (points == null) return;
            skillPixels = Mathf.Max(1f, Mathf.Round(SkillWidth * skillCanvas.scaleFactor));
            bool ru = Localization.CurrentLanguage == Localization.Russian;
            var hp = flow.PlayerHealth;
            points.text = $"{Mathf.CeilToInt(hp.Current)} / {Mathf.CeilToInt(hp.Maximum)}";
            points.color = hp.Current <= hp.Maximum * .25f ? new Color32(255,121,96,255) : Mint;
            HeroProgression progression = warrior.Progression;
            SetPortrait(warrior.Class);
            rankLabel.text = Localization.T("hud.rank",progression.MetaRank);
            wallet.text = ru ? $"ЗОЛОТО  {progression.Gold}" : $"GOLD  {progression.Gold}";
            potions.text = ru ? $"[{PlayControls.Name(PlayKey.Drink)}]  ЗЕЛЬЯ  {progression.Potions}/3" : $"[{PlayControls.Name(PlayKey.Drink)}]  POTIONS  {progression.Potions}/3";
            potions.color = progression.Potions > 0 ? Color.white : Mist;
            RefreshEvent(ru);
            if (chestCard.gameObject.activeSelf && ru != chestRussian) SetChestText(ru);
            RefreshRisk(ru);
            bool vendorOpen = flow.State == GameState.RiftOpen;
            bool notice = Time.time < noticeUntil;
            bool racing = flow.RoomEvent != null && flow.RoomEvent.State == RiftEvent.Stage.Running;
            shop.SetActive((vendorOpen && !racing) || notice);
            if (shop.activeSelf)
            {
                bool altar = vendorOpen && flow.RoomInLocation == 1 && progression.LastAltarDepth < flow.RoomDepth;
                bool forge = vendorOpen && flow.RoomInLocation == 3;
                ((RectTransform)shop.transform).sizeDelta = new Vector2(404,forge || altar ? 155 : vendorOpen ? 128 : 43);
                offers.rectTransform.sizeDelta = new Vector2(364,forge || altar ? 105 : 78);
                if (!notice) tradeTitle.text = ru ? "ТОРГОВЕЦ РАЗЛОМА" : "RIFT MERCHANT";
                offers.enabled = vendorOpen;
                offers.text = ru ? $"[{PlayControls.Name(PlayKey.Buy)}]  Зелье  +30 HP   <color=#FFCA69>15 зол.</color>\n[{PlayControls.Name(PlayKey.Vitality)}]  Максимум HP  +15   <color=#FFCA69>55 зол.</color>" :
                    $"[{PlayControls.Name(PlayKey.Buy)}]  Potion  +30 HP   <color=#FFCA69>15 gold</color>\n[{PlayControls.Name(PlayKey.Vitality)}]  Max HP  +15   <color=#FFCA69>55 gold</color>";
                if (altar)
                {
                    string price = $"<color=#FF9585>−{HeroProgression.AltarCost} HP</color>  +{HeroProgression.AltarReward}" + (ru ? " зол." : " gold");
                    if (flow.ConfirmOffering)
                    {
                        tradeTitle.text = ru ? "ПРОКЛЯТЫЙ АЛТАРЬ" : "CURSED ALTAR";
                        offers.text = price + (ru ? "\n[Y] Принять    [N] Отказаться" : "\n[Y] Accept    [N] Decline");
                    }
                    else offers.text += (ru ? $"\n[{PlayControls.Name(PlayKey.Altar)}] Алтарь  " : $"\n[{PlayControls.Name(PlayKey.Altar)}] Altar  ") + price;
                }
                if (forge)
                {
                    if (progression.LastForgeDepth >= flow.RoomDepth)
                        offers.text += ru ? "\nКузница остыла" : "\nForge cooled";
                    else
                        offers.text += ru ? $"\n[{PlayControls.Name(PlayKey.Forge)}]  Урон +18%   <color=#FFCA69>{HeroProgression.ForgePrice} зол.</color>" :
                            $"\n[{PlayControls.Name(PlayKey.Forge)}]  Damage +18%   <color=#FFCA69>{HeroProgression.ForgePrice} gold</color>";
                }
            }
            heroLabel.text = Localization.T("hud.hero", HeroClassInfo.DisplayName(warrior.Class), progression.CurrentLevel);
            Skill(0,dodgeText,ru ? "УКЛОНЕНИЕ" : "DODGE",PlayControls.Name(PlayKey.Dodge),warrior.DodgeCooldown,ru);
            Skill(1,abilityText,AbilityName(warrior.Class,false),ru ? "ПКМ" : "RMB",warrior.AbilityCooldown,ru);
            Skill(2,secondaryAbilityText,Localization.T(warrior.SecondaryAbilityLocalizationKey),PlayControls.Name(PlayKey.Secondary),warrior.SecondaryAbilityCooldown,ru);
            experienceFill.fillAmount = progression.ExperienceRatio;
            experienceText.text = Localization.T("hud.xp", progression.CurrentExperience, progression.NextLevelExperience);
            string dimensionKey = flow.DimensionName == "NETHER" ? "dimension.nether" : flow.DimensionName == "END" ? "dimension.end" : "dimension.overworld";
            string room = Localization.T("hud.room", Localization.T(dimensionKey), flow.LocationDepth, flow.RoomInLocation, flow.RoomsInLocation);
            string objective;
            if (flow.State == GameState.Upgrade) objective = Localization.T("hud.objective_level_up");
            else if (flow.State == GameState.RelicDraft) objective = Localization.T("hud.objective_relic");
            else if (flow.State == GameState.RouteChoice) objective = Localization.T("hud.objective_route");
            else if (flow.State == GameState.RiftOpen)
                objective = Localization.T(flow.IsFinalRoom ? "hud.objective_rift_open" : "hud.objective_exit_open");
            else if (flow.State == GameState.Transitioning)
                objective = Localization.T(flow.IsFinalRoom ? "hud.objective_next_dimension" : "hud.objective_next_room");
            else objective = Localization.T("hud.enemies", flow.EnemiesRemaining);
            bool guide = vendorOpen && !racing && !flow.IsFinalRoom && flow.GateDirection.sqrMagnitude > .01f;
            gateArrow.gameObject.SetActive(guide);
            objectiveText.margin = guide ? new Vector4(60,0,0,0) : Vector4.zero;
            if (guide)
            {
                int metres = Mathf.CeilToInt(flow.GateDirection.magnitude);
                objective = flow.RoomDepth == 1 && metres > 9 && !flow.RiskQueued ?
                    Localization.T("hud.gate_hint") : Localization.T("hud.gate_distance",metres);
            }
            if (vendorOpen && !racing && flow.RoomInLocation == 2 && progression.LastChestDepth < flow.RoomDepth)
            {
                int available = Mathf.Min(HeroProgression.ChestReward,HeroProgression.MaxGold-progression.Gold);
                objective = available == 0 ? (ru ? "Кошелёк полон. Потратьте золото перед сундуком" :
                        "Wallet full. Spend gold before opening the chest")
                    : (ru ? $"Сундук справа от ворот   <color=#FFCA69>+{available} золота</color>"
                        : $"Chest right of the gate   <color=#FFCA69>+{available} gold</color>");
            }
            objectiveText.text = $"<color=#FFCA69>{room}</color>\n<size=90%>{objective}</size>";
        }

        private static string AbilityName(HeroClass heroClass, bool secondary) =>
            Localization.T($"ability.{heroClass.ToString().ToLowerInvariant()}.{(secondary ? "secondary" : "primary")}");

        public void SelectClass(HeroClass heroClass) => SelectClass(heroClass, true);

        private void SelectClass(HeroClass heroClass, bool announce)
        {
            selectedClass = heroClass;
            warrior.ConfigureClass(heroClass);
            RefreshTitleClass(heroClass);
            RefreshMeta(heroClass);
            RefreshSecondaryVariantButtons();
            RefreshClassButton(warriorButton, heroClass == HeroClass.Warrior);
            RefreshClassButton(archerButton, heroClass == HeroClass.Archer);
            RefreshClassButton(mageButton, heroClass == HeroClass.Mage);
            SetClassButtonLabel(warriorButton, 1, HeroClass.Warrior);
            SetClassButtonLabel(archerButton, 2, HeroClass.Archer);
            SetClassButtonLabel(mageButton, 3, HeroClass.Mage);
            if (announce)
            {
                Debug.Log($"HERO CLASS: {heroClass}");
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(startButton.gameObject);
            }
        }

        private void SelectSecondaryVariant(int variant)
        {
            if (!warrior.SetSecondaryVariant(variant)) return;
            SelectClass(selectedClass, false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(startButton.gameObject);
        }

        private void RefreshSecondaryVariantButtons()
        {
            if (secondaryDefaultButton == null || secondaryAlternateButton == null) return;
            string hero = warrior.Class.ToString().ToLowerInvariant();
            TMP_Text defaultLabel = secondaryDefaultButton.GetComponentInChildren<TMP_Text>();
            TMP_Text alternateLabel = secondaryAlternateButton.GetComponentInChildren<TMP_Text>();
            if (defaultLabel != null) defaultLabel.text = $"4   {Localization.T($"ability.{hero}.secondary")}";
            if (alternateLabel != null) alternateLabel.text = $"5   {Localization.T($"ability.{hero}.secondary_alt")}";
            RefreshClassButton(secondaryDefaultButton, warrior.SecondaryAbilityVariant == 0);
            RefreshClassButton(secondaryAlternateButton, warrior.SecondaryAbilityVariant == 1);
        }

        private void RefreshMeta(HeroClass heroClass)
        {
            HeroMetaSnapshot profile = HeroMetaProgression.Snapshot(heroClass);
            if (classMetaText != null)
            {
                string progress = Localization.T(profile.Rank >= HeroMetaProgression.MaxRank ? "meta.max_progress" : "meta.progress",
                    profile.Rank, profile.Experience, profile.NextRankExperience);
                rankProgress.text = progress;
                classMetaText.text = Localization.T("meta.unlocked", UnlockedSummary(heroClass, profile)) +
                    "\n" + Localization.T("meta.next", NextUnlockSummary(heroClass, profile));
            }
            if (classMetaFill != null) classMetaFill.fillAmount = profile.ExperienceRatio;
        }

        private static string UnlockedSummary(HeroClass heroClass, HeroMetaSnapshot profile)
        {
            if (profile.Rank <= 1) return Localization.T("meta.no_perks");
            string name = PerkName(heroClass, profile.Rank);
            if (profile.Rank >= HeroMetaProgression.MaxRank) return Localization.T("meta.all_perks", name);
            return Localization.T("meta.perk_summary", name, PerkDescription(heroClass, profile.Rank));
        }

        private static string NextUnlockSummary(HeroClass heroClass, HeroMetaSnapshot profile)
        {
            if (profile.Rank >= HeroMetaProgression.MaxRank) return Localization.T("meta.max_reached");
            int rank = profile.Rank + 1;
            return Localization.T("meta.rank_next", rank, PerkName(heroClass, rank), PerkDescription(heroClass, rank));
        }

        private static string PerkName(HeroClass heroClass, int rank) =>
            Localization.T($"meta.perk.{rank}.{heroClass.ToString().ToLowerInvariant()}.name");

        private static string PerkDescription(HeroClass heroClass, int rank)
        {
            string classSuffix = rank == 3 || rank == 4 ? $".{heroClass.ToString().ToLowerInvariant()}" : string.Empty;
            return Localization.T($"meta.perk.{rank}{classSuffix}.description");
        }

        private static void SetClassButtonLabel(Button button, int slot, HeroClass heroClass)
        {
            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = $"{slot}  {HeroClassInfo.DisplayName(heroClass)}";
        }

        private static void RefreshClassButton(Button button, bool selected)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = selected ? Gold : Track;
            colors.highlightedColor = selected ? new Color(1f, 0.84f, 0.47f) : new Color(0.21f, 0.34f, 0.46f);
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;
            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            if (label != null) label.color = selected ? new Color(0.06f, 0.1f, 0.18f) : Color.white;
        }

        private void RefreshDraft()
        {
            HeroProgression progression = warrior.Progression;
            HeroUpgradeOption[] options = progression.CurrentDraft;
            if (options == null || options.Length != 3) return;
            upgradeSubtitle.text = Localization.T("upgrade.subtitle", HeroClassInfo.DisplayName(warrior.Class), progression.CurrentLevel, progression.PendingChoices);
            for (int i = 0; i < upgradeButtons.Length; i++)
            {
                UpgradeCardView card = upgradeCards != null ? upgradeCards[i] : null;
                if (card != null)
                {
                    Sprite sprite = options[i].Id == HeroUpgradeId.KeenEye
                        ? Illustrations.KeenEye : upgradeIconCatalog?.GetIcon(options[i].Id, warrior.Class);
                    card.Render(LocalizedUpgrade(options[i]), i + 1, sprite, warrior.Class);
                    continue;
                }

                // Compatibility fallback for a scene that has not run UpgradeIconSetup yet.
                TMP_Text label = upgradeButtons[i].GetComponentInChildren<TMP_Text>();
                if (label == null) continue;
                HeroUpgradeOption localized = LocalizedUpgrade(options[i]);
                label.text = $"{i + 1}  {localized.Title}\n\n{localized.Description}";
                label.fontSize = 22f;
            }
        }

        private HeroUpgradeOption LocalizedUpgrade(HeroUpgradeOption option)
        {
            string id;
            switch (option.Id)
            {
                case HeroUpgradeId.Power: id = "power"; break;
                case HeroUpgradeId.Vitality: id = "vitality"; break;
                case HeroUpgradeId.Swiftness: id = "swiftness"; break;
                case HeroUpgradeId.Haste: id = "haste"; break;
                case HeroUpgradeId.RiftFury: id = "rift_fury"; break;
                case HeroUpgradeId.RiftAlacrity: id = "rift_alacrity"; break;
                case HeroUpgradeId.KeenEye:
                    int chance = warrior.Progression.CriticalPercent;
                    return new HeroUpgradeOption(option.Id, Localization.T("upgrade.eye.title"),
                        Localization.T("upgrade.eye.description", chance, chance + 5));
                case HeroUpgradeId.RiftSiphon: id = "rift_siphon"; break;
                case HeroUpgradeId.AbilityMastery: id = "ability_mastery"; break;
                default: id = "class_special"; break;
            }
            bool classTitle = option.Id == HeroUpgradeId.Power || option.Id == HeroUpgradeId.AbilityMastery || option.Id == HeroUpgradeId.ClassSpecial;
            bool classDescription = option.Id == HeroUpgradeId.AbilityMastery || option.Id == HeroUpgradeId.ClassSpecial;
            string hero = warrior.Class.ToString().ToLowerInvariant();
            string titleKey = $"upgrade.{id}{(classTitle ? "." + hero : string.Empty)}.title";
            string descriptionKey = $"upgrade.{id}{(classDescription ? "." + hero : string.Empty)}.description";
            return new HeroUpgradeOption(option.Id, Localization.T(titleKey), Localization.T(descriptionKey));
        }

        private void RefreshRouteDraft()
        {
            RoomRouteOption[] options = flow.CurrentRouteDraft;
            if (options == null || options.Length != 3 || routeChoicePanel == null) return;
            int next = flow.RoomInLocation + 1;
            bool boss = next == flow.RoomsInLocation;
            RunChoiceCardData[] cards = new RunChoiceCardData[3];
            for (int i = 0; i < cards.Length; i++)
            {
                RoomRouteOption option = options[i];
                Color accent = option.Type == RoomRouteType.Elite ? new Color(1f, 0.43f, 0.3f) :
                    option.Type == RoomRouteType.Recovery ? new Color(0.35f, 0.95f, 0.65f) : new Color(0.35f, 0.85f, 1f);
                bool recoverySpent = option.Type == RoomRouteType.Recovery && !option.IsAvailable;
                string reward = recoverySpent ? Localization.T("route.recovery.recharge") : Localization.T(RoomRouteOption.RewardKey(option.Type));
                string description;
                if (recoverySpent)
                    description = Localization.T("route.recovery.locked");
                else if (boss)
                {
                    int hp = RoomRouteOption.BossHealth(option.Type, flow.RoomDepth + 1, flow.LocationDepth);
                    string name = Localization.T(flow.DimensionName == "NETHER" ? "boss.colossus" : "boss.name");
                    description = Localization.T("route.boss", name, hp);
                }
                else
                    description = Localization.T(RoomRouteOption.DescriptionKey(option.Type),
                        RoomRouteOption.SquadSize(option.Type, next, flow.LocationDepth));
                if (!recoverySpent && option.Type == RoomRouteType.Recovery)
                    description += "\n" + Localization.T("route.recovery.heal", RoomRouteOption.SanctuaryHealingPercent);
                cards[i] = new RunChoiceCardData(Localization.T(RoomRouteOption.TitleKey(option.Type)), description, reward,
                    Illustrations.Route(option.Type), accent, option.IsAvailable);
            }
            routeChoicePanel.Show(Localization.T("route.title"),
                Localization.T("route.subtitle", next, flow.RoomsInLocation, RoomRouteOption.EntryHealing),
                Localization.T("route.hint"), cards);
        }

        private void RefreshRelicDraft()
        {
            BossRelicSystem relics = flow.Progression.Relics;
            BossRelicOption[] options = relics.CurrentDraft;
            if (options == null || options.Length != 3 || relicChoicePanel == null) return;
            RunChoiceCardData[] cards = new RunChoiceCardData[3];
            for (int i = 0; i < cards.Length; i++)
            {
                BossRelicOption option = options[i];
                string relicKey = RelicLocalizationKey(option.Id);
                cards[i] = new RunChoiceCardData(Localization.T(relicKey + ".title"), Localization.T(relicKey + ".description"),
                    Localization.T("relic.run_relic"), Illustrations.Relic(option.Id), new Color(0.8f, 0.65f, 1f));
            }
            string subtitle = Localization.T("relic.active_count", relics.ActiveRelics.Length, BossRelicSystem.MaxActiveRelics);
            if (relics.PendingReplacement != null)
                subtitle += "  -  " + Localization.T("relic.replacement", Localization.T(RelicLocalizationKey(relics.PendingReplacement.Id) + ".title"));
            relicChoicePanel.Show(Localization.T("relic.title"), subtitle, Localization.T("relic.max_active"), cards);
        }

        private string RelicLocalizationKey(BossRelicId id)
        {
            switch (id)
            {
                case BossRelicId.RiftAmplifier: return "relic.rift_amplifier";
                case BossRelicId.WardenHeart: return "relic.warden_heart";
                case BossRelicId.WindstepPrism: return "relic.windstep_prism";
                case BossRelicId.RiftReach: return warrior.Class == HeroClass.Archer ? "relic.rift_reach.archer" : "relic.rift_reach";
                default: return "relic.bloodedge_cube";
            }
        }

        public string QaTel()
        {
            HeroMetaSnapshot profile = HeroMetaProgression.Snapshot(warrior.Class);
            return $"class={warrior.Class} player_fill={playerHealthFill.fillAmount:0.00} xp_fill={experienceFill.fillAmount:0.00} " +
                $"ability_fill={abilityFill.fillAmount:0.00} secondary_fill={(secondaryAbilityFill != null ? secondaryAbilityFill.fillAmount : 0f):0.00} meta_rank={profile.Rank} meta_xp={profile.Experience}/{profile.NextRankExperience} " +
                $"meta_fill={(classMetaFill != null ? classMetaFill.fillAmount : 0f):0.00} " +
                $"route_panel={(routeChoicePanel != null && routeChoicePanel.IsVisible ? 1 : 0)} relic_panel={(relicChoicePanel != null && relicChoicePanel.IsVisible ? 1 : 0)} " +
                $"language={Localization.CurrentLanguage} {(settingsPanel != null ? settingsPanel.QaTel() : "settings_visible=missing")}";
        }

        public void RefreshState(GameState state)
        {
            if (state == GameState.Title && chestCard != null) chestCard.gameObject.SetActive(false);
            titleScreen.SetActive(state == GameState.Title);
            ShowPreview(state == GameState.Title);
            hudScreen.SetActive(state == GameState.Playing || state == GameState.Paused || state == GameState.RiftOpen || state == GameState.Transitioning);
            combatNumbers?.gameObject.SetActive(state == GameState.Playing || state == GameState.RiftOpen);
            pauseScreen.SetActive(state == GameState.Paused);
            resultsScreen.SetActive(state == GameState.Victory || state == GameState.Defeat);
            upgradeScreen.SetActive(state == GameState.Upgrade);
            routeChoicePanel?.Hide();
            relicChoicePanel?.Hide();

            Button selected = null;
            if (state == GameState.Title)
            {
                // Enter should preserve a valid checkpoint. New Game is still available explicitly.
                selected = continueButton != null ? continueButton : startButton;
                SelectClass(selectedClass, false);
            }
            else if (state == GameState.Paused) selected = resumeButton;
            else if (state == GameState.Upgrade)
            {
                RefreshDraft();
                selected = upgradeButton0;
            }
            else if (state == GameState.RouteChoice) RefreshRouteDraft();
            else if (state == GameState.RelicDraft) RefreshRelicDraft();
            else if (state == GameState.Victory || state == GameState.Defeat)
            {
                selected = retryButton;
                RefreshResults(state);
            }

            if (selected != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(selected.gameObject);
            RefreshHud();
        }
    }
}
