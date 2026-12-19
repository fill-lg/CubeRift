using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRift
{
    [DisallowMultipleComponent]
    public sealed class UpgradeCardView : MonoBehaviour
    {
        public static readonly Vector2 CardSize = new Vector2(450f, 350f);

        [SerializeField] private UnityEngine.UI.Image icon;
        [SerializeField] private UnityEngine.UI.Image accentLine;
        [SerializeField] private TMP_Text slotText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text descriptionText;

        public static UpgradeCardView CreateOrUpdate(UnityEngine.UI.Button button, int slot)
        {
            UpgradeCardView view = button.GetComponent<UpgradeCardView>();
            if (view == null) view = button.gameObject.AddComponent<UpgradeCardView>();

            RectTransform buttonRect = button.GetComponent<RectTransform>();
            buttonRect.sizeDelta = CardSize;

            UnityEngine.UI.Image background = button.GetComponent<UnityEngine.UI.Image>();
            if (background != null)
            {
                background.raycastTarget = true;
                UnityEngine.UI.Outline outline = button.GetComponent<UnityEngine.UI.Outline>();
                if (outline == null) outline = button.gameObject.AddComponent<UnityEngine.UI.Outline>();
                outline.effectColor = new Color(0.42f, 0.65f, 0.78f, 0.34f);
                outline.effectDistance = new Vector2(1.5f, 1.5f);
                outline.useGraphicAlpha = true;
            }

            ColorBlock colors = button.colors;
            colors.normalColor = Hex("1D3049");
            colors.highlightedColor = Hex("345671");
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = Hex("14243A");
            colors.disabledColor = Hex("131F31");
            colors.fadeDuration = 0.12f;
            button.colors = colors;

            TMP_Text oldLabel = null;
            Transform oldLabelTransform = button.transform.Find(button.name + "Label");
            if (oldLabelTransform != null) oldLabel = oldLabelTransform.GetComponent<TMP_Text>();

            view.slotText = MakeText("Slot", button.transform, slot.ToString(), 20f, Hex("F2B84B"),
                new Vector2(0f, 1f), new Vector2(20f, -16f), new Vector2(42f, 34f), FontStyles.Bold);
            view.icon = MakeImage("Icon", button.transform, new Vector2(0.5f, 1f), new Vector2(0f, -22f),
                new Vector2(142f, 142f));
            view.icon.preserveAspect = true;

            if (oldLabel == null) oldLabel = button.transform.Find("Title")?.GetComponent<TMP_Text>();
            view.titleText = oldLabel != null ? oldLabel : MakeText("Title", button.transform, "UPGRADE", 25f,
                Color.white, new Vector2(0.5f, 1f), new Vector2(0f, -172f), new Vector2(410f, 40f), FontStyles.Bold);
            view.titleText.gameObject.name = "Title";
            Place(view.titleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -172f), new Vector2(410f, 40f));
            view.titleText.alignment = TextAlignmentOptions.Center;
            view.titleText.fontStyle = FontStyles.Bold;
            view.titleText.color = Color.white;
            view.titleText.fontSize = 25f;
            view.titleText.enableAutoSizing = true;
            view.titleText.fontSizeMin = 18f;
            view.titleText.fontSizeMax = 25f;
            view.titleText.textWrappingMode = TextWrappingModes.NoWrap;
            view.titleText.raycastTarget = false;

            view.accentLine = MakeImage("AccentLine", button.transform, new Vector2(0.5f, 1f),
                new Vector2(0f, -216f), new Vector2(72f, 3f));
            view.descriptionText = MakeText("Description", button.transform, "", 20f, Hex("D6E3EC"),
                new Vector2(0.5f, 1f), new Vector2(0f, -230f), new Vector2(398f, 88f));
            view.descriptionText.alignment = TextAlignmentOptions.Top;
            view.descriptionText.enableAutoSizing = true;
            view.descriptionText.fontSizeMin = 17f;
            view.descriptionText.fontSizeMax = 20f;
            view.descriptionText.textWrappingMode = TextWrappingModes.Normal;
            return view;
        }

        public void Render(HeroUpgradeOption option, int slot, Sprite sprite, HeroClass heroClass)
        {
            if (slotText != null) slotText.text = slot.ToString();
            if (titleText != null) titleText.text = option.Title;
            if (descriptionText != null) descriptionText.text = option.Description;
            if (icon != null)
            {
                icon.sprite = sprite;
                icon.enabled = sprite != null;
            }
            bool rare = option.Id == HeroUpgradeId.KeenEye;
            if (titleText != null) titleText.color = rare ? Hex("FFCB61") : Color.white;
            if (accentLine != null) accentLine.color = rare ? Hex("FFCB61") : Accent(heroClass);
        }

        private static Color Accent(HeroClass heroClass)
        {
            if (heroClass == HeroClass.Warrior) return Hex("F2B84B");
            return heroClass == HeroClass.Archer ? Hex("59E1E8") : Hex("B58CF2");
        }

        private static UnityEngine.UI.Image MakeImage(string name, Transform parent, Vector2 anchor,
            Vector2 position, Vector2 size)
        {
            Transform existing = parent.Find(name);
            GameObject gameObject = existing != null ? existing.gameObject :
                new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            if (existing == null) gameObject.transform.SetParent(parent, false);
            Place(gameObject.GetComponent<RectTransform>(), anchor, position, size);
            UnityEngine.UI.Image image = gameObject.GetComponent<UnityEngine.UI.Image>();
            image.color = Color.white;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text MakeText(string name, Transform parent, string text, float size, Color color,
            Vector2 anchor, Vector2 position, Vector2 dimensions, FontStyles style = FontStyles.Normal)
        {
            Transform existing = parent.Find(name);
            GameObject gameObject = existing != null ? existing.gameObject :
                new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            if (existing == null) gameObject.transform.SetParent(parent, false);
            Place(gameObject.GetComponent<RectTransform>(), anchor, position, dimensions);
            TMP_Text label = gameObject.GetComponent<TMP_Text>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.fontStyle = style;
            label.alignment = anchor.x == 0f ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            rect.localScale = Vector3.one;
        }

        private static Color Hex(string value) =>
            ColorUtility.TryParseHtmlString("#" + value, out Color color) ? color : Color.magenta;
    }
}
