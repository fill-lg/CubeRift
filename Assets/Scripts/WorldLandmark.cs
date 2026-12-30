using UnityEngine;
using static CubeRift.RiftMarket;

namespace CubeRift
{
    // Only the moving pieces live below this transform. Fixed masonry stays in the room batch.
    internal sealed class WorldLandmark : MonoBehaviour
    {
        private Transform hammer;
        private int visibleLeaves;
        private Transform[] weights, sectors, leaves;
        private float clock, opening;
        private bool open;
        private Vector3 centre;
        private readonly Vector3[] displacement = new Vector3[3];

        internal void Open() => open = true;

        internal static WorldLandmark Build(Transform room, string biome, Vector3 doorway,
            Material stone, Material dark, Material trim, Material accent, bool boss, int extra)
        {
            var motion = Joint(room, "MovingLandmark", Vector3.zero).gameObject.AddComponent<WorldLandmark>();
            var fixedParts = Joint(room, "Threshold", doorway);
            if (biome == "NETHER")
                motion.Foundry(fixedParts, doorway, stone, dark, trim, accent, boss);
            else if (biome == "END")
                motion.Orbit(fixedParts, doorway, stone, dark, trim, accent, boss, extra);
            else
                motion.Grove(trim);
            return motion;
        }

        private void Grove(Material leavesMaterial)
        {
            leaves = new Transform[8];
            for (int i = 0; i < leaves.Length; i++)
            {
                leaves[i] = Part(transform, "Leaf", Vector3.zero, new Vector3(.15f,.045f,.22f), leavesMaterial);
                leaves[i].GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            GameSettings.Changed += ApplyDetail;
            ApplyDetail();
        }

        private void ApplyDetail()
        {
            var preset = GameSettings.Current.GraphicsQuality;
            visibleLeaves = preset == GraphicsPreset.Performance ? 1 : preset == GraphicsPreset.Quality ? leaves.Length : 5;
            for (int i=0; i<leaves.Length; ++i) leaves[i].gameObject.SetActive(i < visibleLeaves);
        }

        private void OnDestroy() => GameSettings.Changed -= ApplyDetail;

        private void Foundry(Transform wall, Vector3 gate, Material stone, Material iron,
            Material copper, Material fire, bool boss)
        {
            // Nothing behind the wall has collision or participates in navigation.
            Part(wall, "Bridge", new Vector3(0,-.16f,-4.8f), new Vector3(3.54f,.28f,10f), iron);
            for (int n = 0; n < 14; n++)
                Part(wall, "Tread", new Vector3(0,.01f,-.5f-n*.66f), new Vector3(3.46f,.07f,.54f), stone);
            Part(wall, "Firebox", new Vector3(0,4.23f,-.14f), new Vector3(7.36f,1.48f,1.82f), iron);
            Part(wall, "Mantel", new Vector3(0,4.99f,-.1f), new Vector3(7.56f,.2f,2), copper);
            Part(wall, "Coals", new Vector3(0,4.17f,.8f), new Vector3(5.2f,.53f,.12f), fire);
            for (int i = -4; i <= 4; i++)
                Part(wall, "Grille", new Vector3(i*.59f,4.17f,.9f), new Vector3(.26f,.74f,.21f), iron);
            weights = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                float arm = side * 2.95f;
                Part(wall, "Chimney", new Vector3(side*2.15f,5.27f,-.38f), new Vector3(1.13f,1.38f,1.35f), stone);
                Part(wall, "Flue", new Vector3(side*2.15f,5.98f,-.38f), new Vector3(1.34f,.23f,1.57f), iron);
                Part(wall, "FlueHeat", new Vector3(side*2.15f,5.73f,-.38f), new Vector3(1.17f,.1f,1.4f), fire);
                Part(wall, "Track", new Vector3(arm,1.97f,-.34f), new Vector3(1.5f,4,1.45f), iron);
                Part(wall, "Rail", new Vector3(side*3.59f,2,.48f), new Vector3(.22f,4.05f,.24f), copper);
                if (!boss)
                {
                    Part(wall, "Doorway", new Vector3(side*2.08f,1.65f,.47f), new Vector3(.76f,3.35f,.48f), iron);
                    Part(wall, "Lip", new Vector3(side*1.78f,1.5f,.73f), new Vector3(.12f,2.88f,.09f), fire);
                }
                Part(wall, "ChainHook", new Vector3(arm,4.07f,.94f), new Vector3(.69f,.7f,.4f), copper);
                Part(wall, "Axle", new Vector3(arm,4.09f,1.16f), new Vector3(.35f,.36f,.25f), iron);
                for (int link=0; link<11; link++)
                {
                    bool flat = (link & 1) == 0;
                    Part(wall,"ChainLink",new Vector3(arm,3.65f-link*.284f,.86f),
                        new Vector3(flat ? .31f : .13f,.29f,flat ? .13f : .29f), flat ? copper : stone);
                }
                var weight = weights[i] = Joint(transform, "Counterweight", gate + new Vector3(arm,2.89f,.88f));
                Part(weight, "Mass", Vector3.zero, new Vector3(1.04f,1.37f,.92f), stone);
                foreach (float y in new[] { -.53f,.53f })
                    Part(weight, "Clamp", Vector3.up*y, new Vector3(1.13f,.18f,1.03f), copper);
                Part(weight, "Inset", Vector3.forward*.49f, new Vector3(.7f,.61f,.09f), iron);
                Part(weight, "Slot", Vector3.forward*.55f, new Vector3(.16f,.42f,.06f), fire);
            }

            var pivot = new Vector3(-12.4f,5.2f,-20.4f);
            hammer = Joint(transform,"DropHammer",pivot);
            Part(wall,"Press",pivot-gate-Vector3.up*3f,new Vector3(1.48f,7.3f,1.65f),iron);
            Part(wall,"Anvil",pivot-gate+new Vector3(5.6f,-2.14f,0),new Vector3(4.1f,.57f,2.6f),stone);
            Part(wall,"Ingot",pivot-gate+new Vector3(5.6f,-1.77f,0),new Vector3(2.4f,.22f,2.23f),fire);
            Part(hammer,"Arm",new Vector3(3.1f,0,0),new Vector3(7.24f,.74f,.9f),copper);
            Part(hammer,"Hub",Vector3.zero,new Vector3(1.34f,1.42f,1.9f),iron);
            Part(hammer,"Head",new Vector3(5.6f,0,0),new Vector3(2.4f,2.8f,2.5f),iron);
            Part(hammer,"Shoe",new Vector3(5.6f,-1.47f,0),new Vector3(2.86f,.36f,2.75f),copper);
            Part(hammer,"Seam",new Vector3(5.6f,-1.12f,0),new Vector3(2.44f,.13f,2.55f),fire);
        }

