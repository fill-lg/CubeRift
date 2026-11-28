Shader "CubeRift/PortalRift"
{
    Properties
    {
        _ColorA ("Deep color", Color) = (0.12, 0.03, 0.35, 1)
        _ColorB ("Bright color", Color) = (0.2, 0.95, 1.0, 1)
        _Speed ("Flow speed", Float) = 1.0
        _Intensity ("Intensity", Float) = 2.2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            float4 _ColorA, _ColorB;
            float _Speed, _Intensity;

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float radius = length(p);
                float angle = atan2(p.y, p.x);
                float time = _Time.y * _Speed;
                float spiral = sin(angle * 7.0 - time * 3.2 + radius * 15.0);
                float fine = sin(angle * 13.0 + time * 2.1 - radius * 24.0);
                float energy = saturate(0.52 + spiral * 0.28 + fine * 0.16);
                float core = saturate(1.0 - radius * 1.7);
                float rim = smoothstep(0.72, 0.98, radius) * (1.0 - smoothstep(0.98, 1.0, radius));
                float3 color = lerp(_ColorA.rgb, _ColorB.rgb, energy + core * 0.35);
                color += _ColorB.rgb * rim * 1.4;
                float alpha = (1.0 - smoothstep(0.86, 1.0, radius)) * (0.55 + energy * 0.45);
                return half4(color * _Intensity, alpha);
            }
            ENDHLSL
        }
    }
}
