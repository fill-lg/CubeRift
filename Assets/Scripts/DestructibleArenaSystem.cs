using System;
using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    /// <summary>
    /// Builds optional crystal caches for ordinary (non-boss) rooms.
    /// They deliberately have no EnemyUnit and are never registered with GameFlow as enemies,
    /// so destroying them cannot award kill XP or count toward encounter completion.
    /// The only reward is an immediate, one-time 4 HP heal per cache; no inventory is involved.
    /// </summary>
    public sealed class DestructibleArenaSystem : MonoBehaviour
    {
        public const float RewardHealing = 4f;
        private const float CacheHealth = 48f;

        private static readonly Vector3 PlayerSpawn = new Vector3(0f, 0f, 6f);
        private static readonly Vector3 RoomExit = new Vector3(0f, 0f, -11.5f);
        private static readonly Vector3[] CandidatePositions =
        {
            new Vector3(-10.6f, 0.03f, -6.2f),
            new Vector3(10.6f, 0.03f, -1.4f),
            new Vector3(-10.6f, 0.03f, 3.6f),
            new Vector3(10.6f, 0.03f, 7f),
            new Vector3(-8.8f, 0.03f, 10.4f),
            new Vector3(8.8f, 0.03f, 10.4f)
        };

        private readonly List<DestructibleProp> props = new List<DestructibleProp>();
        private readonly HashSet<DestructibleProp> rewardedProps = new HashSet<DestructibleProp>();
        private string dimensionName;

        public int Count => props.Count;
        public int BrokenCount { get; private set; }
        public int RewardCount => rewardedProps.Count;
        public float TotalHealingApplied { get; private set; }

        internal static DestructibleArenaSystem Build(Transform parent, string dimensionName, int seed,
            Material stoneSource, Material crystalSource, ArenaLayout layout)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));

            GameObject root = new GameObject("DestructibleArenaSystem");
            root.transform.SetParent(parent, false);
            DestructibleArenaSystem system = root.AddComponent<DestructibleArenaSystem>();
            system.dimensionName = string.IsNullOrWhiteSpace(dimensionName) ? "UNKNOWN" : dimensionName;
            system.Populate(seed, stoneSource, crystalSource, layout);
            return system;
        }

        /// <summary>Applies damage only when target is a live cache owned by this system.</summary>
        public bool TryDamage(Health target, float amount)
        {
            if (target == null) return false;
            DestructibleProp prop = target.GetComponent<DestructibleProp>();
            if (prop == null || prop.Owner != this) return false;
            return prop.TryDamage(amount);
        }

        public string QaTel() =>
            $"broken={BrokenCount} count={Count} reward={RewardCount} reward_kind=heal_4hp " +
            $"heal_applied={TotalHealingApplied:0.0}";

        // Half the diagonal of the freely rotated 1.05 by 1.0 m box.
        internal bool Clear(Vector3 point, float radius)
        {
            foreach (var prop in props)
                if (FlatDistance(point,prop.transform.localPosition) < radius+.73f) return false;
            return true;
        }

        private void Populate(int seed, Material stoneSource, Material crystalSource, ArenaLayout layout)
        {
            System.Random random = new System.Random(seed);
            Vector3[] positions = (Vector3[])CandidatePositions.Clone();
            if (layout.Expanded)
            {
                // Keep the side caches on the perimeter, outside the new running lanes.
                for (int i=0; i<4; ++i) positions[i].x += Mathf.Sign(positions[i].x)*layout.Extension;
                positions[3].z = 5.55f;
            }
            for (int i = 0; i < positions.Length; i++)
            {
                int other = random.Next(i, positions.Length);
                (positions[i], positions[other]) = (positions[other], positions[i]);
            }

            int desiredCount = 2 + random.Next(0, 2);
            for (int i = 0; i < positions.Length && props.Count < desiredCount; i++)
            {
                if (!IsAllowedPosition(positions[i])) continue;
                if (layout.Expanded && !layout.Clear(positions[i],2f)) continue;
                CreateCache(positions[i], random, stoneSource, crystalSource);
            }

            Debug.Log($"DESTRUCTIBLE BUILD: dimension={dimensionName} seed={seed} count={Count} reward=heal_4hp", this);
        }

        private void CreateCache(Vector3 position, System.Random random, Material stoneSource, Material crystalSource)
        {
            GameObject cache = new GameObject($"VoxelCrystalCache_{props.Count + 1}");
            cache.transform.SetParent(transform, false);
            cache.transform.localPosition = position;
            cache.transform.localRotation = Quaternion.Euler(0f, random.Next(0, 360), 0f);

            BoxCollider box = cache.AddComponent<BoxCollider>();
            // Horizontal hero projectiles start at about 1.29 m. Keep the hit volume
            // slightly above the crystal silhouette so free-aim shots cannot pass over it.
            box.center = new Vector3(0f, 0.725f, 0f);
            box.size = new Vector3(1.05f, 1.45f, 1f);

            Health health = cache.AddComponent<Health>();
            health.ConfigureMaximum(CacheHealth);
            DestructibleProp prop = cache.AddComponent<DestructibleProp>();
            prop.Configure(this, random.Next(), stoneSource, crystalSource);
            props.Add(prop);
        }

        private static bool IsAllowedPosition(Vector3 position)
        {
            bool nearEdge = Mathf.Abs(position.x) >= 8.5f || Mathf.Abs(position.z) >= 8.5f;
            return nearEdge && FlatDistance(position, PlayerSpawn) >= 3f &&
                   FlatDistance(position, RoomExit) >= 3f && FlatDistance(position, Vector3.zero) >= 4f;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        internal void NotifyBroken(DestructibleProp prop)
        {
            if (prop == null || !props.Contains(prop) || !rewardedProps.Add(prop)) return;
            BrokenCount++;

            Health player = GameFlow.Instance != null ? GameFlow.Instance.PlayerHealth : null;
            float applied = 0f;
            if (player != null && !player.IsDead)
            {
                float previous = player.Current;
                player.Heal(RewardHealing);
                applied = Mathf.Max(0f, player.Current - previous);
                TotalHealingApplied += applied;
            }

            string playerHealth = player != null ? player.Current.ToString("0.0") : "None";
            Debug.Log($"DESTRUCTIBLE BROKEN: dimension={dimensionName} target={prop.name} " +
                      $"broken={BrokenCount}/{Count} reward=heal_4hp heal_applied={applied:0.0} player_hp={playerHealth}", prop);

            if (player != null && !player.IsDead)
                DropSystem.TryDropCache(prop.transform.position, player);
        }
    }
}
