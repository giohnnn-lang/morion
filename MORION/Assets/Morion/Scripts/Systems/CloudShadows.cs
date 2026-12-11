using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Cloud shade drifting over the land. The ground shader already darkened patches with a scrolling noise
    // (hard-coded speed, size and tints) but the grass on top did not, so under a cloud the blades stayed
    // sunny on a shaded floor. This drives both from the same globals (MorionClouds.hlsl):
    // size, wind, tints and cover come from the profile; the drift is integrated here so changing the wind
    // never makes the clouds jump; ground, grass, trees and water all work out the same cloud pattern in the
    // shader (MorionCloudNoise), so their shade lines up with no texture to share. Rain closes the sky in (CloudRainCover). Tunables: LookProfile.Cloud*.
    public class CloudShadows : MonoBehaviour
    {
        public static CloudShadows Instance { get; private set; }

        static readonly int CloudId = Shader.PropertyToID("_MorionCloud");
        static readonly int OffsetId = Shader.PropertyToID("_MorionCloudOffset");
        static readonly int ShadeId = Shader.PropertyToID("_MorionCloudShade");
        static readonly int SunId = Shader.PropertyToID("_MorionCloudSun");
        static readonly int FoliageId = Shader.PropertyToID("_MorionCloudFoliage");

        Vector2 _offset;

        public Vector2 Offset => _offset;
        public Vector4 LastCloud { get; private set; }
        // The cloud pattern is worked out in the shaders now (MorionCloudNoise), so it is always there. (It used to
        // be the ground's noise texture, which the build could not hand over: PC LOOK_CLOUDS withTex=0.)
        public bool HasTexture => true;
        public string LastScan => "procedural";
        public float LastFoliageShare { get; private set; }

        // Share of the cloud tint the foliage takes: none until the ground's texture is shared.
        public static float FoliageShare(LookProfile L, bool hasTexture) => L.CloudShadeEnabled && hasTexture ? Mathf.Clamp01(L.CloudFoliageShare) : 0f;

        static LookProfile Look => Morion.UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("CloudShadows").AddComponent<CloudShadows>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // The cloud globals for a given wetness (also used by the self-test).
        public static Vector4 CloudGlobal(LookProfile L, float wet)
        {
            float cover = L.CloudRainCover * Mathf.Clamp01(wet);
            return new Vector4(1f / Mathf.Max(1f, L.CloudScale), L.CloudEdge.x + cover, Mathf.Max(L.CloudEdge.x + 0.01f, L.CloudEdge.y) + cover, L.CloudShadeEnabled ? 1f : 0f);
        }

        // CPU mirror of MorionCloudTint (tests).
        public static Color Tint(LookProfile L, Vector4 g, float n)
        {
            if (g.w < 0.5f) return Color.white;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(g.y, g.z, n));
            return Color.Lerp(L.CloudShadeColor, L.CloudSunColor, k);
        }

        void Update()
        {
            var L = Look;
            _offset += L.CloudWind * (Time.deltaTime * WindDirector.Current);   // shared wind: gusts and rain speed the clouds
            float wrap = Mathf.Max(1f, L.CloudScale) * 64f;   // the noise tiles every CloudScale m; keep the float small
            if (Mathf.Abs(_offset.x) > wrap) _offset.x -= Mathf.Sign(_offset.x) * wrap;
            if (Mathf.Abs(_offset.y) > wrap) _offset.y -= Mathf.Sign(_offset.y) * wrap;

            float wet = WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f;
            var g = CloudGlobal(L, wet);
            LastCloud = g;
            Shader.SetGlobalVector(CloudId, g);
            Shader.SetGlobalVector(OffsetId, new Vector4(_offset.x, _offset.y, Mathf.Max(0.5f, L.CloudNoiseCells), 0f));
            Shader.SetGlobalColor(ShadeId, L.CloudShadeColor);
            Shader.SetGlobalColor(SunId, L.CloudSunColor);
            LastFoliageShare = FoliageShare(L, HasTexture);
            Shader.SetGlobalVector(FoliageId, new Vector4(LastFoliageShare, 0f, 0f, 0f));
        }
    }
}
