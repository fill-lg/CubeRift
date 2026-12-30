using UnityEngine;
using UnityEngine.Rendering.Universal;
using static CubeRift.ArenaTemplateBuilder;

namespace CubeRift
{
    // All parts use room-owned materials. Only the two binding roots move with the doors.
    internal static class OvergrownCourt
    {
        private static Transform Block(Transform parent, string name, Vector3 at, Vector3 size,
            Material material, float roll = 0f)
        {
            var t = MakeCube(name, parent, at, size, material, false).transform;
            if (roll != 0f) t.localRotation = Quaternion.Euler(0, 0, roll);
            return t;
        }

        private static void Branch(Transform parent, Vector3 a, Vector3 b, float width, Material wood)
        {
            var span = b - a;
            var t = Block(parent, "Root", (a+b)*.5f,
                new Vector3(width, span.magnitude + width*.42f, width*.86f), wood);
            t.localRotation = Quaternion.FromToRotation(Vector3.up, span);
        }

        internal static void Arch(Transform room, Vector3 entrance, Material stone, Material dark,
            Material sandstone, Material bark, Material moss, Material leaf, Material gold)
        {
            var arch = RiftMarket.Joint(room, "OvergrownArch", entrance);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 P(float x, float y, float z) => new Vector3(x*s, y, z);
                // The gap in the crown frames the watchtower. Both broken halves lean in.
                float rise = s < 0 ? .13f : 0f;
                Block(arch,"Plinth",P(2.16f,.31f,0),new Vector3(1.05f,.62f,1.18f),dark);
                Block(arch,"Course",P(2.12f,2.77f,0),new Vector3(1,.26f,1.08f),sandstone);
                Block(arch,"Corbel",P(2.04f,3.16f,0),new Vector3(1.32f,.46f,1.27f),stone);
                Block(arch,"ArchHeel",P(1.95f,3.61f,0),new Vector3(1.55f,.61f,1.47f),sandstone,-s*9);
                Block(arch,"ArchSpan",P(1.21f,4.04f+rise,-.04f),new Vector3(1.43f,.74f,1.52f),stone,-s*17);
                Block(arch,"Fracture",P(.62f,4.25f+rise,.01f),new Vector3(.4f,.93f,1.67f),sandstone,-s*21);
                Block(arch,"BrokenCoping",P(1.53f,4.48f+rise,.04f),new Vector3(1.28f,.22f,1.57f),moss,-s*15);
                Block(arch,"LintelEdge",P(1.28f,3.37f,.55f),new Vector3(1.63f,.08f,.1f),gold);
                Branch(arch, P(3.84f,.12f,-.5f), P(2.56f,.76f,.36f),.51f,bark);
                Branch(arch, P(2.56f,.76f,.36f), P(2.07f,1.71f,.62f),.48f,bark);
                Branch(arch, P(2.07f,1.71f,.62f), P(2.66f,2.84f,.5f),.42f,bark);
                Branch(arch, P(2.66f,2.84f,.5f), P(2.27f,3.87f,.82f),.4f,bark);
                Branch(arch, P(2.27f,3.87f,.82f), P(.75f,4.6f+rise,.78f),.28f,bark);
                Branch(arch, P(2.34f,.13f,.64f), P(2.68f,1.6f,.68f),.23f,bark);
                Branch(arch, P(2.68f,1.6f,.68f), P(1.92f,2.32f,.58f),.2f,bark);
                Branch(arch, P(2.2f,3.71f,.9f), P(1.53f,3.86f,.91f),.14f,bark);
                for (int j=0; j<5; ++j)
                {
                    float x = 1.16f + .38f*j, y = 4.65f + rise - j*.16f;
                    Block(arch,"CrownMoss",P(x,y,.61f),new Vector3(.73f,.36f,j%2==0?.91f:.97f), j%2==0?moss:leaf);
                    if (j==0 || j==2) continue;
                    float drop = .47f + ((j+s+5)%4)*.28f;
                    Block(arch,"Creeper",P(x,y-drop*.5f,1.06f),new Vector3(.13f,drop,.15f),leaf);
                    Block(arch,"Leaf",P(x+.1f,y-drop+.16f,1),new Vector3(.29f,.19f,.17f),moss,s*18);
                }
            }

            // The same lozenge appears on the standard and the warrior's cloak.
            Block(arch,"Keystone",new Vector3(0,3.64f,.66f),new Vector3(.97f,.97f,.47f),sandstone,45);
            Block(arch,"KeySocket",new Vector3(0,3.64f,.91f),new Vector3(.75f,.75f,.08f),dark,45);
            Block(arch,"Key",new Vector3(0,3.64f,.97f),new Vector3(.4f,.4f,.06f),gold,45);

