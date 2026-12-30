Shader "CubeRift/VolleyWarning"
{
    Properties { _Charge ("Windup, committed, strength", Vector) = (0,0,1,0) }
    SubShader
    {
        Tags { "Queue"="Transparent-4" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Charge;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float2 lane : TEXCOORD0; };
            Varyings vert(float4 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.position = TransformObjectToHClip(vertex.xyz);
                o.lane = uv;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float x = abs(i.lane.x);
                float z = i.lane.y;
                float aa = clamp(fwidth(i.lane.x), .005, .125);
                float spine = 1 - smoothstep(.032, .046+aa, x);
                float band = 1 - smoothstep(.12, .17+aa, x);
                // One travelling tip while tracking. A paired chevron marks committed lanes.
                float phase = (z + x*1.28 - _Charge.x*1.6) / 2.25;
                float tip = abs(frac(phase + .5)-.5)*2.25;
                float echo = abs(frac(phase + .5 + .16)-.5)*2.25;
                tip = lerp(tip, min(tip,echo), _Charge.y);
                float arrow = (1-smoothstep(.058,.093+aa,tip))*(1-smoothstep(.22,.27,x));
                float glow = max(spine * .77, arrow);
                half3 col = lerp(half3(.94,.055,.025), half3(1,.34,.08),glow);
                col = lerp(col,half3(1,.85,.39),_Charge.y * glow);
                float alpha = max(.26*band,glow) * smoothstep(.3,1.1,z) * _Charge.z;
                return half4(col,alpha*(.73+.27*_Charge.x));
            }
            ENDHLSL
        }
    }
}
