Shader "CubeRift/Scenery"
{
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            struct Varyings
            {
                float4 position : SV_POSITION;
                half3 tint : COLOR;
                float fog : TEXCOORD0;
            };

            Varyings vert(float3 p : POSITION, half4 color : COLOR)
            {
                Varyings o;
                // The fourth channel is a wind weight, zero for all masonry.
                float ripple = sin(_Time.y * 1.15 + p.x * .42 + p.z * .37 + p.y * .24);
                p.x += ripple * color.a * .085;
                o.position = TransformObjectToHClip(p);
                o.fog = ComputeFogFactor(o.position.z);
                o.tint = color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    o.tint = SRGBToLinear(o.tint);
                #endif
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                return half4(MixFog(i.tint, i.fog), 1);
            }
            ENDHLSL
        }
    }
}
