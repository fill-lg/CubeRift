using UnityEngine;

namespace CubeRift
{
    public sealed class HeroAppearance : MonoBehaviour
    {
        [SerializeField] private VoxelActorAnimator animator;
        [SerializeField] private GameObject warriorVisual;
        [SerializeField] private GameObject archerVisual;
        [SerializeField] private GameObject mageVisual;
        private readonly HeroRig[] rigs = new HeroRig[3];

        private void OnDestroy()
        {
            foreach (var rig in rigs) rig?.ReleaseMaterials();
        }

        public void ConfigureClass(HeroClass heroClass)
        {
            GameObject selected = heroClass == HeroClass.Archer ? archerVisual :
                heroClass == HeroClass.Mage ? mageVisual : warriorVisual;
            if (warriorVisual != null) warriorVisual.SetActive(selected == warriorVisual);
            if (archerVisual != null) archerVisual.SetActive(selected == archerVisual);
            if (mageVisual != null) mageVisual.SetActive(selected == mageVisual);
            if (selected == null || animator == null) return;

            var rig = rigs[(int)heroClass] ??= new HeroRig(selected.transform, heroClass);
            animator.ConfigureHero(rig, heroClass);
        }
    }

    // Only the visual hierarchy changes. The controller, aim and collisions stay on the actor.
    internal sealed partial class HeroRig
    {
        internal readonly Transform Root, Spine, Neck, Left, Right, Bow, Staff, Sword;
        internal readonly TrailRenderer Trail;
        private readonly Transform[] cloth = new Transform[3];
        private readonly Transform crystal, bowTop, bowBottom, stringTop, stringBottom, arrowRest;
        private readonly Transform plume;
        private readonly Vector3 quiverRest;
        private readonly Transform quiver;
        private float clothLift;
        private readonly Material trim, dark, accent;

