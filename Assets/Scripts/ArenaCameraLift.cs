using Unity.Cinemachine;
using UnityEngine;

namespace CubeRift
{
    // Appended after the deoccluder. These arenas are open above the walls.
    // Recover framing vertically so a pillar cannot steer camera-relative movement.
    [DisallowMultipleComponent]
    internal sealed class ArenaCameraLift : CinemachineExtension
    {
        internal float HalfWidth;
        private const float Inset = .22f;

        // Only the masonry blocks movement. The higher decorations behind it have
        // no colliders, so keep the camera boom on the playing side of the walls.
        private static float ToWall(float start, float direction, float halfSize)
        {
            if (Mathf.Abs(direction) < .0001f) return float.PositiveInfinity;
            return (halfSize - Inset - Mathf.Sign(direction)*start) / Mathf.Abs(direction);
        }

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Body || !state.HasLookAt()) return;
            Vector3 point = state.ReferenceLookAt;
            Vector3 offset = state.GetCorrectedPosition() - point;
            const float minRadius = 4.9f;
            Vector3 position = point + offset;
            if (offset.sqrMagnitude >= minRadius * minRadius &&
                Mathf.Abs(position.x) < HalfWidth-Inset && Mathf.Abs(position.z) < 12.5f-Inset) return;

            // Keep the same azimuth even when the collision normal points sideways.
            Vector3 back = Vector3.ProjectOnPlane(state.RawPosition - point, Vector3.up).normalized;
            if (back.sqrMagnitude < .01f) return;
            float limit = Mathf.Min(ToWall(point.x, back.x, HalfWidth), ToWall(point.z, back.z, 12.5f));
            float depth = Mathf.Max(.42f, Mathf.Min(limit, Vector3.Dot(offset, back)));
            float height = offset.y;
            if (depth < minRadius)
            {
                // In a corner, frame the ground in front of the player. A centred
                // overhead view would use nearly half the image for the outside wall.
                float close = 1f - Mathf.SmoothStep(0f, 1f, depth / minRadius);
                float radius = Mathf.Lerp(minRadius, 6.8f, close);
                height = Mathf.Max(height, Mathf.Sqrt(radius*radius - depth*depth));
                state.OrientationCorrection *= Quaternion.AngleAxis(-11f * close, Vector3.right);
            }
            state.PositionCorrection += back * depth + Vector3.up * height - offset;
        }
    }
}
