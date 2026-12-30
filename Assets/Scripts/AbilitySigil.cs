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
        private static readonly int Tint = Shader.PropertyToID("_Tint");
        private int style;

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

        internal static void Prime(Vector3 position)
        {
            if (shared == null) return;
            // Prepare the actual pipeline and vertex layout on the loading frame.
            // Zero intensity keeps this single warm-up draw invisible.
            var props = new MaterialPropertyBlock();
            props.SetVector(Cast, Vector4.zero);
            var draw = new RenderParams(shared)
            {
                matProps = props, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false
            };
            Graphics.RenderMesh(draw, VoxelGeometry.GroundQuad, 0,
                Matrix4x4.TRS(position, Quaternion.identity, Vector3.one * .12f));
        }

        internal static void ReleaseMaterial()
        {
            // The resumed scene can prepare a new effect before deferred destruction.
            if (shared != null) Object.Destroy(shared);
            shared = null;
        }

        internal void Hide() => renderer.enabled = false;

        internal void Show(HeroClass hero, float radius)
        {
            style = (int)hero;
            renderer.transform.localScale = new Vector3(radius, 1f, radius);
            renderer.enabled = true;
            Draw(0f);
        }

        internal void ShowPulse(float radius, Color tint)
        {
            style = -1;
            state.SetColor(Tint, tint);
            renderer.transform.localScale = new Vector3(radius, 1f, radius);
            renderer.enabled = true;
        }

        internal void Draw(float phase)
        {
            if (!renderer.enabled) return;
            state.SetVector(Cast, new Vector4(style, Mathf.Clamp01(phase),
                GameSettings.Current.ReducedFlashes ? .58f : 1f, 0f));
            renderer.SetPropertyBlock(state);
        }
    }
}
