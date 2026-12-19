using UnityEngine;

namespace CubeRift
{
    /// <summary>
    /// Instant loot dropped on the ground. Lives for a few seconds, then despawns.
    /// Picking it up applies an immediate effect to the player.
    /// </summary>
    public sealed class DropItem : MonoBehaviour
    {
        public const int MaxActiveDrops = 12;
        private static int activeCount;

        [SerializeField] private DropType type;
        [SerializeField, Min(0.1f)] private float lifeTime = 7f;
        [SerializeField, Min(0.1f)] private float pickRadius = 1.2f;
        [SerializeField] private Transform crystalVisual;
        [SerializeField] private Light dropLight;

        private Health playerHealth;
        private float lifeTimer;
        private bool pickedUp;
        private Material ownedMaterial;

        public static void ClearRoom()
        {
            foreach (var item in FindObjectsByType<DropItem>()) item.Despawn();
        }
        private float baseLightIntensity;

        public static void RegisterDrop() => activeCount++;
        public static void ReleaseDrop() => activeCount = Mathf.Max(0, activeCount - 1);
        public static int ActiveCount => activeCount;

        public void Configure(DropType dropType, Health player)
        {
            type = dropType;
            playerHealth = player;
            lifeTimer = lifeTime;
            crystalVisual = transform;
            ownedMaterial = GetComponent<MeshRenderer>().sharedMaterial;
            ApplyVisual();
            RegisterDrop();
        }

        private void ApplyVisual()
        {
            Color color = type switch
            {
                DropType.SmallHeal => new Color(0.35f, 0.95f, 0.65f, 1f),
                DropType.DamageBounty => new Color(1f, 0.45f, 0.25f, 1f),
                DropType.Swiftness => new Color(0.35f, 0.75f, 1f, 1f),
                DropType.XPBonus => new Color(1f, 0.9f, 0.3f, 1f),
                _ => Color.white,
            };

            if (crystalVisual != null)
            {
                var renderer = crystalVisual.GetComponent<MeshRenderer>();
                if (renderer != null && renderer.sharedMaterial != null)
                {
                    Material mat = renderer.sharedMaterial;
                    mat.SetColor("_BaseColor", color);
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", color * 1.2f);
                    renderer.sharedMaterial = mat;
                }
            }

            if (dropLight != null)
            {
                dropLight.color = color;
                baseLightIntensity = dropLight.intensity;
            }
        }

        private void Update()
        {
            if (pickedUp || Time.timeScale <= 0f) return;
            lifeTimer -= Time.deltaTime;
            if (lifeTimer <= 0f)
            {
                Despawn();
                return;
            }

            if (crystalVisual != null)
                crystalVisual.localRotation = Quaternion.Euler(
                    crystalVisual.localEulerAngles.x,
                    crystalVisual.localEulerAngles.y + 90f * Time.deltaTime,
                    crystalVisual.localEulerAngles.z);
            if (dropLight != null)
                dropLight.intensity = baseLightIntensity * (1f + Mathf.Sin(Time.time * 4f) * 0.1f);

            TryPickup();
        }

        private void TryPickup()
        {
            if (playerHealth == null || playerHealth.IsDead) return;
            Vector3 offset = playerHealth.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude <= pickRadius * pickRadius) Pickup();
        }

        private void Pickup()
        {
            if (pickedUp) return;
            pickedUp = true;

            bool success = type switch
            {
                DropType.SmallHeal => ApplySmallHeal(),
                DropType.DamageBounty => ApplyDamageBounty(),
                DropType.Swiftness => ApplySwiftness(),
                DropType.XPBonus => ApplyXPBonus(),
                _ => false,
            };

            if (success)
                Debug.Log($"LOOT PICKUP: type={type} position={transform.position}");
            else
                Debug.LogWarning($"LOOT PICKUP FAILED: type={type} position={transform.position}");

            Despawn();
        }

        private bool ApplySmallHeal()
        {
            if (playerHealth == null || playerHealth.IsDead) return false;
            playerHealth.Heal(15f);
            return true;
        }

        private bool ApplyDamageBounty()
        {
            DropBuffTracker tracker = playerHealth != null
                ? playerHealth.GetComponent<DropBuffTracker>()
                : null;
            if (tracker == null) tracker = playerHealth?.gameObject.AddComponent<DropBuffTracker>();
            if (tracker == null) return false;
            tracker.AddDamageBuff(1.25f, 10f);
            return true;
        }

        private bool ApplySwiftness()
        {
            DropBuffTracker tracker = playerHealth != null
                ? playerHealth.GetComponent<DropBuffTracker>()
                : null;
            if (tracker == null) tracker = playerHealth?.gameObject.AddComponent<DropBuffTracker>();
            if (tracker == null) return false;
            tracker.AddSpeedBuff(1.20f, 10f);
            return true;
        }

        private bool ApplyXPBonus()
        {
            DropBuffTracker tracker = playerHealth != null
                ? playerHealth.GetComponent<DropBuffTracker>()
                : null;
            if (tracker == null) tracker = playerHealth?.gameObject.AddComponent<DropBuffTracker>();
            if (tracker == null) return false;
            tracker.AddXPBonus(1.5f, 20f);
            return true;
        }

        private void Despawn()
        {
            if (!gameObject.activeSelf) return;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (ownedMaterial != null) Destroy(ownedMaterial);
            ReleaseDrop();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, pickRadius);
        }
    }
}
