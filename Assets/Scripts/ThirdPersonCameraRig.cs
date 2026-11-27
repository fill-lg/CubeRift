using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CubeRift
{
    public sealed class ThirdPersonCameraRig : MonoBehaviour
    {
        [SerializeField] private CinemachineOrbitalFollow orbital;
        [SerializeField] private TargetLockController targetLock;
        [SerializeField, Range(0.01f, 0.5f)] private float horizontalSensitivity = 0.12f;
        [SerializeField, Range(0.01f, 0.5f)] private float verticalSensitivity = 0.08f;
        private InputAction lookAction;

        private void Awake()
        {
            lookAction = new InputAction("Look", InputActionType.Value, expectedControlType: "Vector2");
            lookAction.AddBinding("<Mouse>/delta");
            orbital.HorizontalAxis.Recentering.Enabled = false;
            orbital.VerticalAxis.Recentering.Enabled = false;
        }

        private void OnEnable() => lookAction.Enable();
        private void OnDisable() => lookAction.Disable();

        private void Update()
        {
            if (GameFlow.Instance == null || !GameFlow.Instance.IsControllable) return;
            if (targetLock != null && targetLock.Current != null)
            {
                Vector3 fromTarget = targetLock.transform.position - targetLock.Current.transform.position;
                fromTarget.y = 0f;
                if (fromTarget.sqrMagnitude > 0.01f)
                {
                    float desiredYaw = Mathf.Atan2(fromTarget.x, fromTarget.z) * Mathf.Rad2Deg + 180f;
                    float blend = 1f - Mathf.Exp(-8f * Time.deltaTime);
                    orbital.HorizontalAxis.Value = Mathf.LerpAngle(orbital.HorizontalAxis.Value, desiredYaw, blend);
                    orbital.VerticalAxis.Value = Mathf.Lerp(orbital.VerticalAxis.Value, 18f, blend);
                }
                return;
            }

            Vector2 delta = lookAction.ReadValue<Vector2>();
            orbital.HorizontalAxis.Value += delta.x * horizontalSensitivity;
            orbital.VerticalAxis.Value = Mathf.Clamp(
                orbital.VerticalAxis.Value - delta.y * verticalSensitivity, -10f, 45f);
        }

        public void ResetView()
        {
            orbital.HorizontalAxis.Value = 180f;
            orbital.VerticalAxis.Value = 20f;
        }

        public string QaTel() =>
            $"camera_pitch={orbital.VerticalAxis.Value:0.00} target_fps={Application.targetFrameRate} vsync={QualitySettings.vSyncCount}";
    }
}