        private void Orbit(Transform wall, Vector3 gate, Material stone, Material dark,
            Material chalk, Material frost, bool boss, int extra)
        {
            centre = gate + new Vector3(0,2.52f,.87f);
            sectors = new Transform[3];
            const float radius = 2.67f;
            for (int i=0;i<3;i++)
            {
                var sector = sectors[i] = Joint(transform, "OrbitFragment", centre);
                float mid = 120f*i;
                displacement[i] = Quaternion.Euler(0,0,-mid) * Vector3.up * (i==0 ? .73f : .89f);
                for (int j=0;j<8;j++)
                {
                    float angle = mid+(j-3.5f)*15f;
                    var basis = Quaternion.Euler(0,0,-angle);
                    Vector3 radial = basis*Vector3.up;
                    Part(sector, "Arc", radial*radius, new Vector3(.69f,.64f,.62f),
                        j%3==0 ? stone : chalk).localRotation = basis;
                    Part(sector,"Channel",radial*(radius-.25f)+Vector3.forward*.32f,
                        new Vector3(.64f,.095f,.07f),frost).localRotation = basis;
                }
                var jewel = Joint(sector,"Key",Quaternion.Euler(0,0,-mid)*Vector3.up*radius);
                jewel.localRotation = Quaternion.Euler(0,0,45-mid);
                Part(jewel,"Frame",Vector3.forward*.18f,new Vector3(.88f,.88f,.77f),dark);
                Part(jewel,"Rune",Vector3.forward*.62f,new Vector3(.52f,.52f,.15f),frost);
                Part(jewel,"Eye",Vector3.forward*.73f,new Vector3(.26f,.26f,.1f),stone);
            }
            if (!boss)
            {
                for (int i=0; i<10; i++)
                    Part(wall,"Causeway",new Vector3(0,-.1f,-i*1.23f),new Vector3(3.21f,.22f,1.08f),stone);
            }
            for (int s=-1; s<=1; s+=2)
            {
                Part(wall,"Cavity",new Vector3(s*2.15f,1.5f,-.3f),new Vector3(.83f,3.2f,.74f),dark);
                Part(wall,"VoidLine",new Vector3(s*2.32f,1.34f,.09f),new Vector3(.09f,2.54f,.07f),frost);
                Part(wall,"Underlight",new Vector3(s*(12.44f+extra),.13f,11.25f),new Vector3(.12f,.1f,23.8f),frost);
            }
            AlignRing(0);
        }

        private void AlignRing(float t)
        {
            for (int i=0;i<sectors.Length;i++)
            {
                float hover = .072f*Mathf.Sin(clock*1.38f + i*2.0944f);
                sectors[i].localPosition = centre + (displacement[i]+Vector3.up*hover)*(1-t);
                sectors[i].localRotation = Quaternion.Euler(0,0,(i-1)*7f*(1-t));
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            clock += dt;
            if (open && opening < 1f) opening = Mathf.Min(1,opening + Time.unscaledDeltaTime*.82f);
            float progress = Mathf.SmoothStep(0f,1f,opening);
            if (weights != null)
            {
                foreach (var weight in weights)
                {
                    Vector3 p = weight.localPosition;
                    p.y = Mathf.Lerp(2.89f,.81f,progress);
                    weight.localPosition = p;
                }
                float cycle = Mathf.Repeat(clock*.205f,1f);
                float lift = cycle < .7f ? Mathf.SmoothStep(0,1,cycle/.7f)
                    : 1f - Mathf.Pow(Mathf.Clamp01((cycle-.7f)/.22f),2f);
                hammer.localRotation = Quaternion.Euler(0,0,lift*28f);
            }
            else if (sectors != null) AlignRing(progress);
            else if (leaves != null)
            {
                for (int i=0;i<visibleLeaves;i++)
                {
                    float phase = clock+i*9.3f;
                    float t = Mathf.Repeat(phase*.113f,1f);
                    var p = new Vector3((i%2==0?1:-1)*(10.85f+.65f*Mathf.Sin(phase*1.2f)),
                        4.6f - 4.9f*t, -9.4f+3.4f*i+1.6f*t);
                    leaves[i].localPosition = p;
                    leaves[i].localRotation = Quaternion.Euler(phase*43,phase*89,12);
                }
            }
        }
    }
}
