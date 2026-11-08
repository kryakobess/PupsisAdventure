Shader "PupsGame/Arcade Scrolling Space"
{
    Properties
    {
        [PerRendererData] _MainTex ("Nebula", 2D) = "black" {}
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

            float Hash(float2 cell)
            {
                return frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453);
            }

            float Stars(float2 uv, float2 grid, float speed, float trail)
            {
                float2 starUv = (uv + float2(0.0, _Time.y * speed)) * grid;
                float2 cell = floor(starUv);
                float2 offset = 0.24 + 0.52 * float2(Hash(cell + 4.7), Hash(cell + 18.2));
                float2 delta = abs(frac(starUv) - offset);
                float stripe = (1.0 - smoothstep(0.012, 0.052, delta.x))
                    * (1.0 - smoothstep(0.015, trail, delta.y));
                return stripe * step(0.77, Hash(cell + 23.4));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                // Mirror the nebula at its vertical edges so the scroll loops without a seam.
                float scroll = 1.0 - abs(frac((uv.y + _Time.y * 0.075) * 0.5) * 2.0 - 1.0);
                float3 background = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(uv.x, scroll)).rgb * 0.61;
                float distant = Stars(uv, float2(70.0, 40.0), 0.21, 0.09);
                float near = Stars(uv, float2(38.0, 22.0), 0.52, 0.22);
                float3 light = distant * float3(0.35, 0.45, 0.72) + near * float3(0.56, 0.86, 1.0);
                return half4(background + light, 1.0);
            }
            ENDHLSL
        }
    }
}
