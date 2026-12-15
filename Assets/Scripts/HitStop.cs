using UnityEngine;

namespace CubeRift
{
    /// <summary>
    /// Global hit-stop: briefly freezes Time.timeScale when the player takes or deals damage,
    /// then restores the previous scale using unscaled time. No-op while the game is paused.
    /// </summary>
    public sealed class HitStop : MonoBehaviour
    {
        private static HitStop instance;
        private float remaining;
        private float normalTimeScale;

        /// <summary>Trigger a hit-stop. Safe to call from any system.</summary>
        public static void Trigger(float duration = 0.1f)
        {
            if (duration <= 0f) return;
            if (Time.timeScale <= 0f) return; // paused: no hit-stop
            EnsureInstance();
            instance.remaining = Mathf.Max(instance.remaining, duration);
            instance.normalTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }

        private static void EnsureInstance()
        {
            if (instance != null) return;
            GameObject go = new GameObject("HitStop");
            go.hideFlags = HideFlags.HideAndDontSave;
            instance = go.AddComponent<HitStop>();
        }

        private void Update()
        {
            if (remaining <= 0f) return;
            remaining -= Time.unscaledDeltaTime;
            if (remaining > 0f) return;
            Time.timeScale = normalTimeScale;
            remaining = 0f;
        }
    }
}
