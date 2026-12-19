using UnityEngine;
using UnityEngine.UI;

namespace CubeRift
{
    /// <summary>
    /// Soft edge damage indicator on the HUD. Respects GameSettings.Current.ReducedFlashes.
    /// Triggered when the player takes damage.
    /// </summary>
    public sealed class DamageFlash : MonoBehaviour
    {
        private static DamageFlash instance;
        [SerializeField] private Image flashImage;
        private float intensity;
        private Texture2D mask;

        private void OnDestroy()
        {
            if (flashImage != null && mask != null) Destroy(flashImage.sprite);
            if (mask != null) Destroy(mask);
            if (instance == this) instance = null;
        }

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
            Canvas canvas = Object.FindAnyObjectByType<HudController>()?.MapRoot.GetComponentInParent<Canvas>();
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
            const int size = 96;
            var mask = new Texture2D(size, size, TextureFormat.RGBA32, false);
            mask.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(2f*x/(size-1)-1f);
                float dy = Mathf.Abs(2f*y/(size-1)-1f);
                float edge = 1f - (1f - dx*dx*dx*dx) * (1f - dy*dy*dy*dy);
                mask.SetPixel(x, y, new Color(1, 1, 1, edge));
            }
            mask.Apply(false, true);
            instance.mask = mask;
            image.sprite = Sprite.Create(mask, new Rect(0,0,size,size), Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect);
            image.color = new Color(1f, 0.14f, 0.06f, 0f);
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
            intensity = Mathf.MoveTowards(intensity, 0f, Time.unscaledDeltaTime * 1.7f);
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
