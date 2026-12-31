// Lines that keep their width on the screen: orbits, the jump curves and the time rail.
// normal: direction of the line, uv.x: -1 or 1 for the two sides, uv.y: length along the line in metres.
Shader "Eight Gravities/Thread"
{
    Properties
    {
        _Ink ("Ink", Color) = (1, 1, 1, 1)
        _Width ("Width in design pixels", Float) = 4
        _Dash ("Dash length, share", Vector) = (0, 0.5, 0, 0)
        _Until ("Drawn until", Float) = 100000
    }
    SubShader
    {
        Tags { "Queue" = "Transparent-10" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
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
                half4 _Ink;
                float4 _Dash;
                float _Width, _Until;
            CBUFFER_END
            struct Varyings { float4 clip : SV_POSITION; float3 uv : TEXCOORD0; };

            Varyings Vert(float4 position : POSITION, float3 along : NORMAL, float2 uv : TEXCOORD0)
            {
                Varyings o;
                float4 here = TransformObjectToHClip(position.xyz), there = TransformObjectToHClip(position.xyz + along * 0.02);
                float2 size = _ScreenParams.xy;
                float2 way = (there.xy / there.w - here.xy / here.w) * size;
                way = length(way) > 1e-6 ? normalize(way) : float2(1, 0);
                float pixels = _Width * size.y / 1080.0 + 1.5;
                here.xy += float2(-way.y, way.x) * uv.x * pixels / size * here.w;
                o.clip = here;
                o.uv = float3(uv.x * pixels, uv.y, pixels);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                clip(_Until - i.uv.y);
                float ink = saturate(i.uv.z - 0.75 - abs(i.uv.x));
                if (_Dash.x > 0.0) ink *= step(frac(i.uv.y / _Dash.x), _Dash.y);
                return half4(_Ink.rgb, _Ink.a * ink);
            }
            ENDHLSL
        }
    }
}
