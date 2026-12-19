using System;
using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    /// <summary>
    /// Instant loot drop system. Enemies and destructible caches may drop an item on death.
    /// Drops are not persistent: they despawn after a few seconds and do not survive room
    /// transitions. Not to be confused with boss relics, which are drafted after boss kills.
    /// </summary>
    public static class DropSystem
    {
        private static readonly DropType[] AllTypes =
        {
            DropType.SmallHeal,
            DropType.DamageBounty,
            DropType.Swiftness,
            DropType.XPBonus,
        };

        private static readonly System.Random shared = new System.Random(0x4C4F4F54); // "LOOT"

        /// <summary>Chance for an ordinary enemy to drop loot on death.</summary>
        private const float EnemyDropChance = 0.20f;
        /// <summary>Chance for an elite enemy to drop loot on death.</summary>
        private const float EliteDropChance = 0.50f;
        /// <summary>Chance for a destructible cache to drop loot when broken.</summary>
        private const float CacheDropChance = 0.10f;

        public static bool TryDrop(Vector3 position, bool isElite, Health playerHealth)
        {
            if (playerHealth == null || playerHealth.IsDead) return false;
            if (DropItem.ActiveCount >= DropItem.MaxActiveDrops) return false;

            float chance = isElite ? EliteDropChance : EnemyDropChance;
            if (shared.NextDouble() > chance) return false;

            DropType type = AllTypes[shared.Next(AllTypes.Length)];
            Spawn(position, type, playerHealth);
            Debug.Log($"DROP SPAWN: type={type} position={position} elite={isElite} chance={chance:0.00}");
            return true;
        }

        public static bool TryDropCache(Vector3 position, Health playerHealth)
        {
            if (playerHealth == null || playerHealth.IsDead) return false;
            if (DropItem.ActiveCount >= DropItem.MaxActiveDrops) return false;

            if (shared.NextDouble() > CacheDropChance) return false;

            DropType type = AllTypes[shared.Next(AllTypes.Length)];
            Spawn(position, type, playerHealth);
            Debug.Log($"DROP SPAWN (cache): type={type} position={position} chance={CacheDropChance:0.00}");
            return true;
        }

        private static void Spawn(Vector3 position, DropType type, Health playerHealth)
        {
            GameObject go = new GameObject($"Loot_{type}");
            go.transform.position = position + Vector3.up * 0.6f;

            go.transform.localScale = Vector3.one * 0.45f;
            var meshFilter = go.AddComponent<MeshFilter>();
            meshFilter.sharedMesh = VoxelGeometry.Cube;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));

            var collider = go.AddComponent<SphereCollider>();
            collider.isTrigger = true;
            collider.radius = 0.5f;

            var item = go.AddComponent<DropItem>();
            item.Configure(type, playerHealth);
        }

        public static string QaTel() =>
            $"drop_active={DropItem.ActiveCount} drop_max={DropItem.MaxActiveDrops}";
    }
}
