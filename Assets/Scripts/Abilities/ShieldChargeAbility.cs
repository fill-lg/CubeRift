using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    /// <summary>Warrior's short shield rush with one hit per enemy per cast.</summary>
    public sealed class ShieldChargeAbility : HeroSecondaryAbility
    {
        private const float WindupDuration = 0.12f;
        private const float ChargeDuration = 0.30f;
        private const float ChargeDistance = 4.25f;
        private const float HitRadius = 1.15f;
        private const float HitHeight = 0.9f;

        private readonly Collider[] overlapResults = new Collider[64];
        private readonly HashSet<Health> damagedTargets = new HashSet<Health>();

        private GameObject chargeVisual;
        private Transform shieldVisual;
        private Transform trailVisual;
        private float distanceTraveled;
        private int hitCount;

        public override HeroClass AbilityClass => HeroClass.Warrior;
        public override string AbilityName => "SHIELD CHARGE";
        public override float CooldownDuration => 7f;
        public override bool BlocksMovement => true;

        protected override IEnumerator CastRoutine()
        {
            distanceTraveled = 0f;
            hitCount = 0;
            damagedTargets.Clear();
            CleanupVisual();
            BuildVisual();

            try
            {
                if (Owner == null || Character == null) yield break;

                float windupElapsed = 0f;
                while (windupElapsed < WindupDuration)
                {
                    windupElapsed += Time.deltaTime;
                    Vector3 facing = PlanarForward(Owner.transform.forward);
                    UpdateVisual(facing, Mathf.Clamp01(windupElapsed / WindupDuration), true);
                    yield return null;
                }

                if (Owner == null || Character == null) yield break;

                Vector3 chargeDirection = PlanarForward(Owner.transform.forward);
                float damage = Owner.AttackDamage * 1.6f;
                DamageEnemiesAt(Owner.transform.position + Vector3.up * HitHeight, damage);

                float chargeElapsed = 0f;
                while (chargeElapsed < ChargeDuration)
                {
                    float dt = Mathf.Min(Time.deltaTime, ChargeDuration - chargeElapsed);
                    float stepDistance = ChargeDistance * dt / ChargeDuration;
                    Vector3 previousPosition = Owner.transform.position;

                    // Hero displacement is collision-resolved exclusively by CharacterController.
                    CollisionFlags flags = Character.Move(chargeDirection * stepDistance);

                    Vector3 currentPosition = Owner.transform.position;
                    Vector3 actualDelta = currentPosition - previousPosition;
                    actualDelta.y = 0f;
                    distanceTraveled += actualDelta.magnitude;

                    DamageEnemiesAlongPath(previousPosition, currentPosition, damage);
                    chargeElapsed += dt;
                    UpdateVisual(chargeDirection, Mathf.Clamp01(chargeElapsed / ChargeDuration), false);

                    if ((flags & CollisionFlags.Sides) != 0) yield break;
                    yield return null;
                }
            }
            finally
            {
                CleanupVisual();
            }
        }

        private static Vector3 PlanarForward(Vector3 forward)
        {
            forward.y = 0f;
            return forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;
        }

        private void DamageEnemiesAlongPath(Vector3 from, Vector3 to, float damage)
        {
            // Sampling keeps the hit volume continuous even on a long low-framerate step.
            float sampleSpacing = HitRadius * 0.5f;
            int segments = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(from, to) / sampleSpacing));
            for (int i = 0; i <= segments; i++)
            {
                Vector3 center = Vector3.Lerp(from, to, i / (float)segments) + Vector3.up * HitHeight;
                DamageEnemiesAt(center, damage);
            }
        }

        private void DamageEnemiesAt(Vector3 center, float damage)
        {
            int count = Physics.OverlapSphereNonAlloc(center, HitRadius, overlapResults,
                ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Health target = overlapResults[i].GetComponentInParent<Health>();
                if (target == null || target == OwnerHealth || target.IsDead ||
                    (target.GetComponent<EnemyUnit>() == null && target.GetComponent<DestructibleProp>() == null) ||
                    !damagedTargets.Add(target)) continue;

                float applied = target.TakeHeroDamage(damage);
                target.GetComponent<VoxelActorAnimator>()?.TriggerHit();
                hitCount++;
                Debug.Log($"SECONDARY HIT: class={AbilityClass} name={AbilityName} target={target.name} hp={target.Current:0.0} damage={applied:0.0}");
            }
        }

        private void BuildVisual()
        {
            // A missing shared material must not fall back to Unity's pink error material.
            if (Owner == null || ClassMaterial == null) return;

            chargeVisual = new GameObject("ShieldChargeVfx");
            shieldVisual = new GameObject("VoxelShield").transform;
            shieldVisual.SetParent(chargeVisual.transform, false);

            for (int x = -1; x <= 1; x++)
            for (int y = 0; y < 3; y++)
            {
                GameObject cube = CreateVoxel($"Shield_{x}_{y}", shieldVisual, ClassMaterial);
                cube.transform.localPosition = new Vector3(x * 0.29f, 0.66f + y * 0.29f, 0.8f - Mathf.Abs(x) * 0.08f);
                cube.transform.localRotation = Quaternion.Euler(0f, x * -12f, 0f);
                cube.transform.localScale = new Vector3(0.31f, 0.31f, 0.14f);
            }

            GameObject boss = CreateVoxel("ShieldBoss", shieldVisual, ClassMaterial);
            boss.transform.localPosition = new Vector3(0f, 0.95f, 0.91f);
            boss.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            boss.transform.localScale = new Vector3(0.34f, 0.34f, 0.2f);

            trailVisual = new GameObject("ChargeWake").transform;
            trailVisual.SetParent(chargeVisual.transform, false);
            for (int i = 0; i < 6; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                int row = i / 2;
                GameObject cube = CreateVoxel($"Wake_{i}", trailVisual, ClassMaterial);
                cube.transform.localPosition = new Vector3(side * (0.28f + row * 0.15f), 0.35f + row * 0.28f, 0.25f - row * 0.35f);
                cube.transform.localRotation = Quaternion.Euler(0f, side * 12f, side * 18f);
                cube.transform.localScale = new Vector3(0.1f, 0.1f, 0.42f + row * 0.12f);
            }

            UpdateVisual(PlanarForward(Owner.transform.forward), 0f, true);
        }

        private static GameObject CreateVoxel(string name, Transform parent, Material material)
        {
            GameObject cube = new GameObject(name);
            cube.transform.SetParent(parent, false);
            cube.AddComponent<MeshFilter>().sharedMesh = VoxelGeometry.Cube;
            cube.AddComponent<MeshRenderer>().sharedMaterial = material;
            return cube;
        }

        private void UpdateVisual(Vector3 direction, float progress, bool windup)
        {
            if (chargeVisual == null || Owner == null) return;

            chargeVisual.transform.SetPositionAndRotation(Owner.transform.position,
                Quaternion.LookRotation(direction, Vector3.up));

            float shieldScale = windup
                ? Mathf.Lerp(0.62f, 1.08f, Mathf.SmoothStep(0f, 1f, progress))
                : 1f + Mathf.Sin(progress * Mathf.PI) * 0.08f;
            shieldVisual.localScale = Vector3.one * shieldScale;
            trailVisual.localScale = windup
                ? new Vector3(0.7f, 0.7f, Mathf.Lerp(0.15f, 0.6f, progress))
                : new Vector3(1f, 1f, Mathf.Lerp(0.8f, 1.35f, Mathf.Sin(progress * Mathf.PI)));
        }

        protected override void OnCancel()
        {
            CleanupVisual();
            damagedTargets.Clear();
        }

        private void CleanupVisual()
        {
            if (chargeVisual != null) Destroy(chargeVisual);
            chargeVisual = null;
            shieldVisual = null;
            trailVisual = null;
        }

        public override string QaTel() =>
            $"{base.QaTel()} secondary_charge_distance={distanceTraveled:0.00} secondary_charge_hits={hitCount}";
    }
}
