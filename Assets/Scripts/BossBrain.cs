using System;
using UnityEngine;
using UnityEngine.AI;

namespace CubeRift
{
    [RequireComponent(typeof(NavMeshAgent), typeof(Health), typeof(EnemyUnit))]
    public sealed class BossBrain : MonoBehaviour
    {
        private enum BrainState { Pursuit, Telegraph, Attack, Recover, Dead }
        private enum AttackKind { Cleave, Slam, AimedShot, Fan, Ring, Eruption, Lunge }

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
        private VolleyPlan volley;
        private MotionHistory motion;
        private bool Ranged => currentAttack == AttackKind.AimedShot || currentAttack == AttackKind.Fan || currentAttack == AttackKind.Ring;
        internal string WarningKey => serpent != null && serpent.Exposed ? "boss.exposed" :
            state != BrainState.Telegraph ? null : currentAttack switch
        {
            AttackKind.Ring => "boss.ring",
            AttackKind.Fan => volley.Count == 7 ? "boss.fan7" : "boss.fan5",
            AttackKind.AimedShot => "boss.aim",
            AttackKind.Slam => "boss.slam",
            AttackKind.Eruption => "boss.eruption",
            AttackKind.Lunge => "boss.lunge",
            _ => "boss.cleave"
        };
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

        private VoidSerpent serpent;
        internal string NameKey => serpent != null ? "boss.serpent" : IsColossus ? "boss.colossus" : "boss.name";

        internal void ConfigureSerpent(VoidSerpent rig)
        {
            serpent = rig;
            // Flight is scripted. Keep a single damageable head on the boss root.
            agent.enabled = false;
        }

        private InfernalEruption eruption;
        internal bool IsColossus => eruption != null;
        internal void ConfigureEruption(InfernalEruption vents) => eruption = vents;

        internal void ConfigureWarning(Material material)
        {
            if (material == null) return;
            // Keep the template marker as a fallback for melee.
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
            volley = new VolleyPlan(health, playerHealth, true);
            motion = playerHealth.GetComponent<WarriorController>()?.Motion;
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
            if (state == BrainState.Dead) return;

            if (playerHealth == null && GameFlow.Instance != null)
                playerHealth = GameFlow.Instance.PlayerHealth;

            if (GameFlow.Instance == null || GameFlow.Instance.State != GameState.Playing ||
                playerHealth == null || playerHealth.IsDead)
            {
                StopAgent();
                animator?.SetMove(0f);
                return;
            }

            if (serpent == null && !AgentReady)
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
            serpent?.Pose(dt);
        }

        private void UpdatePursuit(Vector3 toPlayer, float distance, float dt)
        {
            if (serpent != null)
            {
                bool ready = serpent.Approach(playerHealth.transform.position,dt);
                FacePlayer(playerHealth.transform.position-transform.position,dt,300f);
                if (!ready) return;
                bool dive = (attackSequence & 1) == 0 && serpent.CanStrike(playerHealth.transform.position);
                if (dive || (attackSequence & 1) == 1) attackSequence++;
                BeginTelegraph(dive ? AttackKind.Lunge :
                    phase == 1 ? AttackKind.AimedShot : phase == 2 ? AttackKind.Fan : AttackKind.Ring);
                return;
            }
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
            bool circling = motion != null && motion.Consistency > .72f &&
                motion.CutOff(playerHealth.transform.position - transform.position).sqrMagnitude > .92f;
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
                nextAttack = pattern % 3 == 2 || (circling && pattern % 3 == 0) ? AttackKind.Slam : AttackKind.Cleave;
            }
            else if (distance <= 4.1f && (pattern & 1) == 1)
            {
                nextAttack = AttackKind.Slam;
            }
            else if (distance <= 20f && HasLineOfSight())
            {
                nextAttack = phase >= 2 && ((pattern & 1) == 1 || (circling && pattern % 4 == 2))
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
            if (attack == AttackKind.Lunge)
                serpent.Mark(playerHealth.transform.position);
            else if (attack == AttackKind.Eruption)
            {
                Transform hero = playerHealth.transform;
                eruption.Mark(hero.position, motion?.TravelDirection(hero.forward) ?? hero.forward, phase);
            }
            else if (Ranged)
            {
                if (attack == AttackKind.Ring) volley.Begin(16, 22.5f, 8.5f, 15f, true);
                else if (attack == AttackKind.Fan) volley.Begin(phase >= 3 ? 7 : 5, phase >= 3 ? 10f : 12f, 12f, 22f);
                else volley.Begin(1, 0, 13f, 24f);
                volley.Update(timer, telegraphDuration);
            }
            else if (UseMeleeWarning) UpdateIndicator();
            else ShowIndicator();

            string attackName = AttackName(attack);
            Debug.Log($"BOSS ATTACK: phase={phase} attack={attackName} stage=telegraph duration={telegraphDuration:0.00}");
            AttackTelegraphed?.Invoke(attackName);
        }

