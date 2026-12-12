// Footprints pressed into the ground, for Footprints.cs. One dynamic mesh holds every print as a flat quad;
// uv runs -1..1 across (x) and heel-to-toe (y), vertex colour carries the print's tint and current strength.
// The sole shape is drawn procedurally (no texture): a round heel and a wider ball of the foot joined by a
// soft waist, with a slightly darker pressed rim. A paw quad (uv x 3..5) draws a pad and four toes instead, a slime patch quad (uv x 7..9) a round wet blob, a skid quad (uv x 11..13) two scraped grooves. Alpha-blended so it darkens the ground beneath it.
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

            // signed distance of a four-toed paw (creatures, Footprints.Paws): a wide pad at the back and four
            // round toes in an arc in front of it, each its own blob with a little ground between them
            float paw(float2 p)
            {
                float pad = length((p - float2(0.0, -0.38)) / float2(0.56, 0.42)) - 1.0;
                float t1 = length((p - float2(-0.62, 0.22)) / float2(0.20, 0.25)) - 1.0;
                float t2 = length((p - float2(-0.22, 0.58)) / float2(0.21, 0.27)) - 1.0;
                float t3 = length((p - float2(0.22, 0.58)) / float2(0.21, 0.27)) - 1.0;
                float t4 = length((p - float2(0.62, 0.22)) / float2(0.20, 0.25)) - 1.0;
                return min(pad, min(min(t1, t2), min(t3, t4)));
            }
            // signed distance of a slime's wet patch (Footprints.Smears): a round blob with a soft wavy edge and a
            // couple of small drops beside it
            float blob(float2 p)
            {
                float ang = atan2(p.y, p.x);
                float edge = 0.07 * sin(ang * 5.0 + 0.8) + 0.04 * sin(ang * 3.0 - 1.7);
                float body = length(p / float2(0.74, 0.80)) - 1.0 - edge;
                float d1 = length((p - float2(0.78, 0.55)) / 0.13) - 1.0;
                float d2 = length((p - float2(-0.70, -0.66)) / 0.09) - 1.0;
                return min(body, min(d1, d2));
            }
            // signed distance of a skid mark (Footprints.Skids): two grooves side by side along the slide, each
            // wobbling a little; p.x runs -1..1 across, p.y is metres along the streak
            float skid(float2 p)
            {
                float w1 = 0.07 * sin(p.y * 21.0) + 0.04 * sin(p.y * 47.0 + 1.3);
                float w2 = 0.06 * sin(p.y * 17.0 + 2.1) + 0.04 * sin(p.y * 39.0 + 0.4);
                float g1 = abs(p.x - 0.46 - w1) / (0.2 + 0.05 * sin(p.y * 9.0)) - 1.0;
                float g2 = abs(p.x + 0.46 - w2) / (0.2 + 0.05 * sin(p.y * 11.0 + 1.7)) - 1.0;
                return min(g1, g2);
            }
            half4 frag(Varyings i) : SV_Target
            {
                // a paw quad's uv x runs 3..5 (centred on 4); a sole's runs -1..1
                // a slime patch's uv x runs 7..9 (centred on 8)
                // a skid mark's uv x runs 11..13 (centred on 12)
                float d = i.uv.x > 10.0 ? skid(i.uv - float2(12.0, 0.0))
                        : i.uv.x > 6.0 ? blob(i.uv - float2(8.0, 0.0))
                        : i.uv.x > 2.0 ? paw(i.uv - float2(4.0, 0.0)) : sole(i.uv);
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
