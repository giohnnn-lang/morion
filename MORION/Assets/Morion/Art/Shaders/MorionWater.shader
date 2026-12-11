// Stylized pond water for WaterPonds.cs. Painted gradient from a pale mint shore to teal to a deep blue
// centre (uv.x = 0 centre .. 1 shore), two scrolling noise layers for soft ripples, a sky-tinted fresnel,
// a sharp sun glint with twinkling sparkles, a slow foam ring at the shore and a soft alpha fade into the
// ground. Receives the sun's shadow (tree shade falls on the water). No textures; all from WaterPonds data.
Shader "Morion/Water"
{
    Properties
    {
        _Shallow ("Shore colour", Color) = (0.62, 0.90, 0.84, 1)
        _Mid ("Mid colour", Color) = (0.20, 0.64, 0.68, 1)
        _Deep ("Deep colour", Color) = (0.08, 0.30, 0.50, 1)
        _Sky ("Sky reflection tint", Color) = (0.80, 0.92, 1.00, 1)
        _Foam ("Foam colour", Color) = (1, 1, 1, 1)
        _MidAt ("Mid colour at (0 centre..1 shore)", Range(0, 1)) = 0.55
        _ShoreFade ("Shore alpha fade width", Range(0.01, 0.6)) = 0.16
        _Opacity ("Centre opacity", Range(0, 1)) = 0.92
        _RippleScale ("Ripple size (1/m)", Float) = 0.9
        _RippleSpeed ("Ripple speed", Float) = 0.35
        _RippleStrength ("Ripple normal strength", Range(0, 1)) = 0.35
        _Fresnel ("Sky fresnel", Range(0, 1)) = 0.45
        _Glint ("Sun glint strength", Float) = 2.2
        _GlintPower ("Sun glint sharpness", Float) = 180
        _Sparkle ("Sparkle density (0..1)", Range(0, 1)) = 0.35
        _FoamWidth ("Foam ring width", Range(0, 0.3)) = 0.07
        _FoamSpeed ("Foam ring speed", Float) = 0.6
        _ShadowStrength ("Sun shadow strength", Range(0, 1)) = 0.55
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Mid, _Deep, _Sky, _Foam;
                half _MidAt, _ShoreFade, _Opacity, _RippleScale, _RippleSpeed, _RippleStrength, _Fresnel;
                half _Glint, _GlintPower, _Sparkle, _FoamWidth, _FoamSpeed, _ShadowStrength;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float fog : TEXCOORD2;
            };

            float hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash21(i), b = hash21(i + float2(1, 0)), c = hash21(i + float2(0, 1)), d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }
            float ripples(float2 p, float t)
            {
                return vnoise(p + float2(t, t * 0.6)) * 0.6 + vnoise(p * 2.3 - float2(t * 0.8, -t * 0.5)) * 0.4;
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs pi = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = pi.positionCS;
                o.positionWS = pi.positionWS;
                o.uv = v.uv;
                o.fog = ComputeFogFactor(pi.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float r = saturate(i.uv.x);               // 0 centre .. 1 shore
                float t = _Time.y * _RippleSpeed;
                float2 p = i.positionWS.xz * _RippleScale;

                // soft ripple normal from the noise slope
                float e = 0.15;
                float h0 = ripples(p, t), hx = ripples(p + float2(e, 0), t), hz = ripples(p + float2(0, e), t);
                float3 n = normalize(float3(-(hx - h0) / e * _RippleStrength, 1.0, -(hz - h0) / e * _RippleStrength));

                // painted depth gradient: deep centre -> mid -> pale shore
                float midAt = clamp(_MidAt, 0.01, 0.99);
                half3 inner = lerp(_Deep.rgb, _Mid.rgb, smoothstep(0.0, midAt, r));
                half3 outer = lerp(_Mid.rgb, _Shallow.rgb, smoothstep(midAt, 1.0, r));
                half3 col = lerp(inner, outer, step(midAt, r));
                col *= 0.94 + 0.12 * h0;                  // a little life in the colour

                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half fres = pow(1.0 - saturate(dot(n, V)), 3.0) * _Fresnel;
                col = lerp(col, _Sky.rgb, fres);

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half sh = lerp(1.0, sun.shadowAttenuation, _ShadowStrength);
                col *= lerp(0.55, 1.0, saturate(sun.color.r * 0.6 + sun.color.g * 0.4)) * sh;

                // sun glint + twinkling sparkles where the ripples catch the light
                float3 H = normalize(sun.direction + V);
                half spec = pow(saturate(dot(n, H)), _GlintPower) * _Glint;
                float tw = vnoise(i.positionWS.xz * 6.0 + _Time.y * 1.7);
                half sparkle = smoothstep(1.0 - _Sparkle * 0.25, 1.0, tw) * pow(saturate(dot(n, H)), 24.0) * _Glint;
                col += (spec + sparkle) * sun.color * sh;

                // slow foam ring a little inside the shore
                float ring = abs(r - (1.0 - _FoamWidth * (1.2 + 0.5 * sin(_Time.y * _FoamSpeed + h0 * 4.0))));
                half foam = (1.0 - smoothstep(0.0, max(_FoamWidth * 0.5, 0.001), ring)) * smoothstep(0.35, 0.65, h0);
                col = lerp(col, _Foam.rgb, foam * 0.7);

                half a = _Opacity * (1.0 - smoothstep(1.0 - _ShoreFade, 1.0, r));
                a = saturate(a + foam * 0.3 * (1.0 - smoothstep(0.97, 1.0, r)));
                col = MixFog(col, i.fog);
                return half4(col, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
