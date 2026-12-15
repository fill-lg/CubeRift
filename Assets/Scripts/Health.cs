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
        public float CurrentShield { get; private set; }
        public float ShieldRemaining { get; private set; }
        public float TotalShieldAbsorbed { get; private set; }
        public bool IsDead => Current <= 0f;
        public bool Invulnerable { get => invulnerable; set => invulnerable = value; }
        public event Action<float, float> Changed;
        public event Action<Health> Died;

        private void Awake() => Current = maximum;

        private void Update()
        {
            if (CurrentShield <= 0f) return;
            ShieldRemaining = Mathf.Max(0f, ShieldRemaining - Time.deltaTime);
            if (ShieldRemaining <= 0f) ClearShield();
        }

        public bool AddShield(float amount, float duration)
        {
            if (IsDead || amount <= 0f || duration <= 0f) return false;
            CurrentShield = Mathf.Max(CurrentShield, amount);
            ShieldRemaining = Mathf.Max(ShieldRemaining, duration);
            Changed?.Invoke(Current, maximum);
            return true;
        }

        public void ClearShield()
        {
            if (CurrentShield <= 0f && ShieldRemaining <= 0f) return;
            CurrentShield = 0f;
            ShieldRemaining = 0f;
            if (!IsDead) Changed?.Invoke(Current, maximum);
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || invulnerable || amount <= 0f) return;
            float absorbed = Mathf.Min(CurrentShield, amount);
            if (absorbed > 0f)
            {
                CurrentShield -= absorbed;
                TotalShieldAbsorbed += absorbed;
                if (CurrentShield <= 0f) ShieldRemaining = 0f;
                Debug.Log($"SHIELD ABSORB: target={name} absorbed={absorbed:0.0} remaining={CurrentShield:0.0}");
            }
            Current = Mathf.Max(0f, Current - (amount - absorbed));
            Changed?.Invoke(Current, maximum);
            if (Current <= 0f)
            {
                CurrentShield = 0f;
                ShieldRemaining = 0f;
                Died?.Invoke(this);
            }
            bool isPlayer = GetComponent<WarriorController>() != null;
            if (isPlayer)
            {
                HitStop.Trigger(0.1f);
                CameraShake.Shake(0.15f, 0.15f);
                DamageFlash.Flash(0.3f);
                Debug.Log($"HIT FEEDBACK: target={name} hit_stop=0.1 camera_shake=0.15 damage_flash=0.3");
            }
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
            RestoreSavedHealth(maximum, maximum);
        }

        internal void RestoreSavedHealth(float maxHP, float hp)
        {
            maximum = Mathf.Max(1f, maxHP);
            Current = Mathf.Clamp(hp, 0f, maximum);
            CurrentShield = 0f;
            ShieldRemaining = 0f;
            invulnerable = false;
            Changed?.Invoke(Current, maximum);
        }
    }
}
