using System;
using UnityEngine;
using UnityEngine.AI;

namespace CubeRift
{
    [RequireComponent(typeof(NavMeshAgent), typeof(Health), typeof(EnemyUnit))]
    public sealed class BossBrain : MonoBehaviour
    {
        private enum BrainState { Pursuit, Telegraph, Attack, Recover, Dead }
        private enum AttackKind { Cleave, Slam, AimedShot, Fan, Ring, Eruption }

        private const float RepathInterval = 0.14f;
        private const float MeleeRange = 3.35f;
        private const float CleaveFacing = .55f;
        private const float SlamRadius = 3.9f;
        private const float AttackStateDuration = 0.12f;
        private const float MinimumTelegraph = 0.55f;

        [SerializeField] private Health playerHealth;
        [SerializeField] private VoxelActorAnimator animator;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private GameObject attackIndicator;
        [SerializeField] private Material projectileMaterial;

        private readonly RaycastHit[] lineOfSightHits = new RaycastHit[64];
        private NavMeshAgent agent;
        private Health health;
        private EnemyUnit unit;
        private BrainState state = BrainState.Pursuit;
        private AttackKind currentAttack;
        private Vector3 indicatorBaseScale = Vector3.one;
        private Vector3 slamPosition;
        private MeleeWarning meleeWarning;
        private bool UseMeleeWarning => meleeWarning != null &&
            (currentAttack == AttackKind.Cleave || currentAttack == AttackKind.Slam);
        private float attackDamage = 24f;
        private float baseMoveSpeed = 3.4f;
        private float timer;
        private float telegraphDuration;
        private float pathTimer;
        private int phase = 1;
        private int attackSequence;
        private int encounterDepth = 1;

        private InfernalEruption eruption;
        internal bool IsColossus => eruption != null;
        internal void ConfigureEruption(InfernalEruption vents) => eruption = vents;

        internal void ConfigureWarning(Material material)
        {
            if (material == null) return;
            // Keep the original marker available for projectiles and the ring.
            var plane = new GameObject("BossMeleeWarning", typeof(MeshFilter), typeof(MeshRenderer));
            plane.transform.SetParent(transform, false);
            meleeWarning = MeleeWarning.Attach(plane, material);
            meleeWarning?.Hide();
        }

        public int Phase => phase;
        public event Action<int> PhaseChanged;
        public event Action<string> AttackTelegraphed;

        private bool AgentReady => agent != null && agent.enabled && agent.isOnNavMesh;
        private float PhaseSpeedMultiplier => phase == 3 ? 1.18f : phase == 2 ? 1.08f : 1f;
        private float CurrentMoveSpeed => baseMoveSpeed * PhaseSpeedMultiplier;
        private Material EffectMaterial => unit != null && unit.EliteMaterial != null
            ? unit.EliteMaterial
            : projectileMaterial;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<Health>();
            unit = GetComponent<EnemyUnit>();
            agent.updateRotation = false;
            health.Died += Die;
            health.Changed += OnHealthChanged;
            CacheIndicatorScale();
            HideIndicator();
            animator?.ConfigureClass(HeroClass.Warrior);
        }

        private void Start()
        {
            StopAgent();
            if (health != null && !health.IsDead) UpdatePhase(health.Current, health.Maximum);
        }

        public void Configure(Health target, VoxelActorAnimator actorAnimator, Transform visualRoot,
            GameObject attackIndicator, Material projectileMaterial, float baseDamage, float moveSpeed, int depth)
        {
            HideIndicator();
            playerHealth = target;
            animator = actorAnimator;
            this.visualRoot = visualRoot;
            this.attackIndicator = attackIndicator;
            this.projectileMaterial = projectileMaterial;
            encounterDepth = Mathf.Max(1, depth);

            float damageDepthScale = 1f + Mathf.Min(20, encounterDepth - 1) * 0.035f;
            float speedDepthScale = 1f + Mathf.Min(10, encounterDepth - 1) * 0.01f;
            attackDamage = Mathf.Max(1f, baseDamage) * damageDepthScale;
            baseMoveSpeed = Mathf.Max(0.1f, moveSpeed) * speedDepthScale;

            if (agent == null) agent = GetComponent<NavMeshAgent>();
            if (health == null) health = GetComponent<Health>();
            if (unit == null) unit = GetComponent<EnemyUnit>();
            agent.updateRotation = false;
            ConfigureAgent();
            CacheIndicatorScale();
            HideIndicator();
            animator?.ConfigureClass(HeroClass.Warrior);

            int pathPhase = Mathf.Abs(Mathf.RoundToInt(transform.position.x * 3f + transform.position.z * 5f));
            pathTimer = RepathInterval * ((pathPhase & 7) / 8f);
        }

