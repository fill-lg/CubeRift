using UnityEngine;
using UnityEngine.UI;

namespace CubeRift
{
    /// <summary>
    /// Full-screen damage flash on the HUD. Respects GameSettings.Current.ReducedFlashes.
    /// Triggered when the player takes damage.
    /// </summary>
    public sealed class DamageFlash : MonoBehaviour
    {
        private static DamageFlash instance;
        [SerializeField] private Image flashImage;
        private float intensity;

        public static void Flash(float amount = 0.3f)
        {
            if (amount <= 0f) return;
            if (GameSettings.Current.ReducedFlashes) amount *= 0.25f;
            EnsureInstance();
            if (instance == null) return;
            instance.intensity = Mathf.Max(instance.intensity, amount);
            instance.UpdateVisual();
        }

        private static void EnsureInstance()
        {
            if (instance != null) return;
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null) return;
            GameObject go = new GameObject("DamageFlash");
            go.hideFlags = HideFlags.HideAndDontSave;
            go.transform.SetParent(canvas.transform, false);
            Image image = go.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = new Color(1f, 0f, 0f, 0f);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            instance = go.AddComponent<DamageFlash>();
            instance.flashImage = image;
        }

        private void Awake()
        {
            if (flashImage != null)
            {
                flashImage.raycastTarget = false;
                flashImage.color = new Color(1f, 0f, 0f, 0f);
            }
        }

        private void Update()
        {
            if (intensity <= 0f) return;
            intensity = Mathf.MoveTowards(intensity, 0f, Time.unscaledDeltaTime * 3f);
            UpdateVisual();
        }

        private void UpdateVisual()
        {
            if (flashImage == null) return;
            Color c = flashImage.color;
            c.a = intensity;
            flashImage.color = c;
            flashImage.gameObject.SetActive(intensity > 0.01f);
        }
    }
}
