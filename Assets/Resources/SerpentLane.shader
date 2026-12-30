Shader "CubeRift/SerpentLane"
{
    Properties { _Lane ("Length, safe start, safe end, windup", Vector) = (10,4,6,0) }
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
            CBUFFER_START(UnityPerMaterial)
                float4 _Lane;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float2 lane : TEXCOORD0; };
            Varyings vert(float3 p : POSITION)
            {
                Varyings o;
                o.position = TransformObjectToHClip(p);
                o.lane = float2(p.x,(p.z+1)*.5*_Lane.x);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float x = abs(i.lane.x);
                float z = i.lane.y;
                float aa = clamp(fwidth(z),.006,.09);
                float opening = min(z-_Lane.y,_Lane.z-z);
                if (opening > 0)
                {
                    // Only the four corners mark the refuge. Its floor stays clear.
                    float rail = max(step(.875,x)*step(opening,.64),step(opening,.135)*step(.49,x));
                    return half4(.12,.98,.79,rail*.86);
                }
                float rim = min(min(z,_Lane.x-z),-opening);
                float stripe = max(smoothstep(.924,.947,x),1-smoothstep(.055,.078+aa,rim));
                float crest = abs(frac((z+.57*x-_Lane.w*1.65)/1.44)-.5);
                float chevron = (1-smoothstep(.042,.065+aa,crest))*(1-smoothstep(.5,.55,x));
                float pulse = 1-smoothstep(.09,.31,abs(z-_Lane.x*_Lane.w));
                half3 tint = lerp(half3(.84,.018,.081),half3(1,.32,.052),max(stripe,chevron));
                return half4(lerp(tint,half3(1,.8,.25),pulse),max(.21+.11*_Lane.w,max(stripe*.92,chevron*.64)));
            }
            ENDHLSL
        }
    }
}