            // A short, non-walkable continuation behind the threshold hides the skybox seam.
            for (int i=0; i<12; i++)
            {
                Block(arch,"Bridge",new Vector3(0,-.17f+i*.095f,-2.62f-i*1.68f),
                    new Vector3(3.46f,.34f,1.7f),sandstone);
                for (int side=-1; side<=1; side+=2)
                    Block(arch,"Parapet",new Vector3(side*1.94f,.32f+i*.095f,-2.62f-i*1.68f),
                        new Vector3(.47f,.92f,1.68f),stone);
            }
        }

        internal static Transform[] Bindings(Transform root, Material bark, Material moss)
        {
            var roots = new Transform[2];
            for (int i=0; i<2; ++i)
            {
                int s = i==0 ? -1 : 1;
                var pivot = roots[i] = RiftMarket.Joint(root,"GateRoot",new Vector3(s*1.98f,1.34f,.47f));
                var elbow = new Vector3(-s*.89f, s*.24f,0);
                Branch(pivot, Vector3.up*s*.84f, elbow,.31f,bark);
                Branch(pivot, elbow, new Vector3(-s*2.08f,-s*.44f,0),.24f,bark);
                Branch(pivot, elbow, new Vector3(-s*1.4f,s*.65f,0),.13f,bark);
                Block(pivot,"Bud",elbow+Vector3.forward*.14f,new Vector3(.37f,.16f,.21f),moss,s*30);
            }
            return roots;
        }

        internal static void RingDetails(Transform room, ArenaLayout layout, Material bark, Material moss, Material trim)
        {
            foreach (var column in layout.Main)
            {
                var foot = column.Center;
                float s = Mathf.Sign(foot.x), t = Mathf.Sign(foot.z);
                var bend = foot+new Vector3(-s*.51f,.69f,-t*.4f);
                Branch(room,foot+new Vector3(-s*1.26f,.11f,-t*.29f),bend,.29f,bark);
                Branch(room,bend,foot+new Vector3(s*.32f,1.58f,-t*.37f),.23f,bark);
                Branch(room,foot+new Vector3(s*.32f,1.58f,-t*.37f),
                    foot+new Vector3(s*.41f,1.91f,t*.16f),.17f,bark);
                Block(room,"Moss",foot+new Vector3(-s*.53f,.43f,-t*.42f),new Vector3(.47f,.18f,.61f),moss);
            }

            // Attach the dressed stones to the actual inner ends, including in the boss court.
            foreach (var rail in layout.Rails)
            {
                float s = Mathf.Sign(rail.Center.x), t = Mathf.Sign(rail.Center.z);
                if (rail.Width > rail.Depth)
                {
                    var head = rail.Center + new Vector3(-s*(rail.Width*.5f-.28f),.54f,0);
                    Block(room,"EndStone",head,new Vector3(.43f,.56f,.75f),trim);
                    Block(room,"EndBand",head+Vector3.up*.19f,new Vector3(.48f,.11f,.76f),bark);
                }
                else
                {
                    var tail = rail.Center + new Vector3(0,.77f,-t*(rail.Depth*.5f-.26f));
                    Block(room,"SplitCap",tail,new Vector3(.75f,.19f,.36f),trim);
                    Block(room,"SplitCapChip",tail+new Vector3(.13f*s,.1f,.3f*t),new Vector3(.4f,.13f,.24f),moss);
                }
            }
        }

        // Project a single, stationary canopy through the sun onto stone, actors and foliage.
        // Project each texel back to the floor so that the sunlit lane ends at the gate.
        internal static Texture2D Canopy(Light sun)
        {
            const int size=128;
            const float span=36f;
            sun.GetUniversalAdditionalLightData().lightCookieSize = Vector2.one*span;
            var tex = new Texture2D(size,size,TextureFormat.R8,true,true)
                { name="Canopy", wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear };
            var pixels = new byte[size*size];
            Vector3 ray = sun.transform.forward;
            for (int y=0;y<size;y++)
            for (int x=0;x<size;x++)
            {
                var p = sun.transform.TransformPoint(new Vector3(((x+.5f)/size-.5f)*span, ((y+.5f)/size-.5f)*span,0));
                p -= ray*(p.y/ray.y);
                float lane = Mathf.Abs(p.x - (p.z+11.25f)*.104f);
                float noise = Mathf.PerlinNoise(p.x*.44f+100f,p.z*.39f+50f);
                float dapple = Mathf.Floor(Mathf.PerlinNoise(x*.24f,y*.24f)*4f)*.055f;
                float light = Mathf.SmoothStep(1f,0f,Mathf.InverseLerp(.7f,4.5f,lane+noise*2f-1f));
                pixels[y*size+x] = (byte)(255*Mathf.Clamp01(.17f+noise*.35f+dapple+.62f*light));
            }
            tex.SetPixelData(pixels,0);
            tex.Apply(true,true);
            return tex;
        }
    }
}
