// A planet or moon seen from far away: its picture, a soft line between day and night, and its air on the edge.
Shader "Eight Gravities/Planet"
{
    Properties
    {
        [NoScaleOffset] _Map ("Picture", 2D) = "white" {}
        _Day ("Day", Color) = (1, 1, 1, 1)
        _Night ("Night", Color) = (0.05, 0.05, 0.12, 1)
        _Air ("Air on the edge", Color) = (0.6, 0.8, 1, 0.8)
        _From ("Direction of the light", Vector) = (-1, 0.3, -0.4, 0)
        _Veil ("Sky in front of it", Range(0, 1)) = 0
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
            #include "EightSky.hlsl"
            TEXTURE2D(_Map); SAMPLER(sampler_Map);
            CBUFFER_START(UnityPerMaterial)
                half4 _Day, _Night, _Air;
                float4 _From;
                half _Veil;
            CBUFFER_END
            struct Varyings { float4 clip : SV_POSITION; float3 position : TEXCOORD0; float3 normal : TEXCOORD1; float2 uv : TEXCOORD2; };

            Varyings Vert(float4 position : POSITION, float3 normal : NORMAL, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.position = TransformObjectToWorld(position.xyz);
                o.normal = TransformObjectToWorldNormal(normal);
                o.clip = TransformWorldToHClip(o.position);
                o.uv = uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 normal = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.position);
                half3 map = SAMPLE_TEXTURE2D(_Map, sampler_Map, i.uv).rgb;
                float light = smoothstep(-0.12, 0.55, dot(normal, normalize(_From.xyz)));
                half3 colour = lerp(map * _Night.rgb, map * _Day.rgb, light);
                float edge = pow(1.0 - saturate(dot(normal, view)), 2.6);
                colour += _Air.rgb * _Air.a * edge * (0.12 + 0.88 * light);
                colour = lerp(colour, EgSky(-view), _Veil);
                return half4(colour, 1);
            }
            ENDHLSL
        }
    }
}
