using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    /// <summary>Room-local, non-blocking environmental hazards with deterministic placement.</summary>
    [DisallowMultipleComponent]
    public sealed class ArenaHazardSystem : MonoBehaviour
    {
        private const float CentralRouteHalfWidth = 3.8f;
        private const float MinimumWarningDuration = 1.15f;
        private static readonly Vector3 PlayerSpawn = new Vector3(0f, 0f, 6f);
        private static readonly Vector3 RoomExit = new Vector3(0f, 0f, -11.5f);
        private static readonly Vector3 BossSpawn = new Vector3(0f, 0f, -3.5f);

        private enum HazardKind { Overworld, Nether, End }
        private enum HazardPhase { Warning, Active, Recovery }

        private sealed class Placement
        {
            public Vector3 Position;
            public float Radius;

            public Placement(Vector3 position, float radius)
            {
                Position = position;
                Radius = radius;
            }
        }

        private sealed class HazardZone
        {
            public int Index;
            public Transform Root;
            public Transform WarningFill;
            public Transform EffectRoot;
            public Material Material;
            public float Radius;
            public float PlayerDamage;
            public float EnemyDamage;
            public float WarningDuration;
            public float ActiveDuration;
            public float RecoveryDuration;
            public float PhaseTime;
            public HazardPhase Phase;
        }

        private readonly List<HazardZone> zones = new List<HazardZone>();
        private readonly List<Material> ownedMaterials = new List<Material>();
        private readonly HashSet<Health> pulseTargets = new HashSet<Health>();
        private Transform roomRoot;
        private Health playerHealth;
        private HazardKind kind;
        private string dimensionName;
        private int totalPulses;
        private int totalHits;
        private int playerHits;
        private int enemyHits;

        public static ArenaHazardSystem Build(Transform parent, string dimensionName, int seed,
            Health playerHealth, Material runeSource)
        {
            if (parent == null || playerHealth == null || runeSource == null)
            {
                Debug.LogError("ARENA HAZARD BUILD FAILED: parent, playerHealth and runeSource are required");
                return null;
            }

            GameObject root = new GameObject("ArenaHazardSystem");
            root.transform.SetParent(parent, false);
            ArenaHazardSystem system = root.AddComponent<ArenaHazardSystem>();
            system.roomRoot = parent;
            system.playerHealth = playerHealth;
            system.dimensionName = string.IsNullOrWhiteSpace(dimensionName)
                ? "OVERWORLD"
                : dimensionName.Trim().ToUpperInvariant();
            system.kind = ParseDimension(system.dimensionName);
            system.Initialize(seed, runeSource);
            return system;
        }

        private void Initialize(int seed, Material runeSource)
        {
            List<Placement> placements = ChoosePlacements(seed);
            System.Random timingRandom = new System.Random(unchecked(seed * 31 + 17));
            for (int i = 0; i < placements.Count; i++)
            {
                Placement placement = placements[i];
                HazardZone zone = new HazardZone
                {
                    Index = i + 1,
                    Radius = placement.Radius,
                    PlayerDamage = 10f + (int)kind * 2f,
                    WarningDuration = MinimumWarningDuration + (float)timingRandom.NextDouble() * 0.3f,
                    ActiveDuration = 0.36f + (float)timingRandom.NextDouble() * 0.08f,
                    RecoveryDuration = 1.65f + (float)timingRandom.NextDouble() * 0.45f,
                    Phase = HazardPhase.Warning,
                    PhaseTime = -i * 0.55f - (float)timingRandom.NextDouble() * 0.2f
                };
                zone.EnemyDamage = zone.PlayerDamage * 1.35f;
                BuildZoneVisual(zone, placement.Position, runeSource);
                zones.Add(zone);
                UpdateVisual(zone);
            }

            Debug.Log($"ARENA HAZARD READY: dimension={dimensionName} seed={seed} zones={zones.Count} " +
                $"warning_min={MinimumWarningDuration:0.00} reduced_flashes={(GameSettings.Current.ReducedFlashes ? 1 : 0)}", this);
        }

        private List<Placement> ChoosePlacements(int seed)
        {
            System.Random random = new System.Random(seed);
            int desiredCount = 2 + random.Next(0, 2);
            List<Vector3> candidates = new List<Vector3>
            {
                new Vector3(-6.2f, 0f, -6f), new Vector3(6.2f, 0f, -6f),
                new Vector3(-6.2f, 0f, -0.5f), new Vector3(6.2f, 0f, -0.5f),
                new Vector3(-6.2f, 0f, 5f), new Vector3(6.2f, 0f, 5f),
                new Vector3(-9.2f, 0f, -7f), new Vector3(9.2f, 0f, -7f),
                new Vector3(-9.2f, 0f, -1.5f), new Vector3(9.2f, 0f, -1.5f),
                new Vector3(-9.2f, 0f, 4.5f), new Vector3(9.2f, 0f, 4.5f)
            };
            for (int i = 0; i < candidates.Count; i++)
            {
                int other = random.Next(i, candidates.Count);
                (candidates[i], candidates[other]) = (candidates[other], candidates[i]);
            }

            List<Placement> selected = new List<Placement>();
            foreach (Vector3 candidate in candidates)
            {
                if (selected.Count >= desiredCount) break;
                float radius = Mathf.Lerp(1.55f, 1.75f, (float)random.NextDouble());
                Vector3 position = candidate + new Vector3(
                    Mathf.Lerp(-0.3f, 0.3f, (float)random.NextDouble()), 0f,
                    Mathf.Lerp(-0.3f, 0.3f, (float)random.NextDouble()));
                if (!IsSafePlacement(position, radius, selected)) continue;
                selected.Add(new Placement(position, radius));
            }
            return selected;
        }

        private static bool IsSafePlacement(Vector3 position, float radius, List<Placement> selected)
        {
            // The complete central combat lane remains hazard-free, including the boss approach.
            if (Mathf.Abs(position.x) - radius < CentralRouteHalfWidth) return false;
            if (Mathf.Abs(position.x) + radius > 11.25f) return false;
            if (position.z - radius < -10.4f || position.z + radius > 9.2f) return false;
            if (FlatDistance(position, PlayerSpawn) < radius + 2f) return false;
            if (FlatDistance(position, RoomExit) < radius + 2.25f) return false;
            if (FlatDistance(position, BossSpawn) < radius + 3f) return false;
            if (SafeIsland.IsNearIsland(position, radius)) return false;
            foreach (Placement other in selected)
                if (FlatDistance(position, other.Position) < radius + other.Radius + 0.75f) return false;
            return true;
        }

        private void BuildZoneVisual(HazardZone zone, Vector3 position, Material runeSource)
        {
            zone.Root = new GameObject($"ArenaHazard_{dimensionName}_{zone.Index}").transform;
            zone.Root.SetParent(transform, false);
            zone.Root.localPosition = position + Vector3.up * 0.075f;

            Material material = new Material(runeSource)
            {
                name = $"ArenaHazard_{dimensionName}_{zone.Index}_Runtime"
            };
            material.EnableKeyword("_EMISSION");
            zone.Material = material;
            ownedMaterials.Add(material);

            Transform warning = NewRoot("GroundWarning", zone.Root);
            for (int i = 0; i < 24; i++)
            {
                float angle = i * Mathf.PI * 2f / 24f;
                GameObject segment = MakeVoxel($"WarningSegment_{i}", warning, material);
                segment.transform.localPosition = new Vector3(
                    Mathf.Cos(angle) * zone.Radius, 0f, Mathf.Sin(angle) * zone.Radius);
                segment.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
                segment.transform.localScale = new Vector3(
                    i % 3 == 0 ? 0.16f : 0.1f, 0.04f, i % 3 == 0 ? 0.4f : 0.28f);
            }

            zone.WarningFill = NewRoot("TelegraphFill", warning);
            for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++)
            {
                GameObject tile = MakeVoxel($"Fill_{x}_{z}", zone.WarningFill, material);
                tile.transform.localPosition = new Vector3(x * zone.Radius * 0.45f, -0.005f, z * zone.Radius * 0.45f);
                tile.transform.localScale = new Vector3(zone.Radius * 0.34f, 0.022f, zone.Radius * 0.34f);
            }

            zone.EffectRoot = NewRoot("ActivePulse", zone.Root);
            switch (kind)
            {
                case HazardKind.Nether:
                    BuildLavaVent(zone);
                    break;
                case HazardKind.End:
                    BuildVoidPulse(zone);
                    break;
                default:
                    BuildRiftThorns(zone);
                    break;
            }
            zone.EffectRoot.gameObject.SetActive(false);
        }

        private void BuildRiftThorns(HazardZone zone)
        {
            for (int i = 0; i < 9; i++)
            {
                float angle = i * Mathf.PI * 2f / 8f;
                float radius = i == 0 ? 0f : zone.Radius * (0.28f + (i % 3) * 0.12f);
                GameObject thorn = MakeVoxel($"RiftThorn_{i}", zone.EffectRoot, zone.Material);
                thorn.transform.localPosition = new Vector3(
                    Mathf.Cos(angle) * radius, 0.48f + (i % 3) * 0.12f, Mathf.Sin(angle) * radius);
                thorn.transform.localRotation = Quaternion.Euler((i % 2 == 0 ? 12f : -12f),
                    angle * Mathf.Rad2Deg, i % 2 == 0 ? 16f : -16f);
                thorn.transform.localScale = new Vector3(
                    i == 0 ? 0.26f : 0.17f, i == 0 ? 1.65f : 0.9f + (i % 3) * 0.22f,
                    i == 0 ? 0.26f : 0.17f);
            }
        }

        private void BuildLavaVent(HazardZone zone)
        {
            GameObject vent = MakeVoxel("LavaVentCore", zone.EffectRoot, zone.Material);
            vent.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            vent.transform.localScale = new Vector3(1.15f, 0.12f, 1.15f);
            for (int i = 0; i < 7; i++)
            {
                float angle = i * Mathf.PI * 2f / 6f;
                float radius = i == 0 ? 0f : zone.Radius * 0.42f;
                GameObject jet = MakeVoxel($"LavaJet_{i}", zone.EffectRoot, zone.Material);
                jet.transform.localPosition = new Vector3(
                    Mathf.Cos(angle) * radius, 0.34f + (i % 3) * 0.12f, Mathf.Sin(angle) * radius);
                jet.transform.localRotation = Quaternion.Euler(0f, i * 17f, i % 2 == 0 ? 7f : -7f);
                jet.transform.localScale = new Vector3(
                    i == 0 ? 0.5f : 0.3f, i == 0 ? 1.25f : 0.6f + (i % 3) * 0.25f,
                    i == 0 ? 0.5f : 0.3f);
            }
        }

        private void BuildVoidPulse(HazardZone zone)
        {
            for (int level = 0; level < 3; level++)
            {
                Transform halo = NewRoot($"VoidHalo_{level}", zone.EffectRoot);
                halo.localPosition = new Vector3(0f, 0.22f + level * 0.45f, 0f);
                halo.localRotation = Quaternion.Euler(0f, level * 45f, 0f);
                float size = zone.Radius * (0.52f + level * 0.18f);
                MakeScaledVoxel("VoidNorth", halo, new Vector3(0f, 0f, size),
                    new Vector3(size * 2f, 0.09f, 0.11f), zone.Material);
                MakeScaledVoxel("VoidSouth", halo, new Vector3(0f, 0f, -size),
                    new Vector3(size * 2f, 0.09f, 0.11f), zone.Material);
                MakeScaledVoxel("VoidEast", halo, new Vector3(size, 0f, 0f),
                    new Vector3(0.11f, 0.09f, size * 2f), zone.Material);
                MakeScaledVoxel("VoidWest", halo, new Vector3(-size, 0f, 0f),
                    new Vector3(0.11f, 0.09f, size * 2f), zone.Material);
            }
            for (int i = 0; i < 4; i++)
            {
                float angle = (i + 0.5f) * Mathf.PI * 0.5f;
                GameObject shard = MakeVoxel($"VoidShard_{i}", zone.EffectRoot, zone.Material);
                shard.transform.localPosition = new Vector3(
                    Mathf.Cos(angle) * zone.Radius * 0.65f, 0.65f, Mathf.Sin(angle) * zone.Radius * 0.65f);
                shard.transform.localRotation = Quaternion.Euler(25f, i * 45f, 25f);
                shard.transform.localScale = new Vector3(0.24f, 0.48f, 0.24f);
            }
        }

        private void Update()
        {
            if (GameFlow.Instance != null && !GameFlow.Instance.IsControllable) return;
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f) return;

            foreach (HazardZone zone in zones)
            {
                zone.PhaseTime += deltaTime;
                while (zone.PhaseTime >= PhaseDuration(zone))
                {
                    zone.PhaseTime -= PhaseDuration(zone);
                    AdvancePhase(zone);
                }
                UpdateVisual(zone);
            }
        }

        private static float PhaseDuration(HazardZone zone)
        {
            switch (zone.Phase)
            {
                case HazardPhase.Active: return zone.ActiveDuration;
                case HazardPhase.Recovery: return zone.RecoveryDuration;
                default: return zone.WarningDuration;
            }
        }

        private void AdvancePhase(HazardZone zone)
        {
            switch (zone.Phase)
            {
                case HazardPhase.Warning:
                    zone.Phase = HazardPhase.Active;
                    totalPulses++;
                    int pulseHits = DamagePulse(zone);
                    Debug.Log($"ARENA HAZARD PULSE: dimension={dimensionName} zone={zone.Index} " +
                        $"pulses={totalPulses} pulse_hits={pulseHits} hits={totalHits}", this);
                    break;
                case HazardPhase.Active:
                    zone.Phase = HazardPhase.Recovery;
                    break;
                default:
                    zone.Phase = HazardPhase.Warning;
                    break;
            }
        }

        private int DamagePulse(HazardZone zone)
        {
            int hitsBefore = totalHits;
            pulseTargets.Clear();
            TryDamage(zone, playerHealth, zone.PlayerDamage, true);
            EnemyUnit[] enemies = roomRoot.GetComponentsInChildren<EnemyUnit>(false);
            foreach (EnemyUnit enemy in enemies)
                if (enemy != null) TryDamage(zone, enemy.GetComponent<Health>(), zone.EnemyDamage, false);
            pulseTargets.Clear();
            return totalHits - hitsBefore;
        }

        private bool TryDamage(HazardZone zone, Health target, float damage, bool isPlayer)
        {
            if (target == null || target.IsDead || !pulseTargets.Add(target)) return false;
            Vector3 offset = target.transform.position - zone.Root.position;
            offset.y = 0f;
            if (offset.sqrMagnitude > zone.Radius * zone.Radius) return false;

            target.TakeDamage(damage);
            totalHits++;
            if (isPlayer) playerHits++;
            else enemyHits++;
            return true;
        }

        private void UpdateVisual(HazardZone zone)
        {
            bool reducedFlashes = GameSettings.Current.ReducedFlashes;
            bool active = zone.Phase == HazardPhase.Active;
            float warningProgress = zone.Phase == HazardPhase.Warning
                ? Mathf.Clamp01(zone.PhaseTime / zone.WarningDuration)
                : active ? 1f : 0f;
            float fillScale = zone.Phase == HazardPhase.Recovery
                ? 0.18f
                : Mathf.Lerp(0.18f, 1f, Mathf.SmoothStep(0f, 1f, warningProgress));
            zone.WarningFill.localScale = new Vector3(fillScale, 1f, fillScale);

            if (zone.EffectRoot.gameObject.activeSelf != active)
                zone.EffectRoot.gameObject.SetActive(active);
            if (active)
            {
                float progress = Mathf.Clamp01(zone.PhaseTime / zone.ActiveDuration);
                float pulse = Mathf.Sin(progress * Mathf.PI);
                if (kind == HazardKind.End)
                {
                    float spread = reducedFlashes ? 1f : Mathf.Lerp(0.82f, 1.12f, progress);
                    zone.EffectRoot.localScale = new Vector3(spread, 1f, spread);
                    zone.EffectRoot.localRotation = Quaternion.Euler(0f, progress * (reducedFlashes ? 12f : 45f), 0f);
                    zone.EffectRoot.localPosition = Vector3.up * (reducedFlashes ? 0f : pulse * 0.16f);
                }
                else
                {
                    float height = reducedFlashes ? 0.78f : 0.76f + pulse * 0.34f;
                    zone.EffectRoot.localScale = new Vector3(1f, height, 1f);
                }
            }
            else
            {
                zone.EffectRoot.localPosition = Vector3.zero;
                zone.EffectRoot.localRotation = Quaternion.identity;
                zone.EffectRoot.localScale = Vector3.one;
            }

            float brightness = active ? 1f : zone.Phase == HazardPhase.Warning
                ? Mathf.Lerp(0.32f, 0.88f, warningProgress) : 0.22f;
            float emission = active
                ? (reducedFlashes ? 0.5f : 1.55f)
                : (reducedFlashes ? 0.16f : 0.28f) + warningProgress * (reducedFlashes ? 0.18f : 0.52f);
            Color baseColor = DimensionColor();
            Color surfaceColor = baseColor * brightness;
            surfaceColor.a = 1f;
            SetColor(zone.Material, "_BaseColor", surfaceColor);
            SetColor(zone.Material, "_Color", surfaceColor);
            SetColor(zone.Material, "_EmissionColor", baseColor * emission);
        }

        private Color DimensionColor()
        {
            switch (kind)
            {
                case HazardKind.Nether: return new Color(1f, 0.22f, 0.035f, 1f);
                case HazardKind.End: return new Color(0.62f, 0.22f, 1f, 1f);
                default: return new Color(0.32f, 1f, 0.48f, 1f);
            }
        }

        private static HazardKind ParseDimension(string value)
        {
            switch (value)
            {
                case "NETHER": return HazardKind.Nether;
                case "END": return HazardKind.End;
                default: return HazardKind.Overworld;
            }
        }

        private static float FlatDistance(Vector3 left, Vector3 right)
        {
            float x = left.x - right.x;
            float z = left.z - right.z;
            return Mathf.Sqrt(x * x + z * z);
        }

        private static Transform NewRoot(string name, Transform parent)
        {
            Transform root = new GameObject(name).transform;
            root.SetParent(parent, false);
            return root;
        }

        private static GameObject MakeVoxel(string name, Transform parent, Material material)
        {
            GameObject voxel = new GameObject(name);
            voxel.transform.SetParent(parent, false);
            voxel.AddComponent<MeshFilter>().sharedMesh = VoxelGeometry.Cube;
            voxel.AddComponent<MeshRenderer>().sharedMaterial = material;
            return voxel;
        }

        private static GameObject MakeScaledVoxel(string name, Transform parent, Vector3 position,
            Vector3 scale, Material material)
        {
            GameObject voxel = MakeVoxel(name, parent, material);
            voxel.transform.localPosition = position;
            voxel.transform.localScale = scale;
            return voxel;
        }

        private static void SetColor(Material material, string property, Color color)
        {
            if (material.HasProperty(property)) material.SetColor(property, color);
        }

        private void OnDestroy()
        {
            foreach (Material material in ownedMaterials)
                if (material != null) Destroy(material);
            ownedMaterials.Clear();
        }

        public string QaTel()
        {
            int activeZones = 0;
            foreach (HazardZone zone in zones)
                if (zone.Phase == HazardPhase.Active) activeZones++;
            return $"hazard_dimension={dimensionName} hazard_zones={zones.Count} pulses={totalPulses} " +
                $"hits={totalHits} player_hits={playerHits} enemy_hits={enemyHits} " +
                $"active_hazards={activeZones} warning_min={MinimumWarningDuration:0.00} " +
                $"reduced_flashes={(GameSettings.Current.ReducedFlashes ? 1 : 0)}";
        }
    }
}
