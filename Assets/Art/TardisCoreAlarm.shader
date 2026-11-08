Shader "PupsGame/Tardis Core Alarm"
{
    Properties
    {
        [PerRendererData] _MainTex ("Rotor Sprite", 2D) = "white" {}
        _AlarmPulse ("Alarm Pulse", Range(0, 1)) = 1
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
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _AlarmPulse;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                float2 uv = input.uv;
                // The full-rect rotor sprite includes the gold console below the glass.
                float glass = smoothstep(0.374, 0.390, uv.x) * (1.0 - smoothstep(0.607, 0.624, uv.x))
                    * smoothstep(0.467, 0.489, uv.y) * (1.0 - smoothstep(0.779, 0.798, uv.y));
                float rings = step(0.42, uv.y) * step(uv.y, 0.838)
                    * step(0.29, uv.x) * step(uv.x, 0.71);
                half cyan = smoothstep(0.02, 0.14, min(sprite.g, sprite.b) - sprite.r);
                half brightness = max(sprite.r, max(sprite.g, sprite.b));
                half3 warning = brightness * half3(_AlarmPulse, 0.075 * _AlarmPulse, 0.038 * _AlarmPulse);
                sprite.rgb = lerp(sprite.rgb, warning, max(glass, rings * cyan));
                return sprite * input.color;
            }
            ENDHLSL
        }
    }
}
