using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    /// <summary>
    /// A safe gameplay island on the arena: the player can stand on it and regenerate a small
    /// amount of HP while there. Enemies do not spawn on islands, and hazard zones avoid them.
    /// Visualised as a raised voxel platform with a crystal marker.
    /// </summary>
    public sealed class SafeIsland : MonoBehaviour
    {
        private static readonly List<Vector3> IslandPositions = new List<Vector3>();

        [SerializeField, Min(0f)] private float healPerSecond = 2f;
        [SerializeField, Min(0.5f)] private float healRadius = 2.5f;
        [SerializeField] private Transform crystalMarker;
        [SerializeField] private Light islandLight;

        private Health playerHealth;
        private float healTimer;
        private float baseLightIntensity;

        /// <summary>True if a hazard zone would overlap this island's footprint.</summary>
        public static bool IsNearIsland(Vector3 position, float radius)
        {
            foreach (Vector3 island in IslandPositions)
            {
                float dx = position.x - island.x;
                float dz = position.z - island.z;
                if (dx * dx + dz * dz < (radius + 2.5f) * (radius + 2.5f)) return true;
            }
            return false;
        }

        public void Configure(Health player)
        {
            playerHealth = player;
            crystalMarker = transform.Find("IslandCrystal");
            islandLight = GetComponentInChildren<Light>();
            IslandPositions.Add(transform.position);
            if (islandLight != null) baseLightIntensity = islandLight.intensity;
        }

        private void OnDisable()
        {
            IslandPositions.Remove(transform.position);
        }

        private void Update()
        {
            if (playerHealth == null || playerHealth.IsDead) return;
            if (GameFlow.Instance == null || !GameFlow.Instance.IsControllable) return;

            float t = Time.time * 2f;
            if (crystalMarker != null)
                crystalMarker.localRotation = Quaternion.Euler(0f, t * 60f, Mathf.Sin(t * 3f) * 10f);
            if (islandLight != null)
                islandLight.intensity = baseLightIntensity * (1f + Mathf.Sin(t * 4f) * 0.15f);

            Vector3 offset = playerHealth.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude > healRadius * healRadius)
            {
                healTimer = 0f;
                return;
            }
            healTimer += Time.deltaTime;
            if (healTimer >= 1f)
            {
                healTimer -= 1f;
                if (playerHealth.Current < playerHealth.Maximum)
                    playerHealth.Heal(healPerSecond);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (transform == null) return;
            Gizmos.color = new Color(0.35f, 0.95f, 0.65f, 0.35f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f, healRadius);
        }
    }
}
