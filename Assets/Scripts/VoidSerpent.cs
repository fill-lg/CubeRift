using UnityEngine;
using static CubeRift.RiftMarket;

namespace CubeRift
{
    // One locked ground lane. Coordinates are measured along its axis, in metres.
    // The safe interval, the landing point and the shader all use this same frame.
    internal sealed partial class VoidSerpent
    {
        private const float HalfWidth = 1.45f, LandingLead = 3.9f;
        private const float Flight = .88f, Drop = .32f;
        private readonly Transform actor, lane;
        private readonly CapsuleCollider body;
        private readonly Material laneMaterial;
        private readonly Collider[] obstacles = new Collider[16];
        private Vector3 origin, direction, landing, takeoff, perch;
        private float length, gapStart, gapEnd, elapsed, lift = 1, windup, grounded;
        private bool flying, pendingFlight = true;
        private int pass;
        private float takeoffPose;
        private readonly Transform aftershock;
        private readonly Transform[] teeth = new Transform[14];
        private readonly float impactHeight;
        private float shockTime, flinch;
        internal bool Exposed { get; private set; }

        internal VoidSerpent(Transform owner, Transform visual, Transform room, Material warning,
            Material obsidian, Material plate, Material edge, Material glow, Material ivory)
        {
            actor = owner;
            body = actor.GetComponent<CapsuleCollider>();
            body.radius = .81f;
            body.height = 1.72f;
            laneMaterial = warning;
            lane = Joint(room,"SerpentStrike",Vector3.zero);
            lane.gameObject.AddComponent<MeshFilter>().sharedMesh = VoxelGeometry.GroundQuad;
            var surface = lane.gameObject.AddComponent<MeshRenderer>();
            surface.sharedMaterial = warning;
            surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            surface.receiveShadows = false;
            aftershock = Joint(room,"VoidFangs",Vector3.zero);
            impactHeight = GameSettings.Current.ReducedFlashes ? .36f : .76f;
            for (int i=0;i<teeth.Length;i++)
            {
                Transform fang = teeth[i] = Joint(aftershock,"Fang",Vector3.zero);
                Part(fang,"Base",new Vector3(0,.27f,0),new Vector3(.26f,.58f,.39f),plate);
                Part(fang,"Point",new Vector3(0,.72f,.06f),new Vector3(.15f,.48f,.23f),edge);
                Part(fang,"Tip",new Vector3(0,.97f,.1f),new Vector3(.087f,.15f,.13f),ivory);
            }
            Hide();
            Build(visual,obsidian,plate,edge,glow,ivory);
            Pose(0);
        }

        // Test a head-sized landing and a hero-sized route into the gap.
        private bool Clear(Vector3 back, Vector3 target)
        {
            Vector3 from = target + back*LandingLead;
            Vector3 to = target + back*1.52f;
            int n = Physics.OverlapCapsuleNonAlloc(from + Vector3.up*.71f, to + Vector3.up*.71f,
                .66f,obstacles,~0,QueryTriggerInteraction.Ignore);
            for (int i=0;i<n;++i)
            {
                var hit = obstacles[i];
                if (hit != body && !(hit is CharacterController) && hit.bounds.max.y > .16f)
                    return false;
            }
            return true;
        }

        private Vector3 FindPerch(Vector3 target)
        {
            Vector3 back = actor.position-target;
            back.y = 0;
            if (back.sqrMagnitude < .01f) back = -actor.forward;
            back.Normalize();
            // The first pass preserves the arena entrance composition. Subsequent
            // passes approach from the flanks, with a bias toward the open centre.
            if (pass > 0) back = Quaternion.Euler(0,pass%2 == 1 ? 34 : -47,0)*back;
            for (int i=0;i<16;++i)
            {
                float angle = (i%2 == 0 ? 1 : -1)*((i+1)/2)*22.5f;
                Vector3 test = Quaternion.Euler(0,angle,0)*back;
                Vector3 site = target + test * 9.5f;
                if (Mathf.Max(Mathf.Abs(site.x),Mathf.Abs(site.z)) > 10.1f) continue;
                if (Clear(test,target)) return site;
            }
            return new Vector3(0,.08f,target.z > 0 ? -4.5f : 4.5f);
        }