        private void UpdateTelegraph(Vector3 toPlayer, float dt)
        {
            StopAgent();
            if (currentAttack != AttackKind.Lunge) FacePlayer(toPlayer, dt, 420f);
            animator?.SetMove(0f);
            timer -= dt;
            if (currentAttack == AttackKind.Lunge) serpent.Warn(timer,telegraphDuration);
            else if (currentAttack == AttackKind.Eruption) eruption.Warn(timer/telegraphDuration);
            else if (Ranged) volley.Update(timer, telegraphDuration);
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
            if (currentAttack != AttackKind.Lunge) FacePlayer(toPlayer, dt, 220f);
            animator?.SetMove(0f);
            timer -= dt;
            if (timer > 0f) return;

            if (serpent != null && (currentAttack == AttackKind.Lunge || !serpent.CanStrike(playerHealth.transform.position)))
                serpent.Retreat();
            state = BrainState.Pursuit;
            pathTimer = 0f;
        }

        private void ExecuteCurrentAttack()
        {
            switch (currentAttack)
            {
                case AttackKind.Lunge:
                    if (serpent.Strike(playerHealth.transform.position)) DamagePlayer(attackDamage,"Lunge");
                    break;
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
                case AttackKind.Fan:
                case AttackKind.Ring:
                    float factor = currentAttack == AttackKind.Ring ? .65f : currentAttack == AttackKind.Fan ? .72f : .9f;
                    volley.Fire(attackDamage * factor, ProjectileStyle.Fire, projectileMaterial);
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
                case AttackKind.Lunge:
                    duration = phase == 1 ? 1.55f : phase == 2 ? 1.39f : 1.24f;
                    break;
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
            if (motion != null && motion.RepeatingDodge && attack != AttackKind.Eruption)
                duration += .16f;
            return Mathf.Max(MinimumTelegraph, duration);
        }

        private float GetRecoveryDuration(AttackKind attack)
        {
            if (attack == AttackKind.Lunge) return 2.3f;
            if (attack == AttackKind.Eruption) return 1.15f;
            float phaseScale = phase == 3 ? 0.62f : phase == 2 ? 0.82f : 1f;
            float baseRecovery = attack == AttackKind.Slam || attack == AttackKind.Ring ? 1.15f : 0.95f;
            return Mathf.Max(0.55f, baseRecovery * phaseScale);
        }

        private static string AttackName(AttackKind attack)
        {
            switch (attack)
            {
                case AttackKind.Lunge: return "Lunge";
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
            volley?.Hide();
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
            if (current < maximum)
            {
                animator?.TriggerHit();
                serpent?.Hit();
            }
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
            serpent?.Hide();
            HideIndicator();
            StopAgent();

            if (animator != null)
            {
                animator.SetMove(0f);
                animator.enabled = false;
            }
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
            volley?.Release();
            HideIndicator();
        }

        public string QaTel() =>
            $"hp={(health != null ? health.Current : 0f):0}/{(health != null ? health.Maximum : 0f):0} " +
            $"phase={phase} state={state} nav={(AgentReady ? 1 : 0)} damage={attackDamage:0.0} " +
            $"speed={CurrentMoveSpeed:0.00} depth={encounterDepth}";
    }
}
