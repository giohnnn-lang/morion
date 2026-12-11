// Ambient particles for AmbientMotes.cs: glowing fireflies / sun dust (additive, HDR intensity so they
// catch the bloom) and drifting leaves (alpha blended). The shape is drawn in the shader, no texture:
// _Shape 0 = soft round dot, 1 = leaf (pointed ellipse with a faint midrib). Colour = vertex colour
// (particle colour over lifetime does the firefly blinking) x _Intensity.
Shader "Morion/Mote"
{
    Properties
    {
        _Intensity ("Intensity (HDR)", Float) = 1
        _Shape ("Shape (0 dot, 1 leaf)", Float) = 0
        _Softness ("Dot softness", Range(0.5, 4)) = 1.6
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst blend", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Mote"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Intensity, _Shape, _Softness;
                float _SrcBlend, _DstBlend;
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

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;
                half a;
                half3 rgb = i.color.rgb;
                if (_Shape < 0.5)
                {
                    a = pow(saturate(1.0 - length(p)), _Softness);
                }
                else
                {
                    // leaf: pointed ellipse along x, soft edge, darker midrib
                    float w = (1.0 - p.x * p.x) * 0.5;
                    float e = abs(p.y) / max(w, 1e-3);
                    a = saturate((1.0 - e) * 6.0) * step(abs(p.x), 1.0);
                    rgb *= lerp(0.78, 1.0, saturate(abs(p.y) * 12.0));
                }
                a *= i.color.a;
                half3 col = rgb * _Intensity;
                // additive (One One): fade by scaling colour with alpha; alpha blend (SrcAlpha OneMinusSrcAlpha): plain alpha
                col = _DstBlend > 0.5 && _DstBlend < 1.5 ? col * a : col;
                col = MixFogColor(col, _DstBlend > 0.5 && _DstBlend < 1.5 ? half3(0, 0, 0) : unity_FogColor.rgb, i.fog);
                return half4(col, a);
            }
            ENDHLSL
        }
    }
}