        private void ConfigureAgent()
        {
            if (agent == null) return;
            agent.speed = CurrentMoveSpeed;
            agent.acceleration = Mathf.Max(20f, CurrentMoveSpeed * 5.5f);
            agent.angularSpeed = 540f + CurrentMoveSpeed * 30f;
            agent.updateRotation = false;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (state == BrainState.Dead)
            {
                if (visualRoot != null)
                {
                    visualRoot.localRotation = Quaternion.Lerp(visualRoot.localRotation,
                        Quaternion.Euler(82f, 0f, 0f), Mathf.Clamp01(8f * dt));
                }
                return;
            }

            if (playerHealth == null && GameFlow.Instance != null)
                playerHealth = GameFlow.Instance.PlayerHealth;

            if (GameFlow.Instance == null || GameFlow.Instance.State != GameState.Playing ||
                playerHealth == null || playerHealth.IsDead)
            {
                StopAgent();
                animator?.SetMove(0f);
                return;
            }

            if (!AgentReady)
            {
                animator?.SetMove(0f);
                return;
            }
            if (dt <= 0f) return;
            eruption?.Update(dt);

            Vector3 toPlayer = playerHealth.transform.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;

            switch (state)
            {
                case BrainState.Pursuit:
                    UpdatePursuit(toPlayer, distance, dt);
                    break;
                case BrainState.Telegraph:
                    UpdateTelegraph(toPlayer, dt);
                    break;
                case BrainState.Attack:
                    UpdateAttack(dt);
                    break;
                case BrainState.Recover:
                    UpdateRecover(toPlayer, dt);
                    break;
            }
        }

        private void UpdatePursuit(Vector3 toPlayer, float distance, float dt)
        {
            FacePlayer(toPlayer, dt, 300f);
            if (TryBeginAttack(distance)) return;

            agent.isStopped = false;
            animator?.SetMove(agent.velocity.magnitude / Mathf.Max(0.1f, agent.speed));
            pathTimer -= dt;
            if (pathTimer > 0f) return;

            pathTimer = RepathInterval;
            if (AgentReady) agent.SetDestination(playerHealth.transform.position);
        }

        private bool TryBeginAttack(float distance)
        {
            int pattern = attackSequence;
            AttackKind nextAttack;

            if (IsColossus && pattern % 2 == 0)
            {
                nextAttack = AttackKind.Eruption;
            }
            else if (phase >= 3 && pattern % 4 == 3 && distance <= 16f)
            {
                nextAttack = AttackKind.Ring;
            }
            else if (distance <= 3.2f)
            {
                nextAttack = pattern % 3 == 2 ? AttackKind.Slam : AttackKind.Cleave;
            }
            else if (distance <= 4.1f && (pattern & 1) == 1)
            {
                nextAttack = AttackKind.Slam;
            }
            else if (distance <= 20f && HasLineOfSight())
            {
                nextAttack = phase >= 2 && (pattern & 1) == 1
                    ? AttackKind.Fan
                    : AttackKind.AimedShot;
            }
            else
            {
                return false;
            }

            attackSequence++;
            BeginTelegraph(nextAttack);
            return true;
        }

