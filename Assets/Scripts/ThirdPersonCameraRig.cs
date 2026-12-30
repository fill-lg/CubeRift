using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CubeRift
{
    public sealed class ThirdPersonCameraRig : MonoBehaviour
    {
        [SerializeField] private CinemachineOrbitalFollow orbital;
        [SerializeField] private CinemachineDeoccluder deoccluder;
        [SerializeField] private TargetLockController targetLock;
        [SerializeField, Range(0.01f, 0.5f)] private float horizontalSensitivity = 0.12f;
        [SerializeField, Range(0.01f, 0.5f)] private float verticalSensitivity = 0.08f;
        private InputAction lookAction;
        private float sensitivityMultiplier = 1f;
        private bool invertY;
        private ArenaCameraLift cameraLift;
        private CinemachineDeoccluder.ObstacleAvoidance? originalAvoidance;

        internal void FrameRoom(ArenaLayout layout)
        {
            if (deoccluder == null) return;
            originalAvoidance ??= deoccluder.AvoidObstacles;
            var options = originalAvoidance.Value;
            if (layout.Expanded)
            {
                // A lateral dodge can end against a gallery wall. Lift the orbit
                // over its lip instead of pulling the lens into the hero's chest.
                if (cameraLift == null) cameraLift = gameObject.AddComponent<ArenaCameraLift>();
                cameraLift.HalfWidth = layout.Width * .5f;
                options.Strategy = CinemachineDeoccluder.ObstacleAvoidance.ResolutionStrategy.PullCameraForward;
                options.UseFollowTarget.Enabled = true;
                options.UseFollowTarget.YOffset = 2.05f;
            }
            if (cameraLift != null) cameraLift.enabled = layout.Expanded;
            deoccluder.AvoidObstacles = options;
        }

        public void ApplySettings(GameSettingsSnapshot settings)
        {
            invertY = settings != null && settings.InvertY;
            sensitivityMultiplier = settings == null ? 1f : Mathf.Clamp(settings.CameraSensitivity,
                GameSettings.MinCameraSensitivity, GameSettings.MaxCameraSensitivity);
        }

        private void Awake()
        {
            lookAction = new InputAction("Look", InputActionType.Value, expectedControlType: "Vector2");
            lookAction.AddBinding("<Mouse>/delta");
            orbital.HorizontalAxis.Recentering.Enabled = false;
            orbital.VerticalAxis.Recentering.Enabled = false;
        }

        private void SyncSettings() => ApplySettings(GameSettings.Current);

        private void OnEnable()
        {
            GameSettings.Changed += SyncSettings;
            SyncSettings();
            lookAction.Enable();
        }

        private void OnDisable()
        {
            GameSettings.Changed -= SyncSettings;
            lookAction.Disable();
        }
        private void OnDestroy() => lookAction.Dispose();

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
                    float close = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.3f, 4.5f, fromTarget.magnitude));
                    orbital.VerticalAxis.Value = Mathf.Lerp(orbital.VerticalAxis.Value, 26f + 10f * close, blend);
                }
                return;
            }

            Vector2 delta = lookAction.ReadValue<Vector2>();
            orbital.HorizontalAxis.Value += delta.x * horizontalSensitivity * sensitivityMultiplier;
            orbital.VerticalAxis.Value = Mathf.Clamp(
                orbital.VerticalAxis.Value + (invertY ? delta.y : -delta.y) * verticalSensitivity * sensitivityMultiplier, -10f, 45f);
        }

        public void ResetView()
        {
            orbital.HorizontalAxis.Value = 180f;
            orbital.VerticalAxis.Value = 20f;
        }

        public string QaTel()
        {
            CinemachineCamera gameplayCamera = GetComponent<CinemachineCamera>();
            Camera camera = Camera.main;
            Transform player = gameplayCamera != null ? gameplayCamera.Target.TrackingTarget : null;
            float distance = camera != null && player != null
                ? Vector3.Distance(camera.transform.position, player.position + Vector3.up * 1.35f)
                : 0f;
            float displacement = deoccluder != null && gameplayCamera != null
                ? deoccluder.GetCameraDisplacementDistance(gameplayCamera)
                : 0f;
            return $"camera_yaw={(camera != null ? camera.transform.eulerAngles.y : 0f):0.00} camera_pitch={orbital.VerticalAxis.Value:0.00} camera_dist={distance:0.00} camera_displaced={displacement:0.00} sensitivity={sensitivityMultiplier:0.00} invert_y={(invertY ? 1 : 0)} target_fps={Application.targetFrameRate} vsync={QualitySettings.vSyncCount}";
        }
    }
}
