using UnityEngine;
using static CubeRift.RiftMarket;

namespace CubeRift
{
    // One room-owned set of vents is reused by all three phases of the Colossus.
    internal sealed class InfernalEruption
    {
        private const float Radius = 1.7f, CoolTime = .55f;
        private sealed class Vent
        {
            public Transform root, fuse, plume;
            public readonly Transform[] jets = new Transform[5];
        }

        private readonly Vent[] vents = new Vent[3];
        private int count;
        private float cooling;
        private readonly bool quiet;

        internal InfernalEruption(Transform room, Material lava, Material rim, Material basalt)
        {
            quiet = GameSettings.Current.ReducedFlashes;
            for (int i=0; i<vents.Length; ++i)
            {
                var vent = vents[i] = new Vent();
                vent.root = Joint(room,"Caldera",Vector3.zero);
                vent.fuse = Joint(vent.root,"Countdown",Vector3.up*.03f);
                vent.plume = Joint(vent.root,"Eruption",Vector3.zero);
                for (int j=0; j<16; ++j)
                {
                    var q = Quaternion.Euler(0,22.5f*j,0);
                    var pos = q*Vector3.forward*Radius;
                    Part(vent.root,"Lip",pos,new Vector3(.61f,.07f,.14f),rim).localRotation = q;
                    if (j%2 == 0)
                        Part(vent.fuse,"Fuse",pos,new Vector3(.5f,.07f,.21f),lava).localRotation = q;
                }
                for (int j=0; j<vent.jets.Length; ++j)
                {
                    var pos = j == 0 ? Vector3.zero : Quaternion.Euler(0,j*90,0)*Vector3.forward*.84f;
                    var jet = vent.jets[j] = Joint(vent.plume,"Rock",pos);
                    Part(jet,"Column",Vector3.up*.5f,new Vector3(.52f,1f,.52f),basalt);
                    Part(jet,"Magma",Vector3.up*.86f,new Vector3(.56f,.2f,.56f),lava);
                    Part(jet,"Cap",Vector3.up*1.04f,new Vector3(.48f,.12f,.48f),rim);
                }
                vent.root.gameObject.SetActive(false);
            }
        }

        internal void Mark(Vector3 target, Vector3 boss, int phase)
        {
            Clear();
            Vector3 axis = boss-target;
            axis.y = 0;
            axis = axis.sqrMagnitude < .01f ? Vector3.forward : axis.normalized;
            target.y = .155f;
            // Keep at least one escape lane open. Skip vents outside the arena.
            Add(target);
            if (phase >= 2) Add(target + axis*3.65f);
            if (phase >= 3) Add(target + Vector3.Cross(Vector3.up,axis)*3.65f);
            Debug.Log($"COLOSSUS vents={count} radius={Radius}");
        }

        private void Add(Vector3 position)
        {
            if (count > 0 && (Mathf.Abs(position.x) > 11f || Mathf.Abs(position.z) > 11f)) return;
            var vent = vents[count++];
            vent.root.position = position;
            vent.root.gameObject.SetActive(true);
            vent.plume.gameObject.SetActive(false);
            vent.fuse.gameObject.SetActive(true);
            vent.fuse.localScale = Vector3.one;
        }

        internal void Warn(float remainingFraction)
        {
            for (int i=0; i<count; ++i)
                vents[i].fuse.localScale = Vector3.one*Mathf.Lerp(.08f,1f,remainingFraction);
        }

        internal bool Erupt(Vector3 player)
        {
            bool hit = false;
            for (int i=0; i<count; ++i)
            {
                var vent = vents[i];
                Vector3 delta = player-vent.root.position;
                delta.y = 0f;
                hit |= delta.sqrMagnitude <= Radius*Radius;
                vent.fuse.gameObject.SetActive(false);
                vent.plume.gameObject.SetActive(true);
            }
            cooling = CoolTime;
            Update(0);
            return hit;
        }

        internal void Update(float dt)
        {
            if (cooling <= 0f) return;
            cooling -= dt;
            if (cooling <= 0f) { Clear(); return; }
            float t = 1f-cooling/CoolTime;
            float lift = Mathf.Lerp(.25f,1f,Mathf.Sin(Mathf.Pow(t,.56f)*Mathf.PI));
            for (int i=0; i<count; ++i)
            {
                var vent = vents[i];
                for (int j=0; j<vent.jets.Length; ++j)
                {
                    float height = (j == 0 ? 2.2f : 1f+.21f*j) * (quiet ? .35f : 1f);
                    vent.jets[j].localScale = new Vector3(1f, height*lift, 1f);
                }
            }
        }

        internal void Clear()
        {
            cooling = 0;
            for (int i=0; i<count; ++i) vents[i].root.gameObject.SetActive(false);
            count = 0;
        }
    }
}
