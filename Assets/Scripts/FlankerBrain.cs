using UnityEngine;
using UnityEngine.AI;

namespace CubeRift
{
    [RequireComponent(typeof(NavMeshAgent), typeof(Health), typeof(EnemyUnit))]
    public sealed class FlankerBrain : MonoBehaviour
    {
        private enum BrainState { Idle, Chase, DashWindup, Dash, MeleeWindup, Recover, Dead }

        private const float RepathInterval = 0.15f;
        private const float FlankDecisionInterval = 1.15f;
        private const float DashCooldownDuration = 4.5f;
        private const float DashMoveSpeed = 13f;
        private const float DashRecoveryDuration = 0.8f;
        private const float MeleeRange = 1.85f;
        private const float DashMinimumRange = 3.2f;
        private const float DashMaximumRange = 9.5f;
        private static readonly Color Coral = new Color(1f, 0.38f, 0.3f, 1f);

        [SerializeField] private Health playerHealth;
        [SerializeField] private VoxelActorAnimator animator;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private GameObject attackIndicator;
        [SerializeField] private Material dashMaterial;

        private NavMeshAgent agent;
        private Health health;
        private EnemyUnit unit;
        private EnemySpecialCoordinator coordinator;
        private BrainState state = BrainState.Idle;
        private NavMeshPath dashPath;
        private Renderer[] indicatorRenderers;
        private Material[] indicatorOriginalMaterials;
        private Material dashTelegraphMaterial;
        private Vector3 indicatorBaseScale = Vector3.one;
        private Vector3 chaseFlankDestination;
        private float attackDamage = 16f;
        private float baseMoveSpeed = 6.8f;
        private float windupDuration = 0.55f;
        private float timer;
        private float pathTimer;
        private float flankDecisionTimer;
        private float dashCooldown;
        private float dashTimeout;
        private int flankSide = 1;
        private int flankAttempt;
        private bool hasChaseFlankDestination;
        private bool eliteModifiersApplied;
        private bool specialOwned;
        private bool dashDamageChecked;
        private bool pathValid;

        public int DashesStarted { get; private set; }
        public int DashHits { get; private set; }
        public bool IsDashing { get; private set; }
        public Vector3 LastFlankDestination { get; private set; }

        private bool OnNavMesh => agent != null && agent.enabled && agent.isOnNavMesh;
        private bool SpecialState => state == BrainState.DashWindup || state == BrainState.Dash;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<Health>();
            unit = GetComponent<EnemyUnit>();
            agent.autoTraverseOffMeshLink = false;
            agent.stoppingDistance = 0f;
            health.Died += Die;
            health.Changed += OnHealthChanged;
        }

        private void Start()
        {
            if (OnNavMesh) agent.isStopped = true;
        }

        public void Configure(Health player, VoxelActorAnimator actorAnimator, Transform actorVisualRoot,
            GameObject indicator, Material material, float damage, float speed, float windup,
            EnemySpecialCoordinator specialCoordinator)
        {
            playerHealth = player;
            animator = actorAnimator;
            visualRoot = actorVisualRoot;
            attackIndicator = indicator;
            dashMaterial = material;
            coordinator = specialCoordinator;
            attackDamage = Mathf.Max(1f, damage);
            baseMoveSpeed = Mathf.Max(0.1f, speed);
            windupDuration = Mathf.Max(0.45f, windup);

            if (agent == null) agent = GetComponent<NavMeshAgent>();
            ConfigureAgent(baseMoveSpeed);
            agent.autoTraverseOffMeshLink = false;
            agent.stoppingDistance = 0f;
            if (animator != null) animator.ConfigureClass(HeroClass.Warrior);

            if (attackIndicator != null)
            {
                indicatorBaseScale = attackIndicator.transform.localScale;
                indicatorRenderers = attackIndicator.GetComponentsInChildren<Renderer>(true);
                indicatorOriginalMaterials = new Material[indicatorRenderers.Length];
                for (int i = 0; i < indicatorRenderers.Length; i++)
                    indicatorOriginalMaterials[i] = indicatorRenderers[i].sharedMaterial;
                attackIndicator.SetActive(false);
            }

            if (dashMaterial != null)
            {
                dashTelegraphMaterial = new Material(dashMaterial) { name = "FlankerCoralDash_Runtime" };
                if (dashTelegraphMaterial.HasProperty("_BaseColor")) dashTelegraphMaterial.SetColor("_BaseColor", Coral);
                if (dashTelegraphMaterial.HasProperty("_Color")) dashTelegraphMaterial.SetColor("_Color", Coral);
                if (dashTelegraphMaterial.HasProperty("_EmissionColor"))
                {
                    dashTelegraphMaterial.EnableKeyword("_EMISSION");
                    dashTelegraphMaterial.SetColor("_EmissionColor", Coral * 1.35f);
                }
            }

            int pathPhase = Mathf.Abs(Mathf.RoundToInt(transform.position.x * 3f + transform.position.z * 5f));
            pathTimer = RepathInterval * ((pathPhase & 7) / 8f);
            flankDecisionTimer = 0f;
        }

