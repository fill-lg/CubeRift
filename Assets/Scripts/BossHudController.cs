using TMPro;
using UnityEngine;

namespace CubeRift
{
    /// <summary>Self-contained, non-interactive boss status display for the active boss.</summary>
    [DisallowMultipleComponent]
    public sealed class BossHudController : MonoBehaviour
    {
        private const float SearchInterval = 0.5f;
        private const float RefreshInterval = 0.1f;

        private GameObject canvasObject;
        private GameObject panelRoot;
        private Sprite uiSprite;
        private UnityEngine.UI.Image healthFill;
        private TMP_Text bossNameText;
        private TMP_Text phaseText;
        private TMP_Text warningText;
        private string warningKey;
        private TMP_Text healthText;
        private BossBrain boss;
        private TargetLockController targetLock;
        private UnityEngine.UI.Image lockDiamond;
        private Health bossHealth;
        private GameFlow flow;
        private float nextBossSearch;
        private float nextRefresh;
        private int currentPhase = 1;
        private float arrival, phasePulse;
        private RectTransform panelRect, crest, leftWing, rightWing;
        private CanvasGroup banner;
        private UnityEngine.UI.Image echo;
        private float echoHold;

        private void AnimatePanel()
        {
            float dt = Time.deltaTime;
            arrival = Mathf.Min(2f, arrival + dt);
            phasePulse = Mathf.Max(0f, phasePulse - dt);
            bool subtle = GameSettings.Current.ReducedFlashes;
            float ready = Mathf.SmoothStep(0f, 1f, arrival / .46f);
            panelRect.anchoredPosition = new Vector2(0, -12f + (subtle ? 0f : 96f * (1f-ready)));
            float open = Mathf.SmoothStep(0f,1f,arrival/.58f) * (1f-Mathf.SmoothStep(0f,1f,(arrival-1.25f)/.5f));
            banner.alpha = open;
            float width = subtle ? 90f : 125f * open;
            leftWing.sizeDelta = rightWing.sizeDelta = new Vector2(width,2f);
            crest.localRotation = Quaternion.Euler(0,0,45f + (subtle ? 0f : (1f-ready)*90f));
            phaseText.transform.localScale = Vector3.one * (subtle ? 1f : 1f+.14f*Mathf.Sin(phasePulse* Mathf.PI/.5f));
            echoHold -= dt;
            if (echoHold <= 0f) echo.fillAmount = Mathf.MoveTowards(echo.fillAmount,healthFill.fillAmount,dt*.63f);
        }

        private void Awake()
        {
            BuildCanvas();
            targetLock = Object.FindAnyObjectByType<TargetLockController>();
        }

        private void OnEnable()
        {
            nextBossSearch = 0f;
            nextRefresh = 0f;
            Localization.Changed += RefreshLocalization;
            RefreshLocalization();
        }

        private void OnDisable()
        {
            Localization.Changed -= RefreshLocalization;
            SetPanelVisible(false);
        }

        private void Update()
        {
            if (panelRoot == null) return;

            flow = GameFlow.Instance;
            bool stateAllowsBossHud = flow != null &&
                (flow.State == GameState.Playing || flow.State == GameState.Paused ||
                 flow.State == GameState.Upgrade || flow.State == GameState.RiftOpen);
            if (!stateAllowsBossHud)
            {
                SetPanelVisible(false);
                return;
            }

            if (!IsAlive(boss, bossHealth))
            {
                boss = null;
                bossHealth = null;
                if (Time.unscaledTime >= nextBossSearch)
                {
                    nextBossSearch = Time.unscaledTime + SearchInterval;
                    TryFindLivingBoss();
                }
            }

            bool alive = IsAlive(boss, bossHealth);
            SetPanelVisible(alive);
            if (!alive) return;
            AnimatePanel();
            if (warningKey != boss.WarningKey)
            {
                warningKey = boss.WarningKey;
                warningText.text = warningKey == null ? string.Empty : Localization.T(warningKey);
            }
            if (Time.unscaledTime < nextRefresh) return;

            nextRefresh = Time.unscaledTime + RefreshInterval;
            RefreshBoss();
        }

        private void TryFindLivingBoss()
        {
            BossBrain[] candidates = UnityEngine.Object.FindObjectsByType<BossBrain>(FindObjectsInactive.Exclude);
            for (int i = 0; i < candidates.Length; i++)
            {
                Health health = candidates[i].GetComponent<Health>();
                if (!IsAlive(candidates[i], health)) continue;
                arrival = phasePulse = echoHold = 0f;
                currentPhase = candidates[i].Phase;
                healthFill.fillAmount = echo.fillAmount = health.Current / health.Maximum;
                boss = candidates[i];
                bossHealth = health;
                RefreshLocalization();
                nextRefresh = 0f;
                return;
            }
        }

