using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CubeRift
{
    // One vertex-coloured mesh per room. It lives outside the walkable area and
    // uses its own seed so adding a tree cannot change the enemy or loot rolls.
    internal sealed class RiftScenery
    {
        private readonly System.Random random;
        private readonly List<Vector3> vertices = new List<Vector3>(16384);
        private readonly List<Color32> tints = new List<Color32>(16384);
        private readonly List<int> indices = new List<int>(24576);

        internal RiftScenery(int seed) => random = new System.Random(seed ^ 0x4C414E44);
        private float Rand(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());

        internal Mesh Build(Transform parent, string biome, Material material)
        {
            bool grove = biome == "OVERWORLD";
            bool lava = biome == "NETHER";
            for (int side = -1; side <= 1; side += 2)
            {
                Standard(side, grove ? 0x107270 : lava ? 0x983044 : 0x643F99,
                    grove ? 0xFFD27C : lava ? 0xFFAF52 : 0xADE9FF);
                if (grove) Garden(side);
                else if (lava) Caldera(side);
                else Observatory(side);
            }

            var mesh = new Mesh { name = "RiftScenery_" + biome };
            if (vertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetColors(tints);
            mesh.SetTriangles(indices, 0);
            mesh.UploadMeshData(true);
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

        // A stepped cloth pennant on each side of the gate. The crest repeats
        // the diamond on the warrior's cloak and stays clear of the doorway.
        private void Standard(int side, int cloth, int thread)
        {
            float x = side * 6.15f;
            Box(x, 3.46f, -12.02f, 2.15f, .12f, .14f, 0x594034);
            Box(x, 2.55f, -12.06f, 1.48f, 1.74f, .08f, cloth);
            for (int i = 0; i < 4; i++)
                Box(x, 1.61f - i*.15f, -12.06f, 1.48f-i*.32f, .16f, .08f, cloth);
            for (int s=-1; s<=1; s+=2)
            {
                Box(x+s*.98f, 3.46f, -12.02f, .18f,.18f,.2f,thread);
                Box(x+s*.64f,2.52f,-12f,.044f,1.66f,.035f,thread);
                Box(x+s*.13f,2.72f,-11.99f,.42f,.075f,.038f,thread,0,-s*45);
                Box(x+s*.13f,2.45f,-11.99f,.42f,.075f,.038f,thread,0, s*45);
            }
            Box(x,2.08f,-11.99f,.083f,.49f,.038f,thread);
            Box(x,2.59f,-11.99f,.13f,.13f,.04f,thread,0,45);
        }

        private void Garden(int side)
        {
            // Light crowns frame the opening, with cooler trees around the flanks.
            Tree(new Vector3(side*10.8f,.2f,-17.5f),1.04f,side<0);
            Tree(new Vector3(side*6.6f,.15f,-19.7f),.78f,side>0);
            Tree(new Vector3(side*15.3f,-.5f,-12f),1.25f,false);
            for (int i=0; i<5; i++)
                Tree(new Vector3(side*Rand(17.5f,21f),-.45f,i*5.9f-7.8f),Rand(.72f,1.09f),i==2);
            for (int i=0; i<3; i++)
                Tree(new Vector3(side*(4+i*6),-1f,22f),Rand(.85f,1.26f),i==1);

            for (int i=0; i<9; i++)
            {
                float x = side*(3.25f+i*1.1f);
                if (Mathf.Abs(Mathf.Abs(x)-6.15f)<1.02f) continue;
                float y = Rand(3.55f,4.05f);
                Box(x,y,-12.63f,1.46f,.47f,1.22f,i%2==0?0x4A975A:0x317B57,45);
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
                Box(side*12.89f,2f,-z,1.17f,.23f,1.96f,i%2==1 ? 0x388359 : 0x4A925B);
                for (int j=0; j<4; ++j)
                {
                    float y = Rand(.18f,.54f);
                    Box(side*(12.28f+j*.19f),2.1f+y*.5f,-z+Rand(-.8f,.8f),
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
                    .54f*scale,0x795544,0,-s*42);
                Box(crown.x+s*1.79f*scale,crown.y-.16f*scale,p.z+Rand(-.4f,.4f),
                    2.7f*scale,1.45f*scale,3.8f*scale,amber?0xC07638:0x23725C,104);
                Box(crown.x+s*2.08f*scale,crown.y+.55f*scale,p.z,
                    1.7f*scale,1.1f*scale,2.78f*scale,amber?0xEC9745:0x33905E,146);
            }
            for (int j=0; j<5; ++j)
            {
                float offset=(j-2)*.74f;
                float y=crown.y+(.58f-Mathf.Abs(offset)*.45f)*scale;
                Box(p.x+offset*scale,y,p.z+2.32f*scale,.82f*scale,.55f*scale,.37f*scale,
                    amber ? (j%2==0?0xF5A646:0xEF9246) : (j%2==0?0x399A61:0x30865C),105);
            }
            Box(p.x,crown.y+.52f*scale,p.z,3.86f*scale,2.16f*scale,4.64f*scale,amber?0xE98B39:0x28885D,103);
            Box(p.x-.28f,crown.y+1.85f*scale,p.z,3.08f*scale,.9f*scale,3.17f*scale,amber?0xFFBE57:0x55A857,177);
            Box(p.x+.27f,crown.y+2.42f*scale,p.z,1.96f*scale,.48f*scale,1.76f*scale,amber?0xFFCF72:0x82BC5B,222);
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
                    Box(p.x+n*1.58f,top*.5f-3,p.z,1.64f,top+6f,3.2f,n==0 ? 0x502C3C : 0x392136);
                    Box(p.x+n*1.58f,top-.12f,p.z,1.73f,.32f,3.25f,0x854044);
                }
                // Vertical incandescent seams stand out from horizontal combat warnings.
                Vector3 front = p + Vector3.forward*(p.z<0?1.64f:-1.64f);
                Box(front.x,h*.5f-1,front.z,.56f,h+1.9f,.09f,0xFB5F28);
                Box(front.x+.04f,h*.51f-1,front.z,.19f,h+1.5f,.14f,0xFFB343);
                Box(p.x-side*.85f,h*.44f,p.z,.18f,h*.76f,3.34f,0xDD412A);
            }
            for (int i=0; i<9; ++i)
            {
                float h = Rand(.32f,1.46f);
                float x = side*(4.04f+i*1.16f);
                Box(x,3.32f+h*.5f,-12.97f,.88f,h,1.2f,0x472537,0,-side*16);
                Box(x,3.32f+h,-12.97f,.92f,.11f,1.21f,0xFD7138,0,-side*16);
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
