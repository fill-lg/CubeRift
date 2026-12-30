using UnityEngine;
using UnityEngine.AI;

namespace CubeRift
{
    // Bound retreats to this room. A wide NavMesh sample
    // near the exit used to snap a retreat to the far side of the scenery.
    internal sealed class RangedFootwork
    {
        private const float WallClearance = 1.15f;
        private const float SafeDepth = 12.5f - WallClearance;
        private readonly float safeWidth;
        private static readonly float[] Turns = { 0, 40, -40, 76, -76 };
        private readonly NavMeshPath path = new NavMeshPath();
        private readonly RaycastHit[] obstacles = new RaycastHit[24];
        private readonly NavMeshAgent agent;
        private readonly Transform hero;
        private float retreatUntil, restUntil, lastAttempt = -10f;
        private int side = 1;

        internal RangedFootwork(NavMeshAgent actor, Transform player)
        {
            agent = actor;
            safeWidth = actor.GetComponent<EnemyUnit>().ArenaHalfWidth - WallClearance;
            hero = player;
        }

        internal bool CanRetreat => Time.time >= restUntil || Time.time < retreatUntil;

        internal bool Retreat(Vector3 towardHero)
        {
            if (Time.time - lastAttempt > .45f)
            {
                // Commit to one short step. A warrior closing the gap must get a punish window.
                retreatUntil = Time.time + .82f;
                restUntil = retreatUntil + 1.15f;
                side = -side;
            }
            lastAttempt = Time.time;
            Vector3 from = agent.transform.position;
            Vector3 away = towardHero.sqrMagnitude > .001f ? -towardHero.normalized : -agent.transform.forward;
            foreach (float angle in Turns)
            {
                Vector3 desired = from + Quaternion.Euler(0, angle * side, 0) * away * 2.85f;
                desired.x = Mathf.Clamp(desired.x, -safeWidth, safeWidth);
                desired.z = Mathf.Clamp(desired.z, -SafeDepth, SafeDepth);
                if (!TryFloor(desired, out var end) || Vector3.Dot(end-from, away) < .24f) continue;
                if (agent.Raycast(end, out _) || !Clear(from, end) || !VisibleFrom(end)) continue;
                if (Follow(end)) return true;
            }
            agent.ResetPath();
            agent.isStopped = true;
            return false;
        }

        internal void Approach()
        {
            Vector3 center = hero.position;
            center.x = Mathf.Clamp(center.x, -safeWidth, safeWidth);
            center.z = Mathf.Clamp(center.z, -SafeDepth, SafeDepth);
            if (TryFloor(center, out var end) && Follow(end)) return;
            Vector3 near = Vector3.MoveTowards(center, agent.transform.position, 1.6f);
            if (TryFloor(near, out end) && Follow(end)) return;
            agent.ResetPath();
            agent.isStopped = true;
        }

        private bool TryFloor(Vector3 desired, out Vector3 end)
        {
            bool found = NavMesh.SamplePosition(desired, out var hit, .65f, agent.areaMask);
            end = hit.position;
            return found && Mathf.Abs(end.y) < .38f && Mathf.Abs(end.x) <= safeWidth &&
                Mathf.Abs(end.z) <= SafeDepth;
        }

        private bool Clear(Vector3 from, Vector3 end)
        {
            Vector3 move = end - from;
            int n = Physics.CapsuleCastNonAlloc(from + Vector3.up * .62f, from + Vector3.up * 1.36f,
                Mathf.Max(.48f, agent.radius), move.normalized, obstacles, move.magnitude + .1f,
                ~0, QueryTriggerInteraction.Ignore);
            return NoWall(n);
        }

        private bool VisibleFrom(Vector3 end)
        {
            Vector3 eye = end + Vector3.up * 1.3f;
            Vector3 delta = hero.position + Vector3.up * 1.05f - eye;
            return NoWall(Physics.RaycastNonAlloc(eye, delta.normalized, obstacles, delta.magnitude,
                ~0, QueryTriggerInteraction.Ignore));
        }

        private bool NoWall(int n)
        {
            for (int i = 0; i < n; ++i)
            {
                var tr = obstacles[i].transform;
                if (!tr.IsChildOf(hero) && tr.GetComponentInParent<EnemyUnit>() == null) return false;
            }
            return n < obstacles.Length;
        }

        private bool Follow(Vector3 end)
        {
            if (!agent.CalculatePath(end, path) || path.status != NavMeshPathStatus.PathComplete ||
                !agent.SetPath(path)) return false;
            agent.isStopped = false;
            return true;
        }
    }
}
