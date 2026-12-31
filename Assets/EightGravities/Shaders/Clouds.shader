// The cloud tops below the platforms on the gas planets: three inks folded into flowing bands.
Shader "Eight Gravities/Clouds"
{
    Properties
    {
        _High ("Tops", Color) = (1, 1, 1, 1)
        _Middle ("Between", Color) = (0.8, 0.7, 0.6, 1)
        _Deep ("Depths", Color) = (0.4, 0.3, 0.3, 1)
        [NoScaleOffset] _Noise ("Noise", 2D) = "gray" {}
        _Flow ("Size, stretch, speed, swirl", Vector) = (0.004, 0.35, 0.004, 0.10)
        _Storm ("Storm x, z, size, strength", Vector) = (0, 0, 60, 0)
        _StormInk ("Storm", Color) = (0.8, 0.3, 0.2, 1)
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
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                half4 _High, _Middle, _Deep, _StormInk;
                float4 _Flow, _Storm;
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
                float2 place = i.position.xz;
                float2 from = place - _Storm.xy;
                float whirl = exp(-dot(from, from) / (_Storm.z * _Storm.z)) * _Storm.w;
                float turn = whirl * 5.0, c = cos(turn), s = sin(turn);
                place = _Storm.xy + float2(c * from.x - s * from.y, s * from.x + c * from.y);

                float2 at = place * _Flow.x * float2(_Flow.y, 1.0);
                float drift = _Time.y * _Flow.z;
                half3 warp = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, at * 0.6 + float2(drift * 0.4, 0)).rgb;
                half3 big = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, at + (warp.gb - 0.5) * _Flow.w * 2.0 + float2(drift, 0)).rgb;
                half3 fine = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, at * 4.3 + (big.gb - 0.5) * _Flow.w * 5.0 + float2(drift * 1.8, 0)).rgb;
                float height = saturate((big.r * 0.72 + fine.r * 0.28 - 0.28) * 2.1);

                half3 colour = lerp(_Deep.rgb, _Middle.rgb, smoothstep(0.05, 0.45, height));
                colour = lerp(colour, _High.rgb, smoothstep(0.42, 0.85, height));
                colour = lerp(colour, _StormInk.rgb * (0.7 + 0.6 * height), smoothstep(0.25, 0.8, whirl) * _StormInk.a);
                float3 normal = normalize(normalize(i.normal) + float3(big.g - 0.5, 0, big.b - 0.5) * 1.5 + float3(fine.g - 0.5, 0, fine.b - 0.5) * 0.7);
                float light = smoothstep(-0.1, 0.7, dot(normal, _EgSunDir.xyz));
                colour *= lerp(_EgShadow.rgb * 0.92, _EgLight.rgb * 1.08, light);
                return half4(EgFade(colour, i.position, _WorldSpaceCameraPos), 1);
            }
            ENDHLSL
        }
    }
}
