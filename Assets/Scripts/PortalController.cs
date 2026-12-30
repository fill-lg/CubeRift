using UnityEngine;

namespace CubeRift
{
    public sealed class PortalController : MonoBehaviour
    {
        [SerializeField] private Transform ring;
        [SerializeField] private Transform innerRing;
        [SerializeField] private Transform runeRing;
        [SerializeField] private GameObject glow;
        [SerializeField] private Light portalLight;
        [SerializeField] private ParticleSystem activationBurst;
        [SerializeField] private ParticleSystem ambientParticles;
        [SerializeField] private Transform player;
        [SerializeField] private RiftRunController run;

        private Vector3 surfaceBaseScale = Vector3.one;
        private float activation;
        internal WorldLandmark Landmark { private get; set; }

        public bool IsActive { get; private set; }

        // The serialized ring segments overlap at their inner corners. Alternate the
        // relief, keeping the child runes and the trigger in their own local frames.
        private static void Relief(Transform parent, string prefix, float depth)
        {
            if (parent == null) return;
            foreach (Transform segment in parent)
            {
                if (!segment.name.StartsWith(prefix, System.StringComparison.Ordinal) ||
                    !int.TryParse(segment.name.Substring(prefix.Length), out int index) || index % 2 == 0) continue;
                var size = segment.localScale;
                size.z = depth;
                segment.localScale = size;
            }
        }

        private void Awake()
        {
            Relief(ring,"OuterStone_",.59f);
            Relief(innerRing,"InnerRune_",.185f);
            if (glow != null)
            {
                surfaceBaseScale = glow.transform.localScale;
                glow.SetActive(false);
            }
            if (portalLight != null) portalLight.enabled = false;
        }

        public void Configure(Transform targetPlayer, RiftRunController targetRun)
        {
            player = targetPlayer;
            run = targetRun;
        }

        internal void UseOrbit()
        {
            if (ring != null && (glow == null || !glow.transform.IsChildOf(ring))) ring.gameObject.SetActive(false);
            if (innerRing != null && (glow == null || !glow.transform.IsChildOf(innerRing))) innerRing.gameObject.SetActive(false);
        }

        public void Activate()
        {
            if (IsActive) return;
            IsActive = true;
            Landmark?.Open();
            activation = 0f;
            if (glow != null)
            {
                glow.SetActive(true);
                glow.transform.localScale = surfaceBaseScale * 0.04f;
            }
            if (portalLight != null) portalLight.enabled = true;
            if (ambientParticles != null) ambientParticles.Play();
            if (activationBurst != null) activationBurst.Play();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (ring != null) ring.Rotate(0f, 0f, (IsActive ? 24f : 3f) * dt);
            if (innerRing != null) innerRing.Rotate(0f, 0f, (IsActive ? -42f : -5f) * dt);
            if (runeRing != null) runeRing.Rotate(0f, 1f, (IsActive ? 32f : 4f) * dt, Space.Self);

            activation = Mathf.MoveTowards(activation, IsActive ? 1f : 0f, dt * 0.72f);
            if (glow != null && IsActive)
            {
                float opening = Mathf.SmoothStep(0.04f, 1f, activation);
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 3.2f) * 0.025f * activation;
                glow.transform.localScale = surfaceBaseScale * opening * pulse;
            }
            if (portalLight != null && IsActive)
                portalLight.intensity = activation * (7f + Mathf.Sin(Time.unscaledTime * 4.5f) * 0.8f);

            if (!IsActive || activation < 0.7f || player == null || run == null || GameFlow.Instance == null || GameFlow.Instance.State != GameState.RiftOpen) return;
            Vector3 offset = player.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= 1.8f * 1.8f) run.EnterPortal();
        }
    }
}
