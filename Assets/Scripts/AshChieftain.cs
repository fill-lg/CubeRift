using UnityEngine;
using static CubeRift.RiftMarket;

namespace CubeRift
{
    // An elite brute with a directional wave. OrcBrain still owns navigation, melee and death.
    public sealed class AshChieftain : MonoBehaviour
    {
        private const float Reach = 8.5f, HalfWidth = 1.15f, Travel = .54f;
        private const int Segments = 10;
        internal const int Bounty = 32;
        internal Health Life { get; private set; }
        internal bool Attacking => lane != null && lane.gameObject.activeSelf;
        private Transform lane, warning, progress;
        private readonly Transform[] shards = new Transform[Segments];
        private float clock, charge, cooldown = .45f, length;
        private bool struck, resolved;
        private readonly RaycastHit[] obstacles = new RaycastHit[16];

        internal void Build(Material obsidian, Material lava, Material gold)
        {
            Life = GetComponent<Health>();
            var visual = transform.Find("VisualRoot");

            foreach (int side in new[] {-1,1})
            {
                var shoulder = Joint(visual,"BasaltPauldron",new Vector3(side*.55f,1.51f,0));
                shoulder.localRotation = Quaternion.Euler(0,0,side*12f);
                Part(shoulder,"Plate",Vector3.zero,new Vector3(.56f,.3f,.66f),obsidian);
                Part(shoulder,"Seam",Vector3.down*.11f,new Vector3(.59f,.065f,.68f),lava);
                Part(shoulder,"Horn",new Vector3(side*.17f,.26f,0),new Vector3(.17f,.41f,.19f),gold);
                Part(shoulder,"HornTip",new Vector3(side*.17f,.52f,0),new Vector3(.105f,.16f,.12f),lava);
                Part(visual,"Mantle",new Vector3(.21f*side,.97f,-.38f),new Vector3(.4f,1.2f,.09f),obsidian)
                    .localRotation = Quaternion.Euler(12,0,side*7f);
            }

            // A torn standard sits outside the crown and above the left pauldron.
            var mast = Joint(visual,"AshStandard",new Vector3(-.6f,1.42f,-.41f));
            mast.localRotation=Quaternion.Euler(-8,0,17);
            Part(mast,"Spar",Vector3.up*.63f,new Vector3(.085f,1.62f,.09f),obsidian);
            Part(mast,"Finial",Vector3.up*1.48f,new Vector3(.14f,.14f,.14f),gold);
            for (int j=0;j<4;j++)
            {
                float height = j%2==0 ? .79f-.07f*j : .51f;
                Vector3 p = new Vector3(-.105f-j*.177f,1.33f,-.025f*(j%2));
                Part(mast,"Cloth",p-Vector3.up*height*.5f,new Vector3(.18f,height,.066f),obsidian);
                Part(mast,"Fringe",p-Vector3.up*(height-.06f),new Vector3(.18f,.108f,.08f),lava);
            }
            Part(mast,"Ember",new Vector3(-.31f,1.03f,.06f),Vector3.one*.21f,lava)
                .localRotation=Quaternion.Euler(0,0,45);

            // The lane belongs to the room, so movement or rotation cannot drag the locked attack.
            lane = Joint(transform.parent,"FaultLine",Vector3.zero);
            warning = Joint(lane,"Telegraph",Vector3.zero);
            for (int side=-1; side<=1; side+=2)
            {
                Part(warning,"Boundary",new Vector3(side*HalfWidth,0,.5f),new Vector3(.075f,.045f,1f),lava);
                Part(warning,"Cap",new Vector3(0,0,side < 0 ? 0f : 1f),new Vector3(2*HalfWidth,.046f,.011f),lava);
            }
            progress = Part(warning,"Windup",Vector3.zero,new Vector3(2f*HalfWidth,.055f,.015f),gold);
            for (int i=0; i<Segments; ++i)
            {
                float frac = (i+.5f)/Segments;
                Part(warning,"Crack",new Vector3((i%2==0?.08f:-.08f),0,frac),new Vector3(.27f,.045f,.075f),lava);
                var shard = shards[i] = Joint(lane,"Fang",Vector3.zero);
                for (int side=-1; side<=1; side+=2)
                {
                    var rock = Part(shard,"Basalt",new Vector3(side*.43f,.43f,0),new Vector3(.64f,.88f,.58f),obsidian);
                    rock.localRotation = Quaternion.Euler(16,0,side*-18f);
                    Part(rock,"Edge",new Vector3(0,.5f,0),new Vector3(1f,.14f,1f),lava);
                }
            }
            lane.gameObject.SetActive(false);
        }

