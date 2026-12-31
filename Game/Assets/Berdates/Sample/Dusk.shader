Shader "Berdates/Dusk"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float4 tint : COLOR;
            };

            Varyings Vert(float3 position : POSITION, float4 tint : COLOR)
            {
                Varyings o;
                o.world = TransformObjectToWorld(position);
                o.position = TransformWorldToHClip(o.world);
                o.tint = tint;
                return o;
            }

            float noise(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031,.1030,.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float3 sky(float2 p)
            {
                float height = saturate(p.y * 1.7);
                float3 horizon = float3(1.0, .75, .47);
                float3 pink = float3(.92, .42, .44);
                float3 violet = float3(.28, .24, .48);
                float3 c = lerp(horizon, pink, smoothstep(.04,.52,height));
                c = lerp(c, violet, smoothstep(.4,1.1,height));
                float d = length(p - float2(.37, .154));
                c += float3(.38,.29,.08) * exp(-d * 5.4);
                return lerp(float3(1.,1.,.86), c, smoothstep(.055,.057,d));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 view = i.world - GetCameraPositionWS();
                float2 p = view.xy / max(.001, view.z);
                float3 c = i.tint.rgb;
                if (i.tint.a < .1)
                {
                    c = sky(p);
                }
                else if (i.tint.a < .7)
                {
                    float2 uv = float2(i.world.x * 2.4, i.world.z * 17);
                    float ripple = noise(floor(uv + float2(_Time.y * .36, sin(_Time.y + uv.x))));
                    float2 reflection = float2(p.x, -p.y) + (ripple - .5) * float2(.13,.088);
                    c = lerp(float3(.32,.21,.39), sky(reflection), saturate(.7 + p.y*.84 + ripple*.26));
                    c *= .86 + .14 * ripple;
                    c += smoothstep(.76,1.,ripple) * exp(-abs(p.x - .37)*10.) * .5;
                }
                else
                {
                    c = lerp(c, float3(.98,.54,.5), .65 * smoothstep(15., 80., view.z));
                    float glow = exp(-length(p - float2(.37, .154))*6.2);
                    c += glow * float3(.34,.14,.08);
                }
                c += (noise(i.position.xy) - .5) * .018;
                #ifndef UNITY_COLORSPACE_GAMMA
                    c = SRGBToLinear(saturate(c));
                #endif
                return half4(c,1.);
            }
            ENDHLSL
        }
    }
}
