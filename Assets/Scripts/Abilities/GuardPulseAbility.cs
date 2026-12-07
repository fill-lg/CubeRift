using System.Collections;
using UnityEngine;

namespace CubeRift
{
    /// <summary>Warrior defensive alternative: one damaging pulse and a capped self-heal.</summary>
    public sealed class GuardPulseAbility : HeroSecondaryAbility
    {
        private const float WindupDuration = 0.35f;
        private const float ImpactVisualDuration = 0.24f;
        private const float PulseRadius = 3.2f;
        private const float DamageMultiplier = 1.15f;
        private const float HealingFraction = 0.12f;
        private const float GroundHeight = 0.14f;

        private GameObject effectRoot;
        private Transform ringVisual;
        private int hitCount;
        private float healingApplied;

        public override HeroClass AbilityClass => HeroClass.Warrior;
        public override string AbilityName => "GUARD PULSE";
        public override float CooldownDuration => 9f;
        public override int VariantIndex => 1;

        protected override IEnumerator CastRoutine()
        {
            hitCount = 0;
            healingApplied = 0f;
            CleanupVisual();

            try
            {
                if (Owner == null || OwnerHealth == null || OwnerHealth.IsDead) yield break;

                BuildVisual();
                float elapsed = 0f;
                while (elapsed < WindupDuration)
                {
                    elapsed += Time.deltaTime;
                    UpdateVisual(elapsed, Mathf.Clamp01(elapsed / WindupDuration), false);
                    yield return null;
                }

                if (Owner == null || OwnerHealth == null || OwnerHealth.IsDead) yield break;

                Vector3 center = Owner.transform.position + Vector3.up * 0.9f;
                float damage = Owner.AttackDamage * DamageMultiplier;
                hitCount = DamageEnemiesInRadius(center, PulseRadius, damage);

                float healthBefore = OwnerHealth.Current;
                OwnerHealth.Heal(OwnerHealth.Maximum * HealingFraction);
                healingApplied = Mathf.Max(0f, OwnerHealth.Current - healthBefore);

                Debug.Log($"GUARD PULSE CAST: hits={hitCount} damage={damage:0.0} radius={PulseRadius:0.00} healing={healingApplied:0.00} hp={OwnerHealth.Current:0.0}/{OwnerHealth.Maximum:0.0}");

                elapsed = 0f;
                while (elapsed < ImpactVisualDuration)
                {
                    elapsed += Time.deltaTime;
                    UpdateVisual(elapsed, Mathf.Clamp01(elapsed / ImpactVisualDuration), true);
                    yield return null;
                }
            }
            finally
            {
                CleanupVisual();
            }
        }

        private void BuildVisual()
        {
            effectRoot = new GameObject("GuardPulseAbility_Effect");
            ringVisual = new GameObject("GuardPulse_RuneRing").transform;
            ringVisual.SetParent(effectRoot.transform, false);

            const int ringSegments = 40;
            for (int i = 0; i < ringSegments; i++)
            {
                float angle = i * Mathf.PI * 2f / ringSegments;
                Vector3 position = new Vector3(
                    Mathf.Cos(angle) * PulseRadius,
                    0f,
                    Mathf.Sin(angle) * PulseRadius);
                GameObject segment = CreateVoxel(
                    $"Guard_Rune_{i:00}",
                    ringVisual,
                    position,
                    new Vector3(i % 5 == 0 ? 0.15f : 0.08f, 0.055f, i % 5 == 0 ? 0.38f : 0.23f));
                segment.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
            }

            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * 2f / 8f;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                GameObject spoke = CreateVoxel(
                    $"Guard_Spoke_{i}",
                    ringVisual,
                    direction * (PulseRadius * 0.76f) + Vector3.up * 0.015f,
                    new Vector3(0.075f, 0.045f, PulseRadius * 0.34f));
                spoke.transform.localRotation = Quaternion.Euler(0f, 90f - angle * Mathf.Rad2Deg, 0f);
            }

            UpdateVisual(0f, 0f, false);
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

        private void UpdateVisual(float elapsed, float progress, bool impact)
        {
            if (effectRoot == null || ringVisual == null || Owner == null) return;

            Vector3 ownerPosition = Owner.transform.position;
            effectRoot.transform.position = new Vector3(ownerPosition.x, GroundHeight, ownerPosition.z);
            ringVisual.localRotation = Quaternion.Euler(0f, elapsed * (impact ? 210f : 85f), 0f);

            float scale = impact
                ? Mathf.Lerp(0.28f, 1.08f, Mathf.SmoothStep(0f, 1f, progress))
                : 1f + Mathf.Sin(progress * Mathf.PI * 4f) * 0.025f;
            ringVisual.localScale = new Vector3(scale, 1f, scale);
        }

        protected override void OnCancel()
        {
            CleanupVisual();
        }

        private void CleanupVisual()
        {
            ringVisual = null;
            if (effectRoot == null) return;
            effectRoot.SetActive(false);
            Destroy(effectRoot);
            effectRoot = null;
        }

        public override string QaTel() =>
            $"{base.QaTel()} secondary_guard_hits={hitCount} secondary_guard_healing={healingApplied:0.00}";
    }
}
