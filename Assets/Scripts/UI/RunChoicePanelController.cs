using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CubeRift
{
    public struct RunChoiceCardData
    {
        public string Title;
        public string Description;
        public string Reward;
        public string Glyph;
        public Color Accent;
        public bool Available;

        public RunChoiceCardData(string title, string description, string reward, string glyph, Color accent, bool available = true)
        {
            Title = title;
            Description = description;
            Reward = reward;
            Glyph = glyph;
            Accent = accent;
            Available = available;
        }
    }

    /// <summary>Reuses the established three-card uGUI language for route and relic choices.</summary>
    public sealed class RunChoicePanelController : MonoBehaviour
    {
        private GameObject panel;
        private TMP_Text titleText;
        private TMP_Text subtitleText;
        private TMP_Text hintText;
        private UnityEngine.UI.Button[] buttons;
        private UpgradeCardView[] cards;
        private TMP_Text[] glyphs;
        private TMP_Text[] rewards;

        public event Action<int> Selected;
        public bool IsVisible => panel != null && panel.activeSelf;

        public void Build(Transform canvas, GameObject upgradeScreen)
        {
            if (panel != null || canvas == null || upgradeScreen == null) return;
            panel = Instantiate(upgradeScreen, canvas, false);
            panel.name = name + "Screen";
            Transform card = panel.transform.Find("UpgradeCard");
            if (card == null) throw new InvalidOperationException("UpgradeCard template missing");
            titleText = card.Find("UpgradeTitle").GetComponent<TMP_Text>();
            subtitleText = card.Find("UpgradeSubtitle").GetComponent<TMP_Text>();
            hintText = card.Find("UpgradeHint").GetComponent<TMP_Text>();
            buttons = new UnityEngine.UI.Button[3];
            cards = new UpgradeCardView[3];
            glyphs = new TMP_Text[3];
            rewards = new TMP_Text[3];
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                buttons[i] = card.Find("UpgradeButton" + i).GetComponent<UnityEngine.UI.Button>();
                buttons[i].onClick.RemoveAllListeners();
                buttons[i].onClick.AddListener(() => Selected?.Invoke(index));
                cards[i] = buttons[i].GetComponent<UpgradeCardView>();
                glyphs[i] = MakeOverlayText("ChoiceGlyph", buttons[i].transform, titleText.font, 30f,
                    new Vector2(0.5f, 1f), new Vector2(0f, -51f), new Vector2(140f, 82f), FontStyles.Bold);
                rewards[i] = MakeOverlayText("ChoiceReward", buttons[i].transform, titleText.font, 16f,
                    new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(408f, 24f), FontStyles.Bold);
            }
            panel.SetActive(false);
        }

        public void Show(string title, string subtitle, string hint, RunChoiceCardData[] options)
        {
            if (panel == null || options == null || options.Length != buttons.Length) return;
            titleText.text = title;
            subtitleText.text = subtitle;
            hintText.text = hint;
            for (int i = 0; i < buttons.Length; i++)
            {
                RunChoiceCardData option = options[i];
                cards[i].Render(new HeroUpgradeOption(HeroUpgradeId.Power, option.Title, option.Description), i + 1, null, HeroClass.Warrior);
                buttons[i].interactable = option.Available;
                CanvasGroup group = buttons[i].GetComponent<CanvasGroup>();
                if (group == null) group = buttons[i].gameObject.AddComponent<CanvasGroup>();
                group.alpha = option.Available ? 1f : 0.58f;
                glyphs[i].text = option.Glyph;
                Color contentColor = option.Available ? option.Accent : new Color(0.55f, 0.61f, 0.68f);
                glyphs[i].color = contentColor;
                rewards[i].text = option.Reward;
                rewards[i].color = contentColor;
            }
            panel.SetActive(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(buttons[0].gameObject);
        }

        public void Hide()
        {
            if (panel != null) panel.SetActive(false);
        }

        private static TMP_Text MakeOverlayText(string objectName, Transform parent, TMP_FontAsset font, float size,
            Vector2 anchor, Vector2 position, Vector2 dimensions, FontStyles style)
        {
            GameObject child = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
            child.transform.SetParent(parent, false);
            RectTransform rect = child.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.sizeDelta = dimensions;
            rect.anchoredPosition = position;
            TMP_Text text = child.GetComponent<TMP_Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }
    }
}
