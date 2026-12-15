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
        private SettingsPanelController settingsPanel;
        private TMP_FontAsset cyrillicFont;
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

        public bool CloseSettingsOverlay()
        {
            if (settingsPanel == null || !settingsPanel.IsVisible) return false;
            settingsPanel.Hide();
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

            Button pauseSettings = CloneButton(pauseMenuButton, "PauseSettingsButton", new Vector2(0f, -400f), 360f);
            pauseSettings.onClick.RemoveAllListeners();
            pauseSettings.onClick.AddListener(ShowSettings);
            BindText(pauseSettings.transform, "PauseMenuButtonLabel", "pause.settings");
        }

        private void ShowSettings()
        {
            settingsPanel.Show();
            titleScreen.SetActive(false);
            pauseScreen.SetActive(false);
        }

        private void OnSettingsClosed()
        {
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
            if (settingsPanel != null && settingsPanel.IsVisible) return;
            Keyboard keyboard = Keyboard.current;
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
            if (flow.State == GameState.Title || Time.unscaledTime < nextHudRefresh) return;
            nextHudRefresh = Time.unscaledTime + 0.1f;
            RefreshHud();
        }

        private void RefreshHud()
        {
            playerHealthFill.fillAmount = flow.PlayerHealth.Current / flow.PlayerHealth.Maximum;
            HeroProgression progression = warrior.Progression;
            heroLabel.text = Localization.T("hud.hero", HeroClassInfo.DisplayName(warrior.Class), progression.CurrentLevel, progression.MetaRank);
            dodgeText.text = warrior.DodgeCooldown <= 0f ? Localization.T("hud.dodge_ready") : Localization.T("hud.dodge_cooldown", warrior.DodgeCooldown);
            string primaryAbility = AbilityName(warrior.Class, false);
            abilityText.text = warrior.AbilityCooldown <= 0f
                ? Localization.T("hud.ability_ready", "RMB", primaryAbility)
                : Localization.T("hud.ability_cooldown", "RMB", primaryAbility, warrior.AbilityCooldown);
            abilityFill.fillAmount = 1f - Mathf.Clamp01(warrior.AbilityCooldown / warrior.AbilityCooldownDuration);
            if (secondaryAbilityText != null)
            {
                string secondaryAbility = Localization.T(warrior.SecondaryAbilityLocalizationKey);
                secondaryAbilityText.text = warrior.SecondaryAbilityCooldown <= 0f
                    ? Localization.T("hud.ability_ready", "E", secondaryAbility)
                    : Localization.T("hud.ability_cooldown", "E", secondaryAbility, warrior.SecondaryAbilityCooldown);
            }
            if (secondaryAbilityFill != null)
                secondaryAbilityFill.fillAmount = 1f - Mathf.Clamp01(warrior.SecondaryAbilityCooldown / warrior.SecondaryAbilityCooldownDuration);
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
            objectiveText.text = $"{room}\n{objective}";
        }

        private static string AbilityName(HeroClass heroClass, bool secondary) =>
            Localization.T($"ability.{heroClass.ToString().ToLowerInvariant()}.{(secondary ? "secondary" : "primary")}");

        public void SelectClass(HeroClass heroClass) => SelectClass(heroClass, true);

        private void SelectClass(HeroClass heroClass, bool announce)
        {
            selectedClass = heroClass;
            warrior.ConfigureClass(heroClass);
            string heroKey = heroClass.ToString().ToLowerInvariant();
            classDescription.text = warrior.SecondaryAbilityVariant == 0
                ? HeroClassInfo.Description(heroClass)
                : Localization.T($"class.{heroKey}.description_alt");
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
            if (defaultLabel != null) defaultLabel.text = $"4 E  {Localization.T($"ability.{hero}.secondary")}";
            if (alternateLabel != null) alternateLabel.text = $"5 E  {Localization.T($"ability.{hero}.secondary_alt")}";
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
                classMetaText.text = $"{progress}\n{Localization.T("meta.unlocked", UnlockedSummary(heroClass, profile))}\n" +
                    Localization.T("meta.next", NextUnlockSummary(heroClass, profile));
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
            colors.normalColor = selected ? new Color(0.95f, 0.72f, 0.29f) : new Color(0.15f, 0.23f, 0.33f);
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
                    Sprite sprite = upgradeIconCatalog != null
                        ? upgradeIconCatalog.GetIcon(options[i].Id, warrior.Class)
                        : null;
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
            RunChoiceCardData[] cards = new RunChoiceCardData[3];
            for (int i = 0; i < cards.Length; i++)
            {
                RoomRouteOption option = options[i];
                Color accent = option.Type == RoomRouteType.Elite ? new Color(1f, 0.43f, 0.3f) :
                    option.Type == RoomRouteType.Recovery ? new Color(0.35f, 0.95f, 0.65f) : new Color(0.35f, 0.85f, 1f);
                bool recoverySpent = option.Type == RoomRouteType.Recovery && !option.IsAvailable;
                string glyph = recoverySpent ? Localization.T("route.recovery.used_glyph") :
                    option.Type == RoomRouteType.Elite ? "ELITE" : option.Type == RoomRouteType.Recovery ? "+HP" : "XP";
                string reward = recoverySpent ? Localization.T("route.recovery.recharge") : Localization.T(RoomRouteOption.RewardKey(option.Type));
                cards[i] = new RunChoiceCardData(Localization.T(RoomRouteOption.TitleKey(option.Type)),
                    Localization.T(RoomRouteOption.DescriptionKey(option.Type)), reward, glyph, accent, option.IsAvailable);
            }
            routeChoicePanel.Show(Localization.T("route.title"), Localization.T("route.subtitle"), Localization.T("route.hint"), cards);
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
                string glyph = option.Id == BossRelicId.WardenHeart ? Localization.T("relic.glyph.hp") :
                    option.Id == BossRelicId.WindstepPrism ? Localization.T("relic.glyph.speed") :
                    option.Id == BossRelicId.RiftReach ? Localization.T("relic.glyph.ability_plus") :
                    option.Id == BossRelicId.BloodedgeCube ? Localization.T("relic.glyph.damage") : Localization.T("relic.glyph.ability");
                string relicKey = RelicLocalizationKey(option.Id);
                cards[i] = new RunChoiceCardData(Localization.T(relicKey + ".title"), Localization.T(relicKey + ".description"),
                    Localization.T("relic.run_relic"), glyph, new Color(0.75f, 0.55f, 1f));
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

        private void RefreshResults(GameState state)
        {
            resultTitle.text = Localization.T(state == GameState.Victory ? "results.victory" : "results.defeat");
            resultTitle.color = state == GameState.Victory ? new Color(0.35f, 0.95f, 1f) : new Color(1f, 0.38f, 0.3f);
            resultStats.text = Localization.T("results.stats", HeroClassInfo.DisplayName(warrior.Class), warrior.Progression.CurrentLevel,
                flow.RunTime, warrior.AttackCount, flow.RoomDepth, warrior.Progression.MetaRank, warrior.Progression.RunMetaExperience);
        }

        public void RefreshState(GameState state)
        {
            titleScreen.SetActive(state == GameState.Title);
            hudScreen.SetActive(state == GameState.Playing || state == GameState.Paused || state == GameState.RiftOpen || state == GameState.Transitioning);
            pauseScreen.SetActive(state == GameState.Paused);
            resultsScreen.SetActive(state == GameState.Victory || state == GameState.Defeat);
            upgradeScreen.SetActive(state == GameState.Upgrade);
            routeChoicePanel?.Hide();
            relicChoicePanel?.Hide();

            Button selected = null;
            if (state == GameState.Title)
            {
                selected = startButton;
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
