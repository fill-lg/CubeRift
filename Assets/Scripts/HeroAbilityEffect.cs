using UnityEngine;

namespace CubeRift
{
    public sealed class HeroAbilityEffect : MonoBehaviour
    {
        private Transform ring;
        private Transform shards;
        private Light glow;
        private float radius;
        private float duration;
        private float elapsed;

        public static void Spawn(Vector3 position, float effectRadius, Material material, Color color, float effectDuration)
        {
            GameObject root = new GameObject("HeroAbilityEffect");
            root.transform.position = position;
            HeroAbilityEffect effect = root.AddComponent<HeroAbilityEffect>();
            effect.radius = effectRadius;
            effect.duration = Mathf.Max(0.1f, effectDuration);
            effect.Build(material, color);
        }

        private void Build(Material material, Color color)
        {
            ring = new GameObject("ExpandingRuneRing").transform;
            ring.SetParent(transform, false);
            for (int i = 0; i < 32; i++)
            {
                float angle = i * Mathf.PI * 2f / 32f;
                GameObject cube = Cube($"Rune_{i}", ring, material);
                cube.transform.localPosition = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                cube.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
                cube.transform.localScale = new Vector3(i % 4 == 0 ? 0.11f : 0.055f, 0.045f, i % 4 == 0 ? 0.24f : 0.15f);
            }

            shards = new GameObject("EnergyShards").transform;
            shards.SetParent(transform, false);
            for (int i = 0; i < 10; i++)
            {
                float angle = i * Mathf.PI * 2f / 10f;
                GameObject cube = Cube($"Shard_{i}", shards, material);
                cube.transform.localPosition = new Vector3(Mathf.Cos(angle) * 0.65f, 0.15f + (i % 3) * 0.14f, Mathf.Sin(angle) * 0.65f);
                cube.transform.localRotation = Quaternion.Euler(25f, angle * Mathf.Rad2Deg, 35f);
                cube.transform.localScale = new Vector3(0.12f, 0.34f, 0.12f);
            }

            GameObject lightObject = new GameObject("AbilityGlow");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.localPosition = Vector3.up * 0.65f;
            glow = lightObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = color;
            glow.range = radius * 1.5f;
            glow.intensity = GameSettings.Current.ReducedFlashes ? 0.8f : 2.5f;
        }

        private GameObject Cube(string name, Transform parent, Material material)
        {
            GameObject cube = new GameObject(name);
            cube.transform.SetParent(parent, false);
            cube.AddComponent<MeshFilter>().sharedMesh = VoxelGeometry.Cube;
            cube.AddComponent<MeshRenderer>().sharedMaterial = material;
            return cube;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float p = Mathf.Clamp01(elapsed / duration);
            float expansion = Mathf.SmoothStep(0.12f, radius, Mathf.Clamp01(p * 1.45f));
            ring.localScale = new Vector3(expansion, 1f, expansion);
            ring.Rotate(0f, 210f * Time.deltaTime, 0f, Space.Self);
            shards.Rotate(0f, -290f * Time.deltaTime, 0f, Space.Self);
            shards.localScale = Vector3.one * Mathf.Lerp(0.5f, radius * 0.75f, p);
            shards.localPosition = Vector3.up * (Mathf.Sin(p * Mathf.PI) * 0.45f);
            if (glow != null) glow.intensity = (GameSettings.Current.ReducedFlashes ? 0.8f : 2.5f) * (1f - p);
            if (p >= 1f) Destroy(gameObject);
        }
    }
}
