using UnityEngine;

namespace CubeRift
{
    public sealed class PortalController : MonoBehaviour
    {
        [SerializeField] private Transform ring;
        [SerializeField] private GameObject glow;
        [SerializeField] private Light portalLight;
        [SerializeField] private Transform player;
        [SerializeField] private RiftRunController run;
        public bool IsActive { get; private set; }

        public void Configure(Transform targetPlayer, RiftRunController targetRun)
        {
            player = targetPlayer;
            run = targetRun;
        }

        public void Activate()
        {
            IsActive = true;
            glow.SetActive(true);
            portalLight.enabled = true;
        }

        private void Update()
        {
            ring.Rotate(0f, 0f, (IsActive ? 34f : 5f) * Time.unscaledDeltaTime);
            if (!IsActive || player == null || run == null || GameFlow.Instance == null || GameFlow.Instance.State != GameState.RiftOpen) return;
            Vector3 offset = player.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= 1.7f * 1.7f) run.EnterPortal();
        }
    }
}
