Shader "PupsGame/Scooter Ride Scenery"
{
    Properties
    {
        _NightTex ("Forest at night", 2D) = "black" {}
        _DawnTex ("Forest at dawn", 2D) = "black" {}
        _SnowTex ("Forest with snow", 2D) = "black" {}
        _Distance ("Distance travelled", Float) = 0
        _Dawn ("Dawn blend", Range(0, 1)) = 0
        _Snow ("Snow blend", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_NightTex); SAMPLER(sampler_NightTex);
            TEXTURE2D(_DawnTex); SAMPLER(sampler_DawnTex);
            TEXTURE2D(_SnowTex); SAMPLER(sampler_SnowTex);

            CBUFFER_START(UnityPerMaterial)
                float _Distance, _Dawn, _Snow;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                // The backdrop is a centered unit sprite. Its solid-color texture uses a sub-rect.
                output.uv = input.positionOS.xy + .5;
                return output;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(.1031, .11369));
                p += dot(p, p.yx + 19.19);
                return frac((p.x + p.y) * p.x);
            }

            float Snowflakes(float2 uv, float2 grid, float speed)
            {
                float2 cells = (uv + float2(_Time.y * speed * .38, _Time.y * speed)) * grid;
                float2 id = floor(cells);
                float2 offset = .2 + .6 * float2(Hash(id + 3.1), Hash(id + 53.2));
                float2 delta = frac(cells) - offset;
                return (1.0 - smoothstep(.024, .066, length(delta))) * step(.72, Hash(id));
            }

            float3 RoadsideGrass(float groundX, float edgeDistance, float grain)
            {
                float2 ground = float2(groundX, edgeDistance * 7.5);
                float2 tufts = ground * float2(34, 44);
                float tuft = Hash(floor(tufts));
                float patch = Hash(floor(ground * float2(2.7, 4.4)));
                float3 shade = lerp(float3(.025, .106, .080), float3(.107, .205, .055), _Dawn);
                float3 tips = lerp(float3(.061, .175, .126), float3(.230, .344, .094), _Dawn);
                float blade = step(.72, tuft) * step(.46, frac(tufts.y + frac(tufts.x) * .8));
                float3 grass = lerp(shade, tips, saturate(patch * .67 + blade * .44));
                grass *= .85 + grain * .24;

                float frost = smoothstep(.17, .77, patch * .75 + tuft * .25);
                float3 snow = lerp(float3(.48, .60, .63), float3(.79, .86, .88), blade * .6 + grain * .4);
                grass = lerp(grass, snow, _Snow * (.31 + frost * .62));

                // Exposed soil below the asphalt, broken by uneven tufts at the verge.
                float soilDepth = .009 + Hash(float2(floor(groundX * 13), 19)) * .008;
                float3 soil = lerp(float3(.077, .065, .053), float3(.177, .136, .085), _Dawn);
                soil *= .8 + grain * .35;
                return lerp(grass, soil, (1.0 - step(soilDepth, edgeDistance)) * (1.0 - _Snow * .45));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                const float roadTop = .5173333; // World y = .13
                const float roadBottom = .144; // World y = -2.67
                float2 uv = floor(input.uv * float2(1280, 720)) / float2(1280, 720);
                float groundX = uv.x * 13.333333 + _Distance;
                float2 grainUV = float2(groundX * 96, uv.y * 720);
                float grain = Hash(floor(grainUV));
                float gravel = Hash(floor(grainUV * .24));
                float3 color;

                if (uv.y >= roadTop + .018)
                {
                    // Mirrored wrap keeps the forest continuous as it moves behind the road.
                    float tileX = (uv.x * 13.333333 + _Distance * .29) / 12.2;
                    float2 forestUV = float2(1.0 - abs(frac(tileX * .5) * 2.0 - 1.0),
                        saturate((uv.y - roadTop - .018) / (1.0 - roadTop - .018)));
                    float3 night = SAMPLE_TEXTURE2D(_NightTex, sampler_NightTex, forestUV).rgb;
                    float3 dawn = SAMPLE_TEXTURE2D(_DawnTex, sampler_DawnTex, forestUV).rgb;
                    float3 winter = SAMPLE_TEXTURE2D(_SnowTex, sampler_SnowTex, forestUV).rgb;
                    color = lerp(lerp(night, dawn, _Dawn), winter, _Snow);
                }
                else if (uv.y < roadBottom || uv.y >= roadTop)
                {
                    float edgeDistance = uv.y < roadBottom ? roadBottom - uv.y : uv.y - roadTop;
                    color = RoadsideGrass(groundX, edgeDistance, grain);
                }
                else
                {
                    float edge = min(uv.y - roadBottom, roadTop - uv.y);
                    float3 asphalt = lerp(float3(.223, .243, .28), float3(.34, .34, .36), _Dawn);
                    color = asphalt * (.80 + grain * .18 + gravel * .19);
                    color *= lerp(.73, 1.0, smoothstep(0, .014, edge));
                    float center = abs(uv.y - (roadBottom + roadTop) * .5);
                    float stripe = step(.006, edge) * (1.0 - step(.010, edge));
                    float dash = (1.0 - step(.0035, center)) * step(.51, frac(groundX / 1.95));
                    color = lerp(color, lerp(float3(.70, .68, .62), float3(.92, .87, .75), _Dawn), (stripe + dash) * .73);
                    float crust = (_Snow * .85) * (1.0 - smoothstep(.005, .065, edge)) * smoothstep(.35, .75, gravel);
                    color = lerp(color, float3(.77, .83, .88), crust);
                }

                float flakes = Snowflakes(input.uv, float2(28.0, 15.8), .075) * .72;
                flakes += Snowflakes(input.uv, float2(51.0, 28.7), .043) * .44;
                color = lerp(color, float3(.91, .96, 1.0), saturate(flakes * _Snow));
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
