// World-space ground: tiled grass with dirt paths (axis-aligned rectangles with ragged edges), lit by URP.
Shader "Morion/Ground"
{
    Properties
    {
        _GrassTex ("Grass", 2D) = "white" {}
        _DirtTex ("Dirt", 2D) = "white" {}
        _NoiseTex ("Noise", 2D) = "gray" {}
        _GrassMeters ("Grass tile size (m)", Float) = 5
        _DirtMeters ("Dirt tile size (m)", Float) = 4
        _Path0 ("Path 0 (center x, center z, half x, half z)", Vector) = (0, 0, 1.9, 15)
        _Path1 ("Path 1 (center x, center z, half x, half z)", Vector) = (-17, -2, 16, 1.6)
        _EdgeNoise ("Edge raggedness (m)", Float) = 0.7
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "../Shaders/MorionDapple.hlsl"
            #include "../Shaders/MorionClouds.hlsl"
            float4 _MorionSeason;
            // rain wetness (LookDirector.Weather): x = wet 0..1, y = grass darken, z = dirt darken, w = puddle cover;
            // _MorionWet2: grass smoothness, dirt smoothness, puddle smoothness, puddle size (m); _MorionPuddleTint: rgb, a = darken
            float4 _MorionWet;
            float4 _MorionWet2;
            float4 _MorionPuddleTint;

            TEXTURE2D(_GrassTex); SAMPLER(sampler_GrassTex);
            TEXTURE2D(_DirtTex); SAMPLER(sampler_DirtTex);
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                float _GrassMeters;
                float _DirtMeters;
                float4 _Path0;
                float4 _Path1;
                float _EdgeNoise;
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
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float BoxDistance(float2 p, float4 box)
            {
                float2 d = abs(p - box.xy) - box.zw;
                return length(max(d, 0)) + min(max(d.x, d.y), 0);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.positionWS.xz;
                half3 grass = SAMPLE_TEXTURE2D(_GrassTex, sampler_GrassTex, p / _GrassMeters).rgb;
                half3 dirt = SAMPLE_TEXTURE2D(_DirtTex, sampler_DirtTex, p / _DirtMeters).rgb;
                // large soft patches hide the tile repeat
                half macro = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, p / 47.0).r;
                grass *= lerp(half3(0.82, 0.88, 0.86), half3(1.16, 1.12, 0.94), saturate((macro - 0.5) * 2.2 + 0.5));

                half ragged = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, p / 9.0).r - 0.5;
                float dist = min(BoxDistance(p, _Path0), BoxDistance(p, _Path1)) + ragged * 2.0 * _EdgeNoise;
                half path = 1.0 - smoothstep(-0.12, 0.18, dist);
                half rim = (1.0 - smoothstep(0.0, 0.75, abs(dist - 0.15))) * (1.0 - path);
                grass = lerp(grass, grass * half3(0.80, 0.82, 0.66), rim);
                dirt = lerp(dirt, dirt * 1.08, saturate(-dist - 0.5));
                // season tint on the grass (LookDirector.Season: rgb tint, a = amount; 0 when unset)
                grass = lerp(grass, grass * _MorionSeason.rgb, saturate(_MorionSeason.a));
                half3 albedo = lerp(grass, dirt, path);
                // rain: darker, faintly glossy ground and puddles in the dirt path (all 0 when dry or unset)
                half gloss = 0.02;
                half pn = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, p / max(_MorionWet2.w, 0.5)).r;   // sampled outside the branch
                half wet = saturate(_MorionWet.x);
                if (wet > 0.001)
                {
                    albedo *= 1.0 - wet * lerp(_MorionWet.y, _MorionWet.z, path);
                    gloss = lerp(gloss, lerp(_MorionWet2.x, _MorionWet2.y, path), wet);
                    half fill = smoothstep(0.33, 1.0, wet) * saturate(_MorionWet.w);
                    half puddle = smoothstep(1.0 - fill, 1.0 - fill + 0.06, pn) * path * step(0.001, fill);
                    albedo = lerp(albedo, albedo * _MorionPuddleTint.rgb * (1.0 - _MorionPuddleTint.a), puddle);
                    gloss = lerp(gloss, _MorionWet2.z, puddle);
                }
                // drifting cloud shade, shared with the grass (MorionClouds.hlsl, CloudShadows.cs)
                half cloud = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, MorionCloudUV(p)).r;
                albedo *= MorionCloudTint(cloud);

                InputData input = (InputData)0;
                input.positionWS = i.positionWS;
                input.normalWS = normalize(i.normalWS);
                input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.bakedGI = SampleSH(input.normalWS);
                input.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.smoothness = gloss;
                surface.occlusion = 1;
                surface.alpha = 1;

                half4 color = UniversalFragmentPBR(input, surface);
                // sun flecks inside tree shade (CanopyDapple.cs)
                half fleck = MorionDapple(i.positionWS);
                if (fleck > 0)
                {
                    Light sun = GetMainLight();
                    half sh = MainLightRealtimeShadow(input.shadowCoord);
                    color.rgb += albedo * sun.color * saturate(dot(input.normalWS, sun.direction)) * fleck * (1.0 - sh);
                }
                color.rgb = MixFog(color.rgb, i.fog);
                return color;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
