using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    /// <summary>
    /// Damageable, non-enemy crystal cache. Existing attacks may either call TryDamage directly
    /// or damage the attached Health; the Died event handles both routes exactly once.
    /// Destruction grants only DestructibleArenaSystem.RewardHealing (4 HP), never kill XP.
    /// Fragments are short-lived renderers without colliders or rigidbodies, so they cannot block routes.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Health), typeof(BoxCollider))]
    public sealed class DestructibleProp : MonoBehaviour
    {
        private readonly List<FragmentState> fragments = new List<FragmentState>();
        private DestructibleArenaSystem owner;
        private Material stoneSource;
        private Material crystalSource;
        private Transform visualRoot;
        private int effectSeed;

        public Health Health { get; private set; }
        public bool IsBroken { get; private set; }
        internal DestructibleArenaSystem Owner => owner;

        private void Awake()
        {
            Health = GetComponent<Health>();
            if (Health != null) Health.Died += OnDied;
        }

        internal void Configure(DestructibleArenaSystem system, int seed, Material stone, Material crystal)
        {
            owner = system;
            effectSeed = seed;
            stoneSource = stone;
            crystalSource = crystal;
            BuildVisual();
        }

        public bool TryDamage(float amount)
        {
            if (Health == null || IsBroken || Health.IsDead || amount <= 0f ||
                float.IsNaN(amount) || float.IsInfinity(amount)) return false;
            if (GameFlow.Instance != null && GameFlow.Instance.State != GameState.Playing) return false;

            Health.TakeDamage(amount);
            Debug.Log($"DESTRUCTIBLE HIT: target={name} damage={amount:0.0} hp={Health.Current:0.0}/{Health.Maximum:0.0}", this);
            return true;
        }

        public string QaTel() =>
            $"broken={(IsBroken ? 1 : 0)} count=1 reward={(IsBroken ? 1 : 0)} " +
            $"hp={(Health != null ? Health.Current : 0f):0.0} fragments={fragments.Count}";

        private void OnDied(Health deadHealth)
        {
            if (IsBroken) return;
            IsBroken = true;

            Collider[] colliders = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = false;
            if (visualRoot != null) visualRoot.gameObject.SetActive(false);

            SpawnFragments();
            if (owner != null) owner.NotifyBroken(this);
        }

        private void BuildVisual()
        {
            visualRoot = new GameObject("VoxelCacheVisual").transform;
            visualRoot.SetParent(transform, false);

            MakeCube("StoneBase", visualRoot, new Vector3(0f, 0.12f, 0f),
                new Vector3(0.96f, 0.24f, 0.88f), stoneSource);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                MakeCube($"StoneCorner_{x}_{z}", visualRoot, new Vector3(x * 0.33f, 0.29f, z * 0.29f),
                    new Vector3(0.22f, 0.18f, 0.22f), stoneSource);

            // The dark, oblique seam separates a sheared tip from the main shard.
            var broken = RiftMarket.Joint(visualRoot,"Fracture",new Vector3(0,.73f,0));
            broken.localRotation=Quaternion.Euler(-6,35,12);
            MakeCube("ShardBase",broken,Vector3.down*.2f,new Vector3(.48f,.54f,.48f),crystalSource);
            MakeCube("Fault",broken,new Vector3(0,.081f,0),new Vector3(.52f,.091f,.52f),stoneSource);
            MakeCube("BrokenTip",broken,new Vector3(.045f,.337f,0),
                new Vector3(.4f,.42f,.39f),crystalSource).transform.localRotation=Quaternion.Euler(0,0,-12);
            for (int i=0;i<4;i++)
            {
                var heading = Quaternion.Euler(0,i*90+15,0);
                var shard = RiftMarket.Part(visualRoot, "CacheShard", heading*new Vector3(0,.56f,.34f),
                    new Vector3(.23f,.69f+i*.084f,.25f),crystalSource);
                shard.localRotation = heading*Quaternion.Euler(27,0,0);
                shard.GetComponent<MeshFilter>().sharedMesh = VoxelGeometry.Crystal;
            }
        }

        private void SpawnFragments()
        {
            System.Random random = new System.Random(effectSeed);
            const int fragmentCount = 8;
            for (int i = 0; i < fragmentCount; i++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                float speed = Mathf.Lerp(0.9f, 1.7f, (float)random.NextDouble());
                Vector3 size = Vector3.one * Mathf.Lerp(0.1f, 0.19f, (float)random.NextDouble());
                Material material = i % 3 == 0 ? stoneSource : crystalSource;
                GameObject fragment = MakeCube($"VoxelFragment_{i}", transform,
                    new Vector3(Mathf.Cos(angle) * 0.16f, 0.55f + (float)random.NextDouble() * 0.3f,
                        Mathf.Sin(angle) * 0.16f), size, material);
                fragment.transform.localRotation = Quaternion.Euler(random.Next(0, 180), random.Next(0, 180), random.Next(0, 180));

                fragments.Add(new FragmentState
                {
                    Transform = fragment.transform,
                    BaseScale = size,
                    Velocity = new Vector3(Mathf.Cos(angle) * speed, Mathf.Lerp(1.8f, 2.8f, (float)random.NextDouble()),
                        Mathf.Sin(angle) * speed),
                    Spin = new Vector3(Mathf.Lerp(-180f, 180f, (float)random.NextDouble()),
                        Mathf.Lerp(-220f, 220f, (float)random.NextDouble()), Mathf.Lerp(-180f, 180f, (float)random.NextDouble())),
                    Lifetime = Mathf.Lerp(0.55f, 0.8f, (float)random.NextDouble())
                });
            }
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f || fragments.Count == 0) return;

            for (int i = fragments.Count - 1; i >= 0; i--)
            {
                FragmentState fragment = fragments[i];
                fragment.Age += deltaTime;
                if (fragment.Transform == null || fragment.Age >= fragment.Lifetime)
                {
                    if (fragment.Transform != null) Destroy(fragment.Transform.gameObject);
                    fragments.RemoveAt(i);
                    continue;
                }

                fragment.Velocity += Vector3.down * (7.5f * deltaTime);
                fragment.Transform.localPosition += fragment.Velocity * deltaTime;
                fragment.Transform.Rotate(fragment.Spin * deltaTime, Space.Self);
                float fadeStart = fragment.Lifetime * 0.45f;
                float shrink = 1f - Mathf.SmoothStep(0f, 1f,
                    Mathf.InverseLerp(fadeStart, fragment.Lifetime, fragment.Age));
                fragment.Transform.localScale = fragment.BaseScale * shrink;
            }
        }

        private static GameObject MakeCube(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject cube = new GameObject(name);
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = position;
            cube.transform.localScale = scale;
            cube.AddComponent<MeshFilter>().sharedMesh = VoxelGeometry.ScaledCube(scale);
            cube.AddComponent<MeshRenderer>().sharedMaterial = material;
            return cube;
        }

        private void OnDestroy()
        {
            if (Health != null) Health.Died -= OnDied;
        }

        private sealed class FragmentState
        {
            public Transform Transform;
            public Vector3 BaseScale;
            public Vector3 Velocity;
            public Vector3 Spin;
            public float Age;
            public float Lifetime;
        }
    }
}
