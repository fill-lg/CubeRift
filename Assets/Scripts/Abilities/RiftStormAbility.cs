using System.Collections;
using UnityEngine;

namespace CubeRift
{
    /// <summary>Mage area alternative: three delayed pulses at a point fixed on cast start.</summary>
    public sealed class RiftStormAbility : HeroSecondaryAbility
    {
        private const float WindupDuration = 0.45f;
        private const float PulseInterval = 0.55f;
        private const float PulseVisualDuration = 0.30f;
        private const float PulseRadius = 3.2f;
        private const float DamageMultiplier = 0.7f;
        private const float TargetRangeBonus = 4f;
        private const float FallbackDistance = 7f;
        private const float GroundHeight = 0.14f;
        private const int PulseCount = 3;

        private GameObject effectRoot;
        private Transform telegraphVisual;
        private GameObject pulseVisual;
        private float pulseVisualAge;
        private int pulsesExecuted;
        private int hitCount;

        public override HeroClass AbilityClass => HeroClass.Mage;
        public override string AbilityName => "RIFT STORM";
        public override float CooldownDuration => 9f;
        public override int VariantIndex => 1;

        protected override IEnumerator CastRoutine()
        {
            pulsesExecuted = 0;
            hitCount = 0;
            CleanupVisuals();

            try
            {
                if (Owner == null || OwnerHealth == null || OwnerHealth.IsDead) yield break;

                Vector3 center = SelectImpactPoint();
                effectRoot = new GameObject("RiftStormAbility_Effect");
                effectRoot.transform.position = center;
                BuildTelegraph();

                float elapsed = 0f;
                while (elapsed < WindupDuration)
                {
                    elapsed += Time.deltaTime;
                    AnimateTelegraph(elapsed);
                    yield return null;
                }

                for (int pulseIndex = 0; pulseIndex < PulseCount; pulseIndex++)
                {
                    if (Owner == null || OwnerHealth == null || OwnerHealth.IsDead) yield break;

                    ApplyPulse(center, pulseIndex);
                    float waitDuration = pulseIndex < PulseCount - 1 ? PulseInterval : PulseVisualDuration;
                    elapsed = 0f;
                    while (elapsed < waitDuration)
                    {
                        float dt = Time.deltaTime;
                        elapsed += dt;
                        AnimateTelegraph(WindupDuration + pulseIndex * PulseInterval + elapsed);
                        AnimatePulse(dt);
                        yield return null;
                    }
                }
            }
            finally
            {
                CleanupVisuals();
            }
        }

        private Vector3 SelectImpactPoint()
        {
            Health target = AimTarget();
            float targetRange = Owner.AttackRange + TargetRangeBonus;
            if (target != null)
            {
                Vector3 toTarget = target.transform.position - Owner.transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude <= targetRange * targetRange)
                {
                    Vector3 targetPoint = target.transform.position;
                    targetPoint.y = GroundHeight;
                    return targetPoint;
                }
            }

            Vector3 forward = Owner.transform.forward;
            forward.y = 0f;
            forward = forward.sqrMagnitude > 0.000001f ? forward.normalized : Vector3.forward;
            Vector3 fallbackPoint = Owner.transform.position + forward * FallbackDistance;
            fallbackPoint.y = GroundHeight;
            return fallbackPoint;
        }

        private void BuildTelegraph()
        {
            telegraphVisual = new GameObject("RiftStorm_Telegraph").transform;
            telegraphVisual.SetParent(effectRoot.transform, false);

            const int ringSegments = 48;
            for (int i = 0; i < ringSegments; i++)
            {
                float angle = i * Mathf.PI * 2f / ringSegments;
                Vector3 position = new Vector3(
                    Mathf.Cos(angle) * PulseRadius,
                    0f,
                    Mathf.Sin(angle) * PulseRadius);
                GameObject segment = CreateVoxel(
                    $"Storm_Rune_{i:00}",
                    telegraphVisual,
                    position,
                    new Vector3(i % 4 == 0 ? 0.14f : 0.07f, 0.05f, i % 4 == 0 ? 0.35f : 0.22f));
                segment.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
            }

            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI * 2f / 12f;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                GameObject spoke = CreateVoxel(
                    $"Storm_Spoke_{i}",
                    telegraphVisual,
                    direction * (PulseRadius * 0.72f) + Vector3.up * 0.015f,
                    new Vector3(0.055f, 0.035f, PulseRadius * 0.4f));
                spoke.transform.localRotation = Quaternion.Euler(0f, 90f - angle * Mathf.Rad2Deg, 0f);
            }

