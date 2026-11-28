using UnityEngine;

namespace CubeRift
{
    public sealed class AmbientVoxel : MonoBehaviour
    {
        [SerializeField] private float bobAmplitude = 0.08f;
        [SerializeField] private float rotationSpeed = 18f;
        [SerializeField] private bool flicker;
        [SerializeField] private Light linkedLight;

        private Vector3 basePosition;
        private Vector3 baseScale;
        private float baseLightIntensity;
        private float phase;

        private void Awake()
        {
            basePosition = transform.localPosition;
            baseScale = transform.localScale;
            if (linkedLight != null) baseLightIntensity = linkedLight.intensity;
            phase = Mathf.Abs(transform.position.x * 1.73f + transform.position.z * 2.37f) + Random.value * 2f;
        }

        public void Configure(float bob, float spin, bool useFlicker, Light light = null)
        {
            bobAmplitude = bob;
            rotationSpeed = spin;
            flicker = useFlicker;
            linkedLight = light;
            basePosition = transform.localPosition;
            baseScale = transform.localScale;
            if (linkedLight != null) baseLightIntensity = linkedLight.intensity;
        }

        private void Update()
        {
            float t = Time.time * 2.2f + phase;
            transform.localPosition = basePosition + Vector3.up * (Mathf.Sin(t) * bobAmplitude);
            if (Mathf.Abs(rotationSpeed) > 0.01f) transform.Rotate(0f, rotationSpeed * Time.deltaTime, 0f, Space.Self);
            if (flicker)
            {
                float pulse = 1f + Mathf.Sin(t * 5.3f) * 0.08f + Mathf.Sin(t * 9.1f) * 0.04f;
                transform.localScale = baseScale * pulse;
                if (linkedLight != null) linkedLight.intensity = baseLightIntensity * pulse;
            }
        }
    }
}
