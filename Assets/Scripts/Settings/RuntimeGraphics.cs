using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CubeRift
{
    // One instance per scene. No changes to the project asset or window mode.
    internal sealed class RuntimeGraphics
    {
        private RenderPipelineAsset previous;
        private UniversalRenderPipelineAsset pipeline;
        private UniversalAdditionalCameraData view;
        private GraphicsPreset? applied;

        internal void Apply(GraphicsPreset preset)
        {
            if (applied == preset) return;
            if (pipeline == null)
            {
                var source = UniversalRenderPipeline.asset;
                var camera = Camera.main;
                // Only the PC asset has the paired renderers for optional SSAO.
                if (source == null || source.name != "PC_RPAsset" || camera == null ||
                    !camera.TryGetComponent(out view)) return;
                previous = QualitySettings.renderPipeline;
                pipeline = Object.Instantiate(source);
                pipeline.name = "CubeRift_PC";
                pipeline.hideFlags = HideFlags.DontSave;
            }

            bool fast = preset == GraphicsPreset.Performance;
            bool high = preset == GraphicsPreset.Quality;
            pipeline.shadowDistance = fast ? 24f : high ? 48f : 36f;
            pipeline.shadowCascadeCount = fast ? 1 : high ? 4 : 2;
            pipeline.cascade2Split = .42f;
            pipeline.mainLightShadowmapResolution = fast ? 1024 : 2048;
            pipeline.maxAdditionalLightsCount = fast ? 2 : 4;
            pipeline.msaaSampleCount = fast ? 2 : 4;
            pipeline.supportsCameraOpaqueTexture = false;
            pipeline.supportsCameraDepthTexture = high;
            if (QualitySettings.renderPipeline != pipeline) QualitySettings.renderPipeline = pipeline;
            view.SetRenderer(high ? 0 : 1);
            applied = preset;
        }

        internal void Release()
        {
            if (pipeline == null) return;
            if (view != null) view.SetRenderer(-1);
            if (QualitySettings.renderPipeline == pipeline) QualitySettings.renderPipeline = previous;
            Object.Destroy(pipeline);
            pipeline = null;
            applied = null;
        }
    }
}
