using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    public sealed class ChainLightningAbility : HeroSecondaryAbility
    {
        private const int MaxTargets = 4;
        private const float InitialRangeBonus = 4f;
        private const float ChainRadius = 5.5f;
        private const float InitialDamageMultiplier = 1.35f;
        private const float ChainDamageMultiplier = 0.85f;
        private const float HopDelay = 0.12f;
        private const float ArcLifetime = 0.30f;
        private const float EmptyCastDistance = 2.4f;

        private static readonly WaitForSeconds HopWait = new WaitForSeconds(HopDelay);
        private static readonly WaitForSeconds ArcWait = new WaitForSeconds(ArcLifetime);

        private readonly Collider[] overlapResults = new Collider[64];
        private readonly HashSet<Health> chainedTargets = new HashSet<Health>();
        private readonly List<GameObject> activeArcs = new List<GameObject>();

        public override HeroClass AbilityClass => HeroClass.Mage;
        public override string AbilityName => "RIFT CHAIN";
        public override float CooldownDuration => 7f;

        protected override IEnumerator CastRoutine()
        {
            chainedTargets.Clear();

            Health initialTarget = AimTarget();
            float initialRange = Owner.AttackRange + InitialRangeBonus;
            if (!IsValidTarget(initialTarget) ||
                (initialTarget.transform.position - Owner.transform.position).sqrMagnitude > initialRange * initialRange)
            {
                Vector3 origin = HeroCastPoint();
                CreateArc(origin, origin + Owner.transform.forward * EmptyCastDistance, 0);
                yield return ArcWait;
                ClearArcs();
                yield break;
            }

            Health currentTarget = initialTarget;
            Vector3 previousPoint = HeroCastPoint();
            float damage = Owner.AttackDamage * InitialDamageMultiplier;
            chainedTargets.Add(currentTarget);

            for (int hitIndex = 0; hitIndex < MaxTargets && IsValidTarget(currentTarget); hitIndex++)
            {
                Vector3 targetPoint = EnemyCastPoint(currentTarget);
                Vector3 targetPosition = currentTarget.transform.position;
                CreateArc(previousPoint, targetPoint, hitIndex);

                float applied = currentTarget.TakeHeroDamage(damage);
                currentTarget.GetComponent<VoxelActorAnimator>()?.TriggerHit();
                Debug.Log($"SECONDARY HIT: class={AbilityClass} name={AbilityName} target={currentTarget.name} hp={currentTarget.Current:0.0} damage={applied:0.0}");

                if (hitIndex == MaxTargets - 1) break;
                yield return HopWait;

                Health nextTarget = FindNextTarget(targetPosition);
                if (nextTarget == null) break;

                previousPoint = targetPoint;
                currentTarget = nextTarget;
                chainedTargets.Add(currentTarget);
                damage *= ChainDamageMultiplier;
            }

            yield return ArcWait;
            ClearArcs();
        }

        protected override void OnCancel()
        {
            chainedTargets.Clear();
            ClearArcs();
        }

        private bool IsValidTarget(Health target) =>
            target != null && target != OwnerHealth && !target.IsDead &&
            (target.GetComponent<EnemyUnit>() != null || target.GetComponent<DestructibleProp>() != null);

        private Health FindNextTarget(Vector3 previousPosition)
        {
            int count = Physics.OverlapSphereNonAlloc(previousPosition, ChainRadius, overlapResults,
                ~0, QueryTriggerInteraction.Ignore);
            Health nearest = null;
            float nearestDistance = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                Health candidate = overlapResults[i].GetComponentInParent<Health>();
                if (!IsValidTarget(candidate) || chainedTargets.Contains(candidate)) continue;

                float distance = (candidate.transform.position - previousPosition).sqrMagnitude;
                if (distance > ChainRadius * ChainRadius || distance >= nearestDistance) continue;
                nearest = candidate;
                nearestDistance = distance;
            }

            return nearest;
        }

        private Vector3 HeroCastPoint() =>
            Owner.transform.position + Vector3.up * 1.25f + Owner.transform.forward * 0.55f;

        private static Vector3 EnemyCastPoint(Health target) =>
            target.transform.position + Vector3.up * 1.05f;

        private void CreateArc(Vector3 start, Vector3 end, int arcIndex)
        {
            Vector3 delta = end - start;
            float length = delta.magnitude;
            if (length < 0.01f) return;

            GameObject root = new GameObject($"RiftChain_Arc_{UseCount}_{arcIndex}");
            root.transform.position = start;
            activeArcs.Add(root);

            Material material = ClassMaterial;
            Vector3 direction = delta / length;
            Vector3 side = Vector3.Cross(direction, Vector3.up);
            if (side.sqrMagnitude < 0.001f) side = Vector3.Cross(direction, Vector3.right);
            side.Normalize();
            Vector3 up = Vector3.Cross(side, direction).normalized;

            int segmentCount = Mathf.Clamp(Mathf.CeilToInt(length / 0.65f), 4, 14);
            Vector3[] points = new Vector3[segmentCount + 1];
            int seed = UseCount * 17 + arcIndex * 7;
            float jaggedness = Mathf.Min(1f, length / 2f);

            for (int i = 0; i <= segmentCount; i++)
            {
                float t = i / (float)segmentCount;
                Vector3 point = delta * t;
                if (i > 0 && i < segmentCount)
                {
                    float envelope = Mathf.Sin(t * Mathf.PI) * jaggedness;
                    float sideOffset = Mathf.Sin(seed + i * 2.17f) * 0.24f * envelope;
                    float upOffset = Mathf.Cos(seed + i * 1.73f) * 0.17f * envelope;
                    point += side * sideOffset + up * upOffset;
                }
                points[i] = point;
            }

            for (int i = 0; i < segmentCount; i++)
                CreateSegment(root.transform, points[i], points[i + 1], 0.13f, material, $"Bolt_{i}");

            int branchIndex = Mathf.Max(1, segmentCount / 2);
            Vector3 branchStart = points[branchIndex];
            Vector3 branchMiddle = branchStart + side * 0.24f + up * 0.12f;
            Vector3 branchEnd = branchStart + side * 0.50f + up * 0.28f;
            CreateSegment(root.transform, branchStart, branchMiddle, 0.085f, material, "Fork_0");
            CreateSegment(root.transform, branchMiddle, branchEnd, 0.085f, material, "Fork_1");
            CreateSpark(root.transform, delta, material);

            Destroy(root, ArcLifetime);
        }

        private static void CreateSegment(Transform parent, Vector3 start, Vector3 end, float width,
            Material material, string objectName)
        {
            Vector3 delta = end - start;
            float length = delta.magnitude;
            if (length < 0.001f) return;

            GameObject cube = CreateCube(parent, objectName, material);
            cube.transform.localPosition = (start + end) * 0.5f;
            cube.transform.localRotation = Quaternion.FromToRotation(Vector3.forward, delta / length);
            cube.transform.localScale = new Vector3(width, width, length + width * 0.6f);
        }

        private static void CreateSpark(Transform parent, Vector3 localPosition, Material material)
        {
            GameObject spark = CreateCube(parent, "ImpactVoxel", material);
            spark.transform.localPosition = localPosition;
            spark.transform.localRotation = Quaternion.Euler(35f, 45f, 20f);
            spark.transform.localScale = Vector3.one * 0.22f;
        }

        private static GameObject CreateCube(Transform parent, string objectName, Material material)
        {
            GameObject cube = new GameObject(objectName);
            cube.transform.SetParent(parent, false);
            cube.AddComponent<MeshFilter>().sharedMesh = VoxelGeometry.Cube;
            MeshRenderer renderer = cube.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.enabled = material != null;
            return cube;
        }

        private void ClearArcs()
        {
            for (int i = 0; i < activeArcs.Count; i++)
                if (activeArcs[i] != null) Destroy(activeArcs[i]);
            activeArcs.Clear();
        }
    }
}