        private void BeginTelegraph(AttackKind attack)
        {
            currentAttack = attack;
            telegraphDuration = GetTelegraphDuration(attack);
            timer = telegraphDuration;
            state = BrainState.Telegraph;
            StopAgent();
            animator?.SetMove(0f);
            animator?.TriggerWindup(telegraphDuration);
            if (attack == AttackKind.Slam)
            {
                slamPosition = transform.position + Vector3.up * 0.06f;
                if (meleeWarning == null)
                    HeroAbilityEffect.Spawn(slamPosition, SlamRadius, EffectMaterial,
                        new Color(1f, 0.24f, 0.06f), telegraphDuration + 0.35f);
            }
            if (attack == AttackKind.Eruption)
                eruption.Mark(playerHealth.transform.position, transform.position, phase);
            else if (UseMeleeWarning) UpdateIndicator();
            else ShowIndicator();

            string attackName = AttackName(attack);
            Debug.Log($"BOSS ATTACK: phase={phase} attack={attackName} stage=telegraph duration={telegraphDuration:0.00}");
            AttackTelegraphed?.Invoke(attackName);
        }

        private void UpdateTelegraph(Vector3 toPlayer, float dt)
        {
            StopAgent();
            FacePlayer(toPlayer, dt, 420f);
            animator?.SetMove(0f);
            timer -= dt;
            if (currentAttack == AttackKind.Eruption) eruption.Warn(timer/telegraphDuration);
            else UpdateIndicator();
            if (timer <= 0f) EnterAttack();
        }

        private void EnterAttack()
        {
            state = BrainState.Attack;
            timer = AttackStateDuration;
            HideIndicator();
            animator?.TriggerAttack();
            Debug.Log($"BOSS ATTACK: phase={phase} attack={AttackName(currentAttack)} stage=strike");
            ExecuteCurrentAttack();
        }

        private void UpdateAttack(float dt)
        {
            StopAgent();
            animator?.SetMove(0f);
            timer -= dt;
            if (timer <= 0f) BeginRecover();
        }

        private void BeginRecover()
        {
            state = BrainState.Recover;
            timer = GetRecoveryDuration(currentAttack);
        }

        private void UpdateRecover(Vector3 toPlayer, float dt)
        {
            StopAgent();
            FacePlayer(toPlayer, dt, 220f);
            animator?.SetMove(0f);
            timer -= dt;
            if (timer > 0f) return;

            state = BrainState.Pursuit;
            pathTimer = 0f;
        }

        private void ExecuteCurrentAttack()
        {
            switch (currentAttack)
            {
                case AttackKind.Eruption:
                    if (eruption.Erupt(playerHealth.transform.position)) DamagePlayer(attackDamage,"Eruption");
                    else Debug.Log("COLOSSUS eruption avoided");
                    break;
                case AttackKind.Cleave:
                    ExecuteCleave();
                    break;
                case AttackKind.Slam:
                    ExecuteSlam();
                    break;
                case AttackKind.AimedShot:
                    FireAimedShot();
                    break;
                case AttackKind.Fan:
                    FireFan();
                    break;
                case AttackKind.Ring:
                    FireRing();
                    break;
            }
        }

        private void ExecuteCleave()
        {
            Vector3 toPlayer = playerHealth.transform.position - transform.position;
            toPlayer.y = 0f;
            Vector3 direction = FlatDirection(toPlayer, transform.forward);
            float distance = toPlayer.magnitude;
            bool inArc = Vector3.Dot(FlatDirection(transform.forward, Vector3.forward), direction) >= CleaveFacing;
            if (distance <= MeleeRange && inArc)
                DamagePlayer(attackDamage, "Cleave");
            else
                Debug.Log($"BOSS ATTACK: attack=Cleave missed distance={distance:0.00}");
        }

        private void ExecuteSlam()
        {
            if (meleeWarning != null)
                HeroAbilityEffect.Spawn(slamPosition, SlamRadius, EffectMaterial,
                    new Color(1f, .24f, .06f), .38f);
            Vector3 toPlayer = playerHealth.transform.position - slamPosition;
            toPlayer.y = 0f;
            float damage = attackDamage * 1.15f;
            if (toPlayer.magnitude <= SlamRadius)
                DamagePlayer(damage, "Slam");
            else
                Debug.Log($"BOSS ATTACK: attack=Slam missed distance={toPlayer.magnitude:0.00} radius={SlamRadius:0.0}");
        }

