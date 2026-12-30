Shader "CubeRift/AbilitySigil"
{
    Properties
    {
        _Cast ("Class, progress, intensity", Vector) = (0,0,1,0)
        _Tint ("Pulse tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        // Draw before hostile telegraphs. Opaque characters occlude both.
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Cast;
                float4 _Tint;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(float3 p : POSITION)
            {
                Varyings o;
                o.position = TransformObjectToHClip(p);
                o.uv = p.xz;
                return o;
            }

            float stroke(float d, float width, float aa)
            {
                return 1 - smoothstep(max(0, width - aa), width + aa, abs(d));
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv;
                float r = length(p);
                float aa = clamp(fwidth(r)*.72, .002, .025);
                float t = _Cast.y;
                float fade = 1 - smoothstep(.56, 1, t);
                float2 q = abs(p);
                float2 fold = float2(max(q.x,q.y), min(q.x,q.y));
                float ring = stroke(r-.973,.008,aa);
                float opacity;
                half3 tint;
                if (_Cast.x < 0)
                {
                    float radius = .11 + .85*smoothstep(0,.69,t);
                    float wave = stroke(r-radius,.022,aa);
                    float tick = frac(atan2(p.y,p.x+.00001)*16/PI + 8*t);
                    float split = smoothstep(.18,.24,tick)*(1-smoothstep(.78,.84,tick));
                    tint = lerp(_Tint.rgb,half3(1,1,1),.23*split);
                    opacity = fade*(wave*(.31+.62*split)+.1*saturate(1-abs(r-radius)*7));
                }
                else if (_Cast.x < .5)
                {
                    // Twin crescent blades. A single sweep tapers into two fine trails.
                    float angle = atan2(p.y, p.x + .00001);
                    float tail = frac(angle/PI + 1.15*t + .23*t*(1-t));
                    float edge = 1 - smoothstep(.2,.87,tail);
                    float front = .56 + .4*(1-(1-t)*(1-t)) - .19*tail;
                    float blade = stroke(r-front,.007+.041*edge,aa)*edge;
                    float trail = stroke(r-front+.094,.01,aa)*edge;
                    float glow = saturate(1-abs(r-front)*6)*edge;
                    float tips = stroke(r-front,.012,aa)*edge;
                    tint = lerp(half3(1,.38,.034), half3(1,.93,.56), max(tips,blade*.6));
                    opacity = fade*max(.23*ring, max(.42*trail,.74*blade)+glow*.13);
                }
                else if (_Cast.x < 1.5)
                {
                    // A fixed border and four converging arrowheads. The target
                    // stays still even if the enemy leaves before the volley lands.
                    float pos = .68-.49*t*t;
                    float mark = stroke(fold.x-pos-fold.y,.021,aa)*(1-smoothstep(.12,.15,fold.y));
                    float crosshair = stroke(fold.x+fold.y-.113,.016,aa);
                    float track = stroke(r-.84,.006,aa)*(1-smoothstep(.13,.21,fold.y));
                    float wave = stroke(r-.91*t*t*t,.021,aa)*smoothstep(.77,1,t);
                    tint = lerp(half3(.10,.99,.54), half3(.88,1,.80), max(mark, wave));
                    opacity = max(max(ring*.77, track*.68), max(max(mark, crosshair)*.94,wave*.7));
                    opacity += .052*(1-smoothstep(.7,.97,r));
                }
                else
                {
                    // Paired squares, four gems and a travelling circular shock wave.
                    float s, c;
                    sincos(.64*t,s,c);
                    q = abs(float2(c*p.x-s*p.y, s*p.x+c*p.y));
                    fold = float2(max(q.x,q.y), min(q.x,q.y));
                    float extent = .39 + .25*smoothstep(0,.52,t);
                    float lattice = min(abs(fold.x-extent),abs((q.x+q.y)*.7071-extent));
                    float corner = abs(fold.x-.9)+fold.y;
                    float gem = stroke(corner-.067,.019,aa);
                    float wave = .17+.8*(1-(1-t)*(1-t));
                    float pulse = stroke(r-wave,.018,aa);
                    float glow = saturate(1-abs(r-wave)*8);
                    tint = lerp(half3(.56,.14,1),half3(.56,.95,1),max(gem,pulse*.89));
                    float opening = smoothstep(.08,.2,abs(p.x)) + step(p.y,0);
                    opacity = fade * max(max(.4*ring,gem), max(.55*stroke(lattice,.009,aa),
                        pulse*.74+glow*.15)) * saturate(opening);
                }
                // Local floor glow instead of enabling a realtime point light on every cast.
                opacity += .045 * fade * (1-smoothstep(.05,.94,r)) * (1-t);
                return half4(tint, saturate(opacity)*_Cast.z*(1-smoothstep(.993,1,r)));
            }
            ENDHLSL
        }
    }
}
