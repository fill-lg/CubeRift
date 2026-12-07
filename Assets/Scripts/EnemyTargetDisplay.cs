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

        private void Awake()
        {
            unit = health.GetComponent<EnemyUnit>();
            mainCamera = Camera.main;
        }

        private void LateUpdate()
        {
            bool visible = targetLock != null && targetLock.Current == health && !health.IsDead &&
                           GameFlow.Instance != null &&
                           (GameFlow.Instance.State == GameState.Playing || GameFlow.Instance.State == GameState.Paused);
            if (displayRoot.activeSelf != visible) displayRoot.SetActive(visible);
            if (!visible) return;

            float ratio = Mathf.Clamp01(health.Current / health.Maximum);
            healthFill.fillAmount = ratio;
            int currentHealth = Mathf.CeilToInt(health.Current);
            int maximumHealth = Mathf.CeilToInt(health.Maximum);
            int currentShield = Mathf.CeilToInt(health.CurrentShield);
            if (currentHealth != lastCurrentHealth || maximumHealth != lastMaximumHealth || currentShield != lastShield)
            {
                lastCurrentHealth = currentHealth;
                lastMaximumHealth = maximumHealth;
                lastShield = currentShield;
                healthText.text = currentShield > 0 ? $"{currentHealth} / {maximumHealth}  +{currentShield} SHIELD" : $"{currentHealth} / {maximumHealth}";
            }
            if (nameText != null && unit != null && displayedName != unit.DisplayName)
            {
                displayedName = unit.DisplayName;
                nameText.text = displayedName;
            }
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera != null) displayRoot.transform.rotation = mainCamera.transform.rotation;
        }

        public string QaTel() =>
            $"target_hp={health.Current:0}/{health.Maximum:0} target_fill={healthFill.fillAmount:0.00} target_visible={(displayRoot.activeSelf ? 1 : 0)}";
    }
}
