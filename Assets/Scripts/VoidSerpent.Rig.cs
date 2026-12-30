using UnityEngine;
using static CubeRift.RiftMarket;

namespace CubeRift
{
    internal sealed partial class VoidSerpent
    {
        private Transform head, jaw, sigil;
        private readonly Transform[] spine = new Transform[11];

        private void Build(Transform visual, Material dark, Material plate, Material edge, Material glow, Material ivory)
        {
            head = Joint(visual,"SerpentHead",Vector3.zero);
            Part(head,"Skull",Vector3.zero,new Vector3(1.81f,1.05f,1.51f),dark);
            Part(head,"Crown",new Vector3(0,.51f,-.05f),new Vector3(1.44f,.35f,1.17f),plate);
            Part(head,"Snout",new Vector3(0,-.17f,.83f),new Vector3(1.26f,.41f,.84f),plate);
            Part(head,"Muzzle",new Vector3(0,-.34f,1.22f),new Vector3(1.34f,.13f,.19f),edge);
            Part(head,"Throat",new Vector3(0,-.47f,.44f),new Vector3(1.16f,.31f,.62f),glow);
            jaw = Joint(head,"Jaw",new Vector3(0,-.35f,.2f));
            Part(jaw,"Chin",new Vector3(0,-.25f,.48f),new Vector3(1.21f,.24f,1.05f),dark);
            Part(jaw,"ChinPlate",new Vector3(0,-.35f,.49f),new Vector3(.94f,.13f,.81f),plate);
            Part(jaw,"Tongue",new Vector3(0,-.14f,.77f),new Vector3(.27f,.07f,.53f),glow);
            foreach (int side in new [] { -1,1 })
            {
                Part(head,"Eye",new Vector3(.56f*side,.17f,.781f),new Vector3(.43f,.154f,.1f),glow)
                    .localRotation = Quaternion.Euler(0,0,17*side);
                Part(head,"Pupil",new Vector3(.56f*side,.17f,.839f),new Vector3(.051f,.153f,.02f),dark);
                Part(head,"Brow",new Vector3(.58f*side,.36f,.81f),new Vector3(.83f,.18f,.31f),edge)
                    .localRotation = Quaternion.Euler(0,0,19*side);
                Part(head,"Fang",new Vector3(.5f*side,-.55f,1.18f),new Vector3(.14f,.4f,.16f),ivory)
                    .localRotation = Quaternion.Euler(-9,0,-8*side);
                Part(head,"Nostril",new Vector3(.37f*side,-.12f,1.26f),new Vector3(.15f,.08f,.055f),dark);
                Part(head,"Cheek",new Vector3(.89f*side,-.05f,.05f),new Vector3(.25f,.67f,1.21f),plate)
                    .localRotation = Quaternion.Euler(0,-side*17,0);
                Part(head,"Fin",new Vector3(1.02f*side,.07f,-.43f),new Vector3(.21f,.54f,1.34f),edge)
                    .localRotation = Quaternion.Euler(21,-side*29,0);
                Part(head,"Antler",new Vector3(.84f*side,.72f,-.37f),new Vector3(.3f,.93f,.35f),plate)
                    .localRotation = Quaternion.Euler(-31,0,-side*30);
                Part(head,"Horn",new Vector3(1.12f*side,1.15f,-.72f),new Vector3(.18f,.57f,.23f),ivory)
                    .localRotation = Quaternion.Euler(-48,0,-side*13);
            }
            Part(head,"Seal",new Vector3(0,.49f,.755f),new Vector3(.52f,.52f,.18f),dark)
                .localRotation = Quaternion.Euler(0,0,45);
            sigil = Part(head,"WeakPoint",new Vector3(0,.49f,.86f),new Vector3(.28f,.28f,.1f),glow);
            sigil.localRotation = Quaternion.Euler(0,0,45);

            for (int i=0;i<spine.Length;++i)
            {
                Transform rib = spine[i] = Joint(visual,"Coil_"+i,Vector3.zero);
                Part(rib,"Scale",Vector3.zero,new Vector3(1.18f,.97f,.92f),i%2 == 0 ? plate : dark);
                Part(rib,"Seam",new Vector3(0,.015f,.37f),new Vector3(1.23f,1.01f,.098f),edge);
                Part(rib,"Belly",new Vector3(0,-.47f,.04f),new Vector3(.88f,.18f,.81f),dark);
                Part(rib,"Crest",new Vector3(0,.55f,-.06f),new Vector3(.19f,.46f,.44f),edge)
                    .localRotation = Quaternion.Euler(-39,0,0);
                for (int side=-1;side<=1;side+=2)
                    Part(rib,"Rune",new Vector3(.59f*side,.12f,-.05f),new Vector3(.076f,.26f,.26f),glow)
                        .localRotation = Quaternion.Euler(45,0,0);
            }
        }

        // Integrate links at a fixed spacing. The coil straightens from the
        // head outwards during the wind-up, then settles behind the jaw.
        internal void Pose(float dt)
        {
            if (shockTime > 0)
            {
                shockTime = Mathf.Max(0,shockTime-dt);
                float riseAndFall = Mathf.Sin(Mathf.PI * Mathf.Sqrt(1-shockTime/.37f));
                aftershock.localScale = new Vector3(1,.08f+impactHeight*riseAndFall,1);
                if (shockTime <= 0) aftershock.gameObject.SetActive(false);
            }
            flinch = Mathf.Max(0,flinch-dt);
            elapsed += dt;
            float wave = elapsed*2.35f;
            float rise = flying ? Mathf.Sin(lift*Mathf.PI) : 0f;
            float height = Mathf.Lerp(1.73f+.12f*Mathf.Sin(wave) + .36f*windup,.77f,grounded) + .73f*rise;
            body.center = new Vector3(0,Mathf.Clamp(height,.89f,1.52f),0);
            float recoil = Mathf.Sin(Mathf.PI*flinch/.16f);
            head.localPosition = Vector3.up*(height+.07f*recoil) - Vector3.forward*(.12f*recoil);
            head.localRotation = Quaternion.Euler(5+windup*8-grounded*11-recoil*6,0,(1-grounded)*Mathf.Sin(wave)*4);
            jaw.localRotation = Quaternion.Euler(5+21*windup+3*Mathf.Sin(wave),0,0);
            float size = Exposed ? .405f : .284f;
            sigil.localScale = new Vector3(size,size,.095f);
            Vector3 p = head.localPosition + Vector3.back*.39f;
            for (int i=0;i<spine.Length;++i)
            {
                float t = (float)i/(spine.Length-1);
                float calm = 1-Mathf.SmoothStep(0,1,(windup-.25f*t)*1.6f);
                float yaw = Mathf.Sin(wave*.69f-i*.61f)*58*calm + 24*rise;
                float arch = Mathf.Sin(.4f+i*.53f-wave*.43f)*13+grounded*9f;
                Quaternion turn = Quaternion.Euler(arch,yaw,0);
                float scale = 1.07f-.66f*t*t;
                p += turn * Vector3.back * (.91f*scale);
                p.y = Mathf.Max(.57f*scale,p.y);
                spine[i].localPosition = p;
                spine[i].localRotation = turn;
                spine[i].localScale = new Vector3(scale,scale,scale);
            }
        }
    }
}
