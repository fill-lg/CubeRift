using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    public sealed class HeroAbilityEffect : MonoBehaviour
    {
        private const int PoolCapacity = 6;
        private const int RuneCount = 32;
        private const int ShardCount = 10;
        private static readonly List<HeroAbilityEffect> effects = new List<HeroAbilityEffect>(PoolCapacity);
        private readonly MeshRenderer[] renderers = new MeshRenderer[RuneCount + ShardCount];
        private int rendererCount;
        private Transform ring;
        private Transform shards;
        private AbilitySigil sigil;
        private Light glow;
        private float radius;
        private float duration;
        private float elapsed;

        public static void Spawn(Vector3 position, float effectRadius, Material material, Color color, float effectDuration, HeroClass? style = null)
        {
            foreach (var idle in effects)
            {
                if (idle.gameObject.activeSelf) continue;
                idle.Play(position, effectRadius, material, color, effectDuration, style);
                return;
            }

            // Never drop a boss warning. Extra simultaneous effects expire without being cached.
            var effect = new GameObject("HeroAbilityEffect").AddComponent<HeroAbilityEffect>();
            effect.Build();
            effects.Add(effect);
            effect.Play(position, effectRadius, material, color, effectDuration, style);
        }

        internal static void ClearRoom()
        {
            for (int i = effects.Count - 1; i >= 0; --i)
                if (effects[i].gameObject.activeSelf) effects[i].Release();
        }

        private void OnDestroy() => effects.Remove(this);

        private void Play(Vector3 position, float effectRadius, Material material, Color color, float effectDuration, HeroClass? style)
        {
            transform.position = position;
            elapsed = 0f;
            radius = effectRadius;
            duration = Mathf.Max(0.1f, effectDuration);
            if (style.HasValue)
            {
                sigil ??= AbilitySigil.Create(transform);
                sigil?.Show(style.Value, radius);
            }
            else sigil?.Hide();
            ring.gameObject.SetActive(!style.HasValue || sigil == null);
            foreach (var renderer in renderers) renderer.sharedMaterial = material;
            ring.localRotation = shards.localRotation = Quaternion.identity;
            glow.color = color;
            glow.range = radius * 1.5f;
            Animate(0f);
            gameObject.SetActive(true);
        }

        private void Release()
        {
            gameObject.SetActive(false);
            foreach (var renderer in renderers) renderer.sharedMaterial = null;
            if (effects.Count > PoolCapacity)
            {
                effects.Remove(this);
                Destroy(gameObject);
            }
        }

        private void Build()
        {
            ring = new GameObject("ExpandingRuneRing").transform;
            ring.SetParent(transform, false);
            for (int i = 0; i < RuneCount; i++)
            {
                float angle = i * Mathf.PI * 2f / RuneCount;
                GameObject cube = Cube($"Rune_{i}", ring);
                cube.transform.localPosition = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                cube.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
            }

            shards = new GameObject("EnergyShards").transform;
            shards.SetParent(transform, false);
            for (int i = 0; i < ShardCount; i++)
            {
                float angle = i * Mathf.PI * 2f / ShardCount;
                GameObject cube = Cube($"Shard_{i}", shards);
                cube.transform.localPosition = new Vector3(Mathf.Cos(angle) * 0.65f, 0.15f + (i % 3) * 0.14f, Mathf.Sin(angle) * 0.65f);
                cube.transform.localRotation = Quaternion.Euler(25f, angle * Mathf.Rad2Deg, 35f);
                cube.transform.localScale = new Vector3(0.12f, 0.34f, 0.12f);
            }

            GameObject lightObject = new GameObject("AbilityGlow");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.localPosition = Vector3.up * 0.65f;
            glow = lightObject.AddComponent<Light>();
            glow.type = LightType.Point;
        }

        private GameObject Cube(string name, Transform parent)
        {
            GameObject cube = new GameObject(name);
            cube.transform.SetParent(parent, false);
            cube.AddComponent<MeshFilter>().sharedMesh = VoxelGeometry.Cube;
            renderers[rendererCount++] = cube.AddComponent<MeshRenderer>();
            return cube;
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
            float expansion = Mathf.SmoothStep(0.12f, radius, Mathf.Clamp01(p * 1.45f));
            ring.localScale = new Vector3(expansion, 1f, expansion);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.52f, 1f, p));
            if (ring.gameObject.activeSelf)
            {
                for (int i = 0; i < ring.childCount; i++)
                    ring.GetChild(i).localScale = new Vector3(i % 4 == 0 ? 0.085f : 0.042f, 0.04f, i % 4 == 0 ? 0.19f : 0.12f) * fade;
                ring.Rotate(0f, 210f * dt, 0f, Space.Self);
            }
            shards.Rotate(0f, -290f * dt, 0f, Space.Self);
            shards.localScale = Vector3.one * Mathf.Lerp(0.5f, radius * 0.75f, p) * Mathf.Sqrt(fade);
            shards.localPosition = Vector3.up * (Mathf.Sin(p * Mathf.PI) * 0.45f);
            if (glow != null) glow.intensity = (GameSettings.Current.ReducedFlashes ? 0.5f : 1.9f) * (1f - p);
        }
    }
}
