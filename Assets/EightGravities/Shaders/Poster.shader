// Everything solid: two inks, one for the sun and one for the shade, with a soft step between them, like a printed poster.
Shader "Eight Gravities/Poster"
{
    Properties
    {
        _Lit ("In the sun", Color) = (1, 1, 1, 1)
        _Shade ("In the shade", Color) = (0.4, 0.4, 0.5, 1)
        [NoScaleOffset] _Map ("Picture", 2D) = "white" {}
        _Second ("Second ink", Color) = (1, 1, 1, 0)
        [NoScaleOffset] _Noise ("Noise", 2D) = "gray" {}
        _Grain ("Size of the patches, relief", Vector) = (0.05, 0.4, 0, 0)
        _Rim ("Light on the edge", Color) = (1, 1, 1, 0.3)
        _Gloss ("Gloss", Range(0, 1)) = 0
        _Mirror ("Mirrors the sky", Range(0, 1)) = 0
        [HDR] _Glow ("Glow", Color) = (0, 0, 0, 0)
        [Toggle(_GROUND)] _Ground ("Ground with patches", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _GROUND
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "EightSky.hlsl"

            TEXTURE2D(_Map); SAMPLER(sampler_Map);
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                half4 _Lit, _Shade, _Second, _Rim, _Glow;
                float4 _Grain;
                half _Gloss, _Mirror, _Ground, _Cull;
            CBUFFER_END

            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 clip : SV_POSITION; float3 position : TEXCOORD0; float3 normal : TEXCOORD1; float2 uv : TEXCOORD2; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.position = TransformObjectToWorld(v.position.xyz);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.clip = TransformWorldToHClip(o.position);
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 normal = normalize(i.normal) * (front ? 1.0 : -1.0);
                float3 toEye = _WorldSpaceCameraPos - i.position;
                float away = length(toEye);
                float3 view = toEye / away;
                half3 lit = _Lit.rgb, shade = _Shade.rgb;
            #if _GROUND
                float2 at = i.position.xz * _Grain.x;
                half3 broad = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, at * 0.23).rgb;
                half3 fine = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, at * 2.7 + broad.rg * 0.12).rgb;
                half patch = smoothstep(0.40, 0.62, broad.r * 0.65 + fine.r * 0.35);
                lit = lerp(lit, _Second.rgb, patch * _Second.a);
                shade = lerp(shade, _Second.rgb * shade * 1.6, patch * _Second.a * 0.5);
                float near = saturate(1.0 - away / 60.0), relief = _Grain.y * (0.22 + 0.78 * saturate(1.0 - away / 180.0));
                normal = normalize(normal + float3(fine.g - 0.5, 0, fine.b - 0.5) * relief * (0.35 + 0.65 * near) + float3(broad.g - 0.5, 0, broad.b - 0.5) * relief * 0.8);
            #else
                half3 map = SAMPLE_TEXTURE2D(_Map, sampler_Map, i.uv).rgb;
                lit *= map; shade *= map;
            #endif
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.position));
                float facing = dot(normal, sun.direction);
                float light = smoothstep(-0.04, 0.42, facing) * lerp(1.0, sun.shadowAttenuation, 0.94);
                half3 below = shade * _EgShadow.rgb * (0.86 + 0.24 * normal.y);
                half3 colour = lerp(below, lit * _EgLight.rgb * (0.90 + 0.12 * facing), light);

                float edge = pow(1.0 - saturate(dot(normal, view)), 3.0);
                colour += _Rim.rgb * _Rim.a * edge * (0.35 + 0.65 * light) * lerp(half3(1, 1, 1), _EgHorizon.rgb, 0.6);
                float3 mirrored = reflect(-view, normal);
                if (_Mirror > 0.0) colour = lerp(colour, EgSky(mirrored) + _EgSunColour.rgb * pow(saturate(dot(mirrored, _EgSunDir.xyz)), 260.0) * 3.0, _Mirror * (0.45 + 0.55 * edge));
                float shine = pow(saturate(dot(normal, normalize(view + sun.direction))), 24.0 + 90.0 * _Gloss);
                colour += _EgLight.rgb * smoothstep(0.35, 0.75, shine) * _Gloss * 0.55 * light;
                colour += _Glow.rgb;
                return half4(EgFade(colour, i.position, _WorldSpaceCameraPos), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Lit, _Shade, _Second, _Rim, _Glow;
                float4 _Grain;
                half _Gloss, _Mirror, _Ground, _Cull;
            CBUFFER_END
            float3 _LightDirection;
            float4 Vert(float4 position : POSITION, float3 normal : NORMAL) : SV_POSITION
            {
                float4 clip = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(position.xyz), TransformObjectToWorldNormal(normal), _LightDirection));
                return ApplyShadowClamping(clip);
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
