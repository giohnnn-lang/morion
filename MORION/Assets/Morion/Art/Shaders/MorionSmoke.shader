// Soft chimney smoke puffs, for ChimneySmoke.cs (particle billboards). Alpha-blended, no texture: a round
// puff with a lumpy, slowly turning edge (each puff starts at a random rotation, so the lumps differ per puff), lit by the sun's colour so it does not glow at night. Vertex colour = tint and fade.
Shader "Morion/Smoke"
{
    Properties
    {
        _Softness ("Edge softness", Range(0.05, 1)) = 0.55
        _Lumps ("Edge lumpiness", Range(0, 0.5)) = 0.18
        _SunLit ("How much the sun's colour lights it", Range(0, 1)) = 0.6
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Smoke"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Softness, _Lumps, _SunLit;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(posWS);
                o.color = v.color;
                o.uv = v.uv * 2.0 - 1.0;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float r = length(i.uv);
                float a = atan2(i.uv.y, i.uv.x);
                float t = _Time.y * 0.25;   // each puff is spawned at a random rotation, so the lumps differ per puff
                float edge = 1.0 - _Lumps * (0.5 + 0.5 * sin(a * 3.0 + t)) * (0.6 + 0.4 * sin(a * 5.0 - t * 1.3));
                half body = 1.0 - smoothstep(edge * (1.0 - _Softness), edge, r);
                half core = 1.0 - smoothstep(0.0, edge, r) * 0.35;
                Light sun = GetMainLight();
                half lum = saturate(dot(sun.color, half3(0.299, 0.587, 0.114)));
                half3 lit = lerp(half3(1, 1, 1), lerp(half3(0.35, 0.38, 0.45), sun.color / max(lum, 0.2), lum), _SunLit);
                half3 col = i.color.rgb * lit * core;
                col = MixFog(col, i.fog);
                return half4(col, body * i.color.a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