        private static Transform Joint(Transform parent, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        private static Transform Block(Transform parent, string name, Material mat, Vector3 pos, Vector3 size, float angle = 0f)
        {
            var t = Joint(parent, name, pos);
            t.localScale = size;
            t.localRotation = Quaternion.Euler(0,0,angle);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = VoxelGeometry.Cube;
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }

        internal HeroRig(Transform root, HeroClass kind)
        {
            Root = root;
            Left = root.Find("LeftArmPivot");
            Right = root.Find("RightArmPivot");
            Spine = Joint(root,"Spine",new Vector3(0,.82f,0));
            Neck = Joint(Spine,"Neck",new Vector3(0,.7f,0));
            trim = root.Find("PauldronTrim_1").GetComponent<Renderer>().sharedMaterial;
            dark = Right.Find("Glove_1").GetComponent<Renderer>().sharedMaterial;
            accent = root.Find("Torso/ChestEmblem").GetComponent<Renderer>().sharedMaterial;
            for (int j = root.childCount - 1; j >= 0; --j)
            {
                Transform part = root.GetChild(j);
                if (part == Spine || part.name.Contains("LegPivot") || part.name.StartsWith("MageRobe") ||
                    part.name == "WaistGuard" || part.name == "BeltBuckle") continue;
                bool face = part.name == "Head" || part.name.StartsWith("Eye") ||
                    part.name.StartsWith("Helmet") || part.name.Contains("Hood");
                part.SetParent(face ? Neck : Spine, true);
            }

            FitEquipment(kind);
            // Raised collar and short bands break up the large back-facing surfaces.
            Block(Spine,"Collar",dark,new Vector3(0,.62f,-.2f),new Vector3(.84f,.14f,.22f));
            foreach (int side in new[]{-1,1})
            {
                Block(Spine,"Clasp",trim,new Vector3(side*.34f,.62f,-.33f),new Vector3(.12f,.12f,.055f),45);
                Block(side < 0 ? Left : Right,"Cuff",trim,new Vector3(0,-.55f,0),new Vector3(.33f,.055f,.37f));
            }

            leftElbow = BendArm(Left, "Left", "-1");
            rightElbow = BendArm(Right, "Right", "1");
            if (kind == HeroClass.Warrior)
            {
                Sword = Right.Find("WarriorSword");
                var original = Sword.GetComponent<TrailRenderer>();
                if (original != null)
                {
                    original.enabled = false;
                    Trail = Joint(Sword,"BladeArc",new Vector3(0,-.94f,0)).gameObject.AddComponent<TrailRenderer>();
                    Trail.sharedMaterial = original.sharedMaterial;
                    Trail.colorGradient = original.colorGradient;
                    Trail.widthCurve = AnimationCurve.EaseInOut(0,.115f,1,0);
                    Trail.minVertexDistance = .03f;
                    Trail.time = .105f;
                    Trail.emitting = false;
                    Trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                plume = Neck.Find("HelmetPlume");
                BladeAndBuckler();
                Sword.SetParent(rightElbow, false);
                // The wrist rotates the hilt. The guard sits ahead of the fist.
                Sword.localPosition = Palm;
                for (int i = 0; i < Sword.childCount; i++)
                    Sword.GetChild(i).localPosition += Vector3.down * .19f;
                Block(Sword,"Grip",dark,Vector3.zero,new Vector3(.105f,.4f,.1f));
                Block(Sword,"Pommel",trim,Vector3.up*.193f,new Vector3(.14f,.104f,.145f), 45);
                var old = Spine.Find("WarriorCape");
                var clothMat = old.GetComponent<Renderer>().sharedMaterial;
                old.gameObject.SetActive(false);
                // Three hinged panels, with a split and chevron at the hem.
                for (int j=0;j<3;j++)
                {
                    var joint = cloth[j] = Joint(j==0 ? Spine : cloth[j-1],"Mantle",
                        j==0 ? new Vector3(0,.62f,-.33f) : new Vector3(0,-.34f,0));
                    Block(joint,"Cloth",clothMat,new Vector3(0,-.176f,0),new Vector3(.73f+.035f*j,.365f,.074f));
                    foreach (int side in new[]{-1,1})
                        Block(joint,"Piping",trim,new Vector3(side*(.33f+.0175f*j),-.17f,-.041f),new Vector3(.033f,.345f,.018f));
                }
                Block(cloth[0],"Sun",trim,new Vector3(0,-.2f,-.046f),new Vector3(.185f,.185f,.024f),45);
                Block(cloth[0],"Inset",dark,new Vector3(0,-.2f,-.063f),new Vector3(.115f,.115f,.018f),45);
                Block(cloth[0],"Core",accent,new Vector3(0,-.2f,-.076f),new Vector3(.058f,.058f,.016f),45);
                Block(cloth[1],"SpineStripe",trim,new Vector3(0,-.11f,-.044f),new Vector3(.04f,.22f,.022f));
                foreach (int side in new[]{-1,1})
                {
                    Block(cloth[2],"Hem",trim,new Vector3(side*.185f,-.273f,-.043f),new Vector3(.39f,.045f,.021f),side*13);
                    Block(cloth[2],"Tail",clothMat,new Vector3(side*.225f,-.37f,0),new Vector3(.335f,.13f,.069f));
                }
            }
            else if (kind == HeroClass.Archer)
            {
                Bow = Left.Find("ArcherBow");
                Bow.SetParent(leftElbow, false);
                Bow.localPosition = Palm;
                var cord = Bow.Find("BowString");
                var stringMat = cord.GetComponent<Renderer>().sharedMaterial;
                cord.gameObject.SetActive(false);
                bowTop = Bow.Find("BowUpper");
                bowBottom = Bow.Find("BowLower");
                stringTop = Block(Bow,"CordUpper",stringMat,Vector3.zero,Vector3.one);
                stringBottom = Block(Bow,"CordLower",stringMat,Vector3.zero,Vector3.one);
                arrowRest = Joint(Bow,"NockedArrow",Vector3.zero);
                Block(arrowRest,"ArrowShaft",stringMat,new Vector3(0,0,.485f),new Vector3(.028f,.028f,.97f));
                Block(arrowRest,"Tip",accent,new Vector3(0,0,.99f),new Vector3(.085f,.085f,.14f),45);
                upperTip = Block(Bow,"UpperTip",accent,Vector3.zero,new Vector3(.13f,.106f,.135f));
                lowerTip = Block(Bow,"LowerTip",accent,Vector3.zero,new Vector3(.13f,.106f,.135f));
                quiver = Joint(Spine,"QuiverMount",new Vector3(.25f,.33f,-.38f));
                quiverRest = quiver.localPosition;
                Block(Neck,"HoodBinding",trim,new Vector3(0,.27f,-.403f),new Vector3(.68f,.044f,.021f));
                Block(Neck,"Feather",accent,new Vector3(-.373f,.63f,-.18f),new Vector3(.1f,.33f,.092f),28);
                Block(Neck,"FeatherTip",trim,new Vector3(-.46f,.766f,-.18f),new Vector3(.1f,.14f,.09f),40);
                var caseMesh = Spine.Find("ArcherQuiver");
                caseMesh.SetParent(quiver,true);
                for (int j=0;j<4;j++)
                {
                    var arrow = Spine.Find("QuiverArrow_"+j);
                    arrow.SetParent(quiver,true);
                    arrow.localPosition += new Vector3((j-1.5f)*.018f,0,-.09f);
                    Block(quiver,"Fletching",j%2==0?trim:accent,arrow.localPosition+Vector3.up*.235f,new Vector3(.065f,.15f,.055f),-12);
                }
                foreach (int side in new[]{-1,1})
                    Block(quiver,"Binding",trim,new Vector3(side*.092f,side*.33f,0),new Vector3(.34f,.065f,.31f),-16);
                Block(Spine,"Sling",dark,new Vector3(-.085f,.285f,-.255f),new Vector3(.125f,.91f,.1f),-38);
                Block(Spine,"Buckle",trim,new Vector3(-.16f,.2f,-.31f),new Vector3(.15f,.1f,.04f),-38);
            }
            else
            {
                Staff = Right.Find("MageStaff");
                Staff.SetParent(rightElbow, false);
                Staff.localPosition = Palm;
                var shaft = Staff.Find("StaffShaft");
                shaft.localPosition = Vector3.zero;
                shaft.localScale = new Vector3(.12f,1.5f,.12f);
                Block(Staff, "Grip", dark, Vector3.zero, new Vector3(.14f,.34f,.14f));
                crystal = Staff.Find("StaffCrystal");
                var glow = crystal.GetComponent<Renderer>().sharedMaterial;
                crystal.GetComponent<Renderer>().sharedMaterial = light;
                Block(Staff,"Ferrule",trim,new Vector3(0,.29f,0),new Vector3(.16f,.13f,.16f));
                Block(Staff,"Collar",trim,new Vector3(0,.57f,0),new Vector3(.19f,.095f,.19f));
                Block(Neck,"HoodClasp",glow,new Vector3(0,.27f,-.417f),new Vector3(.1f,.1f,.024f),45);
                Block(Neck,"HoodBand",trim,new Vector3(0,.27f,-.402f),new Vector3(.69f,.038f,.02f));
                Block(Spine,"Stole",dark,new Vector3(0,.3f,-.244f),new Vector3(.46f,.64f,.075f));
                foreach (int side in new[]{-1,1})
                {
                    Block(Spine,"MantleEdge",trim,new Vector3(side*.24f,.32f,-.286f),new Vector3(.055f,.63f,.045f));
                    Block(Root,"Hem",trim,new Vector3(side*.286f,.41f,-.28f),new Vector3(.23f,.06f,.04f));
                    Block(Staff,"Prong",trim,new Vector3(side*.196f,.92f,0),new Vector3(.065f,.33f,.13f),-side*15);
                }
                Block(Spine,"Sigil",glow,new Vector3(0,.32f,-.3f),new Vector3(.213f,.213f,.025f),45);
                Block(Spine,"Hollow",dark,new Vector3(0,.32f,-.32f),new Vector3(.148f,.148f,.02f),45);
                Block(Spine,"Star",glow,new Vector3(0,.32f,-.336f),new Vector3(.059f,.059f,.02f),45);
            }
        }

        private static void Cord(Transform t, Vector3 tip, Vector3 center)
        {
            t.localPosition = (tip + center) * .5f;
            t.localRotation = Quaternion.FromToRotation(Vector3.up,tip-center);
            t.localScale = new Vector3(.016f,(tip-center).magnitude,.016f);
        }

        internal void Animate(float dt, float stride, float movement, float dash, float draw, float cast, float spin, float ready, float release, float weight)
        {
            float t = GameFlow.Instance != null && GameFlow.Instance.State == GameState.Title
                ? Time.unscaledTime : Time.time;
            leftElbow.localRotation = Quaternion.Euler(-18f - (shield != null ? 14f : 0f) + weight*12f,0,0);
            rightElbow.localRotation = Quaternion.Euler(-22f + weight*16f,0,0);
            if (Sword != null)
            {
                shield.rotation = Spine.rotation * Quaternion.Euler(-4,-24+weight*20,0);
                clothLift = Mathf.Lerp(clothLift, movement*22+dash*26+spin*20,1-Mathf.Exp(-11*dt));
                float flutter = Mathf.Sin(t*4.2f)*1.6f + Mathf.Cos(stride*2)*movement*3;
                cloth[0].localRotation = Quaternion.Euler(12+clothLift+flutter,spin*11,0);
                cloth[1].localRotation = Quaternion.Euler(3+flutter*1.35f,-spin*8,movement*Mathf.Sin(stride)*4);
                cloth[2].localRotation = Quaternion.Euler(3+Mathf.Sin(t*6)*4+flutter,0,-spin*9);
                plume.localRotation = Quaternion.Euler(-5-clothLift*.65f,0,2*Mathf.Sin(stride));
            }
            if (Bow != null)
            {
                PoseBow(ready, draw, release);
                quiver.localPosition = quiverRest + Vector3.up*(.03f*movement*Mathf.Cos(2*stride-.7f));
            }
            if (Staff != null)
            {
                Staff.rotation = Root.rotation * Quaternion.Euler(12+cast*56+dash*26,0,-15+cast*10);
                crystal.localRotation = Quaternion.Euler(0,t*62,36);
                crystal.localPosition = Vector3.up*(1.105f+.035f*Mathf.Sin(3*t)+.12f*cast);
            }
        }
    }
}