        private void ConfigureAgent(float speed)
        {
            agent.speed = speed;
            agent.acceleration = Mathf.Max(24f, speed * 6f);
            agent.angularSpeed = 650f + speed * 30f;
            agent.autoBraking = true;
        }

        public void ApplyEliteModifiers()
        {
            if (eliteModifiersApplied) return;
            eliteModifiersApplied = true;
            attackDamage *= 1.25f;
            baseMoveSpeed *= 1.1f;
            windupDuration = Mathf.Max(0.45f, windupDuration * 0.9f);
            if (agent == null) agent = GetComponent<NavMeshAgent>();
            if (!IsDashing) ConfigureAgent(baseMoveSpeed);
        }

        private void Update()
        {
            if (state == BrainState.Dead) return;

            if (playerHealth == null || animator == null) return;

            if (GameFlow.Instance == null || GameFlow.Instance.State != GameState.Playing || playerHealth.IsDead)
            {
                if (SpecialState) CancelDash("game_not_playing");
                else if (state == BrainState.MeleeWindup)
                {
                    state = BrainState.Chase;
                    SetIndicator(false);
                }
                StopAgent();
                animator.SetMove(0f);
                return;
            }

            if (!OnNavMesh)
            {
                if (SpecialState) CancelDash("navmesh_lost");
                return;
            }

            float dt = Time.deltaTime;
            dashCooldown = Mathf.Max(0f, dashCooldown - dt);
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
                case BrainState.DashWindup:
                    UpdateDashWindup(toPlayer, dt);
                    break;
                case BrainState.Dash:
                    UpdateDash(toPlayer, distance, dt);
                    break;
                case BrainState.MeleeWindup:
                    UpdateMeleeWindup(toPlayer, distance, dt);
                    break;
                case BrainState.Recover:
                    animator.SetMove(0f);
                    timer -= dt;
                    if (timer <= 0f)
                    {
                        state = BrainState.Chase;
                        pathTimer = 0f;
                    }
                    break;
            }
        }

        private void UpdateChase(Vector3 toPlayer, float distance, float dt)
        {
            animator.SetMove(agent.velocity.magnitude / Mathf.Max(0.1f, agent.speed));
            if (distance <= MeleeRange)
            {
                BeginMeleeWindup();
                return;
            }

            if (dashCooldown <= 0f && distance >= DashMinimumRange && distance <= DashMaximumRange &&
                TryBeginDashWindup()) return;

            agent.isStopped = false;
            pathTimer -= dt;
            flankDecisionTimer -= dt;
            if (pathTimer > 0f) return;
            pathTimer = RepathInterval;

            bool shouldFlank = distance > 2.2f && distance <= 13f;
            if (shouldFlank)
            {
                if (flankDecisionTimer <= 0f || !hasChaseFlankDestination)
                {
                    flankDecisionTimer = FlankDecisionInterval;
                    if (TrySelectFlankPath(out NavMeshPath flankPath, out Vector3 flankDestination) &&
                        UseCompletePath(flankPath, flankDestination, true))
                    {
                        chaseFlankDestination = flankDestination;
                        hasChaseFlankDestination = true;
                        return;
                    }
                    hasChaseFlankDestination = false;
                }
                else if (TryFollowDestination(chaseFlankDestination, 2.5f, true))
                {
                    return;
                }
            }

            hasChaseFlankDestination = false;
            FollowPlayer();
        }

        private bool TryBeginDashWindup()
        {
            NavMeshPath candidatePath = null;
            Vector3 destination = Vector3.zero;
            bool havePath = false;

            if (hasChaseFlankDestination && FlatDistance(chaseFlankDestination, playerHealth.transform.position) <= 3.4f)
                havePath = TryBuildCompletePath(chaseFlankDestination, 2.5f, out candidatePath, out destination);

            if (!havePath)
                havePath = TrySelectFlankPath(out candidatePath, out destination) &&
                    PathLength(candidatePath) >= 1.25f && PathLength(candidatePath) <= 18f;

            if (!havePath || coordinator == null || !coordinator.TryBeginSpecial(this))
            {
                dashCooldown = 0.3f;
                return false;
            }

            specialOwned = true;
            dashPath = candidatePath;
            LastFlankDestination = destination;
            chaseFlankDestination = destination;
            hasChaseFlankDestination = true;
            dashDamageChecked = false;
            pathValid = true;
            state = BrainState.DashWindup;
            timer = windupDuration;
            dashCooldown = DashCooldownDuration;
            DashesStarted++;

            StopAgent();
            SetDashIndicatorMaterial(true);
            SetIndicator(true);
            animator.TriggerWindup(windupDuration);
            HeroAbilityEffect.Spawn(transform.position + Vector3.up * 0.06f, 1.3f,
                dashTelegraphMaterial != null ? dashTelegraphMaterial : dashMaterial, Coral, windupDuration, source: this);
            Debug.Log($"FLANKER DASH: windup duration={windupDuration:0.00} side={flankSide} destination={LastFlankDestination}");
            return true;
        }

        private void UpdateDashWindup(Vector3 toPlayer, float dt)
        {
            FacePlayer(toPlayer, false);
            animator.SetMove(0f);
            agent.isStopped = true;
            timer -= dt;
            PulseIndicator(timer, windupDuration);
            if (timer > 0f) return;

            if (!TryBuildCompletePath(LastFlankDestination, 2.5f, out NavMeshPath verifiedPath, out Vector3 verifiedDestination) ||
                PathLength(verifiedPath) < 0.5f)
            {
                CancelDash("path_lost_before_launch");
                return;
            }

            dashPath = verifiedPath;
            LastFlankDestination = verifiedDestination;
            agent.speed = DashMoveSpeed;
            agent.acceleration = 80f;
            agent.angularSpeed = 1000f;
            agent.autoBraking = false;
            agent.isStopped = false;
            if (!agent.SetPath(dashPath) || agent.pathStatus != NavMeshPathStatus.PathComplete)
            {
                CancelDash("path_rejected_at_launch");
                return;
            }

            dashTimeout = Mathf.Clamp(PathLength(dashPath) / DashMoveSpeed + 0.35f, 0.45f, 1.6f);
            state = BrainState.Dash;
            IsDashing = true;
            pathValid = true;
            SetIndicator(false);
            animator.TriggerAttack();
            Debug.Log($"FLANKER DASH: launch speed={agent.speed:0.0} corners={dashPath.corners.Length} timeout={dashTimeout:0.00}");
        }

        private void UpdateDash(Vector3 toPlayer, float distance, float dt)
        {
            if (!OnNavMesh || agent.pathStatus != NavMeshPathStatus.PathComplete)
            {
                CancelDash("path_lost_during_dash");
                return;
            }

            animator.SetMove(1f);
            agent.isStopped = false;
            dashTimeout -= dt;

            if (!dashDamageChecked && distance <= 2f) ResolveDashHit(toPlayer, distance);

            bool finished = !agent.pathPending && (!agent.hasPath || agent.remainingDistance <= 0.18f);
            if (finished)
            {
                if (!dashDamageChecked && distance <= 2f) ResolveDashHit(toPlayer, distance);
                EndDash("destination");
                return;
            }

            if (dashTimeout <= 0f) EndDash("timeout");
        }

        private void ResolveDashHit(Vector3 toPlayer, float distance)
        {
            dashDamageChecked = true;
            FacePlayer(toPlayer, true);
            if (toPlayer.sqrMagnitude <= 0.001f ||
                Vector3.Dot(transform.forward, toPlayer.normalized) <= 0.1f) return;

            float previousHealth = playerHealth.Current;
            playerHealth.TakeMeleeDamage(attackDamage);
            if (playerHealth.Current >= previousHealth) return;

            DashHits++;
            Debug.Log($"FLANKER HIT: player hp={playerHealth.Current:0} damage={attackDamage:0.0} distance={distance:0.00}");
        }

        private void EndDash(string reason)
        {
            IsDashing = false;
            SetIndicator(false);
            SetDashIndicatorMaterial(false);
            ReleaseSpecial();
            RestoreBaseAgent();
            state = BrainState.Recover;
            timer = DashRecoveryDuration;
            pathValid = false;
            dashPath = null;
            Debug.Log($"FLANKER DASH: end reason={reason} damage_checked={(dashDamageChecked ? 1 : 0)} total_hits={DashHits}");
        }

        internal bool WindingUpDash => state == BrainState.DashWindup;

        // Leave time to read the gong prompt before the first dash.
        internal void DelayFirstDash() => dashCooldown = 1.05f;

        internal void BreakWindup(float recovery)
        {
            if (!WindingUpDash) return;
            CancelDash("gong");
            animator.ResetPose();
            animator.TriggerHit();
            state = BrainState.Recover;
            timer = recovery;
        }

        private void CancelDash(string reason)
        {
            if (!SpecialState && !specialOwned) return;
            HeroAbilityEffect.CancelWarning(this);
            IsDashing = false;
            SetIndicator(false);
            SetDashIndicatorMaterial(false);
            ReleaseSpecial();
            RestoreBaseAgent();
            state = BrainState.Chase;
            pathTimer = 0f;
            flankDecisionTimer = 0f;
            hasChaseFlankDestination = false;
            pathValid = false;
            dashPath = null;
            Debug.Log($"FLANKER CANCEL: {reason}");
        }

        private void BeginMeleeWindup()
        {
            state = BrainState.MeleeWindup;
            timer = Mathf.Max(0.32f, windupDuration * 0.7f);
            StopAgent();
            pathValid = false;
            SetIndicator(true);
            animator.TriggerWindup(timer);
        }

        private void UpdateMeleeWindup(Vector3 toPlayer, float distance, float dt)
        {
            FacePlayer(toPlayer, false);
            animator.SetMove(0f);
            timer -= dt;
            float duration = Mathf.Max(0.32f, windupDuration * 0.7f);
            PulseIndicator(timer, duration);
            if (timer > 0f) return;

            SetIndicator(false);
            animator.TriggerAttack();
            if (distance <= 2.05f && toPlayer.sqrMagnitude > 0.001f &&
                Vector3.Dot(transform.forward, toPlayer.normalized) > 0.1f)
                playerHealth.TakeMeleeDamage(attackDamage * 0.45f);

            state = BrainState.Recover;
            timer = 1.1f;
        }

        private bool TrySelectFlankPath(out NavMeshPath selectedPath, out Vector3 selectedDestination)
        {
            selectedPath = null;
            selectedDestination = Vector3.zero;
            Vector3 playerPosition = playerHealth.transform.position;
            Vector3 playerForward = playerHealth.transform.forward;
            playerForward.y = 0f;
            if (playerForward.sqrMagnitude < 0.001f)
            {
                playerForward = transform.position - playerPosition;
                playerForward.y = 0f;
            }
            if (playerForward.sqrMagnitude < 0.001f) playerForward = Vector3.forward;
            playerForward.Normalize();
            Vector3 playerRight = Vector3.Cross(Vector3.up, playerForward).normalized;

            for (int attempt = 0; attempt < 6; attempt++)
            {
                flankSide = -flankSide;
                flankAttempt++;
                bool rear = flankAttempt % 3 == 0;
                float lateral = rear ? 0.85f : 1.6f;
                float behind = rear ? 1.6f : 0.35f;
                Vector3 desired = playerPosition + playerRight * (flankSide * lateral) - playerForward * behind;
                if (!TryBuildCompletePath(desired, 2.5f, out NavMeshPath candidate, out Vector3 destination)) continue;
                if (FlatDistance(destination, playerPosition) > 3.4f || PathLength(candidate) > 18f) continue;

                selectedPath = candidate;
                selectedDestination = destination;
                return true;
            }
            return false;
        }

        private bool TryFollowDestination(Vector3 desiredDestination, float sampleRadius, bool flank)
        {
            if (!TryBuildCompletePath(desiredDestination, sampleRadius, out NavMeshPath candidate, out Vector3 destination))
            {
                pathValid = false;
                return false;
            }
            return UseCompletePath(candidate, destination, flank);
        }

        private bool UseCompletePath(NavMeshPath candidate, Vector3 destination, bool flank)
        {
            if (candidate == null || candidate.status != NavMeshPathStatus.PathComplete ||
                !agent.SetPath(candidate) || agent.pathStatus != NavMeshPathStatus.PathComplete)
            {
                pathValid = false;
                if (OnNavMesh) agent.ResetPath();
                return false;
            }

            pathValid = true;
            if (flank) LastFlankDestination = destination;
            agent.isStopped = false;
            return true;
        }

        private void FollowPlayer()
        {
            if (!TryFollowDestination(playerHealth.transform.position, 4f, false))
            {
                pathValid = false;
                StopAgent();
            }
        }

        private bool TryBuildCompletePath(Vector3 desiredDestination, float sampleRadius,
            out NavMeshPath completePath, out Vector3 sampledDestination)
        {
            completePath = null;
            sampledDestination = desiredDestination;
            if (!OnNavMesh) return false;
            if (!NavMesh.SamplePosition(desiredDestination, out NavMeshHit hit, sampleRadius, NavMesh.AllAreas)) return false;

            NavMeshPath candidate = new NavMeshPath();
            if (!NavMesh.CalculatePath(transform.position, hit.position, NavMesh.AllAreas, candidate) ||
                candidate.status != NavMeshPathStatus.PathComplete || candidate.corners.Length < 2) return false;

            completePath = candidate;
            sampledDestination = hit.position;
            return true;
        }

        private static float PathLength(NavMeshPath path)
        {
            if (path == null || path.corners.Length < 2) return 0f;
            float length = 0f;
            Vector3[] corners = path.corners;
            for (int i = 1; i < corners.Length; i++) length += Vector3.Distance(corners[i - 1], corners[i]);
            return length;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        private void FacePlayer(Vector3 toPlayer, bool instant)
        {
            if (toPlayer.sqrMagnitude <= 0.001f) return;
            Quaternion target = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
            transform.rotation = instant ? target : Quaternion.RotateTowards(transform.rotation, target, 560f * Time.deltaTime);
        }

        private void PulseIndicator(float remaining, float duration)
        {
            if (attackIndicator == null) return;
            float charge = 1f - Mathf.Clamp01(remaining / Mathf.Max(0.01f, duration));
            attackIndicator.transform.localScale = indicatorBaseScale *
                (0.72f + charge * 0.4f + Mathf.Sin(remaining * 28f) * 0.025f);
        }

        private void SetIndicator(bool active)
        {
            if (attackIndicator == null) return;
            attackIndicator.SetActive(active);
            if (!active) attackIndicator.transform.localScale = indicatorBaseScale;
        }

        private void SetDashIndicatorMaterial(bool useDashMaterial)
        {
            if (indicatorRenderers == null || indicatorOriginalMaterials == null) return;
            for (int i = 0; i < indicatorRenderers.Length; i++)
            {
                if (indicatorRenderers[i] == null) continue;
                indicatorRenderers[i].sharedMaterial = useDashMaterial && dashTelegraphMaterial != null
                    ? dashTelegraphMaterial
                    : indicatorOriginalMaterials[i];
            }
        }

        private void StopAgent()
        {
            if (agent == null || !agent.enabled) return;
            if (agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
        }

        private void RestoreBaseAgent()
        {
            if (agent == null || !agent.enabled) return;
            ConfigureAgent(baseMoveSpeed);
            if (agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
        }

        private void ReleaseSpecial()
        {
            if (!specialOwned) return;
            if (coordinator != null) coordinator.EndSpecial(this);
            specialOwned = false;
        }

        private void OnHealthChanged(float current, float maximum)
        {
            if (current < maximum && current > 0f && animator != null) animator.TriggerHit();
        }

        private void Die(Health deadHealth)
        {
            if (state == BrainState.Dead) return;
            if (SpecialState || specialOwned) Debug.Log("FLANKER CANCEL: death");
            IsDashing = false;
            state = BrainState.Dead;
            ReleaseSpecial();
            health.Died -= Die;
            health.Changed -= OnHealthChanged;
            SetIndicator(false);
            SetDashIndicatorMaterial(false);
            if (animator != null) animator.enabled = false;
            StopAgent();
            agent.enabled = false;
            foreach (Collider ownCollider in GetComponents<Collider>()) ownCollider.enabled = false;
            pathValid = false;
            dashPath = null;
        }

        private void OnDestroy()
        {
            ReleaseSpecial();
            if (health != null)
            {
                health.Died -= Die;
                health.Changed -= OnHealthChanged;
            }
            if (dashTelegraphMaterial != null) Destroy(dashTelegraphMaterial);
        }

        public string QaTel()
        {
            string coordinatorTelemetry = coordinator != null ? coordinator.QaTel() : "coordinator=None";
            return $"hp={(health != null ? health.Current : 0f):0}/{(health != null ? health.Maximum : 0f):0} " +
                $"elite={(unit != null && unit.IsElite ? 1 : 0)} ai={state} nav={(OnNavMesh ? 1 : 0)} " +
                $"dash_started={DashesStarted} dash_hits={DashHits} path_valid={(pathValid ? 1 : 0)} " +
                $"dash_cooldown={dashCooldown:0.00} speed={(agent != null ? agent.speed : 0f):0.00} {coordinatorTelemetry}";
        }
    }
}
