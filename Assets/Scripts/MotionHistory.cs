using UnityEngine;

namespace CubeRift
{
    // Observe actual horizontal travel only. Quick reversals break the prediction;
    // a sustained strafe, including a wide orbit, gradually becomes easier to lead.
    internal sealed class MotionHistory
    {
        private Vector3 recent, sustained, previousRoll;
        private float rollAt = -10f;
        private bool repeated;
        internal bool RepeatingDodge => repeated && Time.time - rollAt < 5f;

        // The Colossus reads a single world-space heading at wind-up. Keep it
        // briefly through key releases, even when a wall stops physical travel.
        private Vector3 intent;
        private float intentUntil;

        internal void RecordIntent(Vector3 direction)
        {
            if (direction.sqrMagnitude < .01f) return;
            intent = direction.normalized;
            intentUntil = Time.time + .32f;
        }

        internal Vector3 TravelDirection(Vector3 facing) =>
            Time.time < intentUntil ? intent : recent.sqrMagnitude > .64f ? recent.normalized : facing;

        internal void CompletedDodge(Vector3 displacement)
        {
            displacement.y = 0;
            if (displacement.sqrMagnitude < 1f) return;
            Vector3 direction = displacement.normalized;
            repeated = Time.time - rollAt < 5f && Vector3.Dot(previousRoll, direction) > .72f;
            previousRoll = direction;
            rollAt = Time.time;
        }
        internal float Consistency { get; private set; }

        internal void Reset()
        {
            recent = sustained = Vector3.zero;
            intentUntil = 0f;
            Consistency = 0;
            repeated = false;
            rollAt = -10f;
            previousRoll = Vector3.zero;
        }

        internal void Observe(Vector3 velocity, float dt)
        {
            if (dt <= 0f) return;
            velocity.y = 0;
            velocity = Vector3.ClampMagnitude(velocity, 7f);
            recent = Vector3.Lerp(recent, velocity, 1f - Mathf.Exp(-dt * 10f));
            sustained = Vector3.Lerp(sustained, velocity, 1f - Mathf.Exp(-dt * 1.65f));
            float alignment = Vector3.Dot(recent.normalized, sustained.normalized);
            Consistency = Mathf.InverseLerp(.45f, .94f, alignment) *
                Mathf.InverseLerp(1.2f, 4.1f, sustained.magnitude) *
                Mathf.InverseLerp(.75f, 3f, recent.magnitude);
        }

        internal Vector3 Lead(Vector3 offset, float speed, float lockSeconds)
        {
            float confidence = .24f + .74f * Consistency;
            Vector3 velocity = recent * confidence;
            float time = offset.magnitude / speed + lockSeconds;
            // Two iterations approximate flight time to a moving point. Never chase a dash across the room.
            for (int i = 0; i < 2; ++i)
                time = (offset + velocity * time).magnitude / speed + lockSeconds;
            return Vector3.ClampMagnitude(velocity * time, Mathf.Min(6f, offset.magnitude * .85f));
        }

        internal Vector3 CutOff(Vector3 towardHero)
        {
            // Intercept lateral runners instead of following their exact footsteps.
            Vector3 direction = towardHero.normalized;
            return Vector3.ClampMagnitude((recent - direction * Vector3.Dot(recent, direction)) *
                (.32f * Consistency), 1.75f);
        }
    }
}
