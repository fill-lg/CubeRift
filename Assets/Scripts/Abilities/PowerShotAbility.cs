using System.Collections;
using UnityEngine;

namespace CubeRift
{
    /// <summary>Archer alternative: a short windup followed by one high-speed arrow.</summary>
    public sealed class PowerShotAbility : HeroSecondaryAbility
    {
        private const float WindupDuration = 0.25f;
        private const float DamageMultiplier = 2.6f;
        private const float SpeedMultiplier = 1.65f;
        private const float RangeBonus = 8f;

        private GameObject telegraphRoot;

        public override HeroClass AbilityClass => HeroClass.Archer;
        public override string AbilityName => "POWER SHOT";
        public override float CooldownDuration => 6f;
        public override int VariantIndex => 1;

        protected override IEnumerator CastRoutine()
        {
            CleanupVisual();

            try
            {
                if (Owner == null || OwnerHealth == null || OwnerHealth.IsDead) yield break;

                BuildVisual();
                float elapsed = 0f;
                while (elapsed < WindupDuration)
                {
                    elapsed += Time.deltaTime;
                    Vector3 origin = ProjectileOrigin();
                    UpdateVisual(AimDirection(origin), Mathf.Clamp01(elapsed / WindupDuration));
                    yield return null;
                }

                if (Owner == null || OwnerHealth == null || OwnerHealth.IsDead) yield break;

                Vector3 castOrigin = ProjectileOrigin();
                Vector3 direction = AimDirection(castOrigin);
                float damage = Owner.AttackDamage * DamageMultiplier;
                float speed = Owner.ProjectileSpeed * SpeedMultiplier;
                float range = Owner.AttackRange + RangeBonus;

                CombatProjectile.Spawn(
                    OwnerHealth,
                    true,
                    castOrigin,
                    direction,
                    speed,
                    damage,
                    range,
                    0f,
                    ProjectileStyle.Arrow,
                    Owner.ArrowMaterial);

                Debug.Log($"POWER SHOT CAST: projectiles=1 damage={damage:0.0} speed={speed:0.00} range={range:0.00} splash=0 direction={direction}");
            }
            finally
            {
                CleanupVisual();
            }
        }

        private Vector3 ProjectileOrigin() =>
            Owner.transform.position + Vector3.up * 1.25f + PlanarForward(Owner.transform.forward) * 0.7f;

        private Vector3 AimDirection(Vector3 origin)
        {
            Health target = AimTarget();
            if (target != null)
            {
                Vector3 toTarget = target.transform.position - Owner.transform.position;
                toTarget.y = 0f;
                float range = Owner.AttackRange + RangeBonus;
                if (toTarget.sqrMagnitude <= range * range)
                {
                    Vector3 direction = target.transform.position + Vector3.up * 1.05f - origin;
                    if (direction.sqrMagnitude > 0.000001f) return direction.normalized;
                }
            }

            return PlanarForward(Owner.transform.forward);
        }

        private static Vector3 PlanarForward(Vector3 forward)
        {
            forward.y = 0f;
            return forward.sqrMagnitude > 0.000001f ? forward.normalized : Vector3.forward;
        }

        private void BuildVisual()
        {
            telegraphRoot = new GameObject("PowerShotAbility_Telegraph");
            for (int i = 0; i < 7; i++)
            {
                GameObject voxel = CreateVoxel(
                    $"PowerShot_Charge_{i}",
                    telegraphRoot.transform,
                    new Vector3(0f, 0f, 0.55f + i * 0.24f),
                    new Vector3(i == 6 ? 0.13f : 0.055f, i == 6 ? 0.13f : 0.055f, i == 6 ? 0.2f : 0.15f));
                if (i == 6) voxel.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }

            UpdateVisual(PlanarForward(Owner.transform.forward), 0f);
        }

        private GameObject CreateVoxel(string objectName, Transform parent, Vector3 localPosition, Vector3 localScale)
        {
            GameObject cube = new GameObject(objectName);
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = localPosition;
            cube.transform.localScale = localScale;
            cube.AddComponent<MeshFilter>().sharedMesh = VoxelGeometry.Cube;
            MeshRenderer renderer = cube.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Owner.ArrowMaterial;
            renderer.enabled = Owner.ArrowMaterial != null;
            return cube;
        }

        private void UpdateVisual(Vector3 direction, float progress)
        {
            if (telegraphRoot == null || Owner == null) return;
            telegraphRoot.transform.SetPositionAndRotation(
                ProjectileOrigin(),
                Quaternion.LookRotation(direction, Vector3.up));
            float charge = Mathf.Lerp(0.2f, 1f, Mathf.SmoothStep(0f, 1f, progress));
            telegraphRoot.transform.localScale = new Vector3(1f, 1f, charge);
        }

        protected override void OnCancel()
        {
            CleanupVisual();
        }

        private void CleanupVisual()
        {
            if (telegraphRoot == null) return;
            telegraphRoot.SetActive(false);
            Destroy(telegraphRoot);
            telegraphRoot = null;
        }
    }
}
