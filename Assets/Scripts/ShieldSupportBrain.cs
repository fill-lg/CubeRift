using UnityEngine;
using UnityEngine.AI;

namespace CubeRift
{
    [RequireComponent(typeof(NavMeshAgent), typeof(Health), typeof(EnemyUnit))]
    public sealed class ShieldSupportBrain : MonoBehaviour
    {
        private enum BrainState { Idle, Position, AttackWindup, AttackRecover, ShieldChannel, Dead }

        private const float RepathInterval = 0.18f;
        private const float ShieldCooldownDuration = 9f;
        private const float ShieldChannelDuration = 0.75f;
        private const float ShieldSelectionRadius = 8f;
        private const float ShieldChannelRadius = 10f;
        private const float ShieldDuration = 4f;
        private const float MinimumPlayerDistance = 6f;
        private const float MaximumPlayerDistance = 10f;
        private static readonly Color ShieldCyan = new Color(0.18f, 0.95f, 1f, 1f);

        [SerializeField] private Health playerHealth;
        [SerializeField] private VoxelActorAnimator animator;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private GameObject attackIndicator;
        [SerializeField] private Material shieldMaterial;
        [SerializeField] private EnemySpecialCoordinator coordinator;

        private readonly RaycastHit[] lineOfSightHits = new RaycastHit[64];
        private NavMeshAgent agent;
        private Health health;
        private EnemyUnit unit;
        private BrainState state = BrainState.Idle;
        private Vector3 indicatorBaseScale = Vector3.one;
        private Renderer[] indicatorRenderers = new Renderer[0];
        private Material[][] indicatorOriginalMaterials = new Material[0][];
        private Health shieldTarget;
        private string shieldTargetName = "None";
        private float attackDamage = 12f;
        private float moveSpeed = 3f;
        private float windupDuration = 0.8f;
        private float shieldAmount = 35f;
        private float timer;
        private float pathTimer;
        private float attackCooldown = 2.8f;
        private float shieldCooldown = 1f;
        private bool eliteModifiersApplied;
        private bool ownsSpecial;
        private bool destroying;

        public int ShieldsGranted { get; private set; }
        public string TargetName => IsChanneling ? shieldTargetName : "None";
        public bool IsChanneling => state == BrainState.ShieldChannel;
        public Health ShieldTarget => shieldTarget;

        private bool AgentReady => agent != null && agent.enabled && agent.isOnNavMesh;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<Health>();
            unit = GetComponent<EnemyUnit>();
            health.Died += Die;
            health.Changed += OnHealthChanged;
            CacheIndicator();
            HideIndicator();
            animator?.ConfigureClass(HeroClass.Mage);
        }

        private void Start() => StopAgent();

        public void Configure(Health player, VoxelActorAnimator actorAnimator, Transform root,
            GameObject indicator, Material glowMaterial, float damage, float speed, float windup,
            EnemySpecialCoordinator specialCoordinator)
        {
            CancelChannel("reconfigure");
            HideIndicator();

            playerHealth = player;
            animator = actorAnimator;
            visualRoot = root;
            attackIndicator = indicator;
            shieldMaterial = glowMaterial;
            coordinator = specialCoordinator;
            attackDamage = Mathf.Max(1f, damage);
            moveSpeed = Mathf.Max(0.1f, speed);
            windupDuration = Mathf.Max(0.45f, windup);

            if (agent == null) agent = GetComponent<NavMeshAgent>();
            if (health == null) health = GetComponent<Health>();
            if (unit == null) unit = GetComponent<EnemyUnit>();
            ConfigureAgent(moveSpeed);
            CacheIndicator();
            HideIndicator();
            animator?.ConfigureClass(HeroClass.Mage);

            int pathPhase = Mathf.Abs(Mathf.RoundToInt(transform.position.x * 3f + transform.position.z * 5f));
            pathTimer = RepathInterval * ((pathPhase & 7) / 8f);
        }

        public void ApplyEliteModifiers()
        {
            if (eliteModifiersApplied) return;
            eliteModifiersApplied = true;
            attackDamage *= 1.25f;
            moveSpeed *= 1.1f;
            windupDuration = Mathf.Max(0.45f, windupDuration * 0.9f);
            shieldAmount = 45f;
            if (agent == null) agent = GetComponent<NavMeshAgent>();
            ConfigureAgent(moveSpeed);
        }

