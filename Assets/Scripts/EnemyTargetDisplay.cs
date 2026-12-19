using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRift
{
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

        private string EnemyName()
        {
            if (unit.IsColossus || unit.IsChieftain) return unit.DisplayName;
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
            healthText.fontSizeMax = 21;
            healthText.fontSizeMin = 15;
            mainCamera = Camera.main;
        }

        private void LateUpdate()
        {
            // Boss health and lock-on are already shown by the phase bar.
            bool visible = !boss && targetLock != null && targetLock.Current == health && !health.IsDead &&
                           GameFlow.Instance != null &&
                           (GameFlow.Instance.State == GameState.Playing || GameFlow.Instance.State == GameState.Paused);
            if (displayRoot.activeSelf != visible) displayRoot.SetActive(visible);
            if (!visible) return;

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
                healthText.text = currentShield > 0 ? $"{currentHealth} / {maximumHealth}  +{currentShield} {Localization.T("enemy.shield")}" : $"{currentHealth} / {maximumHealth}";
            }
            if (nameText != null && unit != null && (languageChanged || displayedName != unit.DisplayName))
            {
                displayedName = unit.DisplayName;
                nameText.text = EnemyName();
                nameText.color = unit.IsElite ? new Color32(255,201,97,255) : Color.white;
            }
            displayedLanguage = Localization.CurrentLanguage;
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera != null) displayRoot.transform.rotation = mainCamera.transform.rotation;
        }

        public string QaTel() =>
            $"target_hp={health.Current:0}/{health.Maximum:0} target_fill={healthFill.fillAmount:0.00} target_visible={(displayRoot.activeSelf ? 1 : 0)}";
    }
}
