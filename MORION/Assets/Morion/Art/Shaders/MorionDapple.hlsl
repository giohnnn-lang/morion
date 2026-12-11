#ifndef MORION_DAPPLE_INCLUDED
#define MORION_DAPPLE_INCLUDED
// Sun flecks under tree canopies ("dappled light"): inside the shade a tree casts on the ground, small soft
// spots of sunlight shimmer as the leaves move. CanopyDapple.cs fills the globals each frame:
//   _MorionCanopy[i]   = (x, z of the tree's shadow on the ground, radius m, 1)
//   _MorionCanopyCount = how many are used
//   _MorionDapple      = (1 / spot size m, threshold, softness, strength)
//   _MorionDappleWind  = (shimmer speed, leaf wobble m, 0, 0)
// MorionDapple(posWS) returns 0..1: how much sun gets through at that point (only inside a canopy).
// Callers add  albedo * sun colour * N.L * MorionDapple * (1 - realtime shadow)  so the flecks only
// appear where the tree's real shadow is.

#define MORION_MAX_CANOPY 24
float4 _MorionCanopy[MORION_MAX_CANOPY];
float _MorionCanopyCount;
float4 _MorionDapple;
float4 _MorionDappleWind;

float MorionDappleHash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float MorionDappleNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = MorionDappleHash(i), b = MorionDappleHash(i + float2(1, 0));
    float c = MorionDappleHash(i + float2(0, 1)), d = MorionDappleHash(i + float2(1, 1));
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

half MorionDapple(float3 posWS)
{
    if (_MorionCanopyCount < 0.5 || _MorionDapple.w <= 0.0) return 0;
    float2 p = posWS.xz;
    half inside = 0;
    int n = (int)min(_MorionCanopyCount, (float)MORION_MAX_CANOPY);
    for (int k = 0; k < n; k++)
    {
        float4 c = _MorionCanopy[k];
        float r = max(c.z, 0.01);
        float d = length(p - c.xy) / r;
        inside = max(inside, 1.0 - smoothstep(0.65, 1.0, d));
    }
    if (inside <= 0.001) return 0;
    float t = _Time.y * _MorionDappleWind.x;
    float2 wob = float2(sin(t * 1.3 + p.y * 0.7), cos(t * 1.1 + p.x * 0.6)) * _MorionDappleWind.y;
    float2 q = (p + wob) * _MorionDapple.x;
    float nse = MorionDappleNoise(q) * 0.65 + MorionDappleNoise(q * 2.1 + 17.3 + t * 0.15) * 0.35;
    half spot = smoothstep(_MorionDapple.y, _MorionDapple.y + max(_MorionDapple.z, 0.001), nse);
    return spot * inside * _MorionDapple.w;
}
#endif
