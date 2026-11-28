using System;
using UnityEngine;

namespace CubeRift
{
    public sealed class Health : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float maximum = 100f;
        [SerializeField] private bool invulnerable;

        public float Maximum => maximum;
        public float Current { get; private set; }
        public bool IsDead => Current <= 0f;
        public bool Invulnerable { get => invulnerable; set => invulnerable = value; }
        public event Action<float, float> Changed;
        public event Action<Health> Died;

        private void Awake() => Current = maximum;

        public void TakeDamage(float amount)
        {
            if (IsDead || invulnerable || amount <= 0f) return;
            Current = Mathf.Max(0f, Current - amount);
            Changed?.Invoke(Current, maximum);
            if (Current <= 0f) Died?.Invoke(this);
        }

        public void ConfigureMaximum(float value, bool restoreHealth = true, float healAmount = 0f)
        {
            float previous = Current;
            maximum = Mathf.Max(1f, value);
            Current = restoreHealth ? maximum : Mathf.Min(maximum, previous + healAmount);
            Changed?.Invoke(Current, maximum);
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            Current = Mathf.Min(maximum, Current + amount);
            Changed?.Invoke(Current, maximum);
        }

        public void Restore()
        {
            Current = maximum;
            invulnerable = false;
            Changed?.Invoke(Current, maximum);
        }
    }
}
