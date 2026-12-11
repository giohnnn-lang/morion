// Soft sun shafts slanting down through tree crowns, for LightShafts.cs. Additive, unlit, no texture.
// Mesh: one camera-facing quad per shaft; uv.x = across (0..1), uv.y = along (0 at the crown .. 1 at the
// ground). Vertex colour = shaft colour, alpha = this shaft's strength. Faint drifting dust in the beam.
Shader "Morion/Shaft"
{
    Properties
    {
        _Intensity ("Intensity (HDR)", Float) = 1
        _EdgeSoftness ("Edge softness", Range(0.5, 4)) = 1.6
        _DustScale ("Dust scale", Float) = 3
        _DustSpeed ("Dust drift speed", Float) = 0.15
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Shaft"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Intensity, _EdgeSoftness, _DustScale, _DustSpeed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };

            float shaftHash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float shaftNoise(float2 p)
            {
                float2 c = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = shaftHash(c);
                float b = shaftHash(c + float2(1.0, 0.0));
                float d = shaftHash(c + float2(0.0, 1.0));
                float e = shaftHash(c + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(d, e, u.x), u.y);
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half across = pow(saturate(sin(i.uv.x * 3.14159265)), _EdgeSoftness);
                half along = smoothstep(0.0, 0.18, i.uv.y) * (1.0 - smoothstep(0.55, 1.0, i.uv.y));
                half dust = 0.7 + 0.3 * shaftNoise(float2(i.uv.x * _DustScale, i.uv.y * _DustScale * 2.0 - _Time.y * _DustSpeed));
                half3 col = i.color.rgb * (_Intensity * across * along * dust * i.color.a);
                col = MixFogColor(col, half3(0.0, 0.0, 0.0), i.fog);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
