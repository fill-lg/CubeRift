using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CubeRift
{
    public sealed class FpsCounter : MonoBehaviour
    {
        private GameObject overlay;
        private TMP_Text label;
        private float sampleTime;
        private int sampleFrames;

        public bool Visible { get; private set; }

        private void Awake()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                enabled = false;
                return;
            }

            overlay = new GameObject("FpsCounter", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(canvas.transform, false);
            RectTransform panel = overlay.GetComponent<RectTransform>();
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.right;
            panel.anchoredPosition = new Vector2(-28f, 28f);
            panel.sizeDelta = new Vector2(132f, 44f);
            Image background = overlay.GetComponent<Image>();
            background.color = new Color(0.035f, 0.065f, 0.12f, 0.88f);
            background.raycastTarget = false;

            GameObject textObject = new GameObject("FpsText", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(overlay.transform, false);
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(12f, 6f);
            textRect.offsetMax = new Vector2(-12f, -6f);
            label = textObject.GetComponent<TextMeshProUGUI>();
            label.text = "FPS";
            label.fontSize = 22f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.35f, 0.88f, 0.91f);
            label.raycastTarget = false;
            overlay.SetActive(false);
        }

        private void OnEnable()
        {
            GameSettings.Changed += Sync;
            Sync();
        }

        private void OnDisable()
        {
            GameSettings.Changed -= Sync;
            if (overlay != null) overlay.SetActive(false);
        }

        private void Sync()
        {
            if (overlay == null) return;
            Visible = GameSettings.Current.ShowFps;
            if (overlay.activeSelf == Visible) return;
            overlay.SetActive(Visible);
            sampleTime = 0f;
            sampleFrames = 0;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f9Key.wasPressedThisFrame &&
                (!TryGetComponent<HudController>(out var hud) || !hud.ReadingKey))
                GameSettings.SetShowFps(!Visible);
            if (!Visible) return;

            sampleTime += Time.unscaledDeltaTime;
            sampleFrames++;
            if (sampleTime < 0.25f) return;
            label.text = $"{sampleFrames / sampleTime:0} FPS";
            sampleTime = 0f;
            sampleFrames = 0;
        }
    }
}
