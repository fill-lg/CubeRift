using System;
using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    public enum ProjectileStyle { Arrow, Arcane, Fire }

    public sealed class CombatProjectile : MonoBehaviour
    {
        private Health owner;
        private bool playerOwned;
        private Vector3 direction;
        private float speed;
        private float damage;
        private float remainingDistance;
        private float splashRadius;
        private bool spent;

        public static CombatProjectile Spawn(Health source, bool fromPlayer, Vector3 origin, Vector3 travelDirection,
            float travelSpeed, float hitDamage, float range, float areaRadius, ProjectileStyle style, Material material)
        {
            GameObject root = new GameObject(fromPlayer ? $"Hero_{style}_Projectile" : $"Enemy_{style}_Projectile");
            root.transform.position = origin;
            root.transform.rotation = Quaternion.LookRotation(travelDirection.normalized, Vector3.up);
            CombatProjectile projectile = root.AddComponent<CombatProjectile>();
            projectile.owner = source;
            projectile.playerOwned = fromPlayer;
            projectile.direction = travelDirection.normalized;
            projectile.speed = travelSpeed;
            projectile.damage = hitDamage;
            projectile.remainingDistance = range;
            projectile.splashRadius = areaRadius;
            projectile.BuildVisual(style, material);
            return projectile;
        }

        private void BuildVisual(ProjectileStyle style, Material material)
        {
            if (style == ProjectileStyle.Arrow)
            {
                MakeCube("ArrowShaft", new Vector3(0f, 0f, 0f), new Vector3(0.055f, 0.055f, 0.7f), material);
                MakeCube("ArrowHead", new Vector3(0f, 0f, 0.39f), new Vector3(0.14f, 0.14f, 0.16f), material);
                MakeCube("ArrowFletching", new Vector3(0f, 0f, -0.34f), new Vector3(0.2f, 0.12f, 0.12f), material);
                return;
            }

            float size = style == ProjectileStyle.Arcane ? 0.32f : 0.28f;
            GameObject core = MakeCube("EnergyCore", Vector3.zero, Vector3.one * size, material);
            core.transform.localRotation = Quaternion.Euler(35f, 45f, 20f);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI * 0.5f;
                MakeCube($"EnergyShard_{i}", new Vector3(Mathf.Cos(angle) * 0.3f, Mathf.Sin(angle) * 0.3f, 0f),
                    Vector3.one * 0.11f, material);
            }
            TrailRenderer trail = gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.22f;
            trail.minVertexDistance = 0.035f;
            trail.widthCurve = AnimationCurve.EaseInOut(0f, 0.17f, 1f, 0f);
            trail.sharedMaterial = material;
            Gradient gradient = new Gradient();
            Color color = style == ProjectileStyle.Arcane ? new Color(0.55f, 0.35f, 1f) : new Color(1f, 0.28f, 0.08f);
            gradient.SetKeys(new[] { new GradientColorKey(color, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = gradient;
        }

        private GameObject MakeCube(string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject cube = new GameObject(name);
            cube.transform.SetParent(transform, false);
            cube.transform.localPosition = position;
            cube.transform.localScale = scale;
            cube.AddComponent<MeshFilter>().sharedMesh = VoxelGeometry.Cube;
            cube.AddComponent<MeshRenderer>().sharedMaterial = material;
            return cube;
        }

        private void Update()
        {
            if (spent) return;
            float distance = speed * Time.deltaTime;
            if (distance <= 0f) return;
            RaycastHit[] hits = Physics.RaycastAll(transform.position, direction, distance + 0.08f, ~0, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                Health target = hit.collider.GetComponentInParent<Health>();
                if (target != null)
                {
                    if (target == owner || !IsOpponent(target)) continue;
                    Impact(target.transform.position, target);
                    return;
                }
                if (owner != null && hit.collider.transform.IsChildOf(owner.transform)) continue;
                Impact(hit.point);
                return;
            }

            transform.position += direction * distance;
            transform.Rotate(0f, 0f, 220f * Time.deltaTime, Space.Self);
            remainingDistance -= distance;
            if (remainingDistance <= 0f) Destroy(gameObject);
        }

        private bool IsOpponent(Health target)
        {
            if (playerOwned) return target.GetComponent<EnemyUnit>() != null;
            return target.GetComponent<WarriorController>() != null;
        }

        private void Impact(Vector3 point, Health directTarget = null)
        {
            if (spent) return;
            spent = true;
            if (splashRadius > 0f)
            {
                HashSet<Health> damaged = new HashSet<Health>();
                foreach (Collider collider in Physics.OverlapSphere(point, splashRadius, ~0, QueryTriggerInteraction.Ignore))
                {
                    Health target = collider.GetComponentInParent<Health>();
                    if (target == null || target == owner || !IsOpponent(target) || !damaged.Add(target)) continue;
                    target.TakeDamage(damage);
                    target.GetComponent<VoxelActorAnimator>()?.TriggerHit();
                    Debug.Log($"PROJECTILE AREA HIT: target={target.name} hp={target.Current} damage={damage:0}");
                }
            }
            else if (directTarget != null && !directTarget.IsDead)
            {
                directTarget.TakeDamage(damage);
                directTarget.GetComponent<VoxelActorAnimator>()?.TriggerHit();
                Debug.Log($"PROJECTILE HIT: target={directTarget.name} hp={directTarget.Current} damage={damage:0}");
            }
            Destroy(gameObject);
        }
    }
}
