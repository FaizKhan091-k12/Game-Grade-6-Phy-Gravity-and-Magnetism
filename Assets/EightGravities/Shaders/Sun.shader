// The big sun at the edge of the map.
Shader "Eight Gravities/Sun"
{
    Properties
    {
        [HDR] _Core ("Core", Color) = (1, 0.9, 0.6, 1)
        [HDR] _Edge ("Edge", Color) = (1, 0.4, 0.1, 1)
        [NoScaleOffset] _Noise ("Noise", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                half4 _Core, _Edge;
            CBUFFER_END
            struct Varyings { float4 clip : SV_POSITION; float3 position : TEXCOORD0; float3 normal : TEXCOORD1; };
            Varyings Vert(float4 position : POSITION, float3 normal : NORMAL)
            {
                Varyings o;
                o.position = TransformObjectToWorld(position.xyz);
                o.normal = TransformObjectToWorldNormal(normal);
                o.clip = TransformWorldToHClip(o.position);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 normal = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.position);
                float2 at = normal.xy * 0.9;
                half3 slow = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, at * 0.55 + _Time.y * 0.004).rgb;
                half boil = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, at * 2.1 + (slow.gb - 0.5) * 0.5 - _Time.y * 0.006).r;
                float facing = saturate(dot(normal, view));
                float heat = saturate(pow(facing, 0.55) * 0.86 + (boil - 0.5) * 0.75);
                return half4(lerp(_Edge.rgb, _Core.rgb, heat), 1);
            }
            ENDHLSL
        }
    }
}
