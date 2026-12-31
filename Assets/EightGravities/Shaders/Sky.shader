Shader "Eight Gravities/Sky"
{
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "EightSky.hlsl"

            struct Varyings { float4 position : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings Vert(float4 position : POSITION)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position.xyz);
                o.dir = position.xyz;
                return o;
            }

            float3 Hash(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            float Stars(float3 dir, float cells)
            {
                float3 p = dir * cells, cell = floor(p);
                float3 random = Hash(cell);
                float away = length(p - cell - 0.25 - random * 0.5);
                float size = 0.05 + 0.10 * random.z * random.z * random.z;
                return step(0.80, random.x) * smoothstep(size, size * 0.3, away) * (0.35 + 0.65 * random.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                float3 colour = EgSky(dir);
                float stars = (Stars(dir, 46.0) + Stars(dir.zxy, 83.0) * 0.6) * _EgSkyShape.y * saturate(dir.y * 5.0 + _EgAir.z);
                colour += stars * float3(1.0, 0.95, 0.88);
                float towards = dot(dir, _EgSunDir.xyz), edge = (1.0 - _EgSunDir.w) * 0.12 + 0.00001;
                float disc = smoothstep(_EgSunDir.w - edge, _EgSunDir.w + edge, towards);
                colour = lerp(colour, _EgSunColour.rgb * 2.2, disc * saturate(_EgSunColour.w * 3.0));
                return half4(colour, 1);
            }
            ENDHLSL
        }
    }
}
