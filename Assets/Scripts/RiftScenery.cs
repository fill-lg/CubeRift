using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CubeRift
{
    // One vertex-coloured mesh per room. It lives outside the walkable area and
    // uses its own seed so adding a tree cannot change the enemy or loot rolls.
    internal sealed partial class RiftScenery
    {
        private readonly System.Random random;
        private readonly List<Vector3> vertices = new List<Vector3>(16384);
        private readonly List<Color32> tints = new List<Color32>(16384);
        private readonly List<int> indices = new List<int>(24576);

        internal RiftScenery(int seed) => random = new System.Random(seed ^ 0x4C414E44);
        private float Rand(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());

        internal Mesh Build(Transform parent, string biome, Material material, int extra, ArenaTemplateKind kind)
        {
            bool grove = biome == "OVERWORLD";
            bool lava = biome == "NETHER";
            for (int side = -1; side <= 1; side += 2)
            {
                Standard(side, grove ? 0x107270 : lava ? 0x983044 : 0x643F99,
                    grove ? 0xFFD27C : lava ? 0xFFAF52 : 0xADE9FF, extra > 0 ? kind : (ArenaTemplateKind?)null);
                if (grove) Garden(side, extra);
                else if (lava) Caldera(side);
                else Observatory(side);
            }

            if (extra > 0) Landmarks(extra, grove, lava);
            if (grove) Watchtower();
            else if (!lava) InvertedIsland();
            var mesh = new Mesh { name = "RiftScenery_" + biome };
            if (vertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetColors(tints);
            mesh.SetTriangles(indices, 0);
            mesh.UploadMeshData(!VoxelGeometry.InspectSurfaces);
            var go = new GameObject("Perimeter");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return mesh;
        }

        // Boss and legacy rooms keep the original diamond on both pennants.
        private void Standard(int side, int cloth, int thread, ArenaTemplateKind? kind)
        {
            float x = side * 6.15f;
            Box(x, 3.46f, -12.02f, 2.15f, .12f, .17f, 0x594034);
            Box(x, 2.55f, -12.06f, 1.48f, 1.74f, .08f, cloth);
            for (int i = 0; i < 4; i++)
                Box(x, 1.605f - i*.15f, -12.06f, 1.48f-i*.32f, .15f, .08f, cloth);
            for (int s=-1; s<=1; s+=2)
            {
                Box(x+s*.98f, 3.46f, -12.02f, .18f,.18f,.2f,thread);
                Box(x+s*.64f,2.52f,-12f,.044f,1.66f,.035f,thread);
                if (kind.HasValue) continue;
                Box(x+s*.13f,2.72f,-11.99f,.42f,.075f,.048f+s*.008f,thread,0,-s*45);
                Box(x+s*.13f,2.45f,-11.99f,.42f,.075f,.08f+s*.008f,thread,0, s*45);
            }
            if (kind.HasValue)
            {
                Crest(x, thread, kind.Value);
                return;
            }
            Box(x,2.08f,-11.99f,.083f,.49f,.038f,thread);
            Box(x,2.59f,-11.99f,.13f,.13f,.04f,thread,0,45);
        }

        // One high lantern on the left when facing the exit, a lower pair on the
        // right. These and the rear parapet sit outside the inside faces of the walls.
        private void Landmarks(int extra, bool grove, bool lava)
        {
            int stone = grove ? 0x647074 : lava ? 0x654152 : 0x615B89;
            int dark  = grove ? 0x243945 : lava ? 0x28182A : 0x27233F;
            int roof  = grove ? 0x22776D : lava ? 0xA34132 : 0x7854AC;
            int trim  = grove ? 0xE2A755 : lava ? 0xEC7040 : 0xBAACF7;
            int glow  = grove ? 0xFFF2AB : lava ? 0xFFB338 : 0xADF7FF;
            float x = 13.72f + extra;
            for (int i = -1; i <= 1; i++)
            {
                bool single = i == 0;
                float px = single ? x : -x;
                float z = single ? -5.3f : 1.8f + i*1.85f;
                float height = single ? 2.38f : 2.22f;
                float scale = single ? 1f : .75f;
                Box(px, height*.5f, z, 1.5f*scale, height, 1.5f*scale, stone);
                Box(px, height-.16f, z, 1.74f*scale, .29f, 1.74f*scale, dark);
                Beacon(px, height, z, scale, stone, dark, roof, trim, glow);
            }

            // A low closed sunburst at the starting end. No door outline, no beacon
            // in the centre of the camera's return path, no new combat lights.
            Box(0, 1.41f, 13.36f, 10.1f, .65f, .93f, stone);
            Box(0, 1.33f, 12.82f, 10f, .28f, .19f, dark);
            Box(0, 1.33f, 12.69f, 9.91f, .067f, .1f, trim);
            Box(0, 1.82f, 13.31f, 10.35f, .19f, 1.12f, dark);
            Box(0, 1.91f, 13.18f, 3.48f, .72f, .98f, stone);
            Box(0, 2.37f, 13.17f, 3.76f, .21f, 1.17f, dark);
            Box(0, 1.21f, 12.73f, 2.52f, 2.4f, .21f, dark);
            Box(0, 1.61f, 12.59f, .375f, .375f, .06f, trim, 0, 45);
            for (int i = -3; i <= 3; i++)
            {
                float a = i * 27f;
                Box(.78f*Mathf.Sin(a*Mathf.Deg2Rad), 1.45f+.645f*Mathf.Cos(a*Mathf.Deg2Rad),
                    12.59f, .11f, i==0 ? .31f : .27f, .065f, trim, 0, -a);
            }
            Box(0, 1.24f, 12.59f, 2.08f, .085f, .06f, trim);
            for (int side = -1; side <= 1; side += 2)
            {
                float end = side*5f;
                Box(end, 1.06f, 13.25f, .97f, 2.12f, 1.32f, stone);
                Box(end, 2.18f, 13.25f, 1.23f, .22f, 1.42f, dark);
                Box(end, 2.4f, 13.25f, .81f, .25f, .97f, roof);
                Box(end, 2.56f, 13.25f, .55f, .08f, .67f, trim);
                for (int i = 0; i < 3; i++)
                {
                    float u = (2.43f+i*.72f)*side;
                    if (grove)
                    {
                        Box(u, 1.95f, 13.02f, .72f, .22f, .85f, i==1 ? 0x568F4F : 0x287454);
                        Box(u+.19f*side, 1.87f, 12.66f, .19f, i==1 ? .76f : .48f, .21f, 0x61A058, 85);
                    }
                    else
                    {
                        float h = i==1 ? .93f : .5f;
                        // Tile the cap in its own tilted frame. No roof face underneath the inlay.
                        float angle = (1-i)*side*13;
                        var offset = Quaternion.Euler(0,0,angle) * Vector3.right * .1475f;
                        for (int s = -1; s <= 1; s += 2)
                            Box(u+s*offset.x, 1.9f+h*.5f+s*offset.y, 13.32f, .175f, h, .54f, roof, 0, angle);
                        Box(u, 1.9f+h*.5f, 13.32f, .12f, h, .59f, trim, 0, angle);
                    }
                }
            }
        }

        // Stitched silhouettes follow the floor plan. Gold always marks the exit side.
        private void Crest(float x, int thread, ArenaTemplateKind kind)
        {
            // The shorter corner stitches sit above the long border.
            void Stitch(float dx, float dy, float width, float height)
                => Box(x+dx, 2.56f+dy, -11.99f, width, height,
                    Mathf.Max(width,height) < .3f ? .055f : .038f, thread);

            switch (kind)
            {
                case ArenaTemplateKind.RingCourt:
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Stitch(0, side*.45f, .61f, .17f);
                        Stitch(side*.45f, 0, .17f, .61f);
                        Stitch(.334f, side*.334f, .17f, .17f);
                        Stitch(-.334f, side*.334f, .17f, .17f);
                    }
                    Stitch(0, 0, .23f, .23f);
                    break;
                case ArenaTemplateKind.Crossroads:
                    Stitch(0, 0, .19f, 1.18f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Stitch(.32f*side, 0, .45f, .19f);
                        Stitch(.43f*side, .16f, .16f, .13f);
                        Stitch(.43f*side, -.16f, .16f, .13f);
                        Stitch(.16f, .46f*side, .13f, .16f);
                        Stitch(-.16f, .46f*side, .13f, .16f);
                    }
                    break;
                case ArenaTemplateKind.SplitGallery:
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Stitch(side*.4f, side*.13f, .18f, .9f);
                        Stitch(side*.135f, side*.49f, .35f, .18f);
                    }
                    Stitch(0, 0, .16f, .35f);
                    break;
                case ArenaTemplateKind.Citadel:
                    Stitch(0, .15f, 1.06f, .31f);
                    for (int i = -1; i <= 1; i++) Stitch(.415f*i, .417f, .23f, .224f);
                    for (int side = -1; side <= 1; side += 2) Stitch(side*.31f, -.26f, .29f, .51f);
                    break;
            }
        }

        private void Watchtower()
        {
            const float x=-1.85f, z=-34f;
            Box(x,2.1f,z,5.1f,10f,4.7f,0x405773);
            Box(x,6.52f,z,5.86f,.55f,5.35f,0x273953);
            Box(x,6.99f,z,5.62f,.42f,5.2f,0x9E9B7C);
            for (int s=-1;s<=1;s+=2)
            {
                Box(x+2.13f*s,3.54f,z+2.39f,.48f,6.1f,.5f,0x2B4258);
                Box(x+2.4f*s,7.94f,z,.72f,s>0 ? 1.88f : 2.45f,4.2f,0x51677C);
                Box(x+1.3f*s,7.67f,z+2.18f,.58f,1.32f,.58f,0x3D566F);
                Box(x+1.65f*s,7.21f,z+2.45f,1.92f,.33f,.54f,0x387454);
                Box(x+1.65f*s,6.7f,z+2.78f,.33f,1.31f,.29f,0x347457,70);
            }
            Box(x,5.54f,z+2.36f,.57f,1.33f,.16f,0xFFCA65);
            Box(x-.25f,7.61f,z+2.18f,.53f,1.17f,.52f,0x5C7380);
            Box(x-2.36f,9.43f,z,.11f,3.4f,.12f,0x524032);
            Box(x-3.1f,10.36f,z,1.51f,.72f,.09f,0xDA7839,210);
        }

        private void Garden(int side, int extra)
        {
            // Light crowns frame the opening, with cooler trees around the flanks.
            Tree(new Vector3(side*10.8f,.2f,-17.5f),1.04f,side<0);
            Tree(new Vector3(side*6.6f,.15f,-19.7f),.78f,side>0);
            Tree(new Vector3(side*(15.3f+extra),-.5f,-12f),1.25f,false);
            for (int i=0; i<5; i++)
                Tree(new Vector3(side*(extra+Rand(17.5f,21f)),-.45f,i*5.9f-7.8f),Rand(.72f,1.09f),i==2);
            for (int i=0; i<3; i++)
                Tree(new Vector3(side*(4+i*6),-1f,22f),Rand(.85f,1.26f),i==1);

            for (int i=0; i<9; i++)
            {
                float x = side*(3.25f+i*1.1f);
                if (Mathf.Abs(Mathf.Abs(x)-6.15f)<1.02f) continue;
                float y = Rand(3.55f,4.05f);
                Box(x,y,-12.63f,1.46f,.47f,1.22f+(i%2)*.08f,i%2==0?0x4A975A:0x317B57,45);
                for (int j=0; j<3; ++j)
                {
                    float length = Rand(.35f,1.64f);
                    Box(x+(j-1)*.33f,y-length*.5f,-12.03f,.20f,length,.16f,
                        j==1?0x63AD62:0x258464,75);
                }
            }

            for (int i=0; i<12; ++i)
            {
                float z = -11.6f+i*2.08f;
                Box(side*(12.89f+extra),2f,-z,1.17f,.23f,1.96f,i%2==1 ? 0x388359 : 0x4A925B);
                for (int j=0; j<4; ++j)
                {
                    float y = Rand(.18f,.54f);
                    Box(side*(12.28f+extra+j*.19f),2.1f+y*.5f,-z+Rand(-.8f,.8f),
                        .13f,y,.13f,j==0?0x94C65F:0x5EAD57,120,side*(j-2)*12);
                }
            }
        }

        private void Tree(Vector3 p, float scale, bool amber)
        {
            float height = Rand(4.0f,5.3f)*scale;
            Box(p.x,p.y-2.7f,p.z,5.2f,5.55f,4.9f,0x354F54);
            Box(p.x,p.y,p.z,5.3f,.41f,4.92f,0x4A8E58);
            Box(p.x,p.y+height*.5f,p.z,.78f*scale,height,.75f*scale,0x684639);
            Vector3 crown = p+Vector3.up*height;
            for (int s=-1; s<=1; s+=2)
            {
                Box(crown.x+s*.7f*scale,crown.y-1.11f*scale,p.z,.5f*scale,2.45f*scale,
                    (.54f+s*.033f)*scale,0x795544,0,-s*42);
                Leaves(crown.x+s*1.79f*scale,crown.y-.16f*scale,p.z+Rand(-.4f,.4f),
                    2.7f*scale,1.45f*scale,3.8f*scale,amber?0xC07638:0x23725C,104);
                Leaves(crown.x+s*2.08f*scale,crown.y+.55f*scale,p.z,
                    1.7f*scale,1.1f*scale,2.78f*scale,amber?0xEC9745:0x33905E,146);
            }
            for (int j=0; j<5; ++j)
            {
                float offset=(j-2)*.74f;
                float y=crown.y+(.58f-Mathf.Abs(offset)*.45f)*scale;
                Leaves(p.x+offset*scale,y,p.z+2.32f*scale,.82f*scale,.55f*scale,(.37f+(j%2)*.08f)*scale,
                    amber ? (j%2==0?0xF5A646:0xEF9246) : (j%2==0?0x399A61:0x30865C),105);
            }
            Leaves(p.x,crown.y+.52f*scale,p.z,3.86f*scale,2.16f*scale,4.64f*scale,amber?0xE98B39:0x28885D,103);
            Leaves(p.x-.28f,crown.y+1.85f*scale,p.z,3.08f*scale,.9f*scale,3.17f*scale,amber?0xFFBE57:0x55A857,177);
            Leaves(p.x+.27f,crown.y+2.42f*scale,p.z,1.96f*scale,.48f*scale,1.76f*scale,amber?0xFFCF72:0x82BC5B,222);
        }

        // Branch offsets and scales are rolled independently. Compare only intersecting
        // crowns, once while building the room. Keep the RNG sequence and branch centres.
        private readonly List<Bounds> canopy = new List<Bounds>();
        private void Leaves(float x,float y,float z,float w,float h,float depth,int rgb,byte wind)
        {
            var volume = new Bounds(new Vector3(x,y,z),new Vector3(w,h,depth));
            for (int attempt=0; attempt<4; ++attempt)
            {
                var min = volume.min;
                var max = volume.max;
                var grow = Vector3.zero;
                foreach (var other in canopy)
                {
                    if (!other.Intersects(volume)) continue;
                    var lo = other.min - min;
                    var hi = other.max - max;
                    for (int axis=0; axis<3; ++axis)
                        if (Mathf.Abs(lo[axis])<.004f || Mathf.Abs(hi[axis])<.004f)
                            grow[axis] = .02f;
                }
                if (grow == Vector3.zero) break;
                volume.Expand(grow);
            }
            canopy.Add(volume);
            var size = volume.size;
            Box(x,y,z,size.x,size.y,size.z,rgb,wind);
        }

        private void Caldera(int side)
        {
            for (int i=0; i<10; i++)
            {
                float angle = (16+i*16.8f)*Mathf.Deg2Rad;
                float r = Rand(22f,27f);
                Vector3 p = new Vector3(side*Mathf.Sin(angle)*r,0,-Mathf.Cos(angle)*r);
                float h = Rand(4.5f,10f);
                for (int n=-1; n<=1; ++n)
                {
                    float top = h - Mathf.Abs(n)*Rand(1f,3.8f);
                    Box(p.x+n*1.58f,top*.5f-3,p.z,1.64f,top+6f,n==0 ? 3.14f : 3.2f,n==0 ? 0x502C3C : 0x392136);
                    Box(p.x+n*1.58f,top-.12f,p.z,1.73f,.32f,n==0 ? 3.31f : 3.25f,0x854044);
                }
                // Vertical incandescent seams stand out from horizontal combat warnings.
                Vector3 front = p + Vector3.forward*(p.z<0?1.64f:-1.64f);
                Box(front.x,h*.5f-1,front.z,.56f,h+1.9f,.09f,0xFB5F28);
                Box(front.x+.04f,h*.51f-1,front.z,.19f,h+1.5f,.14f,0xFFB343);
                Box(p.x-side*.85f,h*.44f,p.z,.22f,h*.76f,3.34f,0xDD412A);
            }
            for (int i=0; i<9; ++i)
            {
                float h = Rand(.32f,1.46f);
                float x = side*(4.04f+i*1.16f);
                Box(x,3.32f+h*.5f,-12.97f,.88f,h,1.2f,0x472537,0,-side*16);
                Box(x,3.32f+h,-12.97f,.92f,.11f,1.21f,0xFD7138,0,-side*16);
            }
        }

        private void InvertedIsland()
        {
            // The rock grows wider towards its lower lip. Towers point down into the haze.
            const float x = 8.15f, y = 6.68f, z = -21.4f;
            Box(x,y,z,8.35f,1.14f,5.6f,0x423960);
            Box(x,y+1,z,6.45f,1.57f,4.1f,0x342E51);
            Box(x-.25f,y+2.35f,z,3.8f,1.56f,3.1f,0x2B2848);
            Box(x,y-.67f,z,8.52f,.28f,5.65f,0x8B83C7);
            for (int j=-2;j<=2;j++)
            {
                float h = j==0 ? 3.05f : Mathf.Abs(j)==1 ? 1.6f : .89f;
                float px = x+j*1.58f;
                Box(px,y-.74f-h*.5f,z+.66f,1.07f,h,1.79f,0x6E6097);
                Box(px,y-.74f-h,z+.66f,1.28f,.28f,1.83f,0xA7A2D8);
                Box(px,y-.89f-h,z+.66f,.38f,.51f,1.81f,0xACEEFF);
            }
        }

        private void Observatory(int side)
        {
            for (int i=0; i<7; ++i)
            {
                float angle=(21+i*24f)*Mathf.Deg2Rad;
                float r=Rand(23f,30f);
                Vector3 p=new Vector3(side*Mathf.Sin(angle)*r,Rand(.5f,4f),-Mathf.Cos(angle)*r);
                Box(p.x,p.y-.6f,p.z,5.1f,1.33f,4.6f,0x52436E);
                Box(p.x,p.y-2.2f,p.z,3.5f,2.1f,3.1f,0x352D58);
                Box(p.x,p.y-3.8f,p.z,1.58f,1.32f,1.45f,0x232441);
                for (int j=-1; j<=1; j++)
                {
                    float h=Rand(4.8f,6.45f)*(j==0 ? 1f : .53f);
                    float x=p.x+j*1.54f;
                    Box(x,p.y+h*.47f,p.z,.95f,h,1.08f,j==0?0x9971D4:0x7455AE,0,-j*12);
                    Box(x,p.y+h*.47f,p.z,.18f,h*.9f,1.11f,0xE2B8F4,0,-j*12);
                }
            }
            if (side > 0) return; // Leave the inverted silhouette clear.
            // Broken astronomical rings frame the exit without marking a walkable path.
            for (int i=0; i<36; i++)
            {
                if ((i+side)%9 < 2) continue;
                float a=i*10f*Mathf.Deg2Rad;
                float x=side*9f+Mathf.Sin(a)*4.3f;
                float y=5.5f+Mathf.Cos(a)*4.3f;
                Box(x,y,-22f,.72f,.24f,.31f,i%6==0 ? 0xADEFFF:0xC29AF0,0,-i*10);
            }
        }

        // Axis-aligned faces with per-face light, authored in sRGB. Each block
        // adds 24 vertices without creating a GameObject, collider, or material.
        private void Box(float x,float y,float z,float w,float h,float depth,int rgb,byte wind=0,float roll=0)
        {
            Vector3 center=new Vector3(x,y,z);
            var rotation=Quaternion.Euler(0,0,roll);
            Vector3 right=rotation*Vector3.right*(w*.5f);
            Vector3 up=rotation*Vector3.up*(h*.5f);
            Vector3 front=Vector3.forward*(depth*.5f);
            Face(center+front,right,up,rgb,1f,wind);
            Face(center-front,-right,up,rgb,.78f,wind);
            Face(center+up,front,right,rgb,1.16f,wind);
            Face(center-up,-front,right,rgb,.54f,wind);
            Face(center+right,up,front,rgb,.89f,wind);
            Face(center-right,-up,front,rgb,.72f,wind);
        }

        private void Face(Vector3 c,Vector3 u,Vector3 v,int rgb,float light,byte wind)
        {
            var col=new Color32((byte)Mathf.Min(255,(rgb>>16)*light),
                (byte)Mathf.Min(255,((rgb>>8)&255)*light),(byte)Mathf.Min(255,(rgb&255)*light),wind);
            int k=vertices.Count;
            vertices.Add(c-u-v); vertices.Add(c+u-v); vertices.Add(c+u+v); vertices.Add(c-u+v);
            for (int i=0; i<4; ++i) tints.Add(col);
            indices.Add(k); indices.Add(k+1); indices.Add(k+2);
            indices.Add(k); indices.Add(k+2); indices.Add(k+3);
        }
    }
}
