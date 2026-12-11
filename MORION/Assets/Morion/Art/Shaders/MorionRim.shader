// Soft rim light for creatures (Combat/MonsterRim.cs). Added as one extra material on a monster's renderers,
// so it re-draws the mesh additively and only its silhouette edge lights up (fresnel). Makes creatures read
// against busy grass and at night, and turns warm while one winds up an attack. Colour per renderer
// (MaterialPropertyBlock); fades with fog.
Shader "Morion/Rim"
{
    Properties
    {
        _RimColor ("Rim colour (a = strength)", Color) = (0.85, 0.95, 1, 0.5)
        _RimPower ("Rim tightness", Range(0.5, 8)) = 3
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Rim"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _RimColor;
                half _RimPower;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fog : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs pi = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = pi.positionCS;
                o.positionWS = pi.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fog = ComputeFogFactor(pi.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 N = normalize(i.normalWS);
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half edge = pow(1.0 - saturate(dot(N, V)), max(_RimPower, 0.5));
                half3 col = _RimColor.rgb * (_RimColor.a * edge);
                col = MixFogColor(col, half3(0, 0, 0), i.fog);   // additive: fog fades it to nothing
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
