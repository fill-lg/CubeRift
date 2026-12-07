using TMPro;
using UnityEngine;

namespace CubeRift
{
    /// <summary>Binds one TMP label to a Localization key, including live language changes.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] private TMP_Text target;
        [SerializeField] private string key;
        [Tooltip("Optional existing dynamic TMP font used for Russian text, e.g. LiberationSans SDF - Fallback.")]
        [SerializeField] private TMP_FontAsset cyrillicFont;

        private TMP_FontAsset defaultFont;
        private bool captured;

        public string Key
        {
            get => key;
            set
            {
                key = value;
                if (Application.isPlaying && isActiveAndEnabled) Refresh();
            }
        }

        public TMP_FontAsset CyrillicFont
        {
            get => cyrillicFont;
            set
            {
                cyrillicFont = value;
                if (Application.isPlaying && isActiveAndEnabled) Refresh();
            }
        }

        private void Awake() => Capture();

        private void OnEnable()
        {
            Capture();
            Localization.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => Localization.Changed -= Refresh;

        private void Reset()
        {
            target = GetComponent<TMP_Text>();
        }

        private void Capture()
        {
            if (target == null) target = GetComponent<TMP_Text>();
            if (captured || target == null) return;
            defaultFont = target.font;
            captured = true;
        }

        public void Refresh()
        {
            Capture();
            if (target == null || string.IsNullOrEmpty(key)) return;
            if (cyrillicFont != null)
                target.font = Localization.CurrentLanguage == Localization.Russian ? cyrillicFont : defaultFont;
            target.text = Localization.T(key);
        }
    }
}
