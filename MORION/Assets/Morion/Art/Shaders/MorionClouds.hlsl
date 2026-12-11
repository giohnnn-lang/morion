#ifndef MORION_CLOUDS_INCLUDED
#define MORION_CLOUDS_INCLUDED
// Cloud shade drifting over the land. CloudShadows.cs fills the globals each frame:
//   _MorionCloud       = (1 / cloud size m, cover start, cover end, 1 when on)
//   _MorionCloudOffset = (x, z drift so far m, 0, 0)   (integrated on the CPU, so a wind change never jumps)
//   _MorionCloudShade  = rgb tint under a cloud;  _MorionCloudSun = rgb tint in open sun
// Ground, grass, trees and water all call MorionCloudNoise at the same world spot, so a cloud's shade on the
// grass blades lines up with its shade on the ground under them.
float4 _MorionCloud;
float4 _MorionCloudOffset;
half4 _MorionCloudShade;
half4 _MorionCloudSun;

float2 MorionCloudUV(float2 xz) { return (xz + _MorionCloudOffset.xy) * _MorionCloud.x; }

// The cloud pattern itself, worked out in the shader (no texture), so every surface that calls it (ground,
// grass, trees, water) gets exactly the same shade at the same spot. Two octaves of value noise;
// _MorionCloudOffset.z = noise cells per cloud size (3 when unset).
float MorionCloudHash(float2 q) { q = frac(q * float2(127.31, 311.73)); q += dot(q, q + 34.57); return frac(q.x * q.y); }
float MorionCloudValue(float2 q)
{
    float2 c = floor(q);
    float2 f = frac(q);
    float2 u = f * f * (3.0 - 2.0 * f);
    float n00 = MorionCloudHash(c);
    float n10 = MorionCloudHash(c + float2(1.0, 0.0));
    float n01 = MorionCloudHash(c + float2(0.0, 1.0));
    float n11 = MorionCloudHash(c + float2(1.0, 1.0));
    return lerp(lerp(n00, n10, u.x), lerp(n01, n11, u.x), u.y);
}
half MorionCloudNoise(float2 xz)
{
    float cells = _MorionCloudOffset.z > 0.0 ? _MorionCloudOffset.z : 3.0;
    float2 q = MorionCloudUV(xz) * cells;
    return (half)(MorionCloudValue(q) * 0.65 + MorionCloudValue(q * 2.07 + float2(17.3, 5.9)) * 0.35);
}

// n = MorionCloudNoise(xz). 1,1,1 when cloud shade is off.
half3 MorionCloudTint(half n)
{
    if (_MorionCloud.w < 0.5) return half3(1, 1, 1);
    return lerp(_MorionCloudShade.rgb, _MorionCloudSun.rgb, smoothstep(_MorionCloud.y, _MorionCloud.z, n));
}
#endif
