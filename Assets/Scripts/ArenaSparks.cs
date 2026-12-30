using UnityEngine;
using UnityEngine.Rendering;

namespace CubeRift
{
    // One bounded pool for the entire run. No gameplay RNG or per-hit materials.
    public sealed class ArenaSparks : MonoBehaviour
    {
        private struct Spark
        {
            public Transform Mesh;
            public MeshRenderer Renderer;
            public Vector3 Velocity;
            public float Age, Duration, Width, Length;
        }

        private const int Dust = 24;
        private readonly Spark[] pool = new Spark[Dust + 48];
        private static ArenaSparks active;
        private readonly System.Random random = new System.Random(147);
        private Material amber, mist, gold, shield;
        private int cursor = Dust;
        private float lastBurst = -1;
        private int bursts;
        private int activeDust;

        private void ApplyDetail()
        {
            var preset = GameSettings.Current.GraphicsQuality;
            activeDust = preset == GraphicsPreset.Performance ? 4 : preset == GraphicsPreset.Quality ? Dust : 14;
            for (int i = 0; i < Dust; i++) pool[i].Renderer.enabled = i < activeDust;
        }

        public static void SetTheme(Material source, Color tint)
        {
            if (active == null)
            {
                active = new GameObject("Arena sparks").AddComponent<ArenaSparks>();
                active.Initialize(source);
            }
            active.mist.SetColor("_BaseColor", tint);
            active.mist.SetColor("_EmissionColor", tint * 0.65f);
            for (int i = Dust; i < active.pool.Length; ++i)
            {
                active.pool[i].Duration = 0;
                active.pool[i].Mesh.gameObject.SetActive(false);
            }
        }

        private void Initialize(Material source)
        {
            amber = new Material(source);
            amber.EnableKeyword("_EMISSION");
            amber.SetColor("_BaseColor", new Color(1f, 0.68f, 0.21f));
            amber.SetColor("_EmissionColor", new Color(2.4f, 1.24f, 0.34f));
            mist = new Material(amber);
            gold = new Material(amber);
            gold.SetColor("_BaseColor", new Color(1f, 0.87f, 0.42f));
            gold.SetColor("_EmissionColor", new Color(2.6f, 1.8f, 0.42f));
            shield = new Material(amber);
            shield.SetColor("_BaseColor", new Color(0.38f, 0.94f, 1f));
            shield.SetColor("_EmissionColor", new Color(0.34f, 1.48f, 1.84f));
            for (int i = 0; i < pool.Length; i++)
            {
                var go = new GameObject(i < Dust ? "Mote" : "Spark");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = VoxelGeometry.Cube;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = i < Dust ? mist : amber;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                pool[i].Mesh = go.transform;
                pool[i].Renderer = renderer;
                if (i < Dust) go.transform.localScale = Vector3.zero;
                else go.SetActive(false);
            }
            GameSettings.Changed += ApplyDetail;
            ApplyDetail();
        }

        public static void Hit(Vector3 origin, bool finishing, bool boss, bool critical, bool blocked)
        {
            if (active == null) return;
            bool accent = critical && !GameSettings.Current.ReducedFlashes;
            int count = GameSettings.Current.ReducedFlashes ? 2 : finishing ? 10 : critical ? 8 : 4;
            if (GameSettings.Current.GraphicsQuality == GraphicsPreset.Performance) count = Mathf.Min(2, count);
            if (Time.time - active.lastBurst > .11f) active.bursts = 0;
            active.lastBurst = Time.time;
            if (++active.bursts > 1) count = Mathf.Min(count, accent ? 5 : 2);
            Material tint = blocked ? active.shield : critical ? active.gold : active.amber;
            float start = active.Rand() * Mathf.PI * 2f;
            Camera view = accent ? Camera.main : null;
            for (int i = 0; i < count; ++i)
                active.Emit(origin, finishing, boss, tint, view, start + i * (2f * Mathf.PI / count));
        }

        private float Rand() => (float)random.NextDouble();

        private void Emit(Vector3 origin, bool finishing, bool boss, Material tint, Camera view, float angle)
        {
            ref Spark s = ref pool[cursor++];
            if (cursor >= pool.Length) cursor = Dust;
            s.Renderer.sharedMaterial = tint;
            float a = angle + (Rand() - 0.5f) * 0.45f;
            s.Age = 0;
            if (view != null)
            {
                // Short gold rays at contact, fanning across the visible face of the enemy.
                var cam = view.transform;
                Vector3 ray = cam.right * Mathf.Cos(a) + cam.up * Mathf.Sin(a);
                Vector3 center = origin + Vector3.up * (boss ? 1.8f : 1.15f) - cam.forward * (boss ? 1f : 0.48f);
                s.Mesh.position = center + ray * (boss ? 0.85f : 0.52f);
                s.Velocity = ray * (2.8f + Rand() * 1.8f);
                s.Duration = 0.24f + Rand() * 0.08f;
                s.Width = 0.055f + Rand() * 0.03f;
                s.Length = 0.30f + Rand() * 0.27f;
            }
            else
            {
                Vector3 outward = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                s.Mesh.position = origin + outward * (boss ? 1.05f : 0.54f) + Vector3.up * ((boss ? 1.45f : 0.92f) + Rand() * 0.55f);
                s.Velocity = outward * (1.6f + Rand() * 2.4f) + Vector3.up * (0.6f + Rand() * 2.8f);
                s.Duration = finishing ? 0.43f : 0.27f;
                s.Width = (finishing ? 0.105f : 0.058f) * (0.75f + Rand() * 0.5f);
                s.Length = s.Width * (finishing ? 1.5f : 4f);
            }
            s.Mesh.localScale = new Vector3(s.Width, s.Width, s.Length);
            s.Mesh.rotation = Quaternion.LookRotation(s.Velocity);
            s.Mesh.gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            float t = Time.time;
            for (int i = 0; i < activeDust; i++)
            {
                float a = i * 2.4f;
                float u = Mathf.Repeat(i * 0.371f + t * 0.12f, 1f);
                float r = 10.1f + i % 4 + Mathf.Sin(t + a) * 0.23f;
                var tr = pool[i].Mesh;
                tr.position = new Vector3(Mathf.Cos(a)*r, 0.45f + 3.2f*u, Mathf.Sin(a)*r);
                tr.localScale = Vector3.one * (0.047f * Mathf.Sin(u * Mathf.PI));
                tr.rotation = Quaternion.Euler(35, t * 42 + i * 73, 45);
            }
            for (int i = Dust; i < pool.Length; i++)
            {
                ref Spark s = ref pool[i];
                if (s.Duration <= 0) continue;
                s.Age += Time.deltaTime;
                if (s.Age >= s.Duration)
                {
                    s.Mesh.gameObject.SetActive(false);
                    s.Duration = 0;
                    continue;
                }
                s.Velocity.y -= 12f * Time.deltaTime;
                s.Mesh.position += s.Velocity * Time.deltaTime;
                s.Mesh.rotation = Quaternion.LookRotation(s.Velocity);
                float k = 1 - s.Age / s.Duration;
                s.Mesh.localScale = new Vector3(s.Width, s.Width, s.Length) * k;
            }
        }

        private void OnDestroy()
        {
            GameSettings.Changed -= ApplyDetail;
            if (active == this) active = null;
            Destroy(gold);
            Destroy(shield);
            Destroy(amber);
            Destroy(mist);
        }
    }
}
