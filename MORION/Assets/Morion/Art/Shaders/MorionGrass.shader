// Instanced grass clusters for GrassField.cs (drawn with Graphics.RenderMeshInstanced).
// Colour comes from the ground's own grass texture at the blade's root (so blades melt into the painted
// ground), darker at the base and brighter, warmer at the tip. Wind sway with slow gusts, blades lean away
// from the heroine (_MorionPlayerPos), and shrink to nothing at the edge of the drawn radius (no popping).
// Soft wrap lighting with the sun's shadows, fog. Mesh uv.y = height along the blade (0 root, 1 tip).
Shader "Morion/Grass"
{
    Properties
    {
        _GrassTex ("Ground grass texture (set at runtime)", 2D) = "white" {}
        _GrassMeters ("Grass tile size (m)", Float) = 5
        _GroundTint ("Tint on the ground colour", Color) = (1, 1, 1, 1)
        _TipColor ("Tip colour", Color) = (0.78, 0.92, 0.45, 1)
        _TipBlend ("Tip colour blend", Range(0, 1)) = 0.35
        _BaseShade ("Base darkening", Range(0, 1)) = 0.62
        _TipShade ("Tip brightening", Range(0.5, 2)) = 1.25
        _HueJitter ("Per-cluster colour jitter", Range(0, 0.5)) = 0.1
        _SwayAmp ("Wind sway (m at the tip)", Float) = 0.1
        _SwaySpeed ("Wind speed", Float) = 1.6
        _GustAmp ("Gust extra sway (m)", Float) = 0.08
        _PushRadius ("Push-away radius (m)", Float) = 0.9
        _PushStrength ("Push-away bend (m)", Float) = 0.35
        _PushOthers ("Bend away from monsters/villagers (m)", Float) = 0.3
        _WetGrass ("Wet: darken scale, droop (m), sway damp, sheen", Vector) = (1, 0.06, 0.3, 0.3)
        _WetSheenPower ("Wet sheen tightness", Float) = 18
        _CloudShare ("Cloud shade share", Range(0, 1)) = 1
        _FlowerMode ("Flower clumps (vertex colour marks petals)", Float) = 0
        _PetalA ("Petal colour A", Color) = (1, 0.62, 0.78, 1)
        _PetalB ("Petal colour B", Color) = (1, 0.97, 0.92, 1)
        _PetalC ("Petal colour C", Color) = (1, 0.86, 0.35, 1)
        _PetalWeights ("Petal mix weights A, B, C", Vector) = (0.5, 0.3, 0.2, 0)
        _CenterColor ("Flower centre", Color) = (1, 0.82, 0.3, 1)
        _Wrap ("Light wrap (soft toon)", Range(0, 1)) = 0.6
        _Backlit ("Sun through blades: strength, tightness, flat share, high-sun fade", Vector) = (0, 3, 0, 0)
        _BacklitTint ("Sun-through-blade tint", Color) = (1, 0.95, 0.6, 1)
        _ShadowStrength ("Sun shadow strength", Range(0, 1)) = 0.75
        _Ambient ("Ambient strength", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "MorionDapple.hlsl"
        #include "MorionClouds.hlsl"
        #include "MorionWind.hlsl"

        TEXTURE2D(_GrassTex); SAMPLER(sampler_GrassTex);

        CBUFFER_START(UnityPerMaterial)
            float4 _GrassTex_ST;
            float _GrassMeters;
            half4 _GroundTint;
            half4 _TipColor;
            half _TipBlend, _BaseShade, _TipShade, _HueJitter;
            float _SwayAmp, _SwaySpeed, _GustAmp, _PushRadius, _PushStrength, _PushOthers;
            half _Wrap, _ShadowStrength, _Ambient;
            float _FlowerMode;
            float4 _WetGrass;
            float _WetSheenPower;
            half _CloudShare;
            half4 _PetalA, _PetalB, _PetalC, _PetalWeights, _CenterColor;
            float4 _Backlit;
            half4 _BacklitTint;
        CBUFFER_END

        float4 _MorionPlayerPos;   // xyz heroine, w = 1 when present (global)
        float4 _MorionGrassFade;   // x = centre x, y = centre z, z = radius, w = fade width (global)
        float4 _MorionWet;   // x = wetness 0..1, y = ground grass darken (global, LookDirector.Weather)
        float4 _MorionGrassPushers[6];   // monsters/villagers: xyz feet, w = push radius (0 = unused) (global, GrassField.Pushers)
        float4 _MorionGrassWave;    // ring from a big swing: xyz centre, w = ring radius (global, GrassField.Wave)
        float4 _MorionGrassWaveK;   // x = tip bend (m, 0 = none), y = band width (m)

        struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 vcolor : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            half3 color : TEXCOORD1;
            float fog : TEXCOORD2;
            half h : TEXCOORD3;   // 0 root .. 1 tip
        };

        float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

        Varyings vert(Attributes v)
        {
            UNITY_SETUP_INSTANCE_ID(v);
            Varyings o;
            float3 root = TransformObjectToWorld(float3(0, 0, 0));
            float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
            float h = saturate(v.uv.y);
            float bend = h * h;
            float rnd = Hash(root.xz);

            // shrink toward the edge of the drawn radius
            float2 toC = root.xz - _MorionGrassFade.xy;
            float edge = saturate((_MorionGrassFade.z - length(toC)) / max(_MorionGrassFade.w, 0.01));
            posWS.y = root.y + (posWS.y - root.y) * edge;

            // wind + slow gusts rolling across the field
            float ph = dot(root.xz, float2(0.37, 0.29)) + rnd * 6.2831;
            float gust = saturate(sin(dot(root.xz, float2(0.045, 0.03)) - _Time.y * 0.6) * 0.5 + 0.5);
            float w = sin(_Time.y * _SwaySpeed + ph) + 0.4 * sin(_Time.y * _SwaySpeed * 2.3 + ph * 1.7);
            float wet = saturate(_MorionWet.x);
            float sway = (w * _SwayAmp + gust * gust * _GustAmp) * bend * edge * (1.0 - wet * _WetGrass.z) * MorionWindStrength();
            posWS.y -= wet * _WetGrass.y * bend * edge;   // wet blades droop
            posWS.x += sway;
            posWS.z += sway * 0.55;

            // lean away from the heroine
            float2 d = root.xz - _MorionPlayerPos.xz;
            float dist = length(d);
            float k = saturate(1.0 - dist / max(_PushRadius, 0.01)) * _MorionPlayerPos.w;
            float2 dir = d / max(dist, 0.001);
            posWS.xz += dir * (k * _PushStrength * bend);
            posWS.y -= k * _PushStrength * 0.6 * bend;

            // ...and from monsters and villagers walking through it
            float2 push = 0;
            float down = 0;
            [unroll] for (int pi = 0; pi < 6; pi++)
            {
                float4 pp = _MorionGrassPushers[pi];
                float2 dp = root.xz - pp.xz;
                float dl = length(dp);
                float kp = saturate(1.0 - dl / max(pp.w, 0.01)) * step(0.001, pp.w) * step(abs(root.y - pp.y), 2.0);
                push += dp / max(dl, 0.001) * kp;
                down = max(down, kp);
            }
            float pl = length(push);
            push *= min(1.0, 1.0 / max(pl, 0.001));   // several close together bend it no further than one
            posWS.xz += push * (_PushOthers * bend);
            posWS.y -= down * _PushOthers * 0.6 * bend;

            // ...and lie outward as a ring from a big swing passes over them
            float2 dw = root.xz - _MorionGrassWave.xz;
            float dwl = length(dw);
            float tw = saturate(1.0 - abs(dwl - _MorionGrassWave.w) / max(_MorionGrassWaveK.y, 0.01));
            float kw = tw * tw * _MorionGrassWaveK.x * step(abs(root.y - _MorionGrassWave.y), 2.0);
            posWS.xz += dw / max(dwl, 0.001) * (kw * bend);
            posWS.y -= kw * 0.5 * bend;

            half cloudN = MorionCloudNoise(root.xz);
            half3 ground = SAMPLE_TEXTURE2D_LOD(_GrassTex, sampler_GrassTex, root.xz / max(_GrassMeters, 0.01), 0).rgb * _GroundTint.rgb;
            half3 c = ground * lerp(_BaseShade, _TipShade, h);
            c = lerp(c, c * 0.5 + _TipColor.rgb * 0.6, _TipBlend * h);
            c *= 1.0 + (rnd - 0.5) * 2.0 * _HueJitter;
            // flower clumps: vertex alpha >= 0.9 = petal, 0.6..0.9 = centre (stems stay grass-coloured)
            if (_FlowerMode > 0.5 && v.vcolor.a > 0.6)
            {
                float pick = frac(rnd * 7.31 + 0.17) * max(_PetalWeights.x + _PetalWeights.y + _PetalWeights.z, 1e-3);
                half3 petal = pick < _PetalWeights.x ? _PetalA.rgb : (pick < _PetalWeights.x + _PetalWeights.y ? _PetalB.rgb : _PetalC.rgb);
                c = v.vcolor.a >= 0.9 ? petal * lerp(0.9, 1.08, rnd) : _CenterColor.rgb;
            }

            c *= 1.0 - wet * _MorionWet.y * _WetGrass.x * (1.0 - 0.35 * h);   // darken like the wet ground, tips a little less
            c *= lerp(half3(1, 1, 1), MorionCloudTint(cloudN), _CloudShare);   // same cloud shade as the ground under it

            o.positionWS = posWS;
            o.positionCS = TransformWorldToHClip(posWS);
            o.color = c;
            o.fog = ComputeFogFactor(o.positionCS.z);
            o.h = (half)h;
            return o;
        }

        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            half4 frag(Varyings i) : SV_Target
            {
                Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 n = half3(0, 1, 0);
                half ndl = saturate(dot(n, l.direction) * (1.0 - _Wrap) + _Wrap);
                half shadow = lerp(1.0, l.shadowAttenuation, _ShadowStrength);
                // sun flecks inside tree shade (CanopyDapple.cs)
                shadow = lerp(shadow, 1.0, saturate(MorionDapple(i.positionWS)) * (1.0 - l.shadowAttenuation));
                half3 lit = l.color * (ndl * shadow) + SampleSH(n) * _Ambient;
                half3 col = i.color * lit;
                // soft wet glint toward the sun in rain
                half wetF = (half)saturate(_MorionWet.x);
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                half spec = pow(saturate(dot(half3(0, 1, 0), (half3)normalize(l.direction + v))), max(_WetSheenPower, 1.0));
                col += l.color * (spec * _WetGrass.w * wetF * shadow);
                // sun shining through the blades when the camera looks toward it, mostly at the thin tips
                // (CPU mirror: GrassField.BacklitGlow)
                // flat share: blades stand upright, so what matters is the sun being on the far side across the ground
                // (seen from the high quarter view too), faded as the sun climbs
                float3 vf = float3(-v.x, 0, -v.z), lf = float3(l.direction.x, 0, l.direction.z);
                float flatDot = dot(vf, lf) * rsqrt(max(dot(vf, vf) * dot(lf, lf), 1e-6)) * (1.0 - saturate(l.direction.y) * _Backlit.w);
                float facing = lerp(dot(-v, l.direction), flatDot, saturate(_Backlit.z));
                half back = (half)(pow(saturate(facing), max(_Backlit.y, 0.5)) * _Backlit.x) * i.h * shadow;
                col += i.color * l.color * _BacklitTint.rgb * back;
                col = MixFog(col, i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            Cull Off
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment depthFrag
            #pragma multi_compile_instancing
            half depthFrag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
