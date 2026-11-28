using UnityEngine;

namespace CubeRift
{
    public sealed class VoxelActorAnimator : MonoBehaviour
    {
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform torso;
        [SerializeField] private Transform head;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private TrailRenderer weaponTrail;

        private HeroClass heroClass = HeroClass.Warrior;
        private float moveAmount;
        private float moveTarget;
        private float phase;
        private float attackTime = -1f;
        private float windupTime;
        private float windupDuration;
        private float hitTime;
        private float dodgeTime;

        private void Awake()
        {
            VoxelGeometry.EnhanceActors(visualRoot);
            if (weaponTrail != null) weaponTrail.emitting = false;
        }

        public void ConfigureRig(Transform root, Transform newTorso, Transform newHead, Transform newLeftArm,
            Transform newRightArm, Transform newLeftLeg, Transform newRightLeg, TrailRenderer newWeaponTrail)
        {
            visualRoot = root;
            torso = newTorso;
            head = newHead;
            leftArm = newLeftArm;
            rightArm = newRightArm;
            leftLeg = newLeftLeg;
            rightLeg = newRightLeg;
            weaponTrail = newWeaponTrail;
            attackTime = -1f;
            windupTime = 0f;
            VoxelGeometry.EnhanceActors(visualRoot);
        }

        public void ConfigureClass(HeroClass newClass) => heroClass = newClass;
        public void SetMove(float normalizedSpeed) => moveTarget = Mathf.Clamp01(normalizedSpeed);
        public void TriggerAttack() => attackTime = 0f;
        public void TriggerHit() => hitTime = 0.2f;
        public void TriggerDodge() => dodgeTime = 0.25f;

        public void TriggerWindup(float duration)
        {
            windupDuration = Mathf.Max(0.1f, duration);
            windupTime = windupDuration;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            moveAmount = Mathf.Lerp(moveAmount, moveTarget, 1f - Mathf.Exp(-10f * dt));
            phase += dt * Mathf.Lerp(2.2f, 10.5f, moveAmount);
            float swing = Mathf.Sin(phase) * 43f * moveAmount;
            float idle = Mathf.Sin(phase * 0.65f) * 1.5f;
            float stepBob = Mathf.Abs(Mathf.Sin(phase)) * 0.055f * moveAmount;

            leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            leftArm.localRotation = Quaternion.Euler(-swing * 0.72f + idle, 0f, 7f);
            rightArm.localRotation = Quaternion.Euler(swing * 0.72f + idle, 0f, -7f);
            if (torso != null) torso.localRotation = Quaternion.Euler(-5f * moveAmount, 0f, Mathf.Sin(phase) * 2.5f * moveAmount);
            if (head != null) head.localRotation = Quaternion.Euler(-idle * 0.4f, Mathf.Sin(phase * 0.35f) * 4f * (1f - moveAmount), 0f);

            float bodyYaw = 0f;
            if (windupTime > 0f)
            {
                windupTime = Mathf.Max(0f, windupTime - dt);
                float charge = 1f - windupTime / windupDuration;
                rightArm.localRotation = Quaternion.Euler(Mathf.Lerp(0f, 58f, charge), -18f * charge, -24f * charge);
                bodyYaw = 18f * charge;
            }

            if (attackTime >= 0f)
            {
                windupTime = 0f;
                attackTime += dt;
                float duration = heroClass == HeroClass.Mage ? 0.72f : heroClass == HeroClass.Archer ? 0.44f : 0.46f;
                float p = Mathf.Clamp01(attackTime / duration);
                if (heroClass == HeroClass.Archer) AnimateArcher(p);
                else if (heroClass == HeroClass.Mage) AnimateMage(p, ref bodyYaw);
                else AnimateMelee(p, ref bodyYaw);
                if (weaponTrail != null) weaponTrail.emitting = heroClass == HeroClass.Warrior && p > 0.25f && p < 0.65f;
                if (p >= 1f)
                {
                    attackTime = -1f;
                    if (weaponTrail != null) weaponTrail.emitting = false;
                }
            }
            else if (weaponTrail != null) weaponTrail.emitting = false;

            float dodgeRoll = 0f;
            if (dodgeTime > 0f)
            {
                dodgeTime = Mathf.Max(0f, dodgeTime - dt);
                dodgeRoll = Mathf.Sin((1f - dodgeTime / 0.25f) * Mathf.PI) * 24f;
            }
            visualRoot.localRotation = Quaternion.Euler(0f, bodyYaw, dodgeRoll);

            float hitOffset = 0f;
            if (hitTime > 0f)
            {
                hitTime = Mathf.Max(0f, hitTime - dt);
                hitOffset = -Mathf.Sin(hitTime / 0.2f * Mathf.PI) * 0.14f;
            }
            visualRoot.localPosition = new Vector3(0f, stepBob, hitOffset);
        }

        private void AnimateMelee(float p, ref float bodyYaw)
        {
            if (p < 0.22f)
            {
                float anticipation = p / 0.22f;
                rightArm.localRotation = Quaternion.Euler(Mathf.Lerp(20f, 62f, anticipation), -22f, -28f);
                bodyYaw = 24f * anticipation;
            }
            else if (p < 0.62f)
            {
                float strike = Mathf.SmoothStep(0f, 1f, (p - 0.22f) / 0.4f);
                rightArm.localRotation = Quaternion.Euler(Mathf.Lerp(62f, -148f, strike), Mathf.Lerp(-22f, 18f, strike), -20f);
                bodyYaw = Mathf.Lerp(24f, -28f, strike);
            }
            else
            {
                float recover = (p - 0.62f) / 0.38f;
                rightArm.localRotation = Quaternion.Euler(Mathf.Lerp(-148f, 0f, recover), 0f, Mathf.Lerp(-20f, -7f, recover));
                bodyYaw = Mathf.Lerp(-28f, 0f, recover);
            }
        }

        private void AnimateArcher(float p)
        {
            float draw = Mathf.Sin(Mathf.Clamp01(p) * Mathf.PI);
            leftArm.localRotation = Quaternion.Euler(-82f, 0f, 4f);
            rightArm.localRotation = p < 0.5f
                ? Quaternion.Euler(Mathf.Lerp(-35f, -76f, p * 2f), 0f, -12f)
                : Quaternion.Euler(Mathf.Lerp(-76f, -18f, (p - 0.5f) * 2f), 0f, -7f);
            if (torso != null) torso.localRotation = Quaternion.Euler(-4f, -12f * draw, 0f);
        }

        private void AnimateMage(float p, ref float bodyYaw)
        {
            if (p < 0.32f)
            {
                float charge = p / 0.32f;
                rightArm.localRotation = Quaternion.Euler(Mathf.Lerp(-15f, -115f, charge), -12f, -16f);
                leftArm.localRotation = Quaternion.Euler(-35f * charge, 0f, 12f);
                bodyYaw = 12f * charge;
            }
            else
            {
                float cast = Mathf.SmoothStep(0f, 1f, (p - 0.32f) / 0.68f);
                rightArm.localRotation = Quaternion.Euler(Mathf.Lerp(-115f, -48f, cast), 0f, -8f);
                leftArm.localRotation = Quaternion.Euler(Mathf.Lerp(-35f, 0f, cast), 0f, 7f);
                bodyYaw = Mathf.Lerp(12f, -10f, cast);
            }
        }

        private void OnDisable()
        {
            if (weaponTrail != null) weaponTrail.emitting = false;
        }
    }
}
