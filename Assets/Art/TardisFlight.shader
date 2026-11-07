Shader "PupsGame/Tardis Flight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Nebula", 2D) = "black" {}
        _FlightSpeed ("Flight Speed", Range(0, 3)) = 1.2
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "CanUseSpriteAtlas" = "False"
        }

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

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float _FlightSpeed;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                return output;
            }

            float Hash(float seed)
            {
                seed = frac(seed * 0.1031);
                seed *= seed + 33.33;
                return frac(seed * (seed + seed));
            }

            float3 Nebula(float2 uv, float time)
            {
                // Stagger the two zoom cycles so each texture resets while hidden.
                float phase = frac(time * 0.14);
                float nextPhase = frac(phase + 0.5);
                float2 centered = uv - 0.5;
                float2 firstUv = 0.5 + centered * lerp(1.0, 0.66, phase);
                float2 secondUv = 0.5 + centered * lerp(1.0, 0.66, nextPhase);
                float3 first = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, firstUv).rgb;
                float3 second = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, secondUv).rgb;
                return lerp(first, second, smoothstep(0.0, 1.0, abs(phase * 2.0 - 1.0)));
            }

            float3 StarTrails(float2 centered, float time)
            {
                const float sectorCount = 384.0;
                const float tau = 6.2831853;
                float radius = max(length(centered), 0.0001);
                float sector = (atan2(centered.y, centered.x + 0.00001) / tau + 0.5) * sectorCount;
                float lane = floor(sector);
                float clock = time * lerp(0.34, 0.72, Hash(lane + 18.1)) + Hash(lane + 3.7);
                float life = frac(clock);
                float seed = lane + floor(clock) * 173.71;
                float laneOffset = lerp(0.18, 0.82, Hash(seed + 2.8));
                float crossDistance = abs(frac(sector) - laneOffset) * radius * tau / sectorCount;
                float width = lerp(0.00042, 0.0013, Hash(seed + 19.2));
                float antialias = max(fwidth(radius) * 0.55, 0.0003);
                float across = 1.0 - smoothstep(width * 0.25, width + antialias, crossDistance);

                float headRadius = 0.12 + life * life * 1.12;
                float trailLength = lerp(0.032, 0.14, Hash(seed + 8.1)) * (0.35 + life);
                float distanceBehindHead = headRadius - radius;
                float tail = saturate(1.0 - distanceBehindHead / trailLength);
                float headEdge = smoothstep(-antialias, antialias, distanceBehindHead);
                float envelope = smoothstep(0.0, 0.28, life) * (1.0 - smoothstep(0.85, 1.0, life));
                float3 color = lerp(float3(0.31, 0.74, 1.0), float3(1.0, 0.28, 0.67), Hash(seed + 12.5));
                return color * (across * headEdge * tail * tail * envelope) * lerp(0.3, 1.0, Hash(seed + 27.2));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float time = _Time.y * _FlightSpeed;
                float2 centered = (input.uv - 0.5) * float2(1.777778, 1.0);
                return half4(Nebula(input.uv, time) + StarTrails(centered, time), 1.0);
            }
            ENDHLSL
        }
    }
}
