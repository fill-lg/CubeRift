using UnityEngine;
using UnityEngine.AI;

namespace CubeRift
{
    [RequireComponent(typeof(NavMeshAgent), typeof(Health))]
    public sealed class OrcBrain : MonoBehaviour
    {
        private enum BrainState { Idle, Chase, Windup, Recover, Dead }

        [SerializeField] private Health playerHealth;
        [SerializeField] private VoxelActorAnimator animator;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private GameObject attackIndicator;

        private NavMeshAgent agent;
        private Health health;
        private BrainState state = BrainState.Idle;
        private float timer;
        private float pathTimer;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<Health>();
            health.Died += Die;
            health.Changed += OnHealthChanged;
            attackIndicator.SetActive(false);
        }

        private void Start()
        {
            agent.isStopped = true;
        }

        private void Update()
        {
            if (state == BrainState.Dead)
            {
                visualRoot.localRotation = Quaternion.Lerp(visualRoot.localRotation,
                    Quaternion.Euler(82f, 0f, 0f), 8f * Time.deltaTime);
                return;
            }

            if (GameFlow.Instance == null || GameFlow.Instance.State != GameState.Playing || playerHealth.IsDead)
            {
                if (agent.isOnNavMesh) agent.isStopped = true;
                animator.SetMove(0f);
                return;
            }

            if (!agent.isOnNavMesh) return;
            float dt = Time.deltaTime;
            Vector3 toPlayer = playerHealth.transform.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;

            switch (state)
            {
                case BrainState.Idle:
                    state = BrainState.Chase;
                    break;
                case BrainState.Chase:
                    animator.SetMove(agent.velocity.magnitude / agent.speed);
                    if (distance <= 2.05f)
                    {
                        state = BrainState.Windup;
                        timer = 0.85f;
                        agent.isStopped = true;
                        attackIndicator.SetActive(true);
                    }
                    else
                    {
                        agent.isStopped = false;
                        pathTimer -= dt;
                        if (pathTimer <= 0f)
                        {
                            agent.SetDestination(playerHealth.transform.position);
                            pathTimer = 0.15f;
                        }
                    }
                    break;
                case BrainState.Windup:
                    FacePlayer(toPlayer);
                    animator.SetMove(0f);
                    timer -= dt;
                    attackIndicator.transform.localScale = Vector3.one * (1f + Mathf.Sin(timer * 24f) * 0.08f);
                    if (timer <= 0f)
                    {
                        attackIndicator.SetActive(false);
                        animator.TriggerAttack();
                        if (distance <= 2.5f && Vector3.Dot(transform.forward, toPlayer.normalized) > 0.1f)
                        {
                            playerHealth.TakeDamage(20f);
                            Debug.Log($"ORC HIT: player hp={playerHealth.Current}");
                        }
                        state = BrainState.Recover;
                        timer = 1f;
                    }
                    break;
                case BrainState.Recover:
                    animator.SetMove(0f);
                    timer -= dt;
                    if (timer <= 0f) state = BrainState.Chase;
                    break;
            }
        }

        private void FacePlayer(Vector3 toPlayer)
        {
            if (toPlayer.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(toPlayer.normalized, Vector3.up), 420f * Time.deltaTime);
        }

        private void OnHealthChanged(float current, float maximum)
        {
            if (current < maximum && current > 0f) animator.TriggerHit();
        }

        private void Die()
        {
            state = BrainState.Dead;
            attackIndicator.SetActive(false);
            animator.enabled = false;
            visualRoot.localRotation = Quaternion.Euler(82f, 0f, 0f);
            if (agent.isOnNavMesh) agent.isStopped = true;
            agent.enabled = false;
            foreach (Collider collider in GetComponents<Collider>()) collider.enabled = false;
        }

        public string QaTel() => $"hp={health.Current:0} ai={state} nav={(agent.isOnNavMesh ? 1 : 0)}";
    }
}
