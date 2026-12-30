using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CubeRift
{
    // One dynamic, vertex-coloured mesh per unstable room. No particle objects,
    // physics bodies, light sources or calls to either of the game's random streams.
    internal sealed partial class RiftShardMesh
    {
        private const int Obsidian = 0x321944, Slate = 0x6439A2, Glass = 0xB34CF2, Tip = 0xFE9BFF;
        private const int Core = 0xFFEAB6, Amber = 0xFFB338, Rose = 0xFF7194;
        private readonly List<Vector3> pos = new List<Vector3>(12288);
        private readonly List<int> indices = new List<int>(18432);
        private readonly List<Color> colors = new List<Color>(16384);
        private readonly Mesh mesh;
        private readonly MeshRenderer renderer;
        private bool quiet;

        internal RiftShardMesh(Transform parent, Material material, Mesh target)
        {
            var obj = RiftMarket.Joint(parent,"Shards",Vector3.zero).gameObject;
            mesh = target;
            mesh.MarkDynamic();
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
        }

        internal void Begin()
        {
            pos.Clear();
            indices.Clear();
            colors.Clear();
            quiet = GameSettings.Current.ReducedFlashes;
        }

        internal void Submit()
        {
            renderer.enabled = pos.Count > 0;
            if (pos.Count == 0) return;
            mesh.Clear();
            mesh.SetVertices(pos);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices,0,false);
            mesh.bounds = new Bounds(Vector3.up, new Vector3(40,12,32));
        }

        private void Box(Vector3 center, Vector3 size, Quaternion pose, int color)
        {
            if (size.y < .003f || size.x < .003f || size.z < .003f) return;
            var x = pose*Vector3.right*(.5f*size.x);
            var y = pose*Vector3.up*(.5f*size.y);
            var z = pose*Vector3.forward*(.5f*size.z);
            Face(center+x,y,z,color,.86f);
            Face(center-x,-y,z,color,.68f);
            Face(center+y,z,x,color,1.18f);
            Face(center-y,-z,x,color,.48f);
            Face(center+z,x,y,color,1f);
            Face(center-z,-x,y,color,.78f);
        }

        private void Face(Vector3 c,Vector3 u,Vector3 v,int rgb,float light)
        {
            int k = pos.Count;
            pos.Add(c-u-v); pos.Add(c+u-v); pos.Add(c+u+v); pos.Add(c-u+v);
            // Alpha is the wind weight of the reused perimeter shader.
            if (!quiet && (rgb == Core || rgb == Tip)) light *= 1.18f;
            float intensity = light/255f;
            var tint = new Color((rgb>>16)*intensity, ((rgb>>8)&255)*intensity, (rgb&255)*intensity, 0);
            for (int i=0;i<4;i++) colors.Add(tint);
            indices.Add(k); indices.Add(k+1); indices.Add(k+2);
            indices.Add(k); indices.Add(k+2); indices.Add(k+3);
        }

        private static Vector3 Radial(float degrees) => Quaternion.Euler(0,degrees,0)*Vector3.forward;
        private static float Ease(float t) => t*t*(3-2*t);

        // A contracting square of suspended, point-down crystals. Gold is the
        // time cue. The stationary violet frame remains the actual damage boundary.
        internal void Charge(Vector3 at, float t, bool mark, bool cross)
        {
            float rise = Ease(Mathf.Min(1,t*3));
            float drop = Ease(Mathf.InverseLerp(.80f,1,t));
            float height = (.39f + .83f*rise)*(1f-drop);
            int count = mark || cross ? 4 : 2;
            for (int i=0;i<count;i++)
            {
                float angle = 45 + i*360/count;
                var dir = Radial(angle);
                var p = at + dir*(2.03f-.36f*t);
                float size = (.38f+.25f*t)*(.32f+.68f*rise);
                float lean = 22f*(1-t);
                var pose = Quaternion.Euler(180f-lean,angle+180,0);
                Splinter(p+Vector3.up*(height+size*.7f),pose,size*.91f,size);
                // Discrete steps travel upwards, then fall with the head.
                for (int k=0;k<(quiet ? 1 : 3);k++)
                {
                    float age = Mathf.Repeat(t*1.6f+k/3f+i*.21f,1f);
                    var v = at + dir*(1.71f+.43f*age) + Vector3.up*(.16f+height*age);
                    Box(v,Vector3.one*(.036f+.056f*Mathf.Sin(age*Mathf.PI)),
                        Quaternion.Euler(45,angle,age*180),k==0 ? Core : Tip);
                }
            }
        }

        // A dark split with a narrow hot centre physically connects the jets to
        // the floor. Low, nested layers stay below enemy swing indicators.
        private void Crack(Vector3 start, Vector3 end, float amount)
        {
            if (amount < .02f) return;
            Vector3 delta = end-start;
            var p = (start+end)*.5f;
            Quaternion facing = Quaternion.LookRotation(delta);
            float length = delta.magnitude;
            Box(p+Vector3.up*.030f,new Vector3(.34f*amount,.012f,length+.12f),facing,Obsidian);
            Box(p+Vector3.up*.046f,new Vector3(.21f*amount,.009f,length+.085f),facing,Glass);
            Box(p+Vector3.up*.060f,new Vector3(.077f*amount,.008f,length+.041f),facing,Core);
        }

        // Stagger the peaks away from the contact, never the damage. At impact a
        // thin seam opens along the full strip. Stones drop back below floor level.
        internal void Teeth(Vector3 at, bool along, int length, float focus, float t, bool skipCenter)
        {
            var axis = along ? Vector3.forward : Vector3.right;
            var side = along ? Vector3.right : Vector3.forward;
            int n = (length-1)/2;
            for (int i=-n;i<=n;i++)
            {
                float distance = Mathf.Abs(i-focus);
                if (skipCenter && distance < .68f) continue;
                float delay = .22f*Mathf.Min(1,distance/11f);
                float age = Mathf.Clamp01((t-delay)/.78f);
                float seam = (1-Ease(Mathf.InverseLerp(.36f,.97f,age)))*(quiet ? .68f : 1f);
                float sign = i%2 == 0 ? 1f : -1f;
                Vector3 p = at + axis*i + side*(sign*.26f);
                Crack(p,at + axis*(i+.5f),seam);
                Crack(p,at + axis*(i-.5f),seam);
                float power = Ease(Mathf.Clamp01(age*4.8f))*(1f-Ease(Mathf.InverseLerp(.32f,1f,age)));
                if (power < .01f) continue;
                int seed = i+n+(along ? 0 : 13);
                float s = sign;
                float peak = (.8f+.17f*((seed*7)%4))*(quiet ? .68f : 1f);
                var origin = at+axis*i+side*(s*.26f);
                var tilt = Quaternion.Euler(s*(along ? 11 : 21),seed*47f,s*(along ? 24 : 9));
                Splinter(origin-Vector3.up*.07f,tilt,.82f*power,peak*power);
                var companion = origin-side*(s*1.04f)+axis*.2f;
                Box(companion+Vector3.up*(.17f*power-.03f),new Vector3(.35f,.48f,.43f)*power,
                    Quaternion.Euler(19,seed*29,-27),seed%3==0 ? Glass : Obsidian);
                if (!quiet && seed%3==0) Chip(companion,seed,age,.67f);
            }
        }

        internal void Burst(Vector3 at, float t, bool cross)
        {
            float power = Ease(Mathf.Min(1,t*6f))*(1f-Ease(Mathf.InverseLerp(.25f,.9f,t)));
            float split = Ease(Mathf.InverseLerp(.10f,.45f,t));
            float height = (cross ? 1.34f : 1f)*(quiet ? .68f : 1f);
            for (int i=0;i<8;i++)
            {
                float a = i*45f;
                Vector3 p = at+Radial(a)*(.65f+.41f*split);
                if (!cross || i%2==1)
                {
                    float seam = 1-Ease(Mathf.InverseLerp(.36f,1,t));
                    var elbow = at + Radial(a+12f)*.64f;
                    Crack(at,elbow,seam);
                    Crack(elbow,at+Radial(a)*(1.26f+.17f*split),seam*.85f);
                }
                if (i%2==1 || !cross)
                    Splinter(p-Vector3.up*.085f,Quaternion.Euler(12+28*split,a,0),
                        .95f*power,height*power*(i%2==0 ? .7f : 1.28f));
                if (!quiet && t<.58f)
                {
                    float reach = .55f + Mathf.Sqrt(t)*1.48f;
                    Box(at+Radial(a)*reach+Vector3.up*.14f,new Vector3(.18f*(1-t),.045f,.84f*(1-t/.58f)),
                        Quaternion.Euler(0,a,0),i%2==0 ? Amber : Core);
                }
            }
            if (cross)
            {
                for (int i=0;i<4;i++)
                {
                    float angle = 45+i*90f;
                    Vector3 p = at+Vector3.up*(.15f+power*.78f)+Radial(angle)*(.15f+split*.87f);
                    Box(p,Vector3.one*(power*.37f),Quaternion.Euler(45,angle,45+split*100),i%2==0 ? Tip : Core);
                }
            }
            for (int i=0;i<(quiet ? 6 : cross ? 12 : 18);i++)
                Chip(at+Radial(i*137f)*.35f,i,t,height);
        }

        // Parabolic flight and tumble at deterministic launch angles.
        private void Chip(Vector3 origin, int id, float t, float height)
        {
            float age = t*(1f+.09f*(id%5));
            if (age >= 1f) return;
            Vector3 p = origin + Radial(id*137f)*((1f+(id%7)*.21f)*age);
            p.y += .14f+4f*age*(1-age)*height*(.45f+.24f*(id%6));
            float size = (.075f+.036f*(id%4))*(1-Ease(age));
            Box(p,new Vector3(size,size*1.35f,size),Quaternion.Euler(365*age,37*id,261*age),
                id%4==0 ? Core : id%3==0 ? Obsidian : Tip);
        }

        internal void Guard(Vector3 at, float age, bool broken)
        {
            if (broken)
            {
                var lift = (1-age)*(.54f+age*2.15f);
                for (int i=0; i<6; i++)
                {
                    float angle = 60*i+16;
                    var p = at+Radial(angle)*(.61f+1.24f*age)+Vector3.up*lift;
                    var rot = Quaternion.Euler(23+age*244f,angle,age*127f);
                    float size = 1f-Ease(age);
                    Box(p,new Vector3(.35f,.4f,.104f)*size,rot,Glass);
                    Box(p+rot*Vector3.up*(.18f*size),new Vector3(.38f,.085f,.12f)*size,rot,Core);
                    Box(p-rot*Vector3.up*(.24f*size),new Vector3(.17f,.11f,.08f)*size,rot,Tip);
                }
                for (int i=0;i<(quiet ? 4 : 11);i++) Chip(at+Radial(i*137f)*.47f,i,age,.73f);
                return;
            }
            for (int i=0;i<4;i++)
            {
                float a = i*90+age*134;
                float r = .69f+.48f*(1-age);
                Box(at+Radial(a)*r+Vector3.up*(1.9f-1.25f*age),Vector3.one*(.15f*(1-age)),
                    Quaternion.Euler(35,a,45),Tip);
            }
        }

        internal void Surge(Vector3 at, Vector3 forward, float age, bool release, bool ranged)
        {
            var facing = Quaternion.LookRotation(forward,Vector3.up);
            if (release && !ranged)
            {
                // A short broken crescent follows the existing melee swing.
                for (int i=0; i<9; i++)
                {
                    float a = i/8f;
                    float angle = 102f-120f*age-83f*a;
                    var pose = facing*Quaternion.Euler(0,angle,0);
                    var p = at+pose*Vector3.forward*(1.46f+.45f*age)+Vector3.up*(1.31f-.76f*age-.25f*a);
                    float scale = (1f-age*age)*(.3f+.7f*Mathf.Sin(a*Mathf.PI));
                    Box(p,new Vector3(.32f,.16f*scale,.19f*scale),pose,Glass);
                    Box(p+pose*Vector3.forward*(.105f*scale),new Vector3(.295f,.085f*scale,.046f*scale),
                        pose,i<6 ? Tip : Core);
                }
            }
            for(int i=0;i<(quiet ? 4 : 8);i++)
            {
                float t = release ? age : Mathf.Repeat(age*1.45f+i/8f,1);
                float turn = i*137f+t*65;
                float radius = release ? .4f+t*.42f : 1.14f-.36f*t;
                Vector3 p = at + Radial(turn)*radius + Vector3.up*(release ? .95f-.5f*t : .18f+.91f*t);
                if (release) p += forward*(t*1.42f);
                float scale = release ? 1f-t : Mathf.Sin(t*Mathf.PI);
                Box(p,new Vector3(.135f,.26f,release ? .59f : .145f)*scale,
                    facing*Quaternion.Euler(release ? 10 : 24,0,45),i%2==0 ? Rose : Tip);
            }
        }
    }
}
