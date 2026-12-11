// Fading afterimage of the heroine while she dodges or dashes, for DodgeGhosts.cs. Additive, unlit, no
// texture: a bright rim where the surface turns away from the camera and a faint fill across the body, so
// the copy reads as a soft glowing silhouette that never hides what is behind it. Colour and strength come
// per draw through _BaseColor (rgb = tint, a = strength).
Shader "Morion/Ghost"
{
    Properties
    {
        _BaseColor ("Tint (a = strength)", Color) = (0.6, 0.8, 1, 1)
        _Intensity ("Intensity (HDR)", Float) = 1.2
        _RimPower ("Rim power", Range(0.5, 8)) = 2.5
        _Fill ("Body fill", Range(0, 1)) = 0.25
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Ghost"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Intensity, _RimPower, _Fill;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 viewWS : TEXCOORD1; float fog : TEXCOORD2; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(posWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = GetWorldSpaceViewDir(posWS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half ndv = saturate(dot(normalize(i.normalWS), normalize(i.viewWS)));
                half rim = pow(1.0 - ndv, _RimPower);
                half3 col = _BaseColor.rgb * (_Intensity * _BaseColor.a * (rim + _Fill));
                col = MixFogColor(col, half3(0.0, 0.0, 0.0), i.fog);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
