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
        private float slowRemaining;
        public static bool Slowed => instance != null && instance.slowRemaining > 0f;
        public static void PerfectDodge()
        {
            EnsureInstance();
            instance.slowRemaining = 0.38f;
            if (instance.remaining <= 0f) Time.timeScale = 0.42f;
        }

        /// <summary>Trigger a hit-stop. Safe to call from any system.</summary>
        public static void Trigger(float duration = 0.1f)
        {
            if (duration <= 0f) return;
            if (Time.timeScale <= 0f) return; // paused: no hit-stop
            EnsureInstance();
            instance.remaining = Mathf.Max(instance.remaining, duration);
            Time.timeScale = 0f;
        }

        // GameFlow owns time scale after every state transition.
        public static void Cancel()
        {
            if (instance != null) instance.remaining = instance.slowRemaining = 0f;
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
            if (remaining <= 0f && slowRemaining <= 0f) return;
            // In fixed-step captures a frame can take an arbitrary time to encode.
            // Keep the freeze in sync with the recorded action even at timeScale 0.
            float dt = Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime;
            if (remaining > 0f) remaining = Mathf.Max(0f, remaining - dt);
            else slowRemaining = Mathf.Max(0f, slowRemaining - dt);
            Time.timeScale = remaining > 0f ? 0f : slowRemaining > 0f ? 0.42f : 1f;
        }
    }
}