        private void FireAimedShot()
        {
            if (!HasLineOfSight())
            {
                Debug.Log("BOSS ATTACK: attack=AimedShot blocked");
                return;
            }

            Vector3 origin = ProjectileOrigin();
            Vector3 direction = AimDirection(origin);
            CombatProjectile.Spawn(health, false, origin, direction, 13f, attackDamage * 0.9f, 24f, 0f,
                ProjectileStyle.Fire, projectileMaterial);
        }

        private void FireFan()
        {
            if (!HasLineOfSight())
            {
                Debug.Log("BOSS ATTACK: attack=Fan blocked");
                return;
            }

            Vector3 origin = ProjectileOrigin();
            Vector3 direction = AimDirection(origin);
            int count = phase >= 3 ? 7 : 5;
            float spacing = phase >= 3 ? 10f : 12f;
            for (int i = 0; i < count; i++)
            {
                float angle = (i - (count - 1) * 0.5f) * spacing;
                Vector3 spreadDirection = Quaternion.AngleAxis(angle, Vector3.up) * direction;
                CombatProjectile.Spawn(health, false, origin, spreadDirection, 12f, attackDamage * 0.72f, 22f, 0f,
                    ProjectileStyle.Fire, projectileMaterial);
            }
        }

        private void FireRing()
        {
            const int count = 16;
            Vector3 origin = transform.position + Vector3.up * 1.35f;
            float angleOffset = transform.eulerAngles.y;
            for (int i = 0; i < count; i++)
            {
                float angle = angleOffset + i * (360f / count);
                Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward;
                CombatProjectile.Spawn(health, false, origin, direction, 8.5f, attackDamage * 0.65f, 15f, 0f,
                    ProjectileStyle.Fire, projectileMaterial);
            }
        }

        private Vector3 ProjectileOrigin() => transform.position + Vector3.up * 1.45f + transform.forward * 0.65f;

        private Vector3 AimDirection(Vector3 origin)
        {
            Vector3 targetPoint = playerHealth.transform.position + Vector3.up * 1.05f;
            Vector3 offset = targetPoint - origin;
            if (offset.sqrMagnitude > 0.000001f) return offset.normalized;
            return transform.forward.sqrMagnitude > 0.000001f ? transform.forward.normalized : Vector3.forward;
        }

        private static Vector3 FlatDirection(Vector3 value, Vector3 fallback)
        {
            value.y = 0f;
            if (value.sqrMagnitude > 0.000001f) return value.normalized;
            fallback.y = 0f;
            return fallback.sqrMagnitude > 0.000001f ? fallback.normalized : Vector3.forward;
        }

        private void DamagePlayer(float damage, string attack)
        {
            if (playerHealth == null || playerHealth.IsDead) return;
            playerHealth.TakeEnemyDamage(damage);
            Debug.Log($"BOSS HIT: attack={attack} damage={damage:0.0} player_hp={playerHealth.Current:0}");
        }

        private float GetTelegraphDuration(AttackKind attack)
        {
            float duration;
            switch (attack)
            {
                case AttackKind.Eruption:
                    duration = phase == 1 ? 1.55f : phase == 2 ? 1.35f : 1.2f;
                    break;
                case AttackKind.Cleave:
                    duration = phase == 3 ? 0.60f : phase == 2 ? 0.72f : 0.80f;
                    break;
                case AttackKind.Slam:
                    duration = phase == 3 ? 0.75f : phase == 2 ? 0.90f : 1.00f;
                    break;
                case AttackKind.Fan:
                    duration = phase == 3 ? 0.65f : 0.80f;
                    break;
                case AttackKind.Ring:
                    duration = 0.95f;
                    break;
                default:
                    duration = phase == 3 ? 0.60f : 0.75f;
                    break;
            }
            return Mathf.Max(MinimumTelegraph, duration);
        }

        private float GetRecoveryDuration(AttackKind attack)
        {
            if (attack == AttackKind.Eruption) return 1.15f;
            float phaseScale = phase == 3 ? 0.62f : phase == 2 ? 0.82f : 1f;
            float baseRecovery = attack == AttackKind.Slam || attack == AttackKind.Ring ? 1.15f : 0.95f;
            return Mathf.Max(0.55f, baseRecovery * phaseScale);
        }

