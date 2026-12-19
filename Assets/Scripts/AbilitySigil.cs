using UnityEngine;
using UnityEngine.Rendering;

namespace CubeRift
{
    // One transparent quad per cast. No collider, independent animation clock
    // or extra lights. The parent effect owns the lifetime and drives progress.
    internal sealed class AbilitySigil
    {
        private static readonly int Cast = Shader.PropertyToID("_Cast");
        private static Material shared;
        private readonly MeshRenderer renderer;
        private readonly MaterialPropertyBlock state = new MaterialPropertyBlock();
        private HeroClass style;

        private AbilitySigil(Transform parent)
        {
            var plane = new GameObject("AbilitySigil");
            plane.transform.SetParent(parent, false);
            plane.AddComponent<MeshFilter>().sharedMesh = VoxelGeometry.GroundQuad;
            renderer = plane.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = shared;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
        }

        internal static AbilitySigil Create(Transform parent)
        {
            if (shared == null)
            {
                var shader = Resources.Load<Shader>("AbilitySigil");
                if (shader == null || !shader.isSupported) return null;
                shared = new Material(shader);
            }
            return new AbilitySigil(parent);
        }

        internal static void ReleaseMaterial()
        {
            if (shared != null) Object.Destroy(shared);
        }

        internal void Hide() => renderer.enabled = false;

        internal void Show(HeroClass hero, float radius)
        {
            style = hero;
            renderer.transform.localScale = new Vector3(radius, 1f, radius);
            renderer.enabled = true;
            Draw(0f);
        }

        internal void Draw(float phase)
        {
            if (!renderer.enabled) return;
            state.SetVector(Cast, new Vector4((int)style, Mathf.Clamp01(phase),
                GameSettings.Current.ReducedFlashes ? .58f : 1f, 0f));
            renderer.SetPropertyBlock(state);
        }
    }
}
