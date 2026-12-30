using UnityEngine;

namespace CubeRift
{
    public enum EnemyArchetype
    {
        OrcGuard,
        OrcBrute,
        DemonCaster,
        DemonBrute,
        ShieldSupport,
        Flanker
    }

    [DisallowMultipleComponent]
    public sealed class EnemyUnit : MonoBehaviour
    {
        [SerializeField] private EnemyArchetype archetype;
        [SerializeField] private string displayName = "ORC / RUIN GUARD";

        private Transform eliteRing;
        private Transform eliteCrown;
        private float crownHeight;
        private Renderer[] crownParts;
        private Health life;
        private Transform fallen;
        private GameObject shieldBadges;
        private Quaternion initialPose;
        private Vector3 initialScale, initialOffset;
        private float fallTime;

        public const int CollisionLayer = 8;

        public EnemyArchetype Archetype => archetype;
        internal float ArenaHalfWidth { get; set; } = 12.5f;
        internal bool IsChieftain { get; set; }
        internal bool IsColossus { get; set; }
        internal bool IsSerpent { get; set; }
        public string DisplayName => IsSerpent ? Localization.T("boss.serpent") : IsColossus ? Localization.T("boss.colossus") : IsChieftain ? Localization.T("enemy.ash_chieftain") : displayName;
        public bool IsElite { get; private set; }
        public Material EliteMaterial { get; private set; }

        public void Configure(EnemyArchetype kind, string title)
        {
            archetype = kind;
            displayName = IsElite ? "ELITE / " + title : title;
        }

        internal void FitBruteWeapon()
        {
            Transform arm = transform.Find("VisualRoot/RightArmPivot");
            var weapon = arm != null ? arm.Find("OrcCleaver") : null;
            if (weapon == null) return;
            var blade = weapon.Find("Blade");
            var hand = arm.Find("RightArm");
            if (hand == null || blade == null || !hand.TryGetComponent(out Renderer sleeve) ||
                !blade.TryGetComponent(out Renderer steel)) return;
            var plate = sleeve.sharedMaterial;
            var edge = steel.sharedMaterial;
            RiftMarket.Part(arm,"IronGauntlet",new Vector3(0,-.46f,0),new Vector3(.49f,.5f,.5f),plate);
            RiftMarket.Part(arm,"HotBand",new Vector3(0,-.37f,0),new Vector3(.51f,.072f,.52f),edge);
            blade.localScale = new Vector3(.3f,1.05f,.16f);
            // The gap between the edge pieces cuts a visible notch from both sides.
            RiftMarket.Part(weapon,"Heel",new Vector3(.175f,-.33f,0),new Vector3(.19f,.44f,.14f),edge);
            RiftMarket.Part(weapon,"Bit",new Vector3(.154f,-.86f,0),new Vector3(.215f,.34f,.14f),edge)
                .localRotation = Quaternion.Euler(0,0,-12);
        }

        internal void ShowShield(Material material)
        {
            if (material == null || life == null || life.CurrentShield <= 0f) return;
            if (shieldBadges == null)
            {
                shieldBadges = new GameObject("ShieldBadges");
                shieldBadges.transform.SetParent(transform, false);
                Transform body = transform.Find("VisualRoot");
                if (body != null) shieldBadges.transform.localScale = body.localScale;
                for (int i = 0; i < 4; ++i)
                {
                    var badge = new GameObject("Ward").transform;
                    badge.SetParent(shieldBadges.transform, false);
                    badge.localRotation = Quaternion.Euler(0, 45f + 90f * i, 0);
                    badge.localPosition = badge.localRotation * new Vector3(0, 1.12f, .82f);
                    RiftMarket.Part(badge, "Rim", Vector3.up * .11f, new Vector3(.35f, .055f, .06f), material);
                    RiftMarket.Part(badge, "Plate", Vector3.down * .035f, new Vector3(.3f, .18f, .06f), material);
                    RiftMarket.Part(badge, "Point", Vector3.down * .16f, new Vector3(.15f, .07f, .06f), material);
                }
            }
            shieldBadges.SetActive(true);
        }

        public bool PromoteToElite()
        {
            if (IsElite) return false;
            IsElite = true;
            displayName = "ELITE / " + displayName;

            Health health = GetComponent<Health>();
            if (health != null) health.ConfigureMaximum(Mathf.Round(health.Maximum * 1.6f));
            GetComponent<OrcBrain>()?.ApplyEliteModifiers();
            GetComponent<DemonBrain>()?.ApplyEliteModifiers();
            GetComponent<ShieldSupportBrain>()?.ApplyEliteModifiers();
            GetComponent<FlankerBrain>()?.ApplyEliteModifiers();
            BuildEliteVisual();
            return true;
        }

