using UnityEngine;
using static CubeRift.ArenaTemplateBuilder;

namespace CubeRift
{
    // One contextual action on the entrance face of existing cover. No new obstacle
    // or aim target: a stray projectile or automatic targeting cannot spend the hit.
    internal sealed class OldGong : MonoBehaviour
    {
        internal const float Recovery = 1.65f;
        internal static event System.Action<Vector3> Struck;
        private Health player, opponent;
        private FlankerBrain flanker;
        private ShieldSupportBrain support;
        private Transform disc, mallet;
        private Renderer hubLight;
        private Material amber, brass, iron;
        private float struckAt;
        private bool spent;

        internal bool Dash => flanker != null;
        internal float Remaining => spent ? Mathf.Max(0f, Recovery - (Time.time - struckAt)) : 0f;
        internal bool Visible
        {
            get
            {
                if (spent) return Remaining > 0f;
                if (opponent == null || opponent.IsDead || player == null || player.IsDead) return false;
                Vector3 p = player.transform.position - transform.position;
                return p.z > -.05f && p.x*p.x + p.z*p.z <= 4.1f*4.1f;
            }
        }

        internal bool Ready => !spent && Visible &&
            (flanker != null ? flanker.WindingUpDash : support != null && support.IsChanneling);

        internal void Build(Health hero, Health special, Vector3 mount, Material iron,
            Material brass, Material bronze, Material amber)
        {
            transform.localPosition = mount;
            player = hero;
            opponent = special;
            flanker = special.GetComponent<FlankerBrain>();
            support = special.GetComponent<ShieldSupportBrain>();
            this.brass = brass;
            this.iron = iron;
            this.amber = amber;
            MakeCube("Lintel",transform,new Vector3(0,.78f,-.08f),new Vector3(1.64f,.13f,.26f),iron,false);
            disc = new GameObject("HangingBronze").transform;
            disc.SetParent(transform,false);
            disc.localPosition = Vector3.up*.71f;
            for (int side=-1; side<=1; side+=2)
            {
                MakeCube("Hook",disc,new Vector3(side*.32f,-.14f,0),new Vector3(.075f,.33f,.08f),brass,false);
                MakeCube("Stud",transform,new Vector3(side*.67f,.78f,.065f),new Vector3(.09f,.09f,.06f),brass,false);
            }
            // Stepped silhouette and raised rim on a recessed bronze face.
            for (int row=-3; row<=3; ++row)
            {
                float width = Mathf.Abs(row) == 3 ? .57f : Mathf.Abs(row) == 2 ? .95f : 1.19f;
                Vector3 p = Vector3.up*(row*.17f-.71f);
                MakeCube("Rim",disc,p,new Vector3(width,.169f,.13f),brass,false);
                if (Mathf.Abs(row) != 3)
                    MakeCube("Bronze",disc,p+Vector3.forward*.067f,
                        new Vector3(width-(Mathf.Abs(row)==2 ? .38f : .24f),.169f,.03f),bronze,false);
            }
            var hub = MakeCube("Hub",disc,new Vector3(0,-.71f,.10f),new Vector3(.46f,.46f,.061f),iron,false);
            hub.transform.localRotation = Quaternion.Euler(0,0,45);
            hubLight = MakeCube("StrikePlate",disc,new Vector3(0,-.71f,.15f),new Vector3(.31f,.31f,.106f),brass,false)
                .GetComponent<Renderer>();
            hubLight.transform.localRotation = hub.transform.localRotation;
            mallet = new GameObject("Striker").transform;
            mallet.SetParent(transform,false);
            mallet.localPosition = new Vector3(.63f,-.58f,.26f);
            MakeCube("Handle",mallet,Vector3.up*.39f,new Vector3(.07f,.84f,.07f),brass,false);
            MakeCube("Head",mallet,Vector3.up*.85f,new Vector3(.24f,.21f,.19f),iron,false);
            MakeCube("Band",mallet,Vector3.up*.85f,new Vector3(.078f,.221f,.204f),amber,false);
            if (RunSaveSystem.IsQaIsolated) Debug.Log($"GONG mounted target={opponent.name} position={mount}");
        }

        internal void TryStrike()
        {
            if (!Ready)
            {
                if (RunSaveSystem.IsQaIsolated)
                    Debug.Log($"GONG ignored spent={spent} near={Visible}");
                return;
            }
            if (flanker != null) flanker.BreakWindup(Recovery);
            else support.BreakChannel(Recovery);
            spent = true;
            struckAt = Time.time;
            hubLight.sharedMaterial = iron;
            Struck?.Invoke(transform.position);
            if (RunSaveSystem.IsQaIsolated)
                Debug.Log($"GONG struck target={opponent.name} recovery={Recovery:0.00}");
        }

        private void LateUpdate()
        {
            if (!spent)
            {
                bool open = Ready;
                Material tint = open ? amber : (opponent == null || opponent.IsDead ? iron : brass);
                if (hubLight.sharedMaterial != tint) hubLight.sharedMaterial = tint;
                mallet.localRotation = Quaternion.Euler(0,0,open ? -19f : -5f);
                return;
            }
            float t = Time.time - struckAt;
            if (t >= Recovery)
            {
                disc.localRotation = Quaternion.identity;
                mallet.localRotation = Quaternion.Euler(0,0,-5);
                enabled = false;
                return;
            }
            float strike = Mathf.Min(1f, t*15f) * Mathf.Exp(-8f*Mathf.Max(0,t-.067f));
            mallet.localRotation = Quaternion.Euler(0,0,Mathf.Lerp(-5,47,strike));
            disc.localRotation = Quaternion.Euler(7f*Mathf.Exp(-3f*t)*Mathf.Sin(t*24f),0,0);
        }
    }
}
