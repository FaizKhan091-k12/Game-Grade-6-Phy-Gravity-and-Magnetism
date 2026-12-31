// The rings of Saturn and Uranus. uv.x runs from the inner to the outer edge.
Shader "Eight Gravities/Rings"
{
    Properties
    {
        _Ink ("Bright", Color) = (1, 0.9, 0.7, 1)
        _Dark ("Dark", Color) = (0.6, 0.45, 0.35, 1)
        _Strength ("Strength", Range(0, 1)) = 0.9
        _Lines ("Lines", Float) = 26
        _Thin ("Only a thin ring", Range(0, 1)) = 0
        _Low ("Fades out below this height", Vector) = (-1000, 1, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent-60" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Ink, _Dark;
                float4 _Low;
                half _Strength, _Lines, _Thin;
            CBUFFER_END
            struct Varyings { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float height : TEXCOORD1; };

            Varyings Vert(float4 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(position.xyz);
                o.clip = TransformWorldToHClip(world);
                o.uv = uv;
                o.height = world.y;
                return o;
            }

            float Wave(float x) { return sin(x * _Lines) * 0.5 + sin(x * _Lines * 2.31 + 1.7) * 0.3 + sin(x * _Lines * 5.17 + 0.4) * 0.2; }

            half4 Frag(Varyings i) : SV_Target
            {
                float x = i.uv.x, soft = max(fwidth(x), 0.001);
                float wave = Wave(x) * saturate(0.06 / (soft * _Lines * 0.35 + 0.02)) * 0.5 + 0.5;
                float body = smoothstep(0.0, 0.05, x) * smoothstep(1.0, 0.97, x);
                body *= lerp(0.45, 1.0, smoothstep(0.18, 0.30, x));                                  // the faint inner ring
                body *= 1.0 - 0.94 * smoothstep(0.635, 0.65, x) * smoothstep(0.715, 0.70, x);        // the Cassini gap
                float thin = smoothstep(0.86, 0.89, x) * smoothstep(0.97, 0.94, x) + 0.35 * smoothstep(0.60, 0.61, x) * smoothstep(0.64, 0.63, x) + 0.25 * smoothstep(0.35, 0.36, x) * smoothstep(0.38, 0.37, x);
                body = lerp(body * (0.62 + 0.38 * wave), thin, _Thin);
                half3 colour = lerp(_Dark.rgb, _Ink.rgb, saturate(wave * 0.7 + smoothstep(0.2, 0.6, x) * 0.4));
                return half4(colour, body * _Strength * smoothstep(_Low.x, _Low.x + _Low.y, i.height));
            }
            ENDHLSL
        }
    }
}
