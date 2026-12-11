Shader "Morion/GradientSky"
{
    Properties
    {
        _ZenithColor ("Zenith", Color) = (0.20, 0.45, 0.85, 1)
        _HorizonColor ("Horizon", Color) = (0.75, 0.85, 0.95, 1)
        _GroundColor ("Ground", Color) = (0.35, 0.50, 0.30, 1)
        _SunDirection ("Sun Direction", Vector) = (0, 1, 0, 0)
        _SunColor ("Sun Color", Color) = (1, 0.9, 0.7, 1)
        _StarFade ("Star Fade", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _ZenithColor;
            float4 _HorizonColor;
            float4 _GroundColor;
            float4 _SunDirection;
            float4 _SunColor;
            float _StarFade;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float Hash31(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float t = pow(saturate(d.y), 0.55);
                float3 col = lerp(_HorizonColor.rgb, _ZenithColor.rgb, t);
                col = lerp(col, _GroundColor.rgb, saturate(-d.y * 2.2));

                float sd = max(dot(d, normalize(_SunDirection.xyz)), 0.0);
                col += _SunColor.rgb * (pow(sd, 600.0) * 2.2 + pow(sd, 24.0) * 0.28 + pow(sd, 4.0) * 0.10);

                // simple cell-hash stars, only above the horizon, twinkling slightly
                float3 cell = floor(d * 220.0);
                float star = step(0.997, Hash31(cell)) * saturate(d.y * 3.0);
                col += float3(0.9, 0.95, 1.0) * star * _StarFade * (0.65 + 0.35 * sin(_Time.y * 2.0 + cell.x * 0.7));

                return float4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
