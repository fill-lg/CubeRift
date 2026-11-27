using UnityEngine;

namespace CubeRift
{
    public sealed class VoxelActorAnimator : MonoBehaviour
    {
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;

        private float moveAmount;
        private float phase;
        private float attackTime = -1f;
        private float hitTime;

        public void SetMove(float normalizedSpeed) => moveAmount = Mathf.Clamp01(normalizedSpeed);
        public void TriggerAttack() => attackTime = 0f;
        public void TriggerHit() => hitTime = 0.16f;

        private void Update()
        {
            float dt = Time.deltaTime;
            phase += dt * Mathf.Lerp(2f, 10f, moveAmount);
            float swing = Mathf.Sin(phase) * 42f * moveAmount;
            float idle = Mathf.Sin(phase) * 1.5f;

            leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            leftArm.localRotation = Quaternion.Euler(-swing * 0.65f + idle, 0f, 0f);

            if (attackTime >= 0f)
            {
                attackTime += dt;
                float p = Mathf.Clamp01(attackTime / 0.42f);
                float attackSwing = Mathf.Sin(p * Mathf.PI) * -125f;
                rightArm.localRotation = Quaternion.Euler(attackSwing, 0f, -12f);
                visualRoot.localRotation = Quaternion.Euler(0f, Mathf.Sin(p * Mathf.PI) * -18f, 0f);
                if (p >= 1f) attackTime = -1f;
            }
            else
            {
                rightArm.localRotation = Quaternion.Euler(swing * 0.65f + idle, 0f, 0f);
                visualRoot.localRotation = Quaternion.identity;
            }

            if (hitTime > 0f)
            {
                hitTime -= dt;
                visualRoot.localPosition = new Vector3(0f, 0f, -Mathf.Sin(hitTime / 0.16f * Mathf.PI) * 0.12f);
            }
            else visualRoot.localPosition = Vector3.zero;
        }
    }
}
