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
        private InputAction moveAction;
        private InputAction attackAction;
        private InputAction abilityAction;
        private InputAction secondaryAction;
        private InputAction dodgeAction;
        private HeroSecondaryAbility[] secondaryAbilities;
        private readonly Collider[] overlapResults = new Collider[64];
        private readonly HashSet<Health> damagedTargets = new HashSet<Health>();
        private Vector3 planarVelocity;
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
        private float dodgeCooldown;
        private float abilityTime = -1f;
        private float abilityCooldown;
        private float abilityCooldownMultiplier = 1f;
        private float abilityCooldownReduction;
        private float abilityDamageMultiplier = 1f;
        private float abilityRadiusBonus;
        private int abilityProjectileCountBonus;
        private bool attackHit;
        private bool abilityHit;
        private int attacks;
        private int abilityUses;

        public HeroClass Class { get; private set; } = HeroClass.Warrior;
        public float DodgeCooldown => dodgeCooldown;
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
        public float XPBonusMultiplier => dropBuffs.XPBonusMultiplier;
        public float AttackDuration => attackDuration;
        public float MeleeRadius => meleeRadius;
        public float SplashRadius => splashRadius;
        public float AbilityDamage => attackDamage * classStats.AbilityDamageMultiplier * abilityDamageMultiplier;
        public float AbilityRadius => classStats.AbilityBaseRadius + (Class == HeroClass.Warrior ? meleeRadius : Class == HeroClass.Mage ? splashRadius : 0f) + abilityRadiusBonus;
        public int AbilityProjectileCount => classStats.AbilityProjectileCount + abilityProjectileCountBonus;
        public HeroProgression Progression => progression;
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
            health = GetComponent<Health>();
            progression = GetComponent<HeroProgression>();
            if (progression == null) progression = gameObject.AddComponent<HeroProgression>();
            progression.Configure(this);
            dropBuffs = GetComponent<DropBuffTracker>();
            if (dropBuffs == null) dropBuffs = gameObject.AddComponent<DropBuffTracker>();
            health.Changed += OnHealthChanged;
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

            moveAction = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            attackAction = new InputAction("Attack", InputActionType.Button);
            attackAction.AddBinding("<Mouse>/leftButton");
            abilityAction = new InputAction("Ability", InputActionType.Button);
            abilityAction.AddBinding("<Mouse>/rightButton");
            secondaryAction = new InputAction("SecondaryAbility", InputActionType.Button);
            secondaryAction.AddBinding("<Keyboard>/e");
            dodgeAction = new InputAction("Dodge", InputActionType.Button);
            dodgeAction.AddBinding("<Keyboard>/space");
        }

        private void OnEnable()
        {
            moveAction.Enable();
            attackAction.Enable();
            abilityAction.Enable();
            secondaryAction.Enable();
            dodgeAction.Enable();
        }

        private void OnDisable()
        {
            moveAction.Disable();
            attackAction.Disable();
            abilityAction.Disable();
            secondaryAction.Disable();
            dodgeAction.Disable();
        }

        private void OnDestroy()
        {
            moveAction.Dispose();
            attackAction.Dispose();
            abilityAction.Dispose();
            secondaryAction.Dispose();
            dodgeAction.Dispose();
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

        public void ConfigureClass(HeroClass nextClass)
        {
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
            attackDuration = classStats.AttackDuration * modifiers.AttackDurationMultiplier;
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
            Vector2 input = moveAction.ReadValue<Vector2>();
            Vector3 forward = cameraTransform.forward;
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = cameraTransform.right;
            right.y = 0f;
            right.Normalize();
            Vector3 wishDirection = Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);

            if (dodgeAction.WasPressedThisFrame() && dodgeCooldown <= 0f && !secondaryCasting)
            {
                dodgeDirection = wishDirection.sqrMagnitude > 0.01f ? wishDirection : transform.forward;
                dodgeTime = 0.25f;
                dodgeCooldown = dodgeCooldownDuration;
                attackTime = -1f;
                abilityTime = -1f;
                health.Invulnerable = true;
                animator.TriggerDodge();
                DodgePerformed?.Invoke();
            }

            if (attackAction.WasPressedThisFrame() && attackTime < 0f && abilityTime < 0f && dodgeTime <= 0f && !secondaryCasting)
            {
                attackTime = 0f;
                attackHit = false;
                attacks++;
                FaceTargetForAttack();
                animator.TriggerAttack();
                AttackPerformed?.Invoke(Class);
            }

            if (abilityAction.WasPressedThisFrame() && abilityCooldown <= 0f && abilityTime < 0f && attackTime < 0f && dodgeTime <= 0f && !secondaryCasting)
            {
                abilityTime = 0f;
                abilityHit = false;
                abilityCooldown = AbilityCooldownDuration;
                abilityUses++;
                FaceTargetForAttack();
                animator.TriggerAttack();
                AbilityPerformed?.Invoke(Class);
                Debug.Log($"HERO ABILITY CAST: class={Class} name={AbilityName} cooldown={AbilityCooldownDuration:0.0} damage={AbilityDamage:0.0} radius={AbilityRadius:0.00}");
            }

            if (secondaryAction.WasPressedThisFrame() && !secondaryCasting &&
                abilityTime < 0f && attackTime < 0f && dodgeTime <= 0f && secondary != null && secondary.TryCast())
            {
                FaceTargetForSecondaryAbility();
                animator.TriggerAttack();
                secondaryCasting = true;
            }

            bool acting = attackTime >= 0f || abilityTime >= 0f || secondaryCasting;
            Vector3 desired;
            if (dodgeTime > 0f)
            {
                dodgeTime -= dt;
                desired = dodgeDirection * 16f;
                transform.rotation = Quaternion.LookRotation(dodgeDirection, Vector3.up);
                if (dodgeTime <= 0f) health.Invulnerable = false;
            }
            else
            {
                float speed = acting ? moveSpeed * classStats.ActingMoveMultiplier : moveSpeed;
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

            animator.SetMove(planarVelocity.magnitude / moveSpeed);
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
            if (Class != HeroClass.Warrior)
            {
                Health target = AimTarget();
                Vector3 origin = transform.position + Vector3.up * 1.25f + transform.forward * 0.7f;
                Vector3 direction = transform.forward;
                if (target != null && (target.transform.position - transform.position).sqrMagnitude <= attackRange * attackRange)
                    direction = (target.transform.position + Vector3.up * 1.05f - origin).normalized;
                CombatProjectile.Spawn(health, true, origin, direction,
                    projectileSpeed, attackDamage, attackRange, splashRadius,
                    Class == HeroClass.Archer ? ProjectileStyle.Arrow : ProjectileStyle.Arcane,
                    Class == HeroClass.Archer ? arrowMaterial : magicMaterial);
                Debug.Log($"HERO PROJECTILE: class={Class} damage={attackDamage:0.0} speed={projectileSpeed:0.0} range={attackRange:0.0} splash={splashRadius:0.00}");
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
                target.TakeDamage(attackDamage);
                target.GetComponent<VoxelActorAnimator>()?.TriggerHit();
                HitStop.Trigger(0.05f);
                Debug.Log($"PLAYER HIT: target={target.name} hp={target.Current} damage={attackDamage:0.0}");
            }
        }

        private void PerformAbility()
        {
            if (Class == HeroClass.Warrior)
            {
                Vector3 ground = new Vector3(transform.position.x, 0.14f, transform.position.z);
                HeroAbilityEffect.Spawn(ground, AbilityRadius, arrowMaterial, new Color(1f, 0.68f, 0.2f), 0.55f);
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
                HeroAbilityEffect.Spawn(center, AbilityRadius, magicMaterial, new Color(0.65f, 0.35f, 1f), 0.7f);
                DamageEnemiesInRadius(center + Vector3.up * 0.9f, AbilityRadius, AbilityDamage);
                return;
            }

            Health aim = AimTarget();
            Vector3 origin = transform.position + Vector3.up * 1.25f + transform.forward * 0.7f;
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
            Debug.Log($"HERO ABILITY VOLLEY: class={Class} projectiles={projectileCount} spread={(projectileCount - 1) * 7} speed={projectileSpeed * 1.1f:0.0}");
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
                target.TakeDamage(damage);
                target.GetComponent<VoxelActorAnimator>()?.TriggerHit();
                HitStop.Trigger(0.05f);
                Debug.Log($"ABILITY HIT: class={Class} name={AbilityName} target={target.name} hp={target.Current:0.0} damage={damage:0.0}");
            }
        }

        public void ResetForNextRoom()
        {
            planarVelocity = Vector3.zero;
            verticalVelocity = -2f;
            attackTime = -1f;
            abilityTime = -1f;
            dodgeTime = 0f;
            if (secondaryAbilities != null)
                for (int i = 0; i < secondaryAbilities.Length; i++) secondaryAbilities[i].ResetForNextRoom();
            health.Invulnerable = false;
            animator.SetMove(0f);
        }

        private void OnHealthChanged(float current, float maximum)
        {
            if (current < maximum) animator.TriggerHit();
        }

        public string QaTel() =>
            $"class={Class} hp={health.Current:0}/{health.Maximum:0} dodge={dodgeCooldown:0.00} ability={AbilityName} ability_cd={abilityCooldown:0.00} ability_cd_duration={AbilityCooldownDuration:0.00} ability_uses={abilityUses} ability_damage={AbilityDamage:0.0} ability_radius={AbilityRadius:0.00} ability_projectiles={AbilityProjectileCount} secondary_variant={SecondaryAbilityVariant} {CurrentSecondary?.QaTel()} attacks={attacks} target={(targetLock != null && targetLock.Current != null ? targetLock.Current.name : "None")} state={GameFlow.Instance?.State} {progression.QaTel()} {CombatProjectile.PoolTelemetry}";
    }
}
