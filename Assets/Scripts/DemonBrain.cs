using UnityEngine;
using UnityEngine.AI;

namespace CubeRift
{
    [RequireComponent(typeof(NavMeshAgent), typeof(Health), typeof(EnemyUnit))]
    public sealed class DemonBrain : MonoBehaviour
    {
        private enum BrainState { Idle, Chase, Windup, Recover, Dead }
        private const float RepathInterval = 0.16f;

        [SerializeField] private Health playerHealth;
        [SerializeField] private VoxelActorAnimator animator;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private GameObject attackIndicator;
        [SerializeField] private Material projectileMaterial;

        private NavMeshAgent agent;
        private Health health;
        private EnemyUnit unit;
        private readonly RaycastHit[] lineOfSightHits = new RaycastHit[64];
        private BrainState state = BrainState.Idle;
        private Vector3 indicatorBaseScale;
        private const float BruteReach = 3.05f, BruteFacing = .05f, SlamRadius = 3.8f;
        private MeleeWarning warning;

        internal void ConfigureWarning(Material material) =>
            warning = MeleeWarning.Attach(attackIndicator, material);
        private float attackDamage = 18f;
        private float windupDuration = 1f;
        private float timer;
        private float pathTimer;
        private bool eliteModifiersApplied;

        private RangedFootwork footwork;
        private VolleyPlan volley;
        private bool IsCaster => unit.Archetype == EnemyArchetype.DemonCaster;
        private bool EliteCaster => unit.IsElite && IsCaster;
        internal bool PreparingVolley => IsCaster && state == BrainState.Windup;
        private bool EliteBrute => unit.IsElite && unit.Archetype == EnemyArchetype.DemonBrute;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<Health>();
            unit = GetComponent<EnemyUnit>();
            health.Died += Die;
            health.Changed += OnHealthChanged;
            indicatorBaseScale = attackIndicator.transform.localScale;
            attackIndicator.SetActive(false);
            if (IsCaster)
            {
                footwork = new RangedFootwork(agent, playerHealth.transform);
                volley = new VolleyPlan(health, playerHealth, false);
            }
            animator.ConfigureClass(IsCaster ? HeroClass.Mage : HeroClass.Warrior);
        }

        private void Start() => agent.isStopped = true;

        public void ConfigureDifficulty(float damage, float speed, float windup)
        {
            attackDamage = Mathf.Max(1f, damage);
            windupDuration = Mathf.Max(0.45f, windup);
            if (agent == null) agent = GetComponent<NavMeshAgent>();
            ConfigureAgent(speed);
            int pathPhase = Mathf.Abs(Mathf.RoundToInt(transform.position.x * 3f + transform.position.z * 5f));
            pathTimer = RepathInterval * ((pathPhase & 7) / 8f);
        }

        private void ConfigureAgent(float speed)
        {
            agent.speed = speed;
            agent.acceleration = Mathf.Max(18f, speed * 5.5f);
            agent.angularSpeed = 480f + speed * 30f;
        }

        public void ApplyEliteModifiers()
        {
            if (eliteModifiersApplied) return;
            eliteModifiersApplied = true;
            attackDamage *= 1.25f;
            windupDuration = Mathf.Max(0.45f, windupDuration * 0.9f);
            if (agent == null) agent = GetComponent<NavMeshAgent>();
            ConfigureAgent(agent.speed * 1.1f);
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

            switch (state)
            {
                case BrainState.Idle:
                    state = BrainState.Chase;
                    break;
                case BrainState.Chase:
                    UpdateChase(toPlayer, distance, dt);
                    break;
                case BrainState.Windup:
                    UpdateWindup(toPlayer, distance, dt);
                    break;
                case BrainState.Recover:
                    animator.SetMove(0f);
                    timer -= dt;
                    if (timer <= 0f || (!IsCaster && distance > (EliteBrute ? SlamRadius : BruteReach) && timer <= .43f))
                    {
                        if (!IsCaster) pathTimer = 0f;
                        state = BrainState.Chase;
                    }
                    break;
            }
        }

        private void UpdateChase(Vector3 toPlayer, float distance, float dt)
        {
            animator.SetMove(agent.velocity.magnitude / Mathf.Max(0.1f, agent.speed));
            bool canAttack = IsCaster
                ? distance <= 16f && distance >= 4.5f && HasLineOfSight()
                : distance <= 2.55f;
            if (canAttack)
            {
                BeginWindup();
                return;
            }

            pathTimer -= dt;
            if (pathTimer > 0f) return;
            pathTimer = RepathInterval;
            if (IsCaster)
            {
                if (distance < 4.5f && HasLineOfSight())
                {
                    if (!footwork.CanRetreat || !footwork.Retreat(toPlayer)) BeginWindup();
                }
                else footwork.Approach();
                return;
            }
            agent.isStopped = false;
            agent.SetDestination(playerHealth.transform.position);
        }

