Shader "Berdates/Dusk"
{
    Properties
    {
        _Sun ("Sun direction", Vector) = (.422,.143,.8952,0)
        _LightMix ("Day and night weights", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Sun;
            float4 _LightMix;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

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

            float3 palette(float3 dusk, float3 day, float3 night)
            {
                return lerp(lerp(dusk, day, _LightMix.x), night, _LightMix.y);
            }

            float3 sky(float3 direction)
            {
                float height = saturate(direction.y * 1.7);
                float3 horizon = palette(float3(1.,.75,.47),float3(.88,.94,1.),float3(.39,.35,.54));
                float3 middle = palette(float3(.92,.42,.44),float3(.42,.76,.96),float3(.13,.18,.36));
                float3 zenith = palette(float3(.28,.24,.48),float3(.21,.48,.81),float3(.046,.065,.18));
                float3 c = lerp(horizon, middle, smoothstep(.04,.52,height));
                c = lerp(c, zenith, smoothstep(.4,1.1,height));
                // Stable points of light anchored to the sky as the camera turns.
                float2 cell = direction.xz / (1. + abs(direction.y)) * 132.;
                float star = smoothstep(.974,1.,noise(floor(cell)));
                c += star * (1. - smoothstep(.01,.14,length(frac(cell)-.5)))
                    * smoothstep(.08,.29,direction.y) * _LightMix.y * .72;
                float d = length(direction - _Sun.xyz);
                c += float3(.38,.29,.08) * exp(-d * 5.4) * (1. - _LightMix.y);
                float disc = (1. - smoothstep(.055,.057,d)) * smoothstep(-.06,.01,direction.y);
                return lerp(c, float3(1.,1.,.86), disc);
            }

            float shade(float3 world)
            {
                if (!MainLightShadowsAvailable()) return 0.;
                float4 coord = TransformWorldToShadowCoord(world, false);
                float visibility = SampleMainLightRealtimeShadow(coord, false);
                return (1. - visibility) * (1. - GetMainLightShadowFade(world));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 view = i.world - GetCameraPositionWS();
                float3 ray = normalize(view);
                float3 normal = normalize(cross(ddy(i.world), ddx(i.world)));
                normal *= dot(normal,ray) > 0 ? -1. : 1.;
                float3 c = i.tint.rgb;
                if (i.tint.a < .1)
                {
                    c = sky(ray);
                }
                else if (i.tint.a < .7)
                {
                    float2 uv = float2(i.world.x * 2.4, i.world.z * 17);
                    float ripple = noise(floor(uv + float2(_Time.y * .36, sin(_Time.y + uv.x))));
                    float3 reflection = ray * float3(1,-1,1);
                    reflection.xy += (ripple - .5) * float2(.13,.088);
                    float3 deep = palette(float3(.32,.21,.39),float3(.12,.44,.6),float3(.05,.07,.18));
                    c = lerp(deep, sky(reflection), saturate(.7 + ray.y*.84 + ripple*.26));
                    c *= .86 + .14 * ripple;
                    c += smoothstep(.76,1.,ripple) * exp(-abs(ray.x - _Sun.x)*10.) * saturate(ray.z)
                        * .5 * smoothstep(-.10,.05,_Sun.y);
                    c *= 1. - shade(i.world) * .28;
                    if (_LightMix.y > 0. && ray.z > .1 && i.world.z < 45.)
                    {
                        // Project the reflected ray to the row of lamps on the bridge.
                        float2 hit = i.world.xy + ray.xy * float2(1,-1) * ((45.-i.world.z) / ray.z);
                        float lamp = clamp(round((hit.x-3.)*.25),0.,19.) * 4. + 3.;
                        float dx = abs(hit.x - lamp + (ripple-.5)*.55);
                        float glint = (1.-smoothstep(.03,.42,dx)) * saturate(1.-abs(hit.y-3.)*.38);
                        c += float3(1.,.64,.25) * glint * ripple * _LightMix.y;
                    }
                }
                else
                {
                    float3 source = lerp(_Sun.xyz + float3(0,.55,0),float3(.25,.65,.45),_LightMix.y);
                    float light = saturate(dot(normal, normalize(source)));
                    c *= lerp(float3(.85,.82,.93),float3(1.22,1.13,1.04),light);
                    c *= palette(float3(1,1,1),float3(.96,1.15,1.19),float3(.41,.49,.78));
                    if (i.tint.a < .9) // Lit windows and lanterns
                        c = lerp(float3(1.,.79,.43),float3(.62,.77,.88),_LightMix.x);
                    else
                        c *= lerp(float3(1,1,1),float3(.58,.59,.78),shade(i.world));
                    float3 haze = palette(float3(.98,.54,.5),float3(.78,.88,.99),float3(.22,.24,.43));
                    c = lerp(c, haze, .65 * smoothstep(15., 80., length(view)));
                    float glow = exp(-length(ray - _Sun.xyz)*6.2);
                    c += glow * float3(.34,.14,.08) * (1. - _LightMix.y);
                }
                c += (noise(i.position.xy) - .5) * .018;
                #ifndef UNITY_COLORSPACE_GAMMA
                    c = SRGBToLinear(saturate(c));
                #endif
                return half4(c,1.);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            Cull Off
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Cast
            #pragma fragment Depth
            float3 _LightDirection;

            struct Caster
            {
                float4 position : SV_POSITION;
                float alpha : TEXCOORD0;
            };

            Caster Cast(float3 position : POSITION, float3 normal : NORMAL, float4 tint : COLOR)
            {
                Caster o;
                float3 world = TransformObjectToWorld(position);
                float3 n = TransformObjectToWorldNormal(normal);
                // The promenade is two-sided. Bias away from the light on either winding.
                if (dot(n, _LightDirection) < 0.) n = -n;
                world = ApplyShadowBias(world, n, _LightDirection);
                o.position = ApplyShadowClamping(TransformWorldToHClip(world));
                o.alpha = tint.a;
                return o;
            }

            half4 Depth(Caster i) : SV_Target
            {
                // The sky box and river share the scenery mesh but must not block sunlight.
                clip(i.alpha - .7);
                return 0;
            }
            ENDHLSL
        }
    }
}
