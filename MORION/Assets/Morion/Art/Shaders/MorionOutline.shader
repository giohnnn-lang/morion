// Soft white rim around whatever the heroine can interact with (InteractHighlight.cs): inverted hull pushed
// out along the normals by a constant number of pixels, drawn behind the object (front faces culled), so
// only the rim shows. Colour and alpha come per draw from a MaterialPropertyBlock.
Shader "Morion/Outline"
{
    Properties
    {
        _Color ("Colour (alpha = strength)", Color) = (1, 1, 1, 0.9)
        _WidthPx ("Width (pixels at 1080p)", Float) = 3
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-40" }
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _WidthPx;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float4 cs = TransformObjectToHClip(v.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(v.normalOS);
                float2 nCS = mul((float3x3)GetWorldToHClipMatrix(), nWS).xy;
                float len = length(nCS);
                if (len > 1e-5)
                {
                    // constant on-screen width, scaled from 1080p so it looks the same at any resolution
                    float px = _WidthPx * (_ScreenParams.y / 1080.0);
                    cs.xy += (nCS / len) * (px * 2.0 / _ScreenParams.xy) * cs.w;
                }
                o.positionCS = cs;
                return o;
            }

            half4 frag(Varyings i) : SV_Target { return _Color; }
            ENDHLSL
        }
    }
}
