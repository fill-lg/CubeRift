using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    public sealed class HeroAbilityEffect : MonoBehaviour
    {
        private const int PoolCapacity = 6;
        private const int ShardCount = 10;
        private static readonly List<HeroAbilityEffect> effects = new List<HeroAbilityEffect>(PoolCapacity);
        private static Mesh shardMesh;
        private Transform shards;
        private MeshRenderer shardRenderer;
        private AbilitySigil sigil;
        private float radius, duration, elapsed;

        internal static void Prepare()
        {
            if (effects.Count == 0) Create();
        }

        // Combined fragments have a different vertex layout from individual
        // cubes. Submit both material variants once, inside the hero at load.
        internal static void PrimeFragments(Vector3 position, Material metal, Material magic)
        {
            if (shardMesh == null) return;
            var at = Matrix4x4.TRS(position + Vector3.up, Quaternion.identity, Vector3.one * .0001f);
            Prime(metal);
            if (magic != metal) Prime(magic);

            void Prime(Material material)
            {
                if (material == null) return;
                var draw = new RenderParams(material)
                {
                    shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows = false
                };
                Graphics.RenderMesh(draw, shardMesh, 0, at);
            }
        }

        private static HeroAbilityEffect Create()
        {
            var root = new GameObject("HeroAbilityEffect");
            var effect = root.AddComponent<HeroAbilityEffect>();
            root.SetActive(false);
            effect.Build();
            effects.Add(effect);
            return effect;
        }

        private Object warningSource;

        public static void Spawn(Vector3 position, float effectRadius, Material material, Color color,
            float effectDuration, HeroClass? style = null, Object source = null)
        {
            HeroAbilityEffect effect = null;
            foreach (var idle in effects)
            {
                if (idle.gameObject.activeSelf) continue;
                effect = idle;
                break;
            }
            // Never drop a boss warning. Extra simultaneous effects expire without being cached.
            if (effect == null) effect = Create();
            effect.warningSource = source;
            effect.Play(position, effectRadius, material, color, effectDuration, style);
        }

        internal static void CancelWarning(Object source)
        {
            for (int i = effects.Count-1; i >= 0; --i)
                if (effects[i].warningSource == source) effects[i].Release();
        }

        internal static void ClearRoom()
        {
            for (int i = effects.Count - 1; i >= 0; --i)
                if (effects[i].gameObject.activeSelf) effects[i].Release();
        }

        private void OnDestroy()
        {
            effects.Remove(this);
            if (effects.Count == 0 && shardMesh != null) Destroy(shardMesh);
        }

        private void Play(Vector3 position, float effectRadius, Material material, Color color, float effectDuration, HeroClass? style)
        {
            transform.position = position;
            elapsed = 0f;
            radius = effectRadius;
            duration = Mathf.Max(0.1f, effectDuration);
            if (style.HasValue) sigil?.Show(style.Value, radius);
            else sigil?.ShowPulse(radius, color);
            shardRenderer.sharedMaterial = material;
            shardRenderer.enabled = !GameSettings.Current.ReducedFlashes;
            shards.localRotation = Quaternion.identity;
            Animate(0f);
            gameObject.SetActive(true);
        }

        private void Release()
        {
            gameObject.SetActive(false);
            warningSource = null;
            shardRenderer.sharedMaterial = null;
            if (effects.Count > PoolCapacity)
            {
                effects.Remove(this);
                Destroy(gameObject);
            }
        }

        private void Build()
        {
            // Fixed offsets: rotate all ten fragments as one mesh. Only one ground
            // decal and one unshadowed renderer are submitted, even for the first cast.
            sigil = AbilitySigil.Create(transform);
            shards = new GameObject("EnergyShards").transform;
            shards.SetParent(transform, false);
            if (shardMesh == null)
            {
                var parts = new CombineInstance[ShardCount];
                for (int i = 0; i < ShardCount; ++i)
                {
                    float angle = i * Mathf.PI * 2f / ShardCount;
                    var point = new Vector3(Mathf.Cos(angle)*.65f, .15f+(i%3)*.14f, Mathf.Sin(angle)*.65f);
                    parts[i].mesh = VoxelGeometry.Cube;
                    parts[i].transform = Matrix4x4.TRS(point, Quaternion.Euler(25f,angle*Mathf.Rad2Deg,35f),
                        new Vector3(.12f,.34f,.12f));
                }
                shardMesh = new Mesh { name = "Ability fragments" };
                shardMesh.CombineMeshes(parts);
                shardMesh.UploadMeshData(true);
            }
            shards.gameObject.AddComponent<MeshFilter>().sharedMesh = shardMesh;
            shardRenderer = shards.gameObject.AddComponent<MeshRenderer>();
            shardRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shardRenderer.receiveShadows = false;
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f) return;
            Animate(Time.deltaTime);
            if (elapsed >= duration) Release();
        }

        private void Animate(float dt)
        {
            elapsed += dt;
            float p = Mathf.Clamp01(elapsed / duration);
            sigil?.Draw(p);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.52f, 1f, p));
            shards.Rotate(0f, -290f * dt, 0f, Space.Self);
            shards.localScale = Vector3.one * Mathf.Lerp(.4f, Mathf.Min(1.7f, radius*.57f), p) * Mathf.Sqrt(fade);
            shards.localPosition = Vector3.up * (Mathf.Sin(p * Mathf.PI) * 0.45f);
        }
    }
}