        private static bool IsAlive(BossBrain candidate, Health health)
        {
            return candidate != null && candidate.gameObject.activeInHierarchy &&
                health != null && !health.IsDead && health.Current > 0f;
        }

        private void RefreshBoss()
        {
            if (!IsAlive(boss, bossHealth)) return;

            if (currentPhase != boss.Phase) phasePulse = .5f;
            currentPhase = Mathf.Clamp(boss.Phase, 1, 3);
            float maximum = Mathf.Max(1f, bossHealth.Maximum);
            float current = Mathf.Clamp(bossHealth.Current, 0f, maximum);
            if (current / maximum < healthFill.fillAmount) echoHold = .2f;
            healthFill.fillAmount = Mathf.Clamp01(current / maximum);
            phaseText.text = Localization.T("boss.phase", currentPhase);
            lockDiamond.enabled = targetLock != null && targetLock.Current == bossHealth;
            healthText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(maximum)}";
            if (bossHealth.CurrentShield > 0f)
                healthText.text += $"   +{Mathf.CeilToInt(bossHealth.CurrentShield)} {Localization.T("enemy.shield")}";
        }

        private void RefreshLocalization()
        {
            if (warningText != null && warningKey != null) warningText.text = Localization.T(warningKey);
            if (bossNameText != null) bossNameText.text = Localization.T(boss != null && boss.IsColossus ? "boss.colossus" : "boss.name");
            if (phaseText != null) phaseText.text = Localization.T("boss.phase", currentPhase);
        }

        private void SetPanelVisible(bool visible)
        {
            if (panelRoot != null && panelRoot.activeSelf != visible)
                panelRoot.SetActive(visible);
        }

        public string QaTel()
        {
            bool visible = panelRoot != null && panelRoot.activeSelf;
            string bossName = boss != null ? boss.name : "none";
            float fill = healthFill != null ? healthFill.fillAmount : 0f;
            return $"visible={(visible ? 1 : 0)} boss={bossName} phase={currentPhase} fill={fill:0.00}";
        }

