// Footprints pressed into the ground, for Footprints.cs. One dynamic mesh holds every print as a flat quad;
// uv runs -1..1 across (x) and heel-to-toe (y), vertex colour carries the print's tint and current strength.
// The sole shape is drawn procedurally (no texture): a round heel and a wider ball of the foot joined by a
// soft waist, with a slightly darker pressed rim. Alpha-blended so it darkens the ground beneath it.
Shader "Morion/Print"
{
    Properties
    {
        _Softness ("Edge softness", Range(0.02, 0.5)) = 0.18
        _Rim ("Pressed rim", Range(0, 1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-50" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Print"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Softness, _Rim;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // signed distance (negative inside) of the sole outline in uv space
            float sole(float2 p)
            {
                float heel = length((p - float2(0.0, -0.58)) / float2(0.62, 0.40)) - 1.0;
                float ball = length((p - float2(0.06, 0.30)) / float2(0.80, 0.62)) - 1.0;
                float waist = length((p - float2(0.10, -0.14)) / float2(0.40, 0.46)) - 1.0;
                return min(min(heel, ball), waist);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float d = sole(i.uv);
                half body = 1.0 - smoothstep(-_Softness, 0.0, d);
                half rim = smoothstep(-0.45, -0.1, d) * body;
                half a = body * lerp(1.0 - _Rim * 0.5, 1.0, rim) * i.color.a;
                half3 col = i.color.rgb * lerp(1.0, 1.0 - _Rim * 0.4, rim);
                col = MixFog(col, i.fog);
                return half4(col, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
