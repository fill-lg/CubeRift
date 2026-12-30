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

        internal static event Action<Health, float, float, bool, bool> HeroHit;
        internal float LastHeroHitTime { get; private set; } = float.NegativeInfinity;
        private float nextSparkTime;

        public void TakeDamage(float amount) => ApplyDamage(amount, false);
        private int chain;
        private float chainUntil;
        internal bool Finisher { get; private set; }

        // Two enemies can finish their windups almost simultaneously. A single
        // melee exchange costs the strongest hit regardless of the update order.
        // The fixed window is shorter than the elite guard's 0.24 s follow-up.
        private const float MeleeWindow = .18f;
        private float meleeUntil, meleePeak;
        internal void ResetMeleeWindow() => meleeUntil = meleePeak = 0f;
        internal void TakeEnemyDamage(float amount) => ResolveEnemyDamage(amount, false);
        internal void TakeMeleeDamage(float amount) => ResolveEnemyDamage(amount, true);

        private void ResolveEnemyDamage(float amount, bool melee)
        {
            if (IsDead || amount <= 0f) return;
            if (invulnerable)
            {
                GetComponent<WarriorController>()?.CheckPerfectDodge();
                return;
            }
            var flow = GameFlow.Instance;
            if (flow != null && flow.PlayerHealth == this)
            {
                if (flow.ActiveRisk == 1) amount *= 1f + RunRecord.RiskDamagePercent / 100f;
                amount = flow.Progression.Relics.EnemyHit(amount,melee,MeleeWindow);
                if (melee)
                {
                    if (Time.time < meleeUntil)
                    {
                        // Only the difference can reach the shield/HP, never a second
                        // stop or flash. Extra contacts cannot extend the window.
                        float extra = Mathf.Max(0f, amount - meleePeak);
                        meleePeak += extra;
                        if (extra > 0f) ApplyDamage(extra, false, false);
                        if (RunSaveSystem.IsQaIsolated)
                            Debug.Log($"MELEE OVERLAP: peak={meleePeak:0.###} extra={extra:0.###}");
                        return;
                    }
                    meleeUntil = Time.time + MeleeWindow;
                    meleePeak = amount;
                }
            }
            TakeDamage(amount);
        }

        internal float TakeHeroDamage(float amount, bool basic = false)
        {
            Finisher = false;
            if (basic && !IsDead && !invulnerable && amount > 0f && TryGetComponent<EnemyUnit>(out _))
            {
                if (Time.time > chainUntil) chain = 0;
                chainUntil = Time.time + 1.35f;
                if (++chain == 3)
                {
                    chain = 0;
                    Finisher = true;
                    amount *= 1.25f;
                    if (RunSaveSystem.IsQaIsolated) Debug.Log("COMBO FINISHER");
                }
            }
            return ApplyDamage(amount, true);
        }

        private float ApplyDamage(float amount, bool fromHero, bool react = true)
        {
            if (IsDead || invulnerable || amount <= 0f) return 0f;
            bool enemy = TryGetComponent<EnemyUnit>(out var unit);
            var flow = GameFlow.Instance;
            bool critical = fromHero && enemy && flow != null && flow.RollCritical();
            if (fromHero && enemy && flow != null)
                amount = flow.Progression.Relics.HeroHit(amount,this,unit,flow,critical);
            float before = Current;
            float absorbed = Mathf.Min(CurrentShield, amount);
            if (absorbed > 0f)
            {
                CurrentShield -= absorbed;
                TotalShieldAbsorbed += absorbed;
                if (CurrentShield <= 0f) ShieldRemaining = 0f;
                if (RunSaveSystem.IsQaIsolated) Debug.Log($"SHIELD ABSORB: target={name} absorbed={absorbed:0.0} remaining={CurrentShield:0.0}");
            }
            Current = Mathf.Max(0f, Current - (amount - absorbed));
            float lost = before - Current;
            if (enemy)
            {
                bool boss = TryGetComponent<BossBrain>(out _);
                // A close volley should read as one burst, even if several arrows connect.
                if (Time.time >= nextSparkTime || critical || IsDead)
                {
                    ArenaSparks.Hit(transform.position, IsDead, boss, critical, absorbed > 0f);
                    nextSparkTime = Time.time + 0.11f;
                }
                if (fromHero)
                {
                    if (lost > 0f || absorbed > 0f) LastHeroHitTime = Time.time;
                    HeroHit?.Invoke(this, lost, absorbed, critical, boss);
                    if (RunSaveSystem.IsQaIsolated) Debug.Log($"HERO IMPACT: target={name} crit={(critical ? 1 : 0)} hp_lost={lost:0.##} shield={absorbed:0.##} remaining={Current:0.##}");
                }
            }
            Changed?.Invoke(Current, maximum);
            if (Current <= 0f)
            {
                CurrentShield = 0f;
                ShieldRemaining = 0f;
                Died?.Invoke(this);
            }
            bool isPlayer = GetComponent<WarriorController>() != null;
            if (isPlayer && react)
            {
                if (amount > absorbed) GetComponent<VoxelActorAnimator>()?.TriggerHit();
                HitStop.Trigger(0.1f);
                CameraShake.Shake(0.15f, 0.15f);
                DamageFlash.Flash(0.3f);
                if (RunSaveSystem.IsQaIsolated) Debug.Log($"HIT FEEDBACK: target={name} hit_stop=0.1 camera_shake=0.15 damage_flash=0.3");
            }
            return lost + absorbed;
        }

        public void ConfigureMaximum(float value, bool restoreHealth = true, float healAmount = 0f)
        {
            float previous = Current;
            maximum = Mathf.Max(1f, value);
            if (restoreHealth) LastHeroHitTime = float.NegativeInfinity;
            Current = restoreHealth ? maximum : Mathf.Min(maximum, previous + healAmount);
            Changed?.Invoke(Current, maximum);
        }

        internal bool TrySpendHealth(int cost)
        {
            // An offering is voluntary. Shields, dodge and damage reactions do not apply.
            if (cost <= 0 || Current <= cost) return false;
            Current -= cost;
            Changed?.Invoke(Current, maximum);
            return true;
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
            LastHeroHitTime = float.NegativeInfinity;
            ResetMeleeWindow();
            invulnerable = false;
            Changed?.Invoke(Current, maximum);
        }
    }
}
