using UnityEngine;
using UnityEngine.Rendering;

namespace CubeRift
{
    // One plan for both the floor projection and the physical projectiles.
    // Once the arrows turn gold, changes to movement or boss phase cannot retarget a shot.
    internal sealed class VolleyPlan
    {
        private const float CommitSeconds = .26f;
        private const int Capacity = 16;
        private static readonly int Charge = Shader.PropertyToID("_Charge");
        private static Material shared;
        private readonly Mesh mesh;
        private readonly MeshRenderer surface;
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private readonly Vector3[] vertices = new Vector3[4 * Capacity];
        private readonly Vector2[] uv = new Vector2[4 * Capacity];
        private readonly int[] indices = new int[6 * Capacity];
        private readonly Vector3[] directions = new Vector3[Capacity];
        private readonly RaycastHit[] hits = new RaycastHit[32];
        private readonly Health shooter, target;
        private readonly MotionHistory motion;
        private readonly bool boss;
        private Vector3 origin;
        private float spread, speed, range;
        private bool radial, committed;
        private float refresh;
        private VolleyContact contacts = new VolleyContact();

        // A fan or ring has one damage budget against the single hero. Share it
        // across its rays, including the sweep from the caster to the muzzle.
        internal sealed class VolleyContact
        {
            internal bool HitPlayer;
            internal int InFlight;
        }
        internal int Count { get; private set; }

        internal VolleyPlan(Health owner, Health hero, bool isBoss)
        {
            shooter = owner;
            target = hero;
            motion = hero.GetComponent<WarriorController>()?.Motion;
            boss = isBoss;
            if (shared == null)
            {
                var shader = Resources.Load<Shader>("VolleyWarning");
                if (shader == null || !shader.isSupported) return;
                shared = new Material(shader);
            }
            var go = new GameObject("ShotLanes", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(owner.transform, false);
            var scale = owner.transform.lossyScale;
            go.transform.localScale = new Vector3(1f / scale.x, 1, 1f / scale.z);
            surface = go.GetComponent<MeshRenderer>();
            surface.enabled = false;
            surface.sharedMaterial = shared;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
            mesh = new Mesh { name = "Projected directions" };
            mesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            for (int i = 0; i < Capacity; ++i)
            {
                int t = i * 6, v = i * 4;
                indices[t] = v; indices[t+1] = v+1; indices[t+2] = v+2;
                indices[t+3] = v+2; indices[t+4] = v+1; indices[t+5] = v+3;
            }
        }

        internal void Begin(int count, float degrees, float projectileSpeed, float distance, bool ring = false)
        {
            Count = count;
            spread = degrees;
            speed = projectileSpeed;
            range = distance;
            radial = ring;
            committed = false;
            if (surface != null) surface.enabled = true;
            Aim(false);
        }

        internal void Update(float remaining, float duration)
        {
            if (!committed && (remaining <= CommitSeconds || Time.time >= refresh))
                Aim(remaining <= CommitSeconds);
            if (surface == null) return;
            // Keep the projection in world space even if the actor rotates during its windup.
            surface.transform.SetPositionAndRotation(new Vector3(origin.x,.145f,origin.z), Quaternion.identity);
            block.SetVector(Charge, new Vector4(Mathf.Clamp01(1f - remaining / duration),
                committed ? 1f : 0f, boss ? 1f : .76f, 0));
            surface.SetPropertyBlock(block);
        }

        private void Aim(bool freeze)
        {
            refresh = Time.time + 1f / 30f;
            var tr = shooter.transform;
            Vector3 center = tr.position + Vector3.up * (radial ? 1.35f : boss ? 1.45f : 1.4f);
            Vector3 offset = target.transform.position + Vector3.up * 1.05f - center;
            offset += motion?.Lead(offset, speed, CommitSeconds) ?? Vector3.zero;
            Vector3 heading = Vector3.ProjectOnPlane(offset, Vector3.up).normalized;
            if (heading.sqrMagnitude < .01f) heading = tr.forward;
            float distance = Vector3.Dot(heading, offset);
            float muzzle = Mathf.Min(.65f, Mathf.Max(0f, distance * .45f));
            origin = radial ? center : center + heading * muzzle;
            // A hero rushing the muzzle can be predicted directly under it. A
            // minimum aim distance keeps the whole fan from diving into the floor.
            float slope = offset.y / Mathf.Max(3.2f, distance - muzzle);
            Vector3 forward = radial ? tr.forward : (heading + Vector3.up * slope).normalized;
            committed = freeze;
            for (int i = 0; i < Count; ++i)
            {
                float angle = (radial ? i : i - (Count - 1) * .5f) * spread;
                directions[i] = Quaternion.AngleAxis(angle, Vector3.up) * forward;
            }
            if (surface != null) Project();
        }

        private void Project()
        {
            for (int i = 0; i < Count; ++i)
            {
                Vector3 dir = directions[i];
                float length = range;
                int n = Physics.SphereCastNonAlloc(origin, CombatProjectile.HostileRadius, dir,
                    hits, range, ~0, QueryTriggerInteraction.Ignore);
                for (int j = 0; j < n; ++j)
                {
                    if (hits[j].distance >= length) continue;
                    var actor = hits[j].collider.GetComponentInParent<Health>();
                    if (actor == target || actor == shooter || (actor != null && actor.TryGetComponent<EnemyUnit>(out _))) continue;
                    length = hits[j].distance;
                }
                dir.y = 0;
                Vector3 side = Vector3.Cross(Vector3.up, dir.normalized) * .32f;
                Vector3 end = dir * length;
                int v = 4 * i;
                vertices[v] = -side; vertices[v+1] = side;
                vertices[v+2] = end-side; vertices[v+3] = end+side;
                uv[v] = new Vector2(-.32f, 0); uv[v+1] = new Vector2(.32f, 0);
                uv[v+2] = new Vector2(-.32f, length); uv[v+3] = new Vector2(.32f, length);
            }
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.SetTriangles(indices, 0, Count * 6, 0);
        }

        internal void Fire(float damage, ProjectileStyle style, Material material)
        {
            Hide();
            if (Count > 1)
            {
                if (contacts.InFlight != 0) contacts = new VolleyContact();
                contacts.HitPlayer = false;
            }
            for (int i = 0; i < Count; ++i)
            {
                var shot = CombatProjectile.Spawn(shooter, false, origin, directions[i], speed, damage, range, 0, style, material);
                if (Count > 1) shot.JoinVolley(contacts);
            }
            if (RunSaveSystem.IsQaIsolated)
                Debug.Log($"VOLLEY fired={Count} damage={damage:0.##} locked={committed} origin={origin} heading={directions[Count/2]}");
        }

        internal void Hide() { if (surface != null) surface.enabled = false; }
        internal void Release() { if (mesh != null) Object.Destroy(mesh); }
        internal static void ReleaseMaterial()
        {
            if (shared != null) Object.Destroy(shared);
            shared = null;
        }
    }
}
