using UnityEngine;
using UnityEngine.AI;

namespace CubeRift
{
    [RequireComponent(typeof(NavMeshAgent), typeof(Health), typeof(EnemyUnit))]
    public sealed class OrcBrain : MonoBehaviour
    {
        private enum BrainState { Idle, Chase, Windup, Followup, Recover, Fracture, Dead }
        private const float RepathInterval = 0.15f;

        [SerializeField] private Health playerHealth;
        [SerializeField] private VoxelActorAnimator animator;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private GameObject attackIndicator;

        private NavMeshAgent agent;
        private Health health;
        private EnemyUnit unit;
        private AshChieftain chief;
        private MotionHistory motion;
        private BrainState state = BrainState.Idle;
        private const float Reach = 2.5f, Facing = .1f, SlamRadius = 3.4f;
        private const float SecondReach = 2.65f, SecondFacing = .05f, SecondDelay = .24f;
        private MeleeWarning warning;
        private Vector3 indicatorBaseScale;
        private float timer;
        private float pathTimer;
        private float attackDamage = 20f;
        private float windupDuration = 0.85f, activeWindup;
        private bool eliteModifiersApplied;

        private bool EliteGuard => unit.IsElite && unit.Archetype == EnemyArchetype.OrcGuard;
        private bool Brute => unit.Archetype == EnemyArchetype.OrcBrute;
        private bool EliteBrute => unit.IsElite && Brute;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<Health>();
            unit = GetComponent<EnemyUnit>();
            chief = GetComponent<AshChieftain>();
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

        internal void ConfigureWarning(Material material) =>
            warning = MeleeWarning.Attach(attackIndicator, material);

        private void ShowSwing(float progress)
        {
            if (warning == null)
            {
                attackIndicator.transform.localScale = indicatorBaseScale * (.75f + progress * .35f);
                return;
            }
            bool second = state == BrainState.Followup;
            float radius = EliteBrute ? SlamRadius : second ? SecondReach : Reach;
            float facing = EliteBrute ? -1f : second ? SecondFacing : Facing;
            warning.Draw(transform.position, transform.rotation, radius, facing, progress);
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

        private void Start()
        {
            agent.isStopped = true;
            motion = playerHealth.GetComponent<WarriorController>()?.Motion;
        }

        private void Update()
        {
            if (state == BrainState.Dead) return;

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

            if (chief != null && state != BrainState.Fracture) chief.Cooldown(dt);
            switch (state)
            {
                case BrainState.Idle:
                    state = BrainState.Chase;
                    break;
                case BrainState.Chase:
                    animator.SetMove(agent.velocity.magnitude / Mathf.Max(0.1f, agent.speed));
                    if (chief != null && chief.TryWindup(playerHealth, toPlayer, animator))
                    {
                        agent.isStopped = true;
                        animator.SetMove(0f);
                        state = BrainState.Fracture;
                    }
                    else if (distance <= 2.05f)
                    {
                        BeginWindup();
                    }
                    else
                    {
                        agent.isStopped = false;
                        pathTimer -= dt;
                        if (pathTimer <= 0f)
                        {
                            Vector3 goal = playerHealth.transform.position;
                            if (distance > 3.4f && motion != null)
                            {
                                Vector3 lead = motion.CutOff(toPlayer);
                                if (lead.sqrMagnitude > .12f &&
                                    NavMesh.SamplePosition(goal + lead, out var intercept, .55f, agent.areaMask) &&
                                    !agent.Raycast(intercept.position, out _))
                                    goal = intercept.position;
                            }
                            agent.SetDestination(goal);
                            pathTimer = RepathInterval;
                        }
                    }
                    break;
                case BrainState.Fracture:
                    if (chief.Advance(dt, playerHealth, attackDamage, animator))
                    {
                        state = BrainState.Recover;
                        // The wave has already travelled and its impact animation has finished.
                        timer = .46f;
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
                    // A missed swing should not leave a heavy frozen at the old destination.
                    if (timer <= 0f || (Brute && distance > (EliteBrute ? SlamRadius : Reach) && timer <= .4f))
                    {
                        if (Brute) pathTimer = 0f;
                        state = BrainState.Chase;
                    }
                    break;
            }
        }

        private void BeginWindup()
        {
            state = BrainState.Windup;
            // Repeated same-direction rolls invite a held swing. The warning
            // and animation get exactly the same extra time as the hit test.
            activeWindup = windupDuration + (motion != null && motion.RepeatingDodge ? .16f : 0f);
            timer = activeWindup;
            agent.isStopped = true;
            attackIndicator.SetActive(true);
            ShowSwing(0f);
            animator.TriggerWindup(activeWindup);
        }

        private void UpdateWindup(Vector3 toPlayer, float distance, float dt)
        {
            FacePlayer(toPlayer);
            animator.SetMove(0f);
            timer -= dt;
            float charge = 1f - Mathf.Clamp01(timer / activeWindup);
            ShowSwing(charge);
            if (timer > 0f) return;

            attackIndicator.SetActive(false);
            animator.TriggerAttack();
            if (EliteBrute)
            {
                float slamDamage = attackDamage * 1.15f;
                HeroAbilityEffect.Spawn(transform.position + Vector3.up * 0.06f, SlamRadius,
                    unit.EliteMaterial, new Color(1f, 0.48f, 0.08f), 0.6f);
                bool hit = distance <= SlamRadius;
                if (hit)
                {
                    playerHealth.TakeMeleeDamage(slamDamage);
                    Debug.Log($"ELITE ORC SLAM: player hp={playerHealth.Current:0} damage={slamDamage:0.0} radius=3.4");
                }
                else Debug.Log($"ELITE ORC SLAM: missed distance={distance:0.0} damage={slamDamage:0.0} radius=3.4");
                state = BrainState.Recover;
                timer = .87f;
                return;
            }

            if (distance <= Reach && Vector3.Dot(transform.forward, toPlayer.normalized) > Facing)
            {
                playerHealth.TakeMeleeDamage(attackDamage);
                Debug.Log($"ORC HIT: player hp={playerHealth.Current} damage={attackDamage:0}");
            }
            if (EliteGuard)
            {
                state = BrainState.Followup;
                timer = SecondDelay;
                attackIndicator.SetActive(true);
                ShowSwing(0f);
            }
            else
            {
                state = BrainState.Recover;
                timer = Brute ? .8f : 1f;
            }
        }

        private void UpdateFollowup(Vector3 toPlayer, float distance, float dt)
        {
            FacePlayer(toPlayer);
            animator.SetMove(0f);
            timer -= dt;
            ShowSwing(1f - timer/SecondDelay);
            if (timer > 0f) return;

            attackIndicator.SetActive(false);
            animator.TriggerAttack();
            float followupDamage = attackDamage * 0.65f;
            bool hit = distance <= SecondReach && Vector3.Dot(transform.forward, toPlayer.normalized) > SecondFacing;
            if (hit) playerHealth.TakeMeleeDamage(followupDamage);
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
            if (chief != null) chief.Cancel();
            attackIndicator.SetActive(false);
            animator.enabled = false;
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