        internal bool Approach(Vector3 player, float dt)
        {
            if (pendingFlight)
            {
                pendingFlight = false;
                flying = true;
                player.y = .08f;
                takeoff = actor.position;
                takeoffPose = grounded;
                perch = FindPerch(player);
                lift = 0;
                Exposed = false;
            }
            if (!flying) return true;
            lift = Mathf.Min(1,lift+dt/Flight);
            grounded = takeoffPose*(1-Mathf.SmoothStep(0,1,3*lift));
            actor.position = Vector3.Lerp(takeoff,perch,Mathf.SmoothStep(0,1,lift));
            if (lift < 1) return false;
            flying = false;
            return true;
        }

        internal bool CanStrike(Vector3 target)
        {
            target.y = .08f;
            Vector3 back = actor.position-target;
            return back.sqrMagnitude >= 6f*6f && back.sqrMagnitude <= 15f*15f && Clear(back.normalized,target);
        }

        internal void Retreat()
        {
            pendingFlight = true;
            ++pass;
            Exposed = false;
        }

        internal void Mark(Vector3 target)
        {
            origin = actor.position;
            target.y = origin.y;
            float distance = Vector3.Distance(origin,target);
            direction = (target-origin).normalized;
            actor.rotation = Quaternion.LookRotation(direction);
            landing = target - direction*LandingLead;
            length = distance + 2.85f;
            gapStart = distance - 3.6f;
            gapEnd = distance - 1.32f;
            lane.SetPositionAndRotation(origin + direction*(length*.5f) + Vector3.up*.037f,actor.rotation);
            lane.localScale = new Vector3(HalfWidth,1,length*.5f);
            lane.gameObject.SetActive(true);
            Warn(1,1);
            Debug.Log($"SERPENT lane={length:F2} width={HalfWidth*2:F2} gap={gapStart:F2}..{gapEnd:F2} landing={landing:F2}");
        }

        internal void Warn(float remaining, float duration)
        {
            windup = Mathf.Clamp01(1-remaining/duration);
            float dart = Mathf.SmoothStep(0,1,1-remaining/Drop);
            actor.position = Vector3.Lerp(origin,landing,dart);
            grounded = dart;
            laneMaterial.SetVector("_Lane",new Vector4(length,gapStart,gapEnd,windup));
        }

        internal bool Strike(Vector3 hero)
        {
            Hide();
            // The rear strip erupts at the same instant as the head lands.
            // Neither visual can enter the marked refuge.
            aftershock.SetPositionAndRotation(origin,Quaternion.LookRotation(direction));
            for (int i=0;i<teeth.Length;i++)
            {
                int row = i/2;
                float along = row < 3 ? Mathf.Lerp(.4f,gapStart-.5f,row*.5f)
                    : Mathf.Lerp(gapEnd+.45f,length-.48f,(row-3)/3f);
                int side = i%2 == 0 ? -1 : 1;
                teeth[i].localPosition = new Vector3(side*(HalfWidth-.31f),0,along);
                teeth[i].localRotation = Quaternion.Euler(12,0,side*18);
            }
            shockTime = .37f;
            aftershock.gameObject.SetActive(true);
            Exposed = true;
            actor.position = landing;
            grounded = 1;
            Vector3 offset = hero - origin;
            float z = Vector3.Dot(offset,direction);
            float x = Mathf.Abs(Vector3.Dot(offset,Vector3.Cross(Vector3.up,direction)));
            bool inside = x <= HalfWidth && z >= 0 && z <= length;
            bool safe = z > gapStart && z < gapEnd;
            bool hit = inside && !safe;
            Debug.Log($"SERPENT strike x={x:F2} z={z:F2} gap={inside && safe} hit={hit} head={actor.position:F2}");
            return hit;
        }

        internal void Hit() => flinch = .16f;

        internal void Hide()
        {
            lane.gameObject.SetActive(false);
            aftershock.gameObject.SetActive(false);
            shockTime = 0;
            windup = 0;
        }
    }
}
