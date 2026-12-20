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

        public const int CollisionLayer = 8;

        public EnemyArchetype Archetype => archetype;
        internal bool IsChieftain { get; set; }
        internal bool IsColossus { get; set; }
        public string DisplayName => IsColossus ? Localization.T("boss.colossus") : IsChieftain ? Localization.T("enemy.ash_chieftain") : displayName;
        public bool IsElite { get; private set; }
        public Material EliteMaterial { get; private set; }

        public void Configure(EnemyArchetype kind, string title)
        {
            archetype = kind;
            displayName = IsElite ? "ELITE / " + title : title;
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
            // Combat queries use all layers; only camera occlusion treats enemies as transparent.
            Collider[] colliders = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++) colliders[i].gameObject.layer = CollisionLayer;
        }

        private void Update()
        {
            if (!IsElite) return;
            if (eliteRing != null) eliteRing.Rotate(0f, 32f * Time.deltaTime, 0f, Space.Self);
            if (eliteCrown != null)
            {
                eliteCrown.Rotate(0f, 20f * Time.deltaTime, 0f, Space.Self);
                eliteCrown.localPosition = Vector3.up * (crownHeight + Mathf.Sin(Time.time * 2.2f) * 0.045f);
            }
        }

        private void OnDestroy()
        {
            if (EliteMaterial != null) Destroy(EliteMaterial);
        }
    }
}
