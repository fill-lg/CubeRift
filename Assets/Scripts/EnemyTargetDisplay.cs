using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRift
{
    [DefaultExecutionOrder(505)]
    public sealed class EnemyTargetDisplay : MonoBehaviour
    {
        [SerializeField] private TargetLockController targetLock;
        [SerializeField] private Health health;
        [SerializeField] private GameObject displayRoot;
        [SerializeField] private Image healthFill;
        [SerializeField] private TMP_Text healthText;
        [SerializeField] private TMP_Text nameText;
        private Camera mainCamera;
        private EnemyUnit unit;
        private int lastCurrentHealth = -1;
        private int lastMaximumHealth = -1;
        private int lastShield = -1;
        private string displayedName;
        private string displayedLanguage;
        private bool boss;
        private const float Hold = 2.5f, Fade = .45f;
        private CanvasGroup visibility;
        private RectTransform frame, bar;
        private Vector2 frameSize, barPosition;
        private bool compact;
        private Vector3 frameScale;
        private static readonly List<Rect> occupied = new(12);
        private static readonly List<EnemyTargetDisplay> active = new(8);
        private Rect crown;
        private float measuredGap;
        private static int crownFrame = -1;
        private static int layoutFrame = -1;

        private void OnEnable() => active.Add(this);
        private void OnDisable() => active.Remove(this);

        private string EnemyName()
        {
            if (unit.IsColossus || unit.IsSerpent || unit.IsChieftain) return unit.DisplayName;
            string key = unit.Archetype switch
            {
                EnemyArchetype.OrcGuard => "enemy.guard",
                EnemyArchetype.OrcBrute => "enemy.brute",
                EnemyArchetype.DemonCaster => "enemy.caster",
                EnemyArchetype.DemonBrute => "enemy.demon",
                EnemyArchetype.ShieldSupport => "enemy.support",
                EnemyArchetype.Flanker => "enemy.flanker",
                _ => null
            };
            if (key == null) return unit.DisplayName;
            string label = Localization.T(key);
            return unit.IsElite ? Localization.T("enemy.elite",label) : label;
        }

        private void Awake()
        {
            visibility = displayRoot.AddComponent<CanvasGroup>();
            visibility.blocksRaycasts = false;
            frame = (RectTransform)displayRoot.transform;
            bar = (RectTransform)healthFill.transform.parent;
            frameSize = frame.sizeDelta;
            frame.sizeDelta = new Vector2(frameSize.x, 122f);
            frameScale = frame.localScale;
            barPosition = bar.anchoredPosition;
            unit = health.GetComponent<EnemyUnit>();
            boss = health.GetComponent<BossBrain>() != null;
            var font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF - Fallback");
            if (nameText != null)
            {
                if (font != null) nameText.font = font;
                nameText.textWrappingMode = TextWrappingModes.NoWrap;
                nameText.enableAutoSizing = true;
                nameText.fontSizeMax = 26;
                nameText.fontSizeMin = 16;
            }
            if (font != null) healthText.font = font;
            healthText.enableAutoSizing = true;
            healthText.rectTransform.sizeDelta = new Vector2(340f, 33f);
            healthText.fontSizeMax = 28;
            healthText.fontSizeMin = 15;
            if (!boss)
            {
                // Initialize world-space labels before their first visible hit.
                displayRoot.SetActive(true);
                healthText.SetText("{0} / {1}", 100f, 100f);
                healthText.ForceMeshUpdate();
                displayRoot.SetActive(false);
            }
            mainCamera = Camera.main;
        }

        private void LateUpdate()
        {
            bool locked = targetLock != null && targetLock.Current == health;
            float age = Time.time - health.LastHeroHitTime;
            // The chieftain has a persistent event bar, including his shield.
            bool pinned = unit != null && unit.IsChieftain && GameFlow.Instance != null &&
                          GameFlow.Instance.State == GameState.Playing;
            bool visible = !boss && !pinned && (locked || health.CurrentShield > 0f || age < Hold + Fade) && !health.IsDead &&
                           GameFlow.Instance != null &&
                           (GameFlow.Instance.State == GameState.Playing || GameFlow.Instance.State == GameState.Paused);
            if (displayRoot.activeSelf != visible) displayRoot.SetActive(visible);
            if (!visible) return;

            bool showCompact = !locked;
            if (compact != showCompact)
            {
                compact = showCompact;
                if (nameText != null) nameText.enabled = locked;
                frame.sizeDelta = locked ? new Vector2(frameSize.x, 122f) : new Vector2(frameSize.x, 74f);
                bar.anchoredPosition = locked ? barPosition : new Vector2(0, 19);
            }
            visibility.alpha = locked || health.CurrentShield > 0f ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (age - Hold) / Fade);
            float ratio = Mathf.Clamp01(health.Current / health.Maximum);
            healthFill.fillAmount = ratio;
            int currentHealth = Mathf.CeilToInt(health.Current);
            int maximumHealth = Mathf.CeilToInt(health.Maximum);
            int currentShield = Mathf.CeilToInt(health.CurrentShield);
            bool languageChanged = displayedLanguage != Localization.CurrentLanguage;
            if (languageChanged || currentHealth != lastCurrentHealth || maximumHealth != lastMaximumHealth || currentShield != lastShield)
            {
                lastCurrentHealth = currentHealth;
                lastMaximumHealth = maximumHealth;
                lastShield = currentShield;
                if (currentShield > 0)
                    healthText.text = $"{currentHealth} / {maximumHealth}  +{currentShield} {Localization.T("enemy.shield")}";
                else healthText.SetText("{0} / {1}", (float)currentHealth, maximumHealth);
            }
            if (nameText != null && unit != null && (languageChanged || displayedName != unit.DisplayName))
            {
                displayedName = unit.DisplayName;
                nameText.text = EnemyName();
                nameText.color = unit.IsElite ? new Color32(255,201,97,255) : Color.white;
            }
            displayedLanguage = Localization.CurrentLanguage;
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera != null)
            {
                frame.rotation = mainCamera.transform.rotation;
                float depth = Vector3.Dot(transform.position - mainCamera.transform.position, mainCamera.transform.forward);
                frame.localScale = frameScale * Mathf.Clamp(depth / 9.5f, .92f, 1.85f);
                PlaceAboveEnemy();
            }
        }

        // Project all eight corners. The highest point depends on pitch, distance,
        // the fighter's scale and the current rotation of the crown.
        private Rect ProjectCrown(Bounds bounds)
        {
            Vector3 min = bounds.min, max = bounds.max;
            Vector2 lo = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 hi = -lo;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = mainCamera.WorldToScreenPoint(new Vector3(
                    (i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z));
                if (p.z <= 0f) continue;
                lo = Vector2.Min(lo, p);
                hi = Vector2.Max(hi, p);
            }
            return Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
        }

        private static void BeginFrame()
        {
            if (layoutFrame == Time.frameCount) return;
            layoutFrame = Time.frameCount;
            occupied.Clear();
        }

        // Screen-space HUD elements register before enemy cards in LateUpdate.
        internal static void ReserveOverlay(RectTransform overlay)
        {
            BeginFrame();
            Vector2 min = overlay.TransformPoint(overlay.rect.min);
            Vector2 max = overlay.TransformPoint(overlay.rect.max);
            occupied.Add(Rect.MinMaxRect(min.x, min.y, max.x, max.y));
        }

        // Floating numbers rise until they touch a higher priority card. Work in the same
        // pixel coordinates as the projected cards and reserve each result for the next hit.
        internal static Vector2 PlaceHit(RectTransform layer, Rect local)
        {
            BeginFrame();
            Vector2 start = layer.TransformPoint(local.min);
            Vector2 end = layer.TransformPoint(local.max);
            Rect origin = Rect.MinMaxRect(start.x, start.y, end.x, end.y);
            Rect box = origin;
            float gap = Mathf.Max(3f, Screen.height / 180f);
            for (int pass = 0; pass < occupied.Count; pass++)
            {
                float y = box.y;
                foreach (var other in occupied)
                    if (box.Overlaps(other)) box.y = other.yMin - box.height - gap;
                if (box.y == y) break;
            }
            var screen = new Rect(0, 0, Screen.width, Screen.height);
            if (box.yMin < screen.height * .15f || origin.y - box.y > box.height * 1.8f)
                box = FreeSlot(origin, screen, gap);
            box.x = Mathf.Clamp(box.x, gap, screen.width - gap - box.width);
            occupied.Add(box);
            return (Vector2)layer.InverseTransformVector(box.position - origin.position);
        }

        // Reserve all crowns first, including unselected neighbours in a crowd.
        private void ReserveCrowns()
        {
            if (crownFrame == Time.frameCount) return;
            crownFrame = Time.frameCount;
            foreach (var card in active)
            {
                card.crown = default;
                if (card.unit == null || !card.unit.TryGetCrownBounds(out Bounds bounds)) continue;
                Rect projected = ProjectCrown(bounds);
                if (projected.width <= 0f || projected.height <= 0f) continue;
                card.crown = projected;
                occupied.Add(projected);
            }
        }

        // Prefer a short stack over the owner. If it would leave the viewport
        // or cover the event bar, search the closest free slot on either side.
        private static Rect FreeSlot(Rect start, Rect screen, float gap)
        {
            Rect box = start;
            float limit = screen.yMax - gap;
            for (int pass = 0; pass < occupied.Count && box.yMax <= limit; ++pass)
            {
                float initial = box.y;
                foreach (var other in occupied)
                    if (box.Overlaps(other)) box.y = other.yMax + gap;
                if (box.y == initial) return box;
            }
            if (box.yMax <= limit) return box;

            Rect left = start, right = start;
            left.y = right.y = Mathf.Min(start.y, limit - start.height);
            for (int pass = 0; pass < occupied.Count; ++pass)
            {
                float l = left.x, r = right.x;
                foreach (var other in occupied)
                {
                    if (left.Overlaps(other)) left.x = other.xMin - gap - left.width;
                    if (right.Overlaps(other)) right.x = other.xMax + gap;
                }
                if (left.x == l && right.x == r) break;
            }
            if (left.xMin < screen.xMin + gap) return right;
            if (right.xMax > screen.xMax - gap) return left;
            return start.x - left.x <= right.x - start.x ? left : right;
        }

        // Stack only intersecting cards. Measure the unshifted anchor each frame
        // so a card returns to its owner as soon as the group separates.
        private void PlaceAboveEnemy()
        {
            Vector3 center = mainCamera.WorldToScreenPoint(transform.position);
            if (center.z <= 0f) return;
            Vector3 scale = frame.lossyScale;
            Vector3 top = mainCamera.WorldToScreenPoint(transform.position +
                mainCamera.transform.up * (.5f * frame.rect.height * scale.y));
            float height = Mathf.Max(1f, 2f * (top.y - center.y));
            float width = height * frame.rect.width * scale.x / (frame.rect.height * scale.y);
            var box = new Rect(center.x - width * .5f, center.y - height * .5f, width, height);
            BeginFrame();
            ReserveCrowns();
            float gap = Mathf.Max(4f, mainCamera.pixelHeight / 120f);
            if (crown.height > 0) box.y = Mathf.Max(box.y, crown.yMax + gap);
            Rect screen = mainCamera.pixelRect;
            if (center.x >= screen.xMin && center.x <= screen.xMax && center.y <= screen.yMax)
            {
                box.x = Mathf.Clamp(box.x, screen.xMin + gap, screen.xMax - width - gap);
                box = FreeSlot(box, screen, gap);
            }
            occupied.Add(box);
            center.x = box.center.x;
            center.y = box.center.y;
            frame.position = mainCamera.ScreenToWorldPoint(center);
            if (crown.height > 0 && GameSettings.IsQaIsolated)
            {
                // Sample both transforms now. Telemetry may run after enemy movement
                // but before the next LateUpdate has repositioned the label.
                Vector3 bottom = mainCamera.WorldToScreenPoint(frame.TransformPoint(frame.rect.min));
                Vector3 upper = mainCamera.WorldToScreenPoint(frame.TransformPoint(frame.rect.max));
                measuredGap = Mathf.Max(bottom.y - crown.yMax, Mathf.Max(bottom.x - crown.xMax, crown.xMin - upper.x));
            }
        }

        public string QaTel()
        {
            string status = $"target_hp={health.Current:0}/{health.Maximum:0} target_fill={healthFill.fillAmount:0.00} target_visible={(displayRoot.activeSelf ? 1 : 0)} alpha={visibility.alpha:0.00} compact={compact}";
            if (!displayRoot.activeSelf || mainCamera == null || crown.height <= 0) return status;
            return status + $" crown_gap_px={measuredGap:0.0}";
        }
    }
}