        private void BuildCanvas()
        {
            canvasObject = new GameObject("BossHudCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler));
            canvasObject.layer = gameObject.layer;

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;

            UnityEngine.UI.CanvasScaler scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            Texture2D white = Texture2D.whiteTexture;
            uiSprite = Sprite.Create(white, new Rect(0f, 0f, white.width, white.height),
                new Vector2(0.5f, 0.5f), 100f);
            uiSprite.name = "BossHud_RuntimeWhite";

            Color ink = Hex("091321", new Color(0.035f, 0.075f, 0.13f, 0.96f));
            Color amber = Hex("E8B84E", new Color(0.91f, 0.72f, 0.31f, 1f));
            Color coral = Hex("E76351", new Color(0.91f, 0.39f, 0.32f, 1f));
            Color barBack = Hex("251D29", new Color(0.15f, 0.11f, 0.16f, 1f));
            Color primaryText = Hex("F4F7FA", Color.white);
            Color secondaryText = Hex("D6E3EC", new Color(0.84f, 0.89f, 0.93f, 1f));

            UnityEngine.UI.Image panel = MakeImage("BossPanel", canvasObject.transform,
                new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(560f, 80f), ink);
            panelRoot = panel.gameObject;
            panelRect = panel.rectTransform;
            var seal = new GameObject("WardenSeal", typeof(RectTransform), typeof(CanvasGroup));
            seal.transform.SetParent(panelRoot.transform, false);
            banner = seal.GetComponent<CanvasGroup>();
            banner.alpha = 0;
            Vector2 middle = new Vector2(.5f,.5f);
            var sealRect = (RectTransform)seal.transform;
            sealRect.anchoredPosition = Vector2.down*57f;
            crest = MakeImage("Diamond",sealRect,middle,Vector2.zero,Vector2.one*19f,amber).rectTransform;
            MakeImage("Inset",crest,middle,Vector2.zero,Vector2.one*12f,ink);
            MakeImage("Heart",crest,middle,Vector2.zero,Vector2.one*7f,coral);
            leftWing = MakeImage("Left",sealRect,middle,new Vector2(-20,0),Vector2.zero,amber).rectTransform;
            rightWing = MakeImage("Right",sealRect,middle,new Vector2(20,0),Vector2.zero,amber).rectTransform;
            leftWing.pivot = new Vector2(1,.5f);
            rightWing.pivot = new Vector2(0,.5f);

            MakeImage("BossAccent", panelRoot.transform, new Vector2(0.5f, 1f), Vector2.zero,
                new Vector2(560f, 3f), amber);
            bossNameText = MakeText("BossName", panelRoot.transform, "RIFT WARDEN", 22f, primaryText,
                new Vector2(0f, 1f), new Vector2(18f, -8f), new Vector2(360f, 29f),
                TextAlignmentOptions.Left, FontStyles.Bold);
            bossNameText.characterSpacing = 5f;
            lockDiamond = MakeImage("Locked", panelRoot.transform, middle,
                new Vector2(-249f, -26f), new Vector2(9f, 9f), amber);
            lockDiamond.rectTransform.localRotation = Quaternion.Euler(0, 0, 45f);
            lockDiamond.enabled = false;
            phaseText = MakeText("BossPhase", panelRoot.transform, "PHASE 1 / 3", 15f, amber,
                new Vector2(1f, 1f), new Vector2(-18f, -11f), new Vector2(150f, 24f),
                TextAlignmentOptions.Right, FontStyles.Bold);

            UnityEngine.UI.Image bar = MakeImage("BossHealthBack", panelRoot.transform,
                new Vector2(0f, 1f), new Vector2(18f, -43f), new Vector2(524f, 14f), barBack);
            echo = MakeStretchImage("DamageEcho", bar.transform, amber, 2f);
            echo.type = UnityEngine.UI.Image.Type.Filled;
            echo.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            echo.fillOrigin = 0;
            healthFill = MakeStretchImage("BossHealthFill", bar.transform, coral, 2f);
            healthFill.type = UnityEngine.UI.Image.Type.Filled;
            healthFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            healthFill.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
            healthFill.fillAmount = 1f;
            foreach (float threshold in new[] { .30f, .65f })
                MakeImage("PhaseNotch",bar.transform,middle,new Vector2((threshold-.5f)*520f,0),new Vector2(4,14),ink);

            warningText = MakeText("BossWarning", panelRoot.transform, "", 14f, amber,
                new Vector2(1f, 0f), new Vector2(-18f, 5f), new Vector2(153f, 18f),
                TextAlignmentOptions.Right, FontStyles.Bold);
            healthText = MakeText("BossHealthText", panelRoot.transform, "0 / 0", 14f, secondaryText,
                new Vector2(0.5f, 0f), new Vector2(0f, 5f), new Vector2(220f, 18f),
                TextAlignmentOptions.Center, FontStyles.Normal);
            TMP_FontAsset fallbackFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF - Fallback");
            if (fallbackFont != null)
            {
                TMP_Text[] labels = canvasObject.GetComponentsInChildren<TMP_Text>(true);
                for (int i = 0; i < labels.Length; i++) labels[i].font = fallbackFont;
            }
            panelRoot.SetActive(false);
        }

        private UnityEngine.UI.Image MakeImage(string name, Transform parent, Vector2 anchor,
            Vector2 position, Vector2 size, Color color)
        {
            GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            imageObject.transform.SetParent(parent, false);
            RectTransform rect = imageObject.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;

            UnityEngine.UI.Image image = imageObject.GetComponent<UnityEngine.UI.Image>();
            image.sprite = uiSprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private UnityEngine.UI.Image MakeStretchImage(string name, Transform parent, Color color, float inset)
        {
            GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            imageObject.transform.SetParent(parent, false);
            RectTransform rect = imageObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);

            UnityEngine.UI.Image image = imageObject.GetComponent<UnityEngine.UI.Image>();
            image.sprite = uiSprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text MakeText(string name, Transform parent, string value, float fontSize,
            Color color, Vector2 anchor, Vector2 position, Vector2 size,
            TextAlignmentOptions alignment, FontStyles style)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;

            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = style;
            text.raycastTarget = false;
            return text;
        }

        private static Color Hex(string value, Color fallback)
        {
            return ColorUtility.TryParseHtmlString("#" + value, out Color color) ? color : fallback;
        }

        private void OnDestroy()
        {
            boss = null;
            bossHealth = null;
            if (canvasObject != null) Destroy(canvasObject);
            if (uiSprite != null) Destroy(uiSprite);
        }
    }
}