            CreateVoxel("Storm_Center_X", telegraphVisual, Vector3.up * 0.025f,
                new Vector3(1.15f, 0.045f, 0.09f)).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            CreateVoxel("Storm_Center_Z", telegraphVisual, Vector3.up * 0.025f,
                new Vector3(1.15f, 0.045f, 0.09f)).transform.localRotation = Quaternion.Euler(0f, -45f, 0f);
        }

        private void ApplyPulse(Vector3 center, int pulseIndex)
        {
            ClearPulseVisual();
            BuildPulseVisual(pulseIndex);

            float damage = Owner.AttackDamage * DamageMultiplier;
            int hits = DamageEnemiesInRadius(center + Vector3.up * 0.9f, PulseRadius, damage);
            pulsesExecuted++;
            hitCount += hits;
            Debug.Log($"RIFT STORM PULSE: pulse={pulsesExecuted}/{PulseCount} center={center} radius={PulseRadius:0.00} damage={damage:0.0} hits={hits} total_hits={hitCount}");
        }

        private void BuildPulseVisual(int pulseIndex)
        {
            pulseVisual = new GameObject($"RiftStorm_Pulse_{pulseIndex + 1}");
            pulseVisual.transform.SetParent(effectRoot.transform, false);
            pulseVisualAge = 0f;

            const int ringSegments = 32;
            for (int i = 0; i < ringSegments; i++)
            {
                float angle = i * Mathf.PI * 2f / ringSegments;
                GameObject segment = CreateVoxel(
                    $"Pulse_Rune_{i:00}",
                    pulseVisual.transform,
                    new Vector3(Mathf.Cos(angle) * PulseRadius, 0.035f, Mathf.Sin(angle) * PulseRadius),
                    new Vector3(0.11f, 0.075f, 0.3f));
                segment.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
            }

            for (int i = 0; i < 10; i++)
            {
                float angle = i * Mathf.PI * 2f / 10f;
                GameObject shard = CreateVoxel(
                    $"Pulse_Shard_{i}",
                    pulseVisual.transform,
                    new Vector3(Mathf.Cos(angle) * PulseRadius * 0.68f, 0.28f + (i % 3) * 0.13f,
                        Mathf.Sin(angle) * PulseRadius * 0.68f),
                    new Vector3(0.13f, 0.42f, 0.13f));
                shard.transform.localRotation = Quaternion.Euler(25f, angle * Mathf.Rad2Deg, 35f);
            }

            pulseVisual.transform.localScale = new Vector3(0.2f, 1f, 0.2f);
        }

        private void AnimateTelegraph(float elapsed)
        {
            if (telegraphVisual == null) return;
            float pulse = 1f + Mathf.Sin(elapsed * 15f) * 0.025f;
            telegraphVisual.localScale = new Vector3(pulse, 1f, pulse);
            telegraphVisual.localRotation = Quaternion.Euler(0f, elapsed * 60f, 0f);
        }

        private void AnimatePulse(float dt)
        {
            if (pulseVisual == null || !pulseVisual.activeSelf) return;
            pulseVisualAge += dt;
            float progress = Mathf.Clamp01(pulseVisualAge / PulseVisualDuration);
            float scale = Mathf.Lerp(0.2f, 1.08f, Mathf.SmoothStep(0f, 1f, progress));
            pulseVisual.transform.localScale = new Vector3(scale, 1f, scale);
            pulseVisual.transform.localRotation = Quaternion.Euler(0f, progress * 150f, 0f);
            if (progress >= 1f) pulseVisual.SetActive(false);
        }

        private GameObject CreateVoxel(string objectName, Transform parent, Vector3 localPosition, Vector3 localScale)
        {
            GameObject cube = new GameObject(objectName);
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = localPosition;
            cube.transform.localScale = localScale;
            cube.AddComponent<MeshFilter>().sharedMesh = VoxelGeometry.Cube;
            MeshRenderer renderer = cube.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ClassMaterial;
            renderer.enabled = ClassMaterial != null;
            return cube;
        }

        protected override void OnCancel()
        {
            CleanupVisuals();
        }

        private void ClearPulseVisual()
        {
            if (pulseVisual == null) return;
            pulseVisual.SetActive(false);
            Destroy(pulseVisual);
            pulseVisual = null;
        }

        private void CleanupVisuals()
        {
            ClearPulseVisual();
            telegraphVisual = null;
            if (effectRoot == null) return;
            effectRoot.SetActive(false);
            Destroy(effectRoot);
            effectRoot = null;
        }

        public override string QaTel() =>
            $"{base.QaTel()} secondary_storm_pulses={pulsesExecuted} secondary_storm_hits={hitCount}";
    }
}
