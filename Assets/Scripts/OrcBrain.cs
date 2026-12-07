using UnityEngine;
using UnityEngine.AI;

namespace CubeRift
{
    [RequireComponent(typeof(NavMeshAgent), typeof(Health), typeof(EnemyUnit))]
    public sealed class OrcBrain : MonoBehaviour
    {
        private enum BrainState { Idle, Chase, Windup, Followup, Recover, Dead }
        private const float RepathInterval = 0.15f;

        [SerializeField] private Health playerHealth;
        [SerializeField] private VoxelActorAnimator animator;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private GameObject attackIndicator;

        private NavMeshAgent agent;
        private Health health;
        private EnemyUnit unit;
        private BrainState state = BrainState.Idle;
        private Vector3 indicatorBaseScale;
        private float timer;
        private float pathTimer;
        private float attackDamage = 20f;
        private float windupDuration = 0.85f;
        private bool eliteModifiersApplied;

        private bool EliteGuard => unit.IsElite && unit.Archetype == EnemyArchetype.OrcGuard;
        private bool EliteBrute => unit.IsElite && unit.Archetype == EnemyArchetype.OrcBrute;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<Health>();
            unit = GetComponent<EnemyUnit>();
            health.Died += Die;
            health.Changed += OnHealthChanged;
            indicatorBaseScale = attackIndicator.transform.localScale;
            attackIndicator.SetActive(false);
        }

        public void ConfigureDifficulty(float damage, float speed, float windup)
        {
            attackDamage = Mathf.Max(1f, damage);
            windupDuration = Mathf.Max(0.4f, windup);
            if (agent == null) agent = GetComponent<NavMeshAgent>();
            ConfigureAgent(speed);
            int pathPhase = Mathf.Abs(Mathf.RoundToInt(transform.position.x * 3f + transform.position.z * 5f));
            pathTimer = RepathInterval * ((pathPhase & 7) / 8f);
        }

        private void ConfigureAgent(float speed)
        {
            agent.speed = speed;
            agent.acceleration = Mathf.Max(18f, speed * 5.5f);
            agent.angularSpeed = 540f + speed * 30f;
        }

        public void ApplyEliteModifiers()
        {
            if (eliteModifiersApplied) return;
            eliteModifiersApplied = true;
            attackDamage *= 1.25f;
            windupDuration = Mathf.Max(0.4f, windupDuration * 0.9f);
            if (agent == null) agent = GetComponent<NavMeshAgent>();
            ConfigureAgent(agent.speed * 1.1f);
        }

        private void Start() => agent.isStopped = true;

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
                    animator.SetMove(agent.velocity.magnitude / Mathf.Max(0.1f, agent.speed));
                    if (distance <= 2.05f)
                    {
                        BeginWindup();
                    }
                    else
                    {
                        agent.isStopped = false;
                        pathTimer -= dt;
                        if (pathTimer <= 0f)
                        {
                            agent.SetDestination(playerHealth.transform.position);
                            pathTimer = RepathInterval;
                        }
                    }
                    break;
                case BrainState.Windup:
                    UpdateWindup(toPlayer, distance, dt);
                    break;
                case BrainState.Followup:
                    UpdateFollowup(toPlayer, distance, dt);
                    break;
                case BrainState.Recover:
                    animator.SetMove(0f);
                    timer -= dt;
                    if (timer <= 0f) state = BrainState.Chase;
                    break;
            }
        }

        private void BeginWindup()
        {
            state = BrainState.Windup;
            timer = windupDuration;
            agent.isStopped = true;
            attackIndicator.SetActive(true);
            animator.TriggerWindup(windupDuration);
        }

        private void UpdateWindup(Vector3 toPlayer, float distance, float dt)
        {
            FacePlayer(toPlayer);
            animator.SetMove(0f);
            timer -= dt;
            float charge = 1f - Mathf.Clamp01(timer / windupDuration);
            attackIndicator.transform.localScale = indicatorBaseScale * (0.75f + charge * 0.35f + Mathf.Sin(timer * 24f) * 0.025f);
            if (timer > 0f) return;

            attackIndicator.SetActive(false);
            animator.TriggerAttack();
            if (EliteBrute)
            {
                float slamDamage = attackDamage * 1.15f;
                HeroAbilityEffect.Spawn(transform.position + Vector3.up * 0.06f, 3.4f,
                    unit.EliteMaterial, new Color(1f, 0.48f, 0.08f), 0.6f);
                bool hit = distance <= 3.4f;
                if (hit)
                {
                    playerHealth.TakeDamage(slamDamage);
                    Debug.Log($"ELITE ORC SLAM: player hp={playerHealth.Current:0} damage={slamDamage:0.0} radius=3.4");
                }
                else Debug.Log($"ELITE ORC SLAM: missed distance={distance:0.0} damage={slamDamage:0.0} radius=3.4");
                state = BrainState.Recover;
                timer = 1.15f;
                return;
            }

            if (distance <= 2.5f && Vector3.Dot(transform.forward, toPlayer.normalized) > 0.1f)
            {
                playerHealth.TakeDamage(attackDamage);
                Debug.Log($"ORC HIT: player hp={playerHealth.Current} damage={attackDamage:0}");
            }
            if (EliteGuard)
            {
                state = BrainState.Followup;
                timer = 0.24f;
                attackIndicator.SetActive(true);
            }
            else
            {
                state = BrainState.Recover;
                timer = 1f;
            }
        }

        private void UpdateFollowup(Vector3 toPlayer, float distance, float dt)
        {
            FacePlayer(toPlayer);
            animator.SetMove(0f);
            timer -= dt;
            attackIndicator.transform.localScale = indicatorBaseScale * (0.82f + Mathf.Sin(timer * 32f) * 0.04f);
            if (timer > 0f) return;

            attackIndicator.SetActive(false);
            animator.TriggerAttack();
            float followupDamage = attackDamage * 0.65f;
            bool hit = distance <= 2.65f && Vector3.Dot(transform.forward, toPlayer.normalized) > 0.05f;
            if (hit) playerHealth.TakeDamage(followupDamage);
            Debug.Log($"ORC ELITE FOLLOWUP: hit={(hit ? 1 : 0)} player hp={playerHealth.Current:0} damage={followupDamage:0.0}");
            state = BrainState.Recover;
            timer = 1f;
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

        private void Die(Health deadHealth)
        {
            state = BrainState.Dead;
            attackIndicator.SetActive(false);
            animator.enabled = false;
            visualRoot.localRotation = Quaternion.Euler(82f, 0f, 0f);
            if (agent.isOnNavMesh) agent.isStopped = true;
            agent.enabled = false;
            foreach (Collider collider in GetComponents<Collider>()) collider.enabled = false;
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.Died -= Die;
                health.Changed -= OnHealthChanged;
            }
        }

        public string QaTel() => $"hp={health.Current:0}/{health.Maximum:0} shield={health.CurrentShield:0} absorbed={health.TotalShieldAbsorbed:0} elite={(unit.IsElite ? 1 : 0)} ai={state} nav={(agent.isOnNavMesh ? 1 : 0)} damage={attackDamage:0.0} speed={agent.speed:0.00}";
    }
}