        internal bool TryWindup(Health target, Vector3 toPlayer, VoxelActorAnimator animator)
        {
            if (cooldown > 0f || toPlayer.sqrMagnitude > (Reach-.45f)*(Reach-.45f)) return false;
            var direction = toPlayer.sqrMagnitude > .01f ? toPlayer.normalized : transform.forward;
            Vector3 start = transform.position;
            start.y = .16f;
            length = Reach;
            // Do not aim through static cover. Ignore enemy bodies and the intended target.
            int hits = Physics.RaycastNonAlloc(start+Vector3.up*.39f,direction,obstacles,Reach,
                ~(1 << EnemyUnit.CollisionLayer),QueryTriggerInteraction.Ignore);
            for (int i=0; i<hits; ++i)
            {
                var hit = obstacles[i];
                if (hit.transform.IsChildOf(target.transform) || hit.transform.IsChildOf(transform)) continue;
                length = Mathf.Min(length, hit.distance);
            }
            if (length < toPlayer.magnitude || length < 2f) return false;
            transform.rotation = Quaternion.LookRotation(direction);
            lane.SetPositionAndRotation(start,transform.rotation);
            warning.localScale = new Vector3(1,1,length);
            warning.gameObject.SetActive(true);
            progress.localPosition = Vector3.zero;
            for (int i=0; i<Segments; i++)
            {
                shards[i].localPosition = Vector3.forward*((i+.5f)*length/Segments);
                shards[i].localScale = Vector3.zero;
            }
            lane.gameObject.SetActive(true);
            charge = Life.Current < Life.Maximum*.5f ? 1f : 1.25f;
            clock = 0f;
            struck = resolved = false;
            animator.TriggerWindup(charge);
            Debug.Log($"CHIEFTAIN windup duration={charge:F2} length={length:F1}");
            return true;
        }

        internal void Cooldown(float dt) => cooldown = Mathf.Max(0f,cooldown-dt);

        internal bool Advance(float dt, Health target, float damage, VoxelActorAnimator animator)
        {
            float before = clock;
            clock += dt;
            if (clock < charge)
            {
                progress.localPosition = new Vector3(0,.015f,clock/charge);
                return false;
            }
            if (!struck)
            {
                struck = true;
                animator.TriggerAttack();
                warning.gameObject.SetActive(false);
            }
            float previous = Mathf.Clamp01((before-charge)/Travel);
            float next = (clock-charge)/Travel;
            var local = lane.InverseTransformPoint(target.transform.position);
            // Sweep across this frame's distance, including low frame rates and a perfect dodge.
            if (!resolved && next <= 1f + dt/Travel && Mathf.Abs(local.x) <= HalfWidth &&
                local.z >= 0f && local.z <= length && local.z >= previous*length-.38f &&
                local.z <= next*length+.38f)
            {
                resolved = true;
                target.TakeEnemyDamage(damage);
            }
            for (int i=0;i<Segments;i++)
            {
                float t = Mathf.Clamp01((next-i/(float)Segments)*2.65f);
                float rise = Mathf.Sin(t*Mathf.PI);
                float height = GameSettings.Current.ReducedFlashes ? .35f : .91f;
                shards[i].localScale = t <= 0f || t >= 1f ? Vector3.zero : new Vector3(1f,height*rise,1f);
            }
            if (next < 1.4f) return false;
            Cancel();
            cooldown = Life.Current < Life.Maximum*.5f ? 3.2f : 4.4f;
            Debug.Log($"CHIEFTAIN wave contact={resolved}");
            return true;
        }

        internal void Cancel()
        {
            if (lane != null) lane.gameObject.SetActive(false);
        }
    }
}