        private void ConfigureAgent(float speed)
        {
            if (agent == null) return;
            agent.speed = Mathf.Max(0.1f, speed);
            agent.acceleration = Mathf.Max(18f, agent.speed * 5.5f);
            agent.angularSpeed = 480f + agent.speed * 30f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (state == BrainState.Dead)
            {
                if (visualRoot != null)
                    visualRoot.localRotation = Quaternion.Lerp(visualRoot.localRotation,
                        Quaternion.Euler(82f, 0f, 0f), Mathf.Clamp01(8f * dt));
                return;
            }

            if (playerHealth == null && GameFlow.Instance != null)
                playerHealth = GameFlow.Instance.PlayerHealth;

            if (GameFlow.Instance == null || GameFlow.Instance.State != GameState.Playing ||
                playerHealth == null || playerHealth.IsDead)
            {
                CancelChannel("game_unavailable");
                StopAgent();
                animator?.SetMove(0f);
                return;
            }

            if (!AgentReady)
            {
                CancelChannel("navmesh_lost");
                animator?.SetMove(0f);
                return;
            }
            if (dt <= 0f) return;

            attackCooldown = Mathf.Max(0f, attackCooldown - dt);
            shieldCooldown = Mathf.Max(0f, shieldCooldown - dt);
            Vector3 toPlayer = playerHealth.transform.position - transform.position;
            toPlayer.y = 0f;
            float playerDistance = toPlayer.magnitude;

            switch (state)
            {
                case BrainState.Idle:
                    state = BrainState.Position;
                    break;
                case BrainState.Position:
                    UpdatePosition(toPlayer, playerDistance, dt);
                    break;
                case BrainState.AttackWindup:
                    UpdateAttackWindup(toPlayer, playerDistance, dt);
                    break;
                case BrainState.AttackRecover:
                    StopAgent();
                    animator?.SetMove(0f);
                    timer -= dt;
                    if (timer <= 0f) state = BrainState.Position;
                    break;
                case BrainState.ShieldChannel:
                    UpdateShieldChannel(dt);
                    break;
            }
        }

        private void UpdatePosition(Vector3 toPlayer, float playerDistance, float dt)
        {
            if (shieldCooldown <= 0f)
            {
                Health candidate = FindShieldTarget();
                if (candidate != null && TryBeginShield(candidate)) return;
                shieldCooldown = candidate != null ? 0.5f : 0.75f;
            }

            if (attackCooldown <= 0f && playerDistance >= 4.5f && playerDistance <= 15f && HasLineOfSight())
            {
                BeginAttackWindup();
                return;
            }

            bool shouldMove = playerDistance < MinimumPlayerDistance || playerDistance > MaximumPlayerDistance;
            if (!shouldMove)
            {
                StopAgent();
                animator?.SetMove(0f);
                FaceDirection(toPlayer, dt, 280f);
                return;
            }

            agent.isStopped = false;
            pathTimer -= dt;
            if (pathTimer <= 0f)
            {
                pathTimer = RepathInterval;
                Vector3 desired;
                if (playerDistance < MinimumPlayerDistance)
                {
                    Vector3 away = toPlayer.sqrMagnitude > 0.001f ? -toPlayer.normalized : -transform.forward;
                    desired = transform.position + away * 4f;
                    if (NavMesh.SamplePosition(desired, out NavMeshHit retreatHit, 4f, NavMesh.AllAreas))
                        desired = retreatHit.position;
                }
                else
                {
                    Vector3 towardPlayer = toPlayer.sqrMagnitude > 0.001f ? toPlayer.normalized : transform.forward;
                    desired = playerHealth.transform.position - towardPlayer * 8f;
                    if (!NavMesh.SamplePosition(desired, out NavMeshHit approachHit, 4f, NavMesh.AllAreas))
                        desired = playerHealth.transform.position;
                    else desired = approachHit.position;
                }
                agent.SetDestination(desired);
            }
            animator?.SetMove(agent.velocity.magnitude / Mathf.Max(0.1f, agent.speed));
        }

        private Health FindShieldTarget()
        {
            Health best = null;
            float bestDistance = float.MaxValue;
            bool bestWounded = false;
            foreach (Health candidate in FindObjectsByType<Health>(FindObjectsInactive.Exclude))
            {
                if (!IsEligibleShieldTarget(candidate, ShieldSelectionRadius)) continue;
                bool wounded = candidate.Current < candidate.Maximum;
                float distance = PlanarDistance(candidate.transform.position, transform.position);
                if (best != null && (bestWounded && !wounded || wounded == bestWounded && distance >= bestDistance))
                    continue;
                best = candidate;
                bestDistance = distance;
                bestWounded = wounded;
            }
            return best;
        }

        private bool IsEligibleShieldTarget(Health candidate, float radius)
        {
            if (candidate == null || candidate == health || candidate.IsDead || HasShield(candidate)) return false;
            if (candidate.GetComponent<EnemyUnit>() == null || candidate.GetComponent<ShieldSupportBrain>() != null)
                return false;
            return PlanarDistance(candidate.transform.position, transform.position) <= radius;
        }

