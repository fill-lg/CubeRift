using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    /// <summary>
    /// Shared lifecycle for the E ability. Input, animation gating and class selection
    /// remain in WarriorController; concrete abilities own only their cast routine.
    /// </summary>
    public abstract class HeroSecondaryAbility : MonoBehaviour
    {
        private readonly Collider[] overlapResults = new Collider[64];
        private readonly HashSet<Health> damagedTargets = new HashSet<Health>();
        private Coroutine activeRoutine;

        public abstract HeroClass AbilityClass { get; }
        public abstract string AbilityName { get; }
        public virtual int VariantIndex => 0;
        public abstract float CooldownDuration { get; }
        public float Cooldown { get; private set; }
        public int UseCount { get; private set; }
        public bool IsCasting { get; private set; }

        protected WarriorController Owner { get; private set; }
        protected Health OwnerHealth { get; private set; }
        protected CharacterController Character { get; private set; }
        protected TargetLockController TargetLock { get; private set; }
        protected Material ClassMaterial => Owner != null
            ? (AbilityClass == HeroClass.Mage ? Owner.MagicMaterial : Owner.ArrowMaterial)
            : null;

        public static event Action<HeroClass, string> Performed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Performed = null;

        public virtual void Configure(WarriorController owner)
        {
            Owner = owner;
            OwnerHealth = owner != null ? owner.GetComponent<Health>() : null;
            Character = owner != null ? owner.GetComponent<CharacterController>() : null;
            TargetLock = owner != null ? owner.GetComponent<TargetLockController>() : null;
        }

        public bool TryCast()
        {
            if (Owner == null || OwnerHealth == null || Owner.Class != AbilityClass ||
                OwnerHealth.IsDead || IsCasting || Cooldown > 0f ||
                GameFlow.Instance == null || !GameFlow.Instance.IsControllable) return false;

            Cooldown = CooldownDuration;
            UseCount++;
            IsCasting = true;
            activeRoutine = StartCoroutine(RunCast());
            Performed?.Invoke(AbilityClass, AbilityName);
            Debug.Log($"HERO SECONDARY CAST: class={AbilityClass} name={AbilityName} cooldown={CooldownDuration:0.0}");
            return true;
        }

        private IEnumerator RunCast()
        {
            yield return CastRoutine();
            activeRoutine = null;
            IsCasting = false;
        }

        protected abstract IEnumerator CastRoutine();

        private void Update()
        {
            if (GameFlow.Instance == null || !GameFlow.Instance.IsControllable) return;
            Cooldown = Mathf.Max(0f, Cooldown - Time.deltaTime);
        }

        public void ResetForClassChange()
        {
            Cancel();
            Cooldown = 0f;
            UseCount = 0;
        }

        internal void ShortenCooldown(float seconds) => Cooldown = Mathf.Max(0,Cooldown-seconds);

        public void ResetForNextRoom() => Cancel();

        public virtual void Cancel()
        {
            if (activeRoutine != null) StopCoroutine(activeRoutine);
            activeRoutine = null;
            IsCasting = false;
            OnCancel();
        }

        protected virtual void OnCancel() { }

        private void OnDisable() => Cancel();

        protected Health AimTarget()
        {
            Health target = TargetLock != null
                ? (TargetLock.Current != null ? TargetLock.Current : TargetLock.NearestAvailableTarget())
                : null;
            return target != null && !target.IsDead ? target : null;
        }

        protected int DamageEnemiesInRadius(Vector3 center, float radius, float damage)
        {
            damagedTargets.Clear();
            int hits = 0;
            int count = Physics.OverlapSphereNonAlloc(center, radius, overlapResults,
                ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Health target = overlapResults[i].GetComponentInParent<Health>();
                if (target == null || target == OwnerHealth ||
                    (target.GetComponent<EnemyUnit>() == null && target.GetComponent<DestructibleProp>() == null) ||
                    target.IsDead || !damagedTargets.Add(target)) continue;
                float applied = target.TakeHeroDamage(damage);
                target.GetComponent<VoxelActorAnimator>()?.TriggerHit();
                HitStop.Trigger(0.05f);
                hits++;
                Debug.Log($"SECONDARY HIT: class={AbilityClass} name={AbilityName} target={target.name} hp={target.Current:0.0} damage={applied:0.0}");
            }
            return hits;
        }

        public virtual bool BlocksMovement => false;
        public virtual string QaTel() =>
            $"secondary={AbilityName} secondary_cd={Cooldown:0.00} secondary_cd_duration={CooldownDuration:0.0} secondary_uses={UseCount} secondary_casting={(IsCasting ? 1 : 0)}";
    }
}
