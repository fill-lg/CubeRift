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

        private void LateUpdate()
        {
            bool visible = targetLock != null && targetLock.Current == health && !health.IsDead &&
                           GameFlow.Instance != null &&
                           (GameFlow.Instance.State == GameState.Playing || GameFlow.Instance.State == GameState.Paused);
            if (displayRoot.activeSelf != visible) displayRoot.SetActive(visible);
            if (!visible) return;

            float ratio = Mathf.Clamp01(health.Current / health.Maximum);
            healthFill.fillAmount = ratio;
            healthText.text = $"{Mathf.CeilToInt(health.Current)} / {Mathf.CeilToInt(health.Maximum)}";
            EnemyUnit unit = health.GetComponent<EnemyUnit>();
            if (nameText != null && unit != null) nameText.text = unit.DisplayName;
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera != null) displayRoot.transform.rotation = mainCamera.transform.rotation;
        }

        public string QaTel() =>
            $"target_hp={health.Current:0}/{health.Maximum:0} target_fill={healthFill.fillAmount:0.00} target_visible={(displayRoot.activeSelf ? 1 : 0)}";
    }
}
