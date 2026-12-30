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
        private Transform grille;
        private float activation;
        internal WorldLandmark Landmark { private get; set; }
        internal Transform[] BindingRoots { private get; set; }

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

        public void ConfigureVisuals(Transform gateTransform, GameObject glowObject, Light lightSource, Transform panel = null)
        {
            grille = panel;
            gate = gateTransform;
            readyGlow = glowObject;
            exitLight = lightSource;
            closedGatePosition = gate.localPosition;
        }

        public void Activate()
        {
            if (IsActive) return;
            IsActive = true;
            Landmark?.Open();
            if (readyGlow != null) readyGlow.SetActive(true);
            if (exitLight != null) exitLight.enabled = true;
        }

        internal void ApplyGatePose(float phase)
        {
            if (gate != null)
            {
                float open = Mathf.SmoothStep(0f,1f,phase);
                float rise = 3.25f * open;
                float scale = 1f - .94f * open;
                gate.localPosition = closedGatePosition + Vector3.up * rise;
                gate.localScale = new Vector3(1f, scale, 1f);
                if (grille != null)
                {
                    // Lintel underside is at 3.175 m. Fold the visible pieces just below
                    // it, independently of the gate collider and the original opening time.
                    float room = 3.16f - rise;
                    grille.localScale = new Vector3(1f, Mathf.Clamp01(room / (2.9f * scale)), 1f);
                    grille.gameObject.SetActive(room > .02f);
                }
                gate.gameObject.SetActive(phase < 1f);
            }
            if (BindingRoots != null)
            {
                float retreat = Mathf.SmoothStep(1, .07f, Mathf.Min(1,phase*1.6f));
                foreach (var root in BindingRoots) root.localScale = new Vector3(retreat,1,1);
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool moving = IsActive && activation < 1f;
            activation = Mathf.MoveTowards(activation, IsActive ? 1f : 0f, dt * 0.85f);
            if (moving) ApplyGatePose(activation);
            if (exitLight != null && IsActive)
            {
                bool quiet = GameSettings.Current.ReducedFlashes;
                exitLight.intensity = BindingRoots != null ? Mathf.SmoothStep(4.2f,quiet ? 5f : 9f,activation)
                    : quiet ? 1.65f : 2.2f + Mathf.Sin(Time.time * 2f) * .14f;
            }

            if (!IsActive || player == null || run == null || GameFlow.Instance == null || GameFlow.Instance.State != GameState.RiftOpen) return;
            Vector3 offset = player.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= 1.8f * 1.8f) run.EnterExit();
        }
    }
}