        private void BuildEliteVisual()
        {
            Transform visual = transform.Find("VisualRoot");
            if (visual == null) return;
            visual.localScale *= 1.08f;

            Material eliteSource = Resources.Load<Material>("EliteGold");
            if (eliteSource == null)
            {
                Debug.LogError("ELITE VISUAL: missing Assets/Resources/EliteGold.mat; run EnvironmentArtSetup.Apply", this);
                return;
            }
            EliteMaterial = new Material(eliteSource);
            EliteMaterial.name = "EliteGold_Runtime";

            eliteRing = new GameObject("EliteRuneRing").transform;
            eliteRing.SetParent(visual, false);
            eliteRing.localPosition = new Vector3(0f, 0.055f, 0f);
            for (int i = 0; i < 20; i++)
            {
                float angle = i * Mathf.PI * 2f / 20f;
                GameObject cube = EliteCube($"Rune_{i}", eliteRing, EliteMaterial);
                cube.transform.localPosition = new Vector3(Mathf.Cos(angle) * 0.82f, 0f, Mathf.Sin(angle) * 0.82f);
                cube.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
                cube.transform.localScale = new Vector3(i % 5 == 0 ? 0.15f : 0.075f, 0.055f, i % 5 == 0 ? 0.28f : 0.18f);
            }

            crownHeight = archetype == EnemyArchetype.DemonCaster || archetype == EnemyArchetype.DemonBrute ? 2.62f : 2.3f;
            eliteCrown = new GameObject("EliteCrown").transform;
            eliteCrown.SetParent(visual, false);
            eliteCrown.localPosition = Vector3.up * crownHeight;
            GameObject crownBase = EliteCube("CrownBase", eliteCrown, EliteMaterial);
            crownBase.transform.localScale = new Vector3(0.68f, 0.12f, 0.58f);
            for (int i = 0; i < 5; i++)
            {
                float angle = i * Mathf.PI * 2f / 5f;
                GameObject tooth = EliteCube($"CrownPoint_{i}", eliteCrown, EliteMaterial);
                tooth.transform.localPosition = new Vector3(Mathf.Cos(angle) * 0.27f, 0.2f, Mathf.Sin(angle) * 0.22f);
                tooth.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, Mathf.Cos(angle) * -10f);
                tooth.transform.localScale = new Vector3(0.13f, i == 0 ? 0.46f : 0.34f, 0.13f);
            }
            crownParts = eliteCrown.GetComponentsInChildren<Renderer>(true);
        }

        // Promotion can happen after the label has awakened. Keep the references
        // here and measure the animated mesh only while its card is visible.
        internal bool TryGetCrownBounds(out Bounds bounds)
        {
            bounds = default;
            if (eliteCrown == null || crownParts == null || crownParts.Length == 0) return false;
            bounds = crownParts[0].bounds;
            for (int i = 1; i < crownParts.Length; i++)
                bounds.Encapsulate(crownParts[i].bounds);
            return true;
        }

        private static GameObject EliteCube(string name, Transform parent, Material material)
        {
            GameObject cube = new GameObject(name);
            cube.transform.SetParent(parent, false);
            cube.AddComponent<MeshFilter>().sharedMesh = VoxelGeometry.Cube;
            cube.AddComponent<MeshRenderer>().sharedMaterial = material;
            return cube;
        }

        private void Awake()
        {
            // The original enemy templates are serialized in the scene. The heel shares
            // the shin's back plane and the two wing panels overlap along their seam.
            var body = transform.Find("VisualRoot");
            if (body != null)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var boot = body.Find(side < 0 ? "LeftLegPivot/Boot_-1" : "RightLegPivot/Boot_1");
                    if (boot != null) boot.localPosition = new Vector3(0,-.67f,.047f);
                    var wing = body.Find(side < 0 ? "DemonWing_-1/WingLower" : "DemonWing_1/WingLower");
                    if (wing != null) wing.localScale = new Vector3(.4f,.55f,.115f);
                }
            }
            life = GetComponent<Health>();
            if (life != null) life.Died += OnDeath;
            // Combat queries use all layers; only camera occlusion treats enemies as transparent.
            Collider[] colliders = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++) colliders[i].gameObject.layer = CollisionLayer;
        }

        private void OnDeath(Health _)
        {
            if (eliteCrown != null) eliteCrown.gameObject.SetActive(false);
            if (eliteRing != null) eliteRing.gameObject.SetActive(false);
            if (shieldBadges != null) shieldBadges.SetActive(false);
            fallen = transform.Find("VisualRoot");
            if (fallen == null) return;
            initialPose = fallen.localRotation;
            initialOffset = fallen.localPosition;
            initialScale = fallen.localScale;
            fallTime = 0;
        }

        // Brains stop navigation and collisions immediately. Only the mesh falls.
        private void Update()
        {
            if (fallen != null)
            {
                fallTime += Time.deltaTime;
                float fall = Mathf.Clamp01(fallTime/.34f);
                float settle = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.4f,.73f,fallTime));
                fallen.localRotation = Quaternion.Slerp(initialPose,Quaternion.Euler(84,0,9),fall*fall);
                fallen.localPosition = initialOffset + Vector3.up*(.19f*fall*fall - .52f*settle);
                fallen.localScale = initialScale*(1-.82f*settle);
                if (settle >= 1)
                {
                    fallen.gameObject.SetActive(false);
                    if (RunSaveSystem.IsQaIsolated) Debug.Log($"ENEMY FALL: {name} visible=0 time={fallTime:F2}");
                    enabled = false;
                }
                return;
            }
            if (shieldBadges != null && shieldBadges.activeSelf && life.CurrentShield <= 0f)
                shieldBadges.SetActive(false);
            if (!IsElite) return;
            if (eliteRing != null) eliteRing.Rotate(0f, 32f * Time.deltaTime, 0f, Space.Self);
            if (eliteCrown != null)
            {
                // Keep near crowns readable while leaving sight of the player and
                // ground warnings between several elites. Far crowns stay full size.
                var cam = Camera.main;
                if (cam != null && !cam.orthographic)
                {
                    float depth = Vector3.Dot(eliteCrown.position - cam.transform.position, cam.transform.forward);
                    float visibleHeight = 2f * depth * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad);
                    eliteCrown.localScale = Vector3.one * Mathf.Clamp(visibleHeight * .09f, .18f, 1f);
                }
                eliteCrown.Rotate(0f, 20f * Time.deltaTime, 0f, Space.Self);
                eliteCrown.localPosition = Vector3.up * (crownHeight + Mathf.Sin(Time.time * 2.2f) * 0.045f);
            }
        }

        private void OnDestroy()
        {
            if (life != null) life.Died -= OnDeath;
            if (EliteMaterial != null) Destroy(EliteMaterial);
        }
    }
}