        private void BeginWindup()
        {
            state = BrainState.Windup;
            timer = windupDuration;
            agent.isStopped = true;
            if (IsCaster) volley.Begin(EliteCaster ? 3 : 1, 10f, 11.5f, 24f);
            else attackIndicator.SetActive(true);
            UpdateWarning(0f);
            animator.TriggerWindup(windupDuration);
        }

        private void UpdateWarning(float progress)
        {
            if (IsCaster) volley.Update(timer, windupDuration);
            else if (warning != null)
                warning.Draw(transform.position, transform.rotation, EliteBrute ? SlamRadius : BruteReach,
                    EliteBrute ? -1f : BruteFacing, progress);
            else
                attackIndicator.transform.localScale = indicatorBaseScale * (.72f + progress * .4f);
        }

        private void UpdateWindup(Vector3 toPlayer, float distance, float dt)
        {
            FacePlayer(toPlayer);
            animator.SetMove(0f);
            timer -= dt;
            float charge = 1f - Mathf.Clamp01(timer / windupDuration);
            UpdateWarning(charge);
            if (timer > 0f) return;

            attackIndicator.SetActive(false);
            animator.TriggerAttack();
            if (IsCaster)
            {
                Cast(distance);
                timer = 1.25f;
            }
            else
            {
                BruteAttack(toPlayer, distance);
                timer = .94f;
            }
            state = BrainState.Recover;
        }

        private void Cast(float distance)
        {
            volley.Fire(EliteCaster ? attackDamage * .8f : attackDamage, ProjectileStyle.Fire, projectileMaterial);
            if (RunSaveSystem.IsQaIsolated)
            {
                if (EliteCaster) Debug.Log($"ELITE TRIPLE CAST: count=3 damage={attackDamage * .8f:0.0} distance={distance:0.0} spread=10");
                else Debug.Log($"DEMON CAST: damage={attackDamage:0} distance={distance:0.0}");
            }
        }

        private void BruteAttack(Vector3 toPlayer, float distance)
        {
            if (EliteBrute)
            {
                float slamDamage = attackDamage * 1.2f;
                HeroAbilityEffect.Spawn(transform.position + Vector3.up * 0.06f, SlamRadius,
                    unit.EliteMaterial, new Color(1f, 0.3f, 0.08f), 0.65f);
                bool hit = distance <= SlamRadius;
                if (hit)
                {
                    playerHealth.TakeMeleeDamage(slamDamage);
                    Debug.Log($"ELITE DEMON SLAM: player hp={playerHealth.Current:0} damage={slamDamage:0.0} radius=3.8");
                }
                else Debug.Log($"ELITE DEMON SLAM: missed distance={distance:0.0} damage={slamDamage:0.0} radius=3.8");
                return;
            }

            if (distance <= BruteReach && Vector3.Dot(transform.forward, toPlayer.normalized) > BruteFacing)
            {
                playerHealth.TakeMeleeDamage(attackDamage);
                Debug.Log($"DEMON BRUTE HIT: player hp={playerHealth.Current} damage={attackDamage:0}");
            }
        }

        private bool HasLineOfSight()
        {
            Vector3 origin = transform.position + Vector3.up * 1.4f;
            Vector3 target = playerHealth.transform.position + Vector3.up * 1.05f;
            int hitCount = Physics.RaycastNonAlloc(origin, (target - origin).normalized, lineOfSightHits,
                Vector3.Distance(origin, target) + 0.15f, ~0, QueryTriggerInteraction.Ignore);
            float nearestDistance = float.MaxValue;
            bool visible = false;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = lineOfSightHits[i];
                if (hit.distance >= nearestDistance || hit.collider.transform.IsChildOf(transform)) continue;
                Health hitHealth = hit.collider.GetComponentInParent<Health>();
                if (hitHealth != null && hitHealth.GetComponent<EnemyUnit>() != null) continue;
                nearestDistance = hit.distance;
                visible = hitHealth == playerHealth;
            }
            return visible;
        }

        private void FacePlayer(Vector3 toPlayer)
        {
            if (toPlayer.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(toPlayer.normalized, Vector3.up), 400f * Time.deltaTime);
        }

        private void OnHealthChanged(float current, float maximum)
        {
            if (current < maximum && current > 0f) animator.TriggerHit();
        }

        private void Die(Health deadHealth)
        {
            state = BrainState.Dead;
            volley?.Hide();
            attackIndicator.SetActive(false);
            animator.enabled = false;
            if (agent.isOnNavMesh) agent.isStopped = true;
            agent.enabled = false;
            foreach (Collider collider in GetComponents<Collider>()) collider.enabled = false;
        }

        private void OnDestroy()
        {
            volley?.Release();
            if (health != null)
            {
                health.Died -= Die;
                health.Changed -= OnHealthChanged;
            }
        }

        public string QaTel() =>
            $"hp={health.Current:0}/{health.Maximum:0} kind={unit.Archetype} elite={(unit.IsElite ? 1 : 0)} ai={state} nav={(agent.isOnNavMesh ? 1 : 0)} damage={attackDamage:0.0} speed={agent.speed:0.00}";
    }
}
