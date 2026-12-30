Shader "CubeRift/MeleeWarning"
{
    Properties { _Swing ("Progress, facing limit, heat fill", Vector) = (0,.1,0,0) }
    SubShader
    {
        Tags { "Queue"="Transparent-5" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
                float4 _Swing;
            CBUFFER_END

            Varyings vert(float3 p : POSITION)
            {
                Varyings o;
                o.position = TransformObjectToHClip(p);
                o.uv = p.xz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv;
                float r = length(p);
                float forward = _Swing.y < 0 ? 1 : p.y - r * _Swing.y;
                float aa = clamp(fwidth(r),.001,.025);
                float sector = smoothstep(-aa,aa,forward) * (1-smoothstep(1-aa,1,r));
                // Eruptions already have a solid voxel rim and countdown.
                if (_Swing.z > 0) return half4(.96,.075,.015,sector*_Swing.z);
                float rimLine = 1-smoothstep(.011,.014+aa,min(abs(.976-r),abs(forward-.015)));
                float front = lerp(.18,.965,_Swing.x);
                float arc = 1-smoothstep(.012,.017+aa,abs(front-r));
                float fill = smoothstep(.16,.27,r)*(.075 + .075*step(r,front));
                // Constant outside edge, moving inner arc. No strobe at contact.
                half3 col = lerp(half3(.98,.065,.028), half3(1,.48,.12), arc);
                return half4(col, sector*max(fill,max(rimLine*.77,arc*.89)));
            }
            ENDHLSL
        }
    }
}
