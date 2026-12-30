Shader "CubeRift/ActorContact"
{
    SubShader
    {
        // A small print on the floor, underneath all gameplay indicators.
        Tags { "Queue"="Transparent-100" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off Cull Off Blend DstColor Zero
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(float3 p : POSITION)
            {
                Varyings o;
                o.position = TransformObjectToHClip(p);
                o.uv = p.xz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half2 p = abs(i.uv);
                half d = max(max(p.x,p.y), (p.x + p.y) * .68h);
                half weight = 1 - smoothstep(.3h,1.h,d);
                return half4(1 - half3(.44h,.4h,.32h) * weight, 1);
            }
            ENDHLSL
        }
    }
}