        private static string AttackName(AttackKind attack)
        {
            switch (attack)
            {
                case AttackKind.Eruption: return "Eruption";
                case AttackKind.Cleave: return "Cleave";
                case AttackKind.Slam: return "Slam";
                case AttackKind.Fan: return "Fan";
                case AttackKind.Ring: return "Ring";
                default: return "AimedShot";
            }
        }

        private bool HasLineOfSight()
        {
            if (playerHealth == null) return false;
            Vector3 origin = transform.position + Vector3.up * 1.45f;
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

        private void FacePlayer(Vector3 toPlayer, float dt, float degreesPerSecond)
        {
            if (toPlayer.sqrMagnitude <= 0.000001f) return;
            Vector3 direction = FlatDirection(toPlayer, Vector3.zero);
            Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, degreesPerSecond * dt);
        }

        private void CacheIndicatorScale()
        {
            indicatorBaseScale = attackIndicator != null ? attackIndicator.transform.localScale : Vector3.one;
        }

        private void ShowIndicator()
        {
            if (attackIndicator == null) return;
            attackIndicator.SetActive(true);
            attackIndicator.transform.localScale = indicatorBaseScale * 0.75f;
        }

        private void UpdateIndicator()
        {
            if (telegraphDuration <= 0f) return;
            float charge = 1f - Mathf.Clamp01(timer / telegraphDuration);
            if (UseMeleeWarning)
            {
                bool slam = currentAttack == AttackKind.Slam;
                meleeWarning.Draw(slam ? slamPosition : transform.position, transform.rotation,
                    slam ? SlamRadius : MeleeRange, slam ? -1f : CleaveFacing, charge);
                return;
            }
            if (attackIndicator == null) return;
            attackIndicator.transform.localScale = indicatorBaseScale *
                (0.75f + charge * 0.45f);
        }

        private void HideIndicator()
        {
            meleeWarning?.Hide();
            if (attackIndicator == null) return;
            attackIndicator.SetActive(false);
            attackIndicator.transform.localScale = indicatorBaseScale;
        }

        private void StopAgent()
        {
            if (AgentReady) agent.isStopped = true;
        }

        private void OnHealthChanged(float current, float maximum)
        {
            if (health == null || health.IsDead || state == BrainState.Dead || current <= 0f) return;
            if (current < maximum) animator?.TriggerHit();
            UpdatePhase(current, maximum);
        }

        private void UpdatePhase(float current, float maximum)
        {
            if (maximum <= 0f) return;
            float ratio = current / maximum;
            int desiredPhase = ratio > 0.65f ? 1 : ratio >= 0.30f ? 2 : 3;

            while (phase < desiredPhase && state != BrainState.Dead && !health.IsDead)
            {
                phase++;
                ConfigureAgent();
                Debug.Log($"BOSS PHASE: phase={phase} hp={current:0}/{maximum:0}");
                PhaseChanged?.Invoke(phase);
            }
        }

        private void Die(Health deadHealth)
        {
            if (state == BrainState.Dead) return;
            state = BrainState.Dead;
            eruption?.Clear();
            HideIndicator();
            StopAgent();

            if (animator != null)
            {
                animator.SetMove(0f);
                animator.enabled = false;
            }
            if (visualRoot != null) visualRoot.localRotation = Quaternion.Euler(82f, 0f, 0f);
            if (agent != null) agent.enabled = false;
            Collider[] colliders = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = false;
            Debug.Log($"BOSS DEAD: phase={phase} depth={encounterDepth}");
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.Died -= Die;
                health.Changed -= OnHealthChanged;
            }
            PhaseChanged = null;
            AttackTelegraphed = null;
            HideIndicator();
        }

        public string QaTel() =>
            $"hp={(health != null ? health.Current : 0f):0}/{(health != null ? health.Maximum : 0f):0} " +
            $"phase={phase} state={state} nav={(AgentReady ? 1 : 0)} damage={attackDamage:0.0} " +
            $"speed={CurrentMoveSpeed:0.00} depth={encounterDepth}";
    }
}