        private bool TryBeginShield(Health target)
        {
            if (coordinator == null || !coordinator.TryBeginSpecial(this)) return false;

            shieldTarget = target;
            shieldTargetName = target.name;
            ownsSpecial = true;
            state = BrainState.ShieldChannel;
            timer = ShieldChannelDuration;
            target.Died += OnShieldTargetDied;
            target.Changed += OnShieldTargetChanged;
            StopAgent();
            animator?.SetMove(0f);
            animator?.TriggerWindup(ShieldChannelDuration);
            SetIndicatorMaterial(shieldMaterial);
            ShowIndicator();
            Debug.Log($"SUPPORT SHIELD: begin target={shieldTargetName} channel={ShieldChannelDuration:0.00}", this);
            return true;
        }

        private void UpdateShieldChannel(float dt)
        {
            if (!IsEligibleShieldTarget(shieldTarget, ShieldChannelRadius))
            {
                CancelChannel("target_invalid");
                return;
            }

            Vector3 toTarget = shieldTarget.transform.position - transform.position;
            toTarget.y = 0f;
            FaceDirection(toTarget, dt, 420f);
            StopAgent();
            animator?.SetMove(0f);
            timer -= dt;
            UpdateIndicator(ShieldChannelDuration);
            if (timer > 0f) return;

            Health target = shieldTarget;
            string targetName = shieldTargetName;
            state = BrainState.Position;
            UnsubscribeShieldTarget();
            shieldTarget = null;
            shieldTargetName = "None";
            HideIndicator();
            ReleaseSpecial();
            shieldCooldown = ShieldCooldownDuration;

            target.AddShield(shieldAmount, ShieldDuration);
            ShieldsGranted++;
            animator?.TriggerAttack();
            HeroAbilityEffect.Spawn(target.transform.position + Vector3.up * 0.06f, 1.55f,
                shieldMaterial, ShieldCyan, 0.55f);
            Debug.Log($"SUPPORT SHIELD: granted target={targetName} amount={shieldAmount:0} duration={ShieldDuration:0} total={ShieldsGranted}", this);
        }

        private void CancelChannel(string reason)
        {
            bool wasChanneling = state == BrainState.ShieldChannel || ownsSpecial || shieldTarget != null;
            if (!wasChanneling) return;

            string targetName = shieldTargetName;
            UnsubscribeShieldTarget();
            shieldTarget = null;
            shieldTargetName = "None";
            HideIndicator();
            ReleaseSpecial();
            shieldCooldown = Mathf.Max(shieldCooldown, 1f);
            if (state != BrainState.Dead && !destroying) state = BrainState.Position;
            Debug.Log($"SUPPORT SHIELD CANCEL: target={targetName} reason={reason}", this);
        }

        private void ReleaseSpecial()
        {
            if (!ownsSpecial) return;
            ownsSpecial = false;
            if (coordinator != null) coordinator.EndSpecial(this);
        }

        private void UnsubscribeShieldTarget()
        {
            if (shieldTarget == null) return;
            shieldTarget.Died -= OnShieldTargetDied;
            shieldTarget.Changed -= OnShieldTargetChanged;
        }

        private void OnShieldTargetDied(Health deadHealth) => CancelChannel("target_died");

        private void OnShieldTargetChanged(float current, float maximum)
        {
            if (state != BrainState.ShieldChannel) return;
            if (shieldTarget == null || shieldTarget.IsDead)
                CancelChannel("target_died");
            else if (HasShield(shieldTarget))
                CancelChannel("target_already_shielded");
            else if (PlanarDistance(shieldTarget.transform.position, transform.position) > ShieldChannelRadius)
                CancelChannel("target_out_of_range");
        }

        private static bool HasShield(Health target) => target != null && target.CurrentShield > 0f;

        private void BeginAttackWindup()
        {
            state = BrainState.AttackWindup;
            timer = windupDuration;
            StopAgent();
            RestoreIndicatorMaterials();
            ShowIndicator();
            animator?.TriggerWindup(windupDuration);
        }

        private void UpdateAttackWindup(Vector3 toPlayer, float playerDistance, float dt)
        {
            FaceDirection(toPlayer, dt, 400f);
            StopAgent();
            animator?.SetMove(0f);
            timer -= dt;
            UpdateIndicator(windupDuration);
            if (timer > 0f) return;

            HideIndicator();
            animator?.TriggerAttack();
            if (playerDistance <= 16f && HasLineOfSight()) Cast();
            attackCooldown = 3.4f;
            timer = 0.75f;
            state = BrainState.AttackRecover;
        }

        private void Cast()
        {
            Vector3 origin = transform.position + Vector3.up * 1.4f + transform.forward * 0.65f;
            Vector3 target = playerHealth.transform.position + Vector3.up * 1.05f;
            Vector3 direction = (target - origin).normalized;
            CombatProjectile.Spawn(health, false, origin, direction, 11.5f, attackDamage, 24f, 0f,
                ProjectileStyle.Arcane, shieldMaterial);
        }

