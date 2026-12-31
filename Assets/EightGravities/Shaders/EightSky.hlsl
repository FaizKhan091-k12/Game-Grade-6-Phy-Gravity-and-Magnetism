#ifndef EIGHT_SKY_INCLUDED
#define EIGHT_SKY_INCLUDED

// The air of the world that is shown now. Set by World.cs; the sky, the ground and everything on it share these,
// so the far ground always melts into exactly the sky that stands behind it.
float4 _EgZenith, _EgMiddle, _EgHorizon, _EgBelow;
float4 _EgSunDir;    // xyz: towards the sun, w: cosine of its size
float4 _EgSunColour; // rgb: the disc, w: strength of the light around it
float4 _EgSkyShape;  // x: height of the middle colour, y: stars, z: size of the glow, w: soft bands
float4 _EgLight;     // tint of everything in the sun
float4 _EgShadow;    // tint of everything in the shade
float4 _EgAir;       // x: how fast the distance fades, y: how much of it at most

float3 EgSky(float3 dir)
{
    float up = saturate(dir.y);
    float bands = sin(dir.y * 38.0 + sin(dir.x * 3.0 + dir.z * 2.0) * 0.7) * 0.5 + 0.5;
    float low = saturate(up / _EgSkyShape.x + (bands - 0.5) * _EgSkyShape.w * saturate(up * 14.0));
    float high = saturate((up - _EgSkyShape.x) / (1.0 - _EgSkyShape.x));
    float3 colour = lerp(_EgHorizon.rgb, _EgMiddle.rgb, 1.0 - pow(1.0 - low, 1.7));
    colour = lerp(colour, _EgZenith.rgb, high * (2.0 - high));
    colour = lerp(colour, _EgBelow.rgb, smoothstep(0.0, 0.35, -dir.y));
    float towards = saturate(dot(dir, _EgSunDir.xyz));
    colour += _EgSunColour.rgb * _EgSunColour.w * (pow(towards, _EgSkyShape.z) * 0.55 + pow(towards, _EgSkyShape.z * 9.0) * 0.45);
    return colour;
}

/// Mixes a surface into the air in front of it.
float3 EgFade(float3 colour, float3 position, float3 eye)
{
    float3 to = position - eye;
    float away = length(to);
    float3 dir = to / max(away, 0.001);
    dir.y = max(dir.y, 0.004);
    float amount = _EgAir.y * (1.0 - exp(-pow(max(away * _EgAir.x, 0.0), 1.35)));
    return lerp(colour, EgSky(normalize(dir)), amount);
}
#endif
