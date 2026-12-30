using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRift
{
    // Project the point of contact after camera follow. A hit can outlive its enemy.
    [DefaultExecutionOrder(510)]
    public sealed class CombatNumbers : MonoBehaviour
    {
        private const float MergeWindow = 0.11f;
        private const float Lifetime = 0.76f;
        private static readonly Color Normal = new Color32(252, 250, 231, 255);
        private static readonly Color Gold = new Color32(255, 202, 81, 255);
        private static readonly Color Cyan = new Color32(107, 238, 255, 255);

        private sealed class Entry
        {
            public RectTransform Root;
            public CanvasGroup Group;
            public Image Plate;
            public TextMeshProUGUI Value, Caption;
            public Health Target;
            public Vector3 Point;
            public float Age, Hp, Shield, Side, Width;
            public bool Active, Critical, Boss;
            public int Hits;
        }

        private readonly Entry[] entries = new Entry[10];
        private RectTransform layer;
        private Camera view;
        private Material ink;

        internal static CombatNumbers Create(Transform parent, TMP_FontAsset font)
        {
            var obj = new GameObject("CombatNumbers", typeof(RectTransform), typeof(Canvas));
            obj.SetActive(false);
            var rect = (RectTransform)obj.transform;
            rect.SetParent(parent, false);
            rect.SetAsFirstSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var numbers = obj.AddComponent<CombatNumbers>();
            numbers.layer = rect;
            numbers.ink = new Material(font.material) { name = "Damage text outline" };
            numbers.ink.EnableKeyword("OUTLINE_ON");
            numbers.ink.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(13, 21, 33, 255));
            numbers.ink.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.24f);
            for (int i = 0; i < numbers.entries.Length; ++i)
            {
                var root = new GameObject("Hit", typeof(RectTransform)).GetComponent<RectTransform>();
                root.SetParent(rect, false);
                root.gameObject.SetActive(false);
                var group = root.gameObject.AddComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                var plate = new GameObject("CaptionPlate", typeof(RectTransform)).AddComponent<Image>();
                plate.transform.SetParent(root, false);
                plate.raycastTarget = false;
                plate.color = new Color32(12, 21, 33, 215);
                plate.rectTransform.anchoredPosition = Vector2.up * 43f;
                numbers.entries[i] = new Entry
                {
                    Root = root,
                    Group = group,
                    Plate = plate,
                    Value = numbers.Label(root, font, 0f),
                    Caption = numbers.Label(root, font, 43f)
                };
            }
            return numbers;
        }

        private void Start()
        {
            // The HUD was inactive in Create. Let TMP initialize on a live
            // canvas before combat, then hide the entries before rendering.
            foreach (var e in entries)
            {
                if (e.Active) continue;
                e.Root.gameObject.SetActive(true);
                e.Value.SetText("0123456789");
                e.Value.ForceMeshUpdate();
                e.Caption.SetText("CRIT 123");
                e.Caption.ForceMeshUpdate();
                e.Value.text = e.Caption.text = string.Empty;
                e.Root.gameObject.SetActive(false);
            }
        }

        private TextMeshProUGUI Label(RectTransform parent, TMP_FontAsset font, float offset)
        {
            var text = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.rectTransform.sizeDelta = new Vector2(220, 75);
            text.rectTransform.anchoredPosition = Vector2.up * offset;
            text.raycastTarget = false;
            text.font = font;
            text.fontSharedMaterial = ink;
            text.fontStyle = FontStyles.Bold;
            text.fontSize = 23f;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        private void OnEnable() => Health.HeroHit += OnHit;

        private void OnDisable()
        {
            Health.HeroHit -= OnHit;
            foreach (var e in entries)
                if (e.Active) Hide(e);
        }

        private void OnDestroy()
        {
            if (ink != null) Destroy(ink);
        }

        private static void Hide(Entry e)
        {
            e.Root.gameObject.SetActive(false);
            e.Target = null;
            e.Active = false;
        }

        private void OnHit(Health target, float lost, float absorbed, bool critical, bool boss)
        {
            if (GameSettings.Current.HideDamageNumbers) return;
            if (view == null) view = Camera.main;
            if (view == null) return;
            Vector3 point = target.transform.position + Vector3.up * (boss ? 2.45f : 1.8f);
            Vector3 screen = view.WorldToViewportPoint(point);
            if (!OnScreen(screen)) return;

            Entry free = null, oldest = entries[0], previous = null;
            foreach (var item in entries)
            {
                if (!item.Active) { free ??= item; continue; }
                if (item.Age > oldest.Age) oldest = item;
                if (item.Target == target && (previous == null || item.Age < previous.Age))
                    previous = item;
            }

            // Do not restart the merge window on every tick of a sustained attack.
            bool merge = previous != null && previous.Age <= MergeWindow;
            var e = merge ? previous : free ?? oldest;
            if (!merge)
            {
                e.Side = screen.x < 0.5f ? -1f : 1f;
                if (previous != null) e.Side = -previous.Side;
                if (screen.x < 0.13f || screen.x > 0.87f) e.Side = screen.x < 0.5f ? 1f : -1f;
                e.Hp = e.Shield = e.Age = 0f;
                e.Critical = false;
                e.Hits = 0;
                e.Active = true;
                e.Target = target;
                e.Boss = boss;
                e.Point = point;
            }
            e.Hits++;
            e.Hp += lost;
            e.Shield += absorbed;
            e.Critical |= critical;
            e.Root.gameObject.SetActive(true);
            e.Group.alpha = 1f;
            bool shieldOnly = e.Hp <= 0f;
            e.Value.fontSize = e.Critical ? 56f : 43f;
            e.Value.color = shieldOnly ? Cyan : e.Critical ? Gold : Normal;
            e.Value.SetText("{0}", Display(shieldOnly ? e.Shield : e.Hp));
            bool ru = Localization.CurrentLanguage == Localization.Russian;
            string crit = ru ? "КРИТ" : "CRIT";
            string shield = ru ? "ЩИТ" : "SHIELD";
            e.Caption.enabled = e.Critical || e.Shield > 0f || e.Hits > 1;
            e.Caption.color = e.Shield > 0f ? Cyan : Gold;
            if (e.Shield > 0f)
            {
                string prefix = e.Critical ? crit + "  " + shield : shield;
                if (shieldOnly) e.Caption.text = prefix;
                else e.Caption.SetText(prefix + " {0}", Display(e.Shield));
            }
            else if (e.Hits > 1)
            {
                string series = ru ? "СЕРИЯ {0}" : "{0} HITS";
                e.Caption.SetText(e.Critical ? series + "  " + crit : series, e.Hits);
                if (!e.Critical) e.Caption.color = Normal;
            }
            else if (e.Critical) e.Caption.text = crit;
            if (target.Finisher && e.Shield <= 0f)
            {
                e.Caption.enabled = true;
                e.Caption.text = (ru ? "КОМБО" : "COMBO") + (e.Critical ? "  " + crit : "");
            }
            e.Plate.enabled = e.Caption.enabled;
            e.Width = Mathf.Max(70f, e.Value.preferredWidth + 10f);
            if (e.Plate.enabled)
            {
                e.Plate.rectTransform.sizeDelta = new Vector2(e.Caption.preferredWidth + 18f, 30f);
                e.Width = Mathf.Max(e.Width, e.Plate.rectTransform.sizeDelta.x);
            }
        }

        private static int Display(float amount) => Mathf.Max(1, Mathf.FloorToInt(amount + 0.5f));
        private static bool OnScreen(Vector3 p) => p.z > 0f && p.x >= 0f && p.x <= 1f && p.y >= 0f && p.y <= 1f;

        private void LateUpdate()
        {
            if (view == null) return;
            Vector2 size = layer.rect.size;
            bool reduced = GameSettings.Current.ReducedFlashes;
            for (int i = 0; i < entries.Length; ++i)
            {
                var e = entries[i];
                if (!e.Active) continue;
                e.Age += Time.deltaTime;
                var screen = view.WorldToViewportPoint(e.Point);
                if (e.Age >= Lifetime || !OnScreen(screen)) { Hide(e); continue; }
                float t = e.Age / Lifetime;
                float rise = t * (2f - t);
                float drift = (e.Boss ? 192f : e.Hits > 1 || e.Shield > 0f ? 180f : 140f) + rise * (reduced ? 8f : 42f);
                Vector2 pos = new Vector2((screen.x - 0.5f) * size.x + e.Side * drift,
                    (screen.y - 0.5f) * size.y + rise * (reduced ? 40f : 94f));
                pos.x = Mathf.Clamp(pos.x, 100f - size.x / 2f, size.x / 2f - 100f);
                float ceiling = size.y / 2f - 185f;
                if (pos.x < 492f - size.x / 2f) ceiling -= 140f;
                pos.y = Mathf.Clamp(pos.y, 135f - size.y / 2f, ceiling);
                // Resolve hits after the world-space bars and crowns, even when the target has died.
                float pad = e.Critical ? 1.19f : 1.11f;
                var box = new Rect(pos.x - e.Width * pad * .5f, pos.y - 30f * pad,
                    e.Width * pad, (e.Plate.enabled ? 90f : 60f) * pad);
                e.Root.anchoredPosition = pos + EnemyTargetDisplay.PlaceHit(layer, box);
                float pop = reduced ? 0f : Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 4f));
                e.Root.localScale = Vector3.one * (1f + pop * (e.Critical ? 0.19f : 0.11f));
                float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.58f, 1f, t));
                e.Group.alpha = alpha;
            }
        }
    }
}