        private bool HasLineOfSight()
        {
            if (playerHealth == null) return false;
            Vector3 origin = transform.position + Vector3.up * 1.4f;
            Vector3 target = playerHealth.transform.position + Vector3.up * 1.05f;
            Vector3 offset = target - origin;
            float distance = offset.magnitude;
            if (distance <= 0.0001f) return true;

            int hitCount = Physics.RaycastNonAlloc(origin, offset / distance, lineOfSightHits,
                distance + 0.15f, ~0, QueryTriggerInteraction.Ignore);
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

        private void FaceDirection(Vector3 direction, float dt, float degreesPerSecond)
        {
            if (direction.sqrMagnitude <= 0.001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(direction.normalized, Vector3.up), degreesPerSecond * dt);
        }

        private void CacheIndicator()
        {
            indicatorBaseScale = attackIndicator != null ? attackIndicator.transform.localScale : Vector3.one;
            if (attackIndicator == null)
            {
                indicatorRenderers = new Renderer[0];
                indicatorOriginalMaterials = new Material[0][];
                return;
            }

            indicatorRenderers = attackIndicator.GetComponentsInChildren<Renderer>(true);
            indicatorOriginalMaterials = new Material[indicatorRenderers.Length][];
            for (int i = 0; i < indicatorRenderers.Length; i++)
                indicatorOriginalMaterials[i] = indicatorRenderers[i].sharedMaterials;
        }

        private void ShowIndicator()
        {
            if (attackIndicator == null) return;
            attackIndicator.SetActive(true);
            attackIndicator.transform.localScale = indicatorBaseScale * 0.72f;
        }

        private void UpdateIndicator(float duration)
        {
            if (attackIndicator == null || duration <= 0f) return;
            float charge = 1f - Mathf.Clamp01(timer / duration);
            attackIndicator.transform.localScale = indicatorBaseScale *
                (0.72f + charge * 0.42f + Mathf.Sin(charge * 24f) * 0.025f);
        }

        private void HideIndicator()
        {
            RestoreIndicatorMaterials();
            if (attackIndicator == null) return;
            attackIndicator.SetActive(false);
            attackIndicator.transform.localScale = indicatorBaseScale;
        }

        private void SetIndicatorMaterial(Material material)
        {
            if (material == null) return;
            for (int i = 0; i < indicatorRenderers.Length; i++)
            {
                if (indicatorRenderers[i] == null) continue;
                Material[] materials = indicatorRenderers[i].sharedMaterials;
                for (int j = 0; j < materials.Length; j++) materials[j] = material;
                indicatorRenderers[i].sharedMaterials = materials;
            }
        }

        private void RestoreIndicatorMaterials()
        {
            for (int i = 0; i < indicatorRenderers.Length; i++)
                if (indicatorRenderers[i] != null)
                    indicatorRenderers[i].sharedMaterials = indicatorOriginalMaterials[i];
        }

        private void OnHealthChanged(float current, float maximum)
        {
            if (state != BrainState.Dead && current < maximum && current > 0f)
                animator?.TriggerHit();
        }

        private void Die(Health deadHealth)
        {
            if (state == BrainState.Dead) return;
            state = BrainState.Dead;
            CancelChannel("dead");
            if (health != null)
            {
                health.Died -= Die;
                health.Changed -= OnHealthChanged;
            }
            UnsubscribeShieldTarget();
            HideIndicator();
            StopAgent();

            if (animator != null)
            {
                animator?.SetMove(0f);
                animator.enabled = false;
            }
            if (visualRoot != null) visualRoot.localRotation = Quaternion.Euler(82f, 0f, 0f);
            if (agent != null) agent.enabled = false;
            Collider[] colliders = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = false;
        }

        private void OnDestroy()
        {
            destroying = true;
            CancelChannel("destroy");
            UnsubscribeShieldTarget();
            if (health != null)
            {
                health.Died -= Die;
                health.Changed -= OnHealthChanged;
            }
            HideIndicator();
        }

        private void StopAgent()
        {
            if (AgentReady) agent.isStopped = true;
        }

        private static float PlanarDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        public string QaTel() =>
            $"hp={(health != null ? health.Current : 0f):0}/{(health != null ? health.Maximum : 0f):0} " +
            $"shield_target={TargetName} shields_granted={ShieldsGranted} ai={state} nav={(AgentReady ? 1 : 0)} " +
            $"cooldown={shieldCooldown:0.00} speed={(agent != null ? agent.speed : 0f):0.00} " +
            $"damage={attackDamage:0.0} elite={(unit != null && unit.IsElite ? 1 : 0)} " +
            $"{(coordinator != null ? coordinator.QaTel() : "special_owner=None")}";
    }
}
