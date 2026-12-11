// Soft target ring on the ground under the creature the heroine's next swing will turn toward, for
// Combat/TargetRing.cs. Drawn on one flat quad (uv -1..1), no texture: a soft solid ring, an outer ring broken
// into slowly turning dashes, and a very faint fill inside. _Pulse (0..1, set per hit) brightens it and pushes
// the dashes outward a little. Colour, spin and pulse come per draw (MaterialPropertyBlock).
Shader "Morion/Ring"
{
    Properties
    {
        _BaseColor ("Colour (a = strength)", Color) = (1, 0.85, 0.45, 0.8)
        _Width ("Ring width", Range(0.02, 0.4)) = 0.09
        _Softness ("Edge softness", Range(0.005, 0.2)) = 0.04
        _Dashes ("Outer dashes", Range(0, 12)) = 3
        _DashFill ("Dash length (share)", Range(0.05, 0.95)) = 0.55
        _InnerFill ("Inner fill", Range(0, 0.5)) = 0.08
        _Spin ("Spin (radians)", Float) = 0
        _Pulse ("Hit pulse", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-40" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Ring"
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
                half4 _BaseColor;
                half _Width, _Softness, _Dashes, _DashFill, _InnerFill, _Pulse;
                float _Spin;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv * 2.0 - 1.0;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half band(float r, float centre, float halfWidth, float soft)
            {
                return 1.0 - smoothstep(halfWidth - soft, halfWidth + soft, abs(r - centre));
            }

            half4 frag(Varyings i) : SV_Target
            {
                float r = length(i.uv);
                float ringR = 0.72;
                half solid = band(r, ringR, _Width * 0.5, _Softness);

                float outerR = 0.9 + _Pulse * 0.06;
                float a = atan2(i.uv.y, i.uv.x) + _Spin;
                float seg = frac(a / 6.2831853 * max(_Dashes, 1.0));
                half dashOn = _Dashes > 0.5 ? smoothstep(0.0, 0.04, seg) * (1.0 - smoothstep(_DashFill - 0.04, _DashFill, seg)) : 0.0;
                half dash = band(r, outerR, _Width * 0.3, _Softness) * dashOn;

                half inner = _InnerFill * (1.0 - smoothstep(ringR - 0.1, ringR, r));
                half alpha = saturate(max(max(solid, dash * 0.85), inner)) * _BaseColor.a * (1.0 + _Pulse * 0.6);
                alpha *= 1.0 - smoothstep(0.97, 1.0, r);   // never touches the quad edge
                half3 col = _BaseColor.rgb * (1.0 + _Pulse * 0.5);
                col = MixFog(col, i.fog);
                return half4(col, saturate(alpha));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
