using System;
using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    public enum ProjectileStyle { Arrow, Arcane, Fire }

    public sealed class CombatProjectile : MonoBehaviour
    {
        private const int MaxPooledPerStyleAndMaterial = 32;

        private readonly struct PoolKey : IEquatable<PoolKey>
        {
            private readonly ProjectileStyle style;
            internal readonly Material Material;

            public PoolKey(ProjectileStyle projectileStyle, Material projectileMaterial)
            {
                style = projectileStyle;
                Material = projectileMaterial;
            }

            public bool Equals(PoolKey other) => style == other.style && ReferenceEquals(Material, other.Material);
            public override bool Equals(object obj) => obj is PoolKey other && Equals(other);
            public override int GetHashCode() => ((int)style * 397) ^ (ReferenceEquals(Material, null) ? 0 : Material.GetHashCode());
        }

        private static readonly Dictionary<PoolKey, Stack<CombatProjectile>> Pools =
            new Dictionary<PoolKey, Stack<CombatProjectile>>();
        private static Transform poolRoot;
        private static int totalCreated;
        private static int totalReused;
        private static int activeCount;

        public static event Action<Vector3, bool> ImpactOccurred;

        private Health owner;
        private bool playerOwned, basicAttack;
        private bool checkLaunch;
        private VolleyPlan.VolleyContact volley;

        internal void JoinVolley(VolleyPlan.VolleyContact contacts)
        {
            volley = contacts;
            volley.InFlight++;
        }

        private Vector3 launchPoint;
        private float tipRadius;
        // Between the half-width (.14) and half-diagonal (.198) of the spinning fire cube.
        internal const float HostileRadius = .18f;
        private const float ArrowHeadWidth = .14f;
        private Vector3 direction;
        private float speed;
        private float damage;
        private float remainingDistance;
        private float splashRadius;
        private bool spent;
        private TrailRenderer trail;
        private PoolKey poolKey;
        private readonly RaycastHit[] raycastHits = new RaycastHit[64];
        private readonly Collider[] overlapResults = new Collider[64];
        private readonly HashSet<Health> damagedTargets = new HashSet<Health>();

        public static string PoolTelemetry
        {
            get
            {
                int available = 0;
                foreach (Stack<CombatProjectile> pool in Pools.Values) available += pool.Count;
                return $"pool_created={totalCreated} pool_reused={totalReused} pool_active={activeCount} pool_available={available}";
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticPool()
        {
            Pools.Clear();
            poolRoot = null;
            totalCreated = 0;
            totalReused = 0;
            activeCount = 0;
            ImpactOccurred = null;
        }

        public static CombatProjectile Spawn(Health source, bool fromPlayer, Vector3 origin, Vector3 travelDirection,
            float travelSpeed, float hitDamage, float range, float areaRadius, ProjectileStyle style, Material material, bool basicAttack = false)
        {
            Vector3 normalizedDirection = travelDirection.sqrMagnitude > 0.000001f
                ? travelDirection.normalized
                : Vector3.forward;
            PoolKey key = new PoolKey(style, material);
            Stack<CombatProjectile> pool = GetPool(key);
            CombatProjectile projectile = null;
            while (pool.Count > 0 && projectile == null) projectile = pool.Pop();
            if (projectile == null) projectile = Create(key, style, material, fromPlayer);
            else totalReused++;
            projectile.transform.SetPositionAndRotation(origin, Quaternion.LookRotation(normalizedDirection, Vector3.up));
            projectile.owner = source;
            projectile.playerOwned = fromPlayer;
            projectile.basicAttack = basicAttack;
            projectile.checkLaunch = source != null;
            if (projectile.checkLaunch)
            {
                var pos = source.transform.position;
                projectile.launchPoint = new Vector3(pos.x, origin.y, pos.z);
            }
            projectile.tipRadius = !fromPlayer ? HostileRadius : style == ProjectileStyle.Arrow ? ArrowHeadWidth * .5f : 0f;
            projectile.direction = normalizedDirection;
            projectile.speed = travelSpeed;
            projectile.damage = hitDamage;
            projectile.remainingDistance = range;
            projectile.splashRadius = areaRadius;
            projectile.spent = false;
            projectile.damagedTargets.Clear();
            projectile.gameObject.SetActive(true);
            if (projectile.trail != null)
            {
                projectile.trail.enabled = true;
                projectile.trail.Clear();
            }
            activeCount++;
            return projectile;
        }

        private static Stack<CombatProjectile> GetPool(PoolKey key)
        {
            EnsurePoolRoot();
            if (!Pools.TryGetValue(key, out var pool))
            {
                pool = new Stack<CombatProjectile>(8);
                Pools.Add(key, pool);
            }
            return pool;
        }

        private static CombatProjectile Create(PoolKey key, ProjectileStyle style, Material material, bool fromPlayer)
        {
            var root = new GameObject(fromPlayer ? $"Hero_{style}_Projectile" : $"Enemy_{style}_Projectile");
            root.SetActive(false);
            root.transform.SetParent(poolRoot, false);
            var shot = root.AddComponent<CombatProjectile>();
            shot.poolKey = key;
            shot.BuildVisual(style, material);
            ++totalCreated;
            return shot;
        }

        internal static void Prepare(ProjectileStyle style, Material material, int count, bool hero)
        {
            var key = new PoolKey(style, material);
            var pool = GetPool(key);
            count = Mathf.Min(MaxPooledPerStyleAndMaterial, count);
            while (pool.Count < count) pool.Push(Create(key, style, material, hero));
        }

        internal static void ClearRoom(List<Material> temporary)
        {
            if (poolRoot == null) return;
            for (int i = poolRoot.childCount - 1; i >= 0; --i)
            {
                var shot = poolRoot.GetChild(i).GetComponent<CombatProjectile>();
                if (shot == null) continue;
                if (shot.gameObject.activeSelf) shot.Release();
                // Boss and support materials belong to the room, not the whole run.
                if (!temporary.Contains(shot.poolKey.Material)) continue;
                Pools.Remove(shot.poolKey);
                Destroy(shot.gameObject);
            }
        }

        private static void EnsurePoolRoot()
        {
            if (poolRoot != null) return;
            // A scene reload can destroy inactive members without running Release.
            Pools.Clear();
            activeCount = totalReused = totalCreated = 0;
            poolRoot = new GameObject("ProjectilePool").transform;
        }

        private void BuildVisual(ProjectileStyle style, Material material)
        {
            if (style == ProjectileStyle.Arrow)
            {
                MakeCube("ArrowShaft", new Vector3(0f, 0f, 0f), new Vector3(0.055f, 0.055f, 0.7f), material);
                MakeCube("ArrowHead", new Vector3(0f, 0f, 0.39f), new Vector3(ArrowHeadWidth, ArrowHeadWidth, .16f), material);
                MakeCube("ArrowFletching", new Vector3(0f, 0f, -0.34f), new Vector3(0.2f, 0.12f, 0.12f), material);
                CreateTrail(material, 0.085f, 0.054f, new Color(1f, 0.81f, 0.44f));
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
            bool arcane = style == ProjectileStyle.Arcane;
            CreateTrail(material, arcane ? 0.16f : 0.22f, arcane ? 0.14f : 0.17f,
                arcane ? new Color(0.65f, 0.46f, 1f) : new Color(1f, 0.28f, 0.08f));
        }

        private void CreateTrail(Material material, float lifetime, float width, Color color)
        {
            trail = gameObject.AddComponent<TrailRenderer>();
            trail.time = lifetime;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.minVertexDistance = 0.035f;
            trail.widthCurve = AnimationCurve.EaseInOut(0f, width, 1f, 0f);
            trail.sharedMaterial = material;
            Gradient gradient = new Gradient();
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
            var renderer = cube.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return cube;
        }

        private void Update()
        {
            if (spent) return;
            if (remainingDistance <= 0f) { Release(); return; }
            float distance = Mathf.Min(remainingDistance, speed * Time.deltaTime);
            if (distance <= 0f) return;
            if (checkLaunch)
            {
                checkLaunch = false;
                // Sweep the gap from the shooter to the muzzle on both teams.
                // SphereCast ignores initial overlap (point blank or radial launch).
                if (!playerOwned)
                {
                    int count = Physics.OverlapSphereNonAlloc(launchPoint, tipRadius, overlapResults,
                        ~0, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < count; ++i)
                    {
                        var target = overlapResults[i].GetComponentInParent<Health>();
                        if (target == null || target == owner || target.IsDead || !IsOpponent(target)) continue;
                        Impact(launchPoint, target);
                        return;
                    }
                }
                Vector3 offset = transform.position - launchPoint;
                if (offset.sqrMagnitude > .0001f &&
                    Sweep(launchPoint, offset.normalized, offset.magnitude, true)) return;
            }
            if (Sweep(transform.position, direction, Mathf.Min(distance + .08f, remainingDistance), false)) return;
            transform.position += direction * distance;
            transform.Rotate(0f, 0f, 220f * Time.deltaTime, Space.Self);
            remainingDistance -= distance;
            if (remainingDistance <= 0f) Release();
        }

        private bool Sweep(Vector3 origin, Vector3 heading, float length, bool launch)
        {
            int hitCount = tipRadius > 0f
                ? Physics.SphereCastNonAlloc(origin, tipRadius, heading, raycastHits, length, ~0, QueryTriggerInteraction.Ignore)
                : Physics.RaycastNonAlloc(origin, heading, raycastHits, length, ~0, QueryTriggerInteraction.Ignore);
            float nearestDistance = float.MaxValue;
            Vector3 impactPoint = Vector3.zero;
            Health directTarget = null;
            bool hasImpact = false;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = raycastHits[i];
                if (hit.distance >= nearestDistance) continue;
                Health target = hit.collider.GetComponentInParent<Health>();
                if (target != null)
                {
                    if (target == owner || target.IsDead || !IsOpponent(target)) continue;
                    nearestDistance = hit.distance;
                    impactPoint = target.transform.position;
                    directTarget = target;
                    hasImpact = true;
                    continue;
                }
                if (owner != null && hit.collider.transform.IsChildOf(owner.transform)) continue;
                nearestDistance = hit.distance;
                impactPoint = hit.point;
                directTarget = null;
                hasImpact = true;
            }

            if (!hasImpact) return false;
            if (playerOwned && RunSaveSystem.IsQaIsolated && (launch || directTarget == null))
                Debug.Log($"PROJECTILE CONTACT: launch={launch} target={(directTarget != null ? directTarget.name : "world")} metres={nearestDistance:0.00}");
            Impact(impactPoint, directTarget);
            return true;
        }

        private bool IsOpponent(Health target)
        {
            if (playerOwned) return target.GetComponent<EnemyUnit>() != null || target.GetComponent<DestructibleProp>() != null;
            return target.GetComponent<WarriorController>() != null;
        }

        private void Impact(Vector3 point, Health directTarget = null)
        {
            if (spent) return;
            spent = true;
            ImpactOccurred?.Invoke(point, directTarget != null || splashRadius > 0f);
            if (splashRadius > 0f)
            {
                damagedTargets.Clear();
                int overlapCount = Physics.OverlapSphereNonAlloc(point, splashRadius, overlapResults,
                    ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < overlapCount; i++)
                {
                    Health target = overlapResults[i].GetComponentInParent<Health>();
                    if (target == null || target == owner || !IsOpponent(target) || !damagedTargets.Add(target)) continue;
                    DamageTarget(target, "PROJECTILE AREA HIT");
                }
            }
            else if (directTarget != null && !directTarget.IsDead)
            {
                DamageTarget(directTarget, "PROJECTILE HIT");
            }
            Release();
        }

        private void DamageTarget(Health target, string label)
        {
            float applied = damage;
            if (playerOwned)
            {
                applied = target.TakeHeroDamage(damage, basicAttack);
                if (applied <= 0f) return;
                target.GetComponent<VoxelActorAnimator>()?.TriggerHit();
                HitStop.Trigger(0.04f);
            }
            else
            {
                if (volley != null)
                {
                    if (volley.HitPlayer) return;
                    volley.HitPlayer = true;
                }
                target.TakeEnemyDamage(damage);
                if (target.Invulnerable) return;
            }
            if (RunSaveSystem.IsQaIsolated) Debug.Log($"{label}: target={target.name} hp={target.Current} damage={applied:0.##}");
        }

        private void Release()
        {
            if (!gameObject.activeSelf) return;
            spent = true;
            if (trail != null)
            {
                trail.enabled = false;
                trail.Clear();
            }
            if (volley != null)
            {
                volley.InFlight--;
                volley = null;
            }
            gameObject.SetActive(false);
            activeCount = Mathf.Max(0, activeCount - 1);
            if (!Pools.TryGetValue(poolKey, out Stack<CombatProjectile> pool))
            {
                pool = new Stack<CombatProjectile>();
                Pools.Add(poolKey, pool);
            }
            if (pool.Count < MaxPooledPerStyleAndMaterial) pool.Push(this);
            else Destroy(gameObject);
        }
    }
}
