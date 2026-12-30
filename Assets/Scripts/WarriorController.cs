using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CubeRift
{
    [RequireComponent(typeof(CharacterController), typeof(Health))]
    public sealed class WarriorController : MonoBehaviour
    {
        private static readonly int[] selectedSecondaryVariants = new int[3];

        [SerializeField] private Transform cameraTransform;
        [SerializeField] private VoxelActorAnimator animator;
        [SerializeField] private Health enemyHealth;
        [SerializeField] private TargetLockController targetLock;
        [SerializeField] private HeroAppearance appearance;
        [SerializeField] private Material arrowMaterial;
        [SerializeField] private Material magicMaterial;
        [SerializeField] private HeroClassDefinition[] classDefinitions;
        [SerializeField, Min(1f)] private float moveSpeed = 5.5f;

        private CharacterController controller;
        private Health health;
        private HeroProgression progression;
        private DropBuffTracker dropBuffs;
        private HeroClassStats classStats = HeroClassStats.DefaultFor(HeroClass.Warrior);
        private InputAction attackAction;
        private InputAction abilityAction;
        private HeroSecondaryAbility[] secondaryAbilities;
        private readonly Collider[] overlapResults = new Collider[64];
        private readonly HashSet<Health> damagedTargets = new HashSet<Health>();
        private Vector3 planarVelocity, dodgeOrigin;
        internal readonly MotionHistory Motion = new MotionHistory();
        private Vector3 dodgeDirection;
        private float verticalVelocity;
        private float attackTime = -1f;
        private float attackDuration = 0.42f;
        private float attackDamage = 25f;
        private float attackRange = 2.4f;
        private float meleeRadius = 1.25f;
        private float splashRadius;
        private float projectileSpeed = 27f;
        private float dodgeCooldownDuration = 1.1f;
        private float dodgeTime;
        private bool perfectUsed;
        internal void CheckPerfectDodge()
        {
            if (perfectUsed || dodgeTime < 0.13f || GameFlow.Instance.State != GameState.Playing) return;
            perfectUsed = true;
            progression.Relics.OnPerfectDodge();
            HitStop.PerfectDodge();
            Debug.Log("PERFECT DODGE");
        }
        private float dodgeCooldown;
        private float abilityTime = -1f;
        private float abilityCooldown;
        private float abilityCooldownMultiplier = 1f;
        private float abilityCooldownReduction;
        private float abilityDamageMultiplier = 1f;
        private float abilityRadiusBonus;
        private int abilityProjectileCountBonus;
        private enum CombatInput { None, Basic, Primary, Secondary }
        private const float BufferSeconds = .14f;
        private CombatInput buffered;
        private float bufferUntil;
        private bool attackHit;
        private bool abilityHit;
        private int attacks;
        private int abilityUses;

        public HeroClass Class { get; private set; } = HeroClass.Warrior;
        public float DodgeCooldown => dodgeCooldown;
        public float DodgeCooldownDuration => dodgeCooldownDuration;
        public float AbilityCooldown => abilityCooldown;
        public float AbilityCooldownDuration =>
            Mathf.Max(2f, classStats.AbilityCooldown * abilityCooldownMultiplier - abilityCooldownReduction);
        public string AbilityName => classStats.AbilityName;
        public int AttackCount => attacks;
        public int AbilityUseCount => abilityUses;
        public float AttackDamage => attackDamage * dropBuffs.DamageBuffMultiplier;
        public float AttackRange => attackRange;
        public float ProjectileSpeed => projectileSpeed;
        public float MaximumHealth => health != null ? health.Maximum : classStats.MaximumHealth;
        public float MoveSpeed => moveSpeed * dropBuffs.SpeedBuffMultiplier;
        public float ConsumeXPBonus() => dropBuffs.ConsumeXPBonus();
        public float AttackDuration => attackDuration;
        public float MeleeRadius => meleeRadius;
        public float SplashRadius => splashRadius;
        public float AbilityDamage => AttackDamage * classStats.AbilityDamageMultiplier * abilityDamageMultiplier;
        public float AbilityRadius => classStats.AbilityBaseRadius + (Class == HeroClass.Warrior ? meleeRadius : Class == HeroClass.Mage ? splashRadius : 0f) + abilityRadiusBonus;
        public int AbilityProjectileCount => classStats.AbilityProjectileCount + abilityProjectileCountBonus;
        public HeroProgression Progression => progression;
        internal Vector3 ProjectileOrigin =>
            animator.Muzzle(transform.position + Vector3.up * 1.25f + transform.forward * .7f);
        public Material ArrowMaterial => arrowMaterial;
        public Material MagicMaterial => magicMaterial;
        public string SecondaryAbilityName => CurrentSecondary != null ? CurrentSecondary.AbilityName : "SECOND SKILL";
        public int SecondaryAbilityVariant => selectedSecondaryVariants[(int)Class];
        public string SecondaryAbilityLocalizationKey =>
            $"ability.{Class.ToString().ToLowerInvariant()}.{(SecondaryAbilityVariant == 0 ? "secondary" : "secondary_alt")}";
        public float SecondaryAbilityCooldown => CurrentSecondary != null ? CurrentSecondary.Cooldown : 0f;
        public float SecondaryAbilityCooldownDuration => CurrentSecondary != null ? CurrentSecondary.CooldownDuration : 1f;
        public int SecondaryAbilityUseCount => CurrentSecondary != null ? CurrentSecondary.UseCount : 0;
        private HeroSecondaryAbility CurrentSecondary
        {
            get
            {
                if (secondaryAbilities == null) return null;
                for (int i = 0; i < secondaryAbilities.Length; i++)
                    if (secondaryAbilities[i] != null && secondaryAbilities[i].AbilityClass == Class &&
                        secondaryAbilities[i].VariantIndex == SecondaryAbilityVariant)
                        return secondaryAbilities[i];
                return null;
            }
        }

        public static event Action<HeroClass> AttackPerformed;
        public static event Action<HeroClass> AbilityPerformed;
        public static event Action DodgePerformed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAudioEvents()
        {
            AttackPerformed = null;
            AbilityPerformed = null;
            DodgePerformed = null;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            // Rooms have a flat foundation. Keep a little tolerance for seams, but
            // don't let the capsule round up onto cover during rolls or charges.
            controller.stepOffset = .04f;
            HitStop.Prepare();
            HeroAbilityEffect.Prepare();
            CombatProjectile.Prepare(ProjectileStyle.Arrow, arrowMaterial, 7, true);
            CombatProjectile.Prepare(ProjectileStyle.Arcane, magicMaterial, 2, true);
            health = GetComponent<Health>();
            progression = GetComponent<HeroProgression>();
            if (progression == null) progression = gameObject.AddComponent<HeroProgression>();
            progression.Configure(this);
            dropBuffs = GetComponent<DropBuffTracker>();
            if (dropBuffs == null) dropBuffs = gameObject.AddComponent<DropBuffTracker>();

            secondaryAbilities = new HeroSecondaryAbility[]
            {
                gameObject.AddComponent<ShieldChargeAbility>(),
                gameObject.AddComponent<GuardPulseAbility>(),
                gameObject.AddComponent<ArrowRainAbility>(),
                gameObject.AddComponent<PowerShotAbility>(),
                gameObject.AddComponent<ChainLightningAbility>(),
                gameObject.AddComponent<RiftStormAbility>()
            };
            for (int i = 0; i < secondaryAbilities.Length; i++) secondaryAbilities[i].Configure(this);

            attackAction = new InputAction("Attack", InputActionType.Button);
            attackAction.AddBinding("<Mouse>/leftButton");
            abilityAction = new InputAction("Ability", InputActionType.Button);
            abilityAction.AddBinding("<Mouse>/rightButton");
        }

        private void Start()
        {
            AbilitySigil.Prime(transform.position);
            HeroAbilityEffect.PrimeFragments(transform.position, arrowMaterial, magicMaterial);
        }

        private void OnEnable()
        {
            attackAction.Enable();
            abilityAction.Enable();
        }

        private void OnDisable()
        {
            buffered = CombatInput.None;
            attackAction.Disable();
            abilityAction.Disable();
        }

        private void OnDestroy()
        {
            attackAction.Dispose();
            abilityAction.Dispose();
        }

        public bool SetSecondaryVariant(int variantIndex)
        {
            if (variantIndex < 0 || variantIndex > 1 || GameFlow.Instance == null || GameFlow.Instance.State != GameState.Title)
                return false;
            RestoreSecondaryVariant(variantIndex);
            return true;
        }

        internal void RestoreSecondaryVariant(int variantIndex)
        {
            selectedSecondaryVariants[(int)Class] = Mathf.Clamp(variantIndex, 0, 1);
            if (secondaryAbilities != null)
                for (int i = 0; i < secondaryAbilities.Length; i++)
                    if (secondaryAbilities[i] != null && secondaryAbilities[i].AbilityClass == Class)
                        secondaryAbilities[i].ResetForClassChange();
            Debug.Log($"HERO SECONDARY VARIANT: class={Class} variant={variantIndex} name={SecondaryAbilityName}");
        }

        internal int OutfitId => appearance != null ? appearance.OutfitId(Class) : 0;
        internal void PreviewOutfit(int id)
        {
            if (appearance != null) appearance.Preview(Class, id);
        }

        public void ConfigureClass(HeroClass nextClass)
        {
            buffered = CombatInput.None;
            Motion.Reset();
            Class = nextClass;
            classStats = HeroClassStats.DefaultFor(Class);
            if (classDefinitions != null)
            {
                for (int i = 0; i < classDefinitions.Length; i++)
                {
                    HeroClassDefinition definition = classDefinitions[i];
                    if (definition == null || definition.Class != Class) continue;
                    classStats = definition.Stats;
                    break;
                }
            }
            if (health == null) health = GetComponent<Health>();
            attackTime = -1f;
            attackHit = false;
            abilityTime = -1f;
            abilityHit = false;
            abilityCooldown = 0f;
            abilityUses = 0;
            if (secondaryAbilities != null)
                for (int i = 0; i < secondaryAbilities.Length; i++) secondaryAbilities[i].ResetForClassChange();
            if (progression == null)
            {
                progression = GetComponent<HeroProgression>();
                if (progression == null) progression = gameObject.AddComponent<HeroProgression>();
                progression.Configure(this);
            }
            ApplyProgression(progression.GetModifiers(Class), true, 0f);
            if (appearance != null) appearance.ConfigureClass(Class);
            animator.ConfigureClass(Class);
        }

        public void ApplyProgression(HeroStatModifiers modifiers, bool restoreHealth, float healAmount)
        {
            moveSpeed = classStats.MoveSpeed * modifiers.MoveMultiplier;
            // Very fast stacks still need to reach their release frame.
            attackDuration = Mathf.Max(classStats.AttackHitTime+.012f,classStats.AttackDuration * modifiers.AttackDurationMultiplier);
            attackDamage = classStats.AttackDamage * modifiers.DamageMultiplier;
            attackRange = classStats.AttackRange + modifiers.RangeBonus;
            meleeRadius = classStats.MeleeRadius + modifiers.MeleeRadiusBonus;
            splashRadius = classStats.SplashRadius + modifiers.SplashRadiusBonus;
            projectileSpeed = classStats.ProjectileSpeed * modifiers.ProjectileSpeedMultiplier;
            dodgeCooldownDuration = classStats.DodgeCooldown * modifiers.DodgeCooldownMultiplier;
            abilityCooldownMultiplier = modifiers.AbilityCooldownMultiplier;
            abilityCooldownReduction = modifiers.AbilityCooldownReduction;
            abilityDamageMultiplier = modifiers.AbilityDamageMultiplier;
            abilityRadiusBonus = modifiers.AbilityRadiusBonus;
            abilityProjectileCountBonus = modifiers.AbilityProjectileCountBonus;
            abilityCooldown = Mathf.Min(abilityCooldown, AbilityCooldownDuration);
            health.ConfigureMaximum(classStats.MaximumHealth + modifiers.MaximumHealthBonus, restoreHealth, healAmount);
        }

        private void Update()
        {
            if (GameFlow.Instance == null || !GameFlow.Instance.IsControllable || health.IsDead)
            {
                buffered = CombatInput.None;
                if (health.IsDead && secondaryAbilities != null)
                    for (int i = 0; i < secondaryAbilities.Length; i++) secondaryAbilities[i].Cancel();
                animator.SetMove(0f);
                return;
            }

            float dt = Time.deltaTime;
            dodgeCooldown = Mathf.Max(0f, dodgeCooldown - dt);
            abilityCooldown = Mathf.Max(0f, abilityCooldown - dt);
            HeroSecondaryAbility secondary = CurrentSecondary;
            bool secondaryCasting = secondary != null && secondary.IsCasting;
            Vector2 input = PlayControls.Move();
            Vector3 forward = cameraTransform.forward;
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = cameraTransform.right;
            right.y = 0f;
            right.Normalize();
            Vector3 wishDirection = Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);

            if (PlayControls.Pressed(PlayKey.Dodge) && dodgeCooldown <= 0f && !secondaryCasting)
            {
                dodgeOrigin = transform.position;
                dodgeDirection = wishDirection.sqrMagnitude > 0.01f ? wishDirection : transform.forward;
                buffered = CombatInput.None;
                perfectUsed = false;
                dodgeTime = 0.25f;
                dodgeCooldown = dodgeCooldownDuration;
                attackTime = -1f;
                abilityTime = -1f;
                health.Invulnerable = true;
                animator.TriggerDodge();
                DodgePerformed?.Invoke();
            }

            Motion.RecordIntent(dodgeTime > 0f ? dodgeDirection : wishDirection);

            // Remember one press near the end of an animation. Hit-stop freezes
            // this timer with the action. Dodging, menus and changing rooms clear it.
            CombatInput pressed = CombatInput.None;
            if (dodgeTime <= 0f)
            {
                if (attackAction.WasPressedThisFrame()) pressed = CombatInput.Basic;
                else if (abilityAction.WasPressedThisFrame() && abilityCooldown <= BufferSeconds)
                    pressed = CombatInput.Primary;
                else if (PlayControls.Pressed(PlayKey.Secondary) && secondary != null && secondary.Cooldown <= BufferSeconds)
                    pressed = CombatInput.Secondary;
            }
            if (pressed != CombatInput.None)
            {
                buffered = pressed;
                bufferUntil = Time.time + BufferSeconds;
            }
            else if (Time.time > bufferUntil) buffered = CombatInput.None;

            CombatInput action = CombatInput.None;
            if (buffered != CombatInput.None && attackTime < 0f && abilityTime < 0f &&
                dodgeTime <= 0f && !secondaryCasting && dt > 0f &&
                (buffered != CombatInput.Primary || abilityCooldown <= 0f) &&
                (buffered != CombatInput.Secondary || (secondary != null && secondary.Cooldown <= 0f)))
            {
                action = buffered;
                buffered = CombatInput.None;
            }
            if (action == CombatInput.Basic)
            {
                attackTime = 0f;
                attackHit = false;
                attacks++;
                FaceTargetForAttack();
                animator.BeginAction(attackDuration, classStats.AttackHitTime, false);
                AttackPerformed?.Invoke(Class);
            }

            else if (action == CombatInput.Primary)
            {
                abilityTime = 0f;
                abilityHit = false;
                abilityCooldown = AbilityCooldownDuration;
                if (GameFlow.Instance.State == GameState.Playing) progression.Relics.OnPrimary();
                abilityUses++;
                FaceTargetForAttack();
                animator.BeginAction(0.5f, 0.2f, true);
                AbilityPerformed?.Invoke(Class);
                if (RunSaveSystem.IsQaIsolated) Debug.Log($"HERO ABILITY CAST: class={Class} name={AbilityName} cooldown={AbilityCooldownDuration:0.0} damage={AbilityDamage:0.0} radius={AbilityRadius:0.00}");
            }

            else if (action == CombatInput.Secondary && secondary != null && secondary.TryCast())
            {
                if (GameFlow.Instance.State == GameState.Playing) progression.Relics.OnSecondary();
                FaceTargetForSecondaryAbility();
                animator.BeginSecondary(SecondaryAbilityVariant);
                secondaryCasting = true;
            }

            bool acting = attackTime >= 0f || abilityTime >= 0f || secondaryCasting;
            Vector3 desired;
            if (dodgeTime > 0f)
            {
                dodgeTime -= dt;
                desired = dodgeDirection * 16f;
                transform.rotation = Quaternion.LookRotation(dodgeDirection, Vector3.up);
                if (dodgeTime <= 0f)
                {
                    health.Invulnerable = false;
                    Motion.CompletedDodge(transform.position - dodgeOrigin);
                }
            }
            else
            {
                float speed = MoveSpeed * (acting ? classStats.ActingMoveMultiplier : 1f);
                desired = wishDirection * speed;
                if (secondaryCasting && secondary.BlocksMovement)
                {
                    desired = Vector3.zero;
                    planarVelocity = Vector3.zero;
                }
                if (wishDirection.sqrMagnitude > 0.001f && !acting)
                {
                    Quaternion target = Quaternion.LookRotation(wishDirection, Vector3.up);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, target, 720f * dt);
                }
            }

            planarVelocity = Vector3.MoveTowards(planarVelocity, desired, 35f * dt);
            verticalVelocity = controller.isGrounded ? -2f : verticalVelocity - 24f * dt;
            controller.Move((planarVelocity + Vector3.up * verticalVelocity) * dt);

            if (attackTime >= 0f)
            {
                attackTime += dt;
                if (!attackHit && attackTime >= classStats.AttackHitTime)
                {
                    attackHit = true;
                    PerformAttack();
                }
                if (attackTime >= attackDuration) attackTime = -1f;
            }

            if (abilityTime >= 0f)
            {
                abilityTime += dt;
                if (!abilityHit && abilityTime >= 0.2f)
                {
                    abilityHit = true;
                    PerformAbility();
                }
                if (abilityTime >= 0.5f) abilityTime = -1f;
            }

            Vector3 actual = controller.velocity;
            actual.y = 0f;
            Motion.Observe(actual, dt);
            animator.SetMove(actual.magnitude / MoveSpeed);
            if (transform.position.y < -8f) health.TakeDamage(health.Maximum);
        }

        private Health AimTarget()
        {
            Health target = targetLock != null
                ? (targetLock.Current != null ? targetLock.Current : targetLock.NearestAvailableTarget())
                : enemyHealth;
            return target != null && !target.IsDead ? target : null;
        }

        private void FaceTargetForAttack()
        {
            Health target = AimTarget();
            if (Class != HeroClass.Warrior)
            {
                if (target != null)
                {
                    Vector3 toTarget = target.transform.position - transform.position;
                    toTarget.y = 0f;
                    if (toTarget.sqrMagnitude <= attackRange * attackRange && toTarget.sqrMagnitude > 0.001f)
                        transform.rotation = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
                }
                return;
            }

            if (target == null) return;
            Vector3 toEnemy = target.transform.position - transform.position;
            toEnemy.y = 0f;
            if (toEnemy.sqrMagnitude <= 3.2f * 3.2f && toEnemy.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(toEnemy.normalized, Vector3.up);
        }

        private void FaceTargetForSecondaryAbility()
        {
            Health target = AimTarget();
            if (target == null) return;
            Vector3 toTarget = target.transform.position - transform.position;
            toTarget.y = 0f;
            float aimRange = Class == HeroClass.Warrior ? 7.5f : attackRange;
            if (toTarget.sqrMagnitude <= aimRange * aimRange && toTarget.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
        }

        private void PerformAttack()
        {
            // Resolve once on release so every target of this swing or splash shares one charge.
            float basicDamage = progression.Relics.BeginBasicAttack(AttackDamage);
            if (Class != HeroClass.Warrior)
            {
                Health target = AimTarget();
                Vector3 origin = ProjectileOrigin;
                Vector3 direction = transform.forward;
                if (target != null && (target.transform.position - transform.position).sqrMagnitude <= attackRange * attackRange)
                    direction = (target.transform.position + Vector3.up * 1.05f - origin).normalized;
                CombatProjectile.Spawn(health, true, origin, direction,
                    projectileSpeed, basicDamage, attackRange, splashRadius,
                    Class == HeroClass.Archer ? ProjectileStyle.Arrow : ProjectileStyle.Arcane,
                    Class == HeroClass.Archer ? arrowMaterial : magicMaterial, true);
                if (RunSaveSystem.IsQaIsolated) Debug.Log($"HERO PROJECTILE: class={Class} damage={basicDamage:0.0} speed={projectileSpeed:0.0} range={attackRange:0.0} splash={splashRadius:0.00}");
                return;
            }

            Vector3 center = transform.position + Vector3.up + transform.forward * 1.1f;
            damagedTargets.Clear();
            int hitCount = Physics.OverlapSphereNonAlloc(center, meleeRadius, overlapResults);
            for (int i = 0; i < hitCount; i++)
            {
                Health target = overlapResults[i].GetComponentInParent<Health>();
                if (target == null || target == health || (target.GetComponent<EnemyUnit>() == null && target.GetComponent<DestructibleProp>() == null) || target.IsDead || !damagedTargets.Add(target)) continue;
                Vector3 toTarget = target.transform.position - transform.position;
                toTarget.y = 0f;
                if (Vector3.Dot(transform.forward, toTarget.normalized) < 0.1f) continue;
                float applied = target.TakeHeroDamage(basicDamage, true);
                target.GetComponent<VoxelActorAnimator>()?.TriggerHit();
                HitStop.Trigger(0.05f);
                if (RunSaveSystem.IsQaIsolated) Debug.Log($"PLAYER HIT: target={target.name} hp={target.Current} damage={applied:0.0}");
            }
        }

        private void PerformAbility()
        {
            if (Class == HeroClass.Warrior)
            {
                Vector3 ground = new Vector3(transform.position.x, 0.14f, transform.position.z);
                HeroAbilityEffect.Spawn(ground, AbilityRadius, arrowMaterial, new Color(1f, 0.68f, 0.2f), 0.55f, Class);
                DamageEnemiesInRadius(transform.position + Vector3.up * 0.9f, AbilityRadius, AbilityDamage);
                return;
            }

            if (Class == HeroClass.Mage)
            {
                Health target = AimTarget();
                Vector3 center = transform.position + transform.forward * 5f;
                if (target != null && (target.transform.position - transform.position).sqrMagnitude <= (attackRange + 4f) * (attackRange + 4f))
                    center = target.transform.position;
                center.y = 0.14f;
                HeroAbilityEffect.Spawn(center, AbilityRadius, magicMaterial, new Color(0.65f, 0.35f, 1f), 0.7f, Class);
                DamageEnemiesInRadius(center + Vector3.up * 0.9f, AbilityRadius, AbilityDamage);
                return;
            }

            Health aim = AimTarget();
            Vector3 origin = ProjectileOrigin;
            Vector3 direction = transform.forward;
            if (aim != null && (aim.transform.position - transform.position).sqrMagnitude <= (attackRange + 4f) * (attackRange + 4f))
                direction = (aim.transform.position + Vector3.up * 1.05f - origin).normalized;
            int projectileCount = AbilityProjectileCount;
            for (int i = 0; i < projectileCount; i++)
            {
                float angle = (i - (projectileCount - 1) * 0.5f) * 7f;
                Vector3 shotDirection = Quaternion.AngleAxis(angle, Vector3.up) * direction;
                CombatProjectile.Spawn(health, true, origin, shotDirection,
                    projectileSpeed * 1.1f, AbilityDamage, attackRange + 4f, 0f,
                    ProjectileStyle.Arrow, arrowMaterial);
            }
            Vector3 effectPosition = new Vector3(transform.position.x, 0.14f, transform.position.z);
            HeroAbilityEffect.Spawn(effectPosition, 1.3f, arrowMaterial, new Color(0.55f, 1f, 0.65f), 0.35f);
            if (RunSaveSystem.IsQaIsolated) Debug.Log($"HERO ABILITY VOLLEY: class={Class} projectiles={projectileCount} spread={(projectileCount - 1) * 7} speed={projectileSpeed * 1.1f:0.0}");
        }

        private void DamageEnemiesInRadius(Vector3 center, float radius, float damage)
        {
            damagedTargets.Clear();
            int hitCount = Physics.OverlapSphereNonAlloc(center, radius, overlapResults,
                ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hitCount; i++)
            {
                Health target = overlapResults[i].GetComponentInParent<Health>();
                if (target == null || target == health || (target.GetComponent<EnemyUnit>() == null && target.GetComponent<DestructibleProp>() == null) || target.IsDead || !damagedTargets.Add(target)) continue;
                float applied = target.TakeHeroDamage(damage);
                target.GetComponent<VoxelActorAnimator>()?.TriggerHit();
                HitStop.Trigger(0.05f);
                if (RunSaveSystem.IsQaIsolated) Debug.Log($"ABILITY HIT: class={Class} name={AbilityName} target={target.name} hp={target.Current:0.0} damage={applied:0.0}");
            }
        }

        internal void ShortenCooldowns(float primary, float secondary)
        {
            abilityCooldown = Mathf.Max(0,abilityCooldown-primary);
            if (secondary > 0) CurrentSecondary?.ShortenCooldown(secondary);
            if (RunSaveSystem.IsQaIsolated)
                Debug.Log($"RELIC REFUND primary={primary:0.##} secondary={secondary:0.##} left={abilityCooldown:0.##}/{SecondaryAbilityCooldown:0.##}");
        }

        public void ResetForNextRoom()
        {
            progression.Relics.ResetEncounter();
            buffered = CombatInput.None;
            Motion.Reset();
            health.ResetMeleeWindow();
            dropBuffs.ClearRoom();
            planarVelocity = Vector3.zero;
            verticalVelocity = -2f;
            attackTime = -1f;
            abilityTime = -1f;
            dodgeTime = 0f;
            if (secondaryAbilities != null)
                for (int i = 0; i < secondaryAbilities.Length; i++) secondaryAbilities[i].ResetForNextRoom();
            health.Invulnerable = false;
            animator.ResetPose();
        }

        public string QaTel() =>
            $"class={Class} hp={health.Current:0}/{health.Maximum:0} dodge={dodgeCooldown:0.00} ability={AbilityName} ability_cd={abilityCooldown:0.00} ability_cd_duration={AbilityCooldownDuration:0.00} ability_uses={abilityUses} ability_damage={AbilityDamage:0.0} ability_radius={AbilityRadius:0.00} ability_projectiles={AbilityProjectileCount} secondary_variant={SecondaryAbilityVariant} {CurrentSecondary?.QaTel()} attacks={attacks} target={(targetLock != null && targetLock.Current != null ? targetLock.Current.name : "None")} state={GameFlow.Instance?.State} {progression.QaTel()} {CombatProjectile.PoolTelemetry}";
    }
}
