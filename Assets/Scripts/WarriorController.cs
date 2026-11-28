using UnityEngine;
using UnityEngine.InputSystem;

namespace CubeRift
{
    [RequireComponent(typeof(CharacterController), typeof(Health))]
    public sealed class WarriorController : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private VoxelActorAnimator animator;
        [SerializeField] private Health enemyHealth;
        [SerializeField] private TargetLockController targetLock;
        [SerializeField] private HeroAppearance appearance;
        [SerializeField] private Material arrowMaterial;
        [SerializeField] private Material magicMaterial;
        [SerializeField, Min(1f)] private float moveSpeed = 5.5f;

        private CharacterController controller;
        private Health health;
        private HeroProgression progression;
        private InputAction moveAction;
        private InputAction attackAction;
        private InputAction dodgeAction;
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
        private float baseMoveSpeed = 5.5f;
        private float baseAttackDuration = 0.42f;
        private float baseAttackDamage = 25f;
        private float baseAttackRange = 2.4f;
        private float baseMaximumHealth = 120f;
        private float baseProjectileSpeed = 27f;
        private float dodgeTime;
        private float dodgeCooldown;
        private bool attackHit;
        private int attacks;

        public HeroClass Class { get; private set; } = HeroClass.Warrior;
        public float DodgeCooldown => dodgeCooldown;
        public int AttackCount => attacks;
        public float AttackDamage => attackDamage;
        public float MaximumHealth => health != null ? health.Maximum : baseMaximumHealth;
        public float MoveSpeed => moveSpeed;
        public float AttackDuration => attackDuration;
        public float MeleeRadius => meleeRadius;
        public float SplashRadius => splashRadius;
        public HeroProgression Progression => progression;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            progression = GetComponent<HeroProgression>();
            if (progression == null) progression = gameObject.AddComponent<HeroProgression>();
            progression.Configure(this);
            health.Changed += OnHealthChanged;

            moveAction = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            attackAction = new InputAction("Attack", InputActionType.Button);
            attackAction.AddBinding("<Mouse>/leftButton");
            dodgeAction = new InputAction("Dodge", InputActionType.Button);
            dodgeAction.AddBinding("<Keyboard>/space");
        }

        private void OnEnable()
        {
            moveAction.Enable();
            attackAction.Enable();
            dodgeAction.Enable();
        }

        private void OnDisable()
        {
            moveAction.Disable();
            attackAction.Disable();
            dodgeAction.Disable();
        }

        public void ConfigureClass(HeroClass nextClass)
        {
            Class = nextClass;
            if (health == null) health = GetComponent<Health>();
            switch (Class)
            {
                case HeroClass.Archer:
                    baseMoveSpeed = 5.9f;
                    baseAttackDuration = 0.44f;
                    baseAttackDamage = 18f;
                    baseAttackRange = 22f;
                    baseMaximumHealth = 90f;
                    baseProjectileSpeed = 27f;
                    break;
                case HeroClass.Mage:
                    baseMoveSpeed = 5.2f;
                    baseAttackDuration = 0.72f;
                    baseAttackDamage = 34f;
                    baseAttackRange = 18f;
                    baseMaximumHealth = 85f;
                    baseProjectileSpeed = 17f;
                    break;
                default:
                    baseMoveSpeed = 5.5f;
                    baseAttackDuration = 0.42f;
                    baseAttackDamage = 25f;
                    baseAttackRange = 2.4f;
                    baseMaximumHealth = 120f;
                    baseProjectileSpeed = 27f;
                    break;
            }
            attackTime = -1f;
            attackHit = false;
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
            moveSpeed = baseMoveSpeed * modifiers.MoveMultiplier;
            attackDuration = baseAttackDuration * modifiers.AttackDurationMultiplier;
            attackDamage = baseAttackDamage * modifiers.DamageMultiplier;
            attackRange = baseAttackRange + modifiers.RangeBonus;
            meleeRadius = 1.25f + modifiers.MeleeRadiusBonus;
            splashRadius = (Class == HeroClass.Mage ? 2.15f : 0f) + modifiers.SplashRadiusBonus;
            projectileSpeed = baseProjectileSpeed * modifiers.ProjectileSpeedMultiplier;
            dodgeCooldownDuration = 1.1f * modifiers.DodgeCooldownMultiplier;
            health.ConfigureMaximum(baseMaximumHealth + modifiers.MaximumHealthBonus, restoreHealth, healAmount);
        }

        private void Update()
        {
            if (GameFlow.Instance == null || !GameFlow.Instance.IsControllable || health.IsDead)
            {
                animator.SetMove(0f);
                return;
            }

            float dt = Time.deltaTime;
            dodgeCooldown = Mathf.Max(0f, dodgeCooldown - dt);
            Vector2 input = moveAction.ReadValue<Vector2>();
            Vector3 forward = cameraTransform.forward;
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = cameraTransform.right;
            right.y = 0f;
            right.Normalize();
            Vector3 wishDirection = Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);

            if (dodgeAction.WasPressedThisFrame() && dodgeCooldown <= 0f)
            {
                dodgeDirection = wishDirection.sqrMagnitude > 0.01f ? wishDirection : transform.forward;
                dodgeTime = 0.25f;
                dodgeCooldown = dodgeCooldownDuration;
                attackTime = -1f;
                health.Invulnerable = true;
                animator.TriggerDodge();
            }

            if (attackAction.WasPressedThisFrame() && attackTime < 0f && dodgeTime <= 0f)
            {
                attackTime = 0f;
                attackHit = false;
                attacks++;
                FaceTargetForAttack();
                animator.TriggerAttack();
            }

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
                float speed = attackTime >= 0f ? moveSpeed * (Class == HeroClass.Warrior ? 0.45f : 0.7f) : moveSpeed;
                desired = wishDirection * speed;
                if (wishDirection.sqrMagnitude > 0.001f && attackTime < 0f)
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
                if (!attackHit && attackTime >= (Class == HeroClass.Warrior ? 0.16f : 0.22f))
                {
                    attackHit = true;
                    PerformAttack();
                }
                if (attackTime >= attackDuration) attackTime = -1f;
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
            foreach (Collider hit in Physics.OverlapSphere(center, meleeRadius))
            {
                Health target = hit.GetComponentInParent<Health>();
                if (target == null || target == health || target.GetComponent<EnemyUnit>() == null || target.IsDead) continue;
                Vector3 toTarget = target.transform.position - transform.position;
                toTarget.y = 0f;
                if (Vector3.Dot(transform.forward, toTarget.normalized) < 0.1f) continue;
                target.TakeDamage(attackDamage);
                target.GetComponent<VoxelActorAnimator>()?.TriggerHit();
                Debug.Log($"PLAYER HIT: target={target.name} hp={target.Current} damage={attackDamage:0.0}");
            }
        }

        public void ResetForNextRoom()
        {
            planarVelocity = Vector3.zero;
            verticalVelocity = -2f;
            attackTime = -1f;
            dodgeTime = 0f;
            health.Invulnerable = false;
            animator.SetMove(0f);
        }

        private void OnHealthChanged(float current, float maximum)
        {
            if (current < maximum) animator.TriggerHit();
        }

        public string QaTel() =>
            $"class={Class} hp={health.Current:0}/{health.Maximum:0} dodge={dodgeCooldown:0.00} attacks={attacks} target={(targetLock != null && targetLock.Current != null ? targetLock.Current.name : "None")} state={GameFlow.Instance?.State} {progression.QaTel()}";
    }
}
