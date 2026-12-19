using UnityEngine;
using UnityEngine.Rendering;

namespace CubeRift
{
    // Keep the warning in world metres even when an elite or boss is scaled up.
    internal sealed class MeleeWarning
    {
        private static readonly int Swing = Shader.PropertyToID("_Swing");
        private readonly MeshRenderer renderer;
        private readonly MaterialPropertyBlock data = new MaterialPropertyBlock();

        private MeleeWarning(MeshRenderer surface, Material material)
        {
            renderer = surface;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        internal static MeleeWarning Attach(GameObject indicator, Material material)
        {
            if (material == null || indicator == null ||
                !indicator.TryGetComponent<MeshFilter>(out var filter) ||
                !indicator.TryGetComponent<MeshRenderer>(out var surface)) return null;
            filter.sharedMesh = VoxelGeometry.GroundQuad;
            return new MeleeWarning(surface, material);
        }

        internal void Draw(Vector3 center, Quaternion rotation, float radius, float facing, float progress)
        {
            var tr = renderer.transform;
            tr.SetPositionAndRotation(new Vector3(center.x, .14f, center.z), rotation);
            Vector3 scale = tr.parent.lossyScale;
            tr.localScale = new Vector3(radius / scale.x, 1f, radius / scale.z);
            data.SetVector(Swing, new Vector4(Mathf.Clamp01(progress), facing, 0, 0));
            renderer.SetPropertyBlock(data);
            renderer.enabled = true;
        }

        internal void Hide()
        {
            if (renderer != null) renderer.enabled = false;
        }
    }
}
