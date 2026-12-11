#ifndef MORION_CLOUDS_INCLUDED
#define MORION_CLOUDS_INCLUDED
// Cloud shade drifting over the land. CloudShadows.cs fills the globals each frame:
//   _MorionCloud       = (1 / cloud size m, cover start, cover end, 1 when on)
//   _MorionCloudOffset = (x, z drift so far m, 0, 0)   (integrated on the CPU, so a wind change never jumps)
//   _MorionCloudShade  = rgb tint under a cloud;  _MorionCloudSun = rgb tint in open sun
// The ground and the grass sample the same noise texture with the same uv, so a cloud's shade on the grass
// blades lines up with its shade on the ground under them.
float4 _MorionCloud;
float4 _MorionCloudOffset;
half4 _MorionCloudShade;
half4 _MorionCloudSun;

float2 MorionCloudUV(float2 xz) { return (xz + _MorionCloudOffset.xy) * _MorionCloud.x; }

// n = the noise texture's red at MorionCloudUV. 1,1,1 when cloud shade is off.
half3 MorionCloudTint(half n)
{
    if (_MorionCloud.w < 0.5) return half3(1, 1, 1);
    return lerp(_MorionCloudShade.rgb, _MorionCloudSun.rgb, smoothstep(_MorionCloud.y, _MorionCloud.z, n));
}
#endif
