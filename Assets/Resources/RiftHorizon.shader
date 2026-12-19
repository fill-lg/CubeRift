Shader "CubeRift/Horizon"
{
    Properties
    {
        _Sky ("Zenith", Color) = (0.12,0.38,0.6,1)
        _Haze ("Horizon", Color) = (0.72,0.84,0.9,1)
        _Deep ("Abyss", Color) = (0.24,0.41,0.54,1)
        _Rim ("Light", Color) = (1,0.85,0.57,1)
        _Biome ("Biome", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 position : SV_POSITION; float3 ray : TEXCOORD0; };
            half4 _Sky, _Haze, _Deep, _Rim;
            float _Biome;
            Varyings vert(float3 position : POSITION)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.ray = position;
                return o;
            }
            float hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031,.1030,.0973));
                q += dot(q,q.yzx + 33.33);
                return frac((q.x + q.y)*q.z);
            }
            float ridge(float2 a, float elevation)
            {
                float height = .046*sin(a.x*12+a.y*6) + .032*cos(a.y*22-a.x*9);
                height += .012*sin(a.x*47+a.y*31);
                return floor((height + elevation)*88)/88;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.ray);
                float y = d.y;
                float2 az = d.xz / max(length(d.xz),.001);
                half3 col = lerp(_Haze.rgb, _Sky.rgb, smoothstep(-.045,.30,y));
                col = lerp(col, _Deep.rgb, smoothstep(.015,.39,-y));
                float glow = saturate(dot(d,normalize(float3(.108,.083,-.99))));
                float halo = glow*glow;
                halo *= halo;
                halo *= halo;
                halo *= halo;
                float tight = halo*halo;
                tight *= tight;
                tight *= tight;

                if (_Biome < .5)
                {
                    // Bands of block clouds slide well above the arena sightline.
                    float2 p = d.xz / max(.06,y);
                    p.x += _Time.y * .032;
                    p = floor(p * 4) * .25;
                    float cloud = sin(p.x*.62 + p.y*1.25) + .48*cos(p.x*1.7-p.y*.8) +
                                  .28*cos(p.y*3.1+p.x);
                    float fade = smoothstep(.075,.20,y)*(1-smoothstep(.72,.96,y));
                    col = lerp(col, half3(.82,.92,1), fade * (step(.66,cloud)*.29 + step(1.,cloud)*.26));
                    col += _Rim.rgb * (.11*halo + .43*tight);
                    col = lerp(col,half3(1.7,1.35,.76),smoothstep(.99845,.99865,glow));
                }
                else if (_Biome < 1.5)
                {
                    float smoke = .48 + .18*sin(az.x*13+az.y*17+y*22+_Time.y*.075);
                    col += _Rim.rgb * ((.18*halo+.32*tight) * smoke);
                }
                else
                {
                    float2 cell = float2(atan2(d.x,d.z)*40,y*120);
                    float dotMask = 1-smoothstep(.035,.18,length(frac(cell)-.5));
                    col += .76*step(.977,hash(floor(cell)))*dotMask*smoothstep(-.09,.1,y);
                    // A broken planet with a cyan rim behind the violet skyline.
                    col += _Rim.rgb * (.11*halo + .17*tight);
                    col = lerp(col,half3(.63,.90,1),smoothstep(.9957,.9960,glow));
                    col = lerp(col,_Deep.rgb + .08*_Rim.rgb,smoothstep(.9964,.99675,glow));
                }

                float farEdge = ridge(az,.055);
                float nearEdge = ridge(float2(-az.y,az.x),-.015);
                col = lerp(col, lerp(_Deep.rgb, _Haze.rgb, .46),
                    .76 * (1-smoothstep(farEdge-.002,farEdge+.002,y)));
                col = lerp(col, _Deep.rgb, .46 * (1-smoothstep(nearEdge-.002,nearEdge+.002,y)));
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
