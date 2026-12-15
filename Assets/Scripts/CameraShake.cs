using UnityEngine;

namespace CubeRift
{
    /// <summary>
    /// Camera shake driven by GameSettings.Current.CameraShake. Adds a brief random offset
    /// to the camera's local position in LateUpdate so it does not fight Cinemachine framing.
    /// </summary>
    public sealed class CameraShake : MonoBehaviour
    {
        private static CameraShake instance;
        private float intensity;
        private float duration;

        /// <summary>Trigger a camera shake. Ignored when the camera-shake setting is off.</summary>
        public static void Shake(float intensity = 0.15f, float duration = 0.15f)
        {
            if (intensity <= 0f || duration <= 0f) return;
            if (!GameSettings.Current.CameraShake) return;
            EnsureInstance();
            if (instance == null) return;
            instance.intensity = Mathf.Max(instance.intensity, intensity);
            instance.duration = Mathf.Max(instance.duration, duration);
        }

        private static void EnsureInstance()
        {
            if (instance != null) return;
            Camera main = Camera.main;
            if (main == null) return;
            GameObject go = new GameObject("CameraShake");
            go.hideFlags = HideFlags.HideAndDontSave;
            go.transform.SetParent(main.transform, false);
            go.transform.localPosition = Vector3.zero;
            instance = go.AddComponent<CameraShake>();
        }

        private void LateUpdate()
        {
            if (duration <= 0f) return;
            duration -= Time.unscaledDeltaTime;
            float shake = Mathf.PerlinNoise(Time.unscaledTime * 30f, Time.unscaledTime * 37f) * 2f - 1f;
            transform.localPosition = Random.insideUnitSphere * intensity * shake;
            if (duration <= 0f)
            {
                transform.localPosition = Vector3.zero;
                intensity = 0f;
            }
        }
    }
}
