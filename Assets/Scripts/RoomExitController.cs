using UnityEngine;

namespace CubeRift
{
    public sealed class RoomExitController : MonoBehaviour
    {
        [SerializeField] private Transform gate;
        [SerializeField] private GameObject readyGlow;
        [SerializeField] private Light exitLight;
        [SerializeField] private Transform player;
        [SerializeField] private RiftRunController run;

        private Vector3 closedGatePosition;
        private float activation;

        public bool IsActive { get; private set; }

        private void Awake()
        {
            if (gate != null) closedGatePosition = gate.localPosition;
            if (readyGlow != null) readyGlow.SetActive(false);
            if (exitLight != null) exitLight.enabled = false;
        }

        public void Configure(Transform targetPlayer, RiftRunController targetRun)
        {
            player = targetPlayer;
            run = targetRun;
            if (gate != null) closedGatePosition = gate.localPosition;
        }

        public void ConfigureVisuals(Transform gateTransform, GameObject glowObject, Light lightSource)
        {
            gate = gateTransform;
            readyGlow = glowObject;
            exitLight = lightSource;
            closedGatePosition = gate.localPosition;
        }

        public void Activate()
        {
            if (IsActive) return;
            IsActive = true;
            if (readyGlow != null) readyGlow.SetActive(true);
            if (exitLight != null) exitLight.enabled = true;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            activation = Mathf.MoveTowards(activation, IsActive ? 1f : 0f, dt * 0.85f);
            if (gate != null) gate.localPosition = closedGatePosition + Vector3.up * (activation * 3.4f);
            if (exitLight != null && IsActive) exitLight.intensity = 2.2f + Mathf.Sin(Time.time * 4f) * 0.35f;

            if (!IsActive || player == null || run == null || GameFlow.Instance == null || GameFlow.Instance.State != GameState.RiftOpen) return;
            Vector3 offset = player.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= 1.8f * 1.8f) run.EnterExit();
        }
    }
}
