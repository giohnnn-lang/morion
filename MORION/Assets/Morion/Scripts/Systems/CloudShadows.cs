using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Cloud shade drifting over the land. The ground shader already darkened patches with a scrolling noise
    // (hard-coded speed, size and tints) but the grass on top did not, so under a cloud the blades stayed
    // sunny on a shaded floor. This drives both from the same globals (MorionClouds.hlsl):
    // size, wind, tints and cover come from the profile; the drift is integrated here so changing the wind
    // never makes the clouds jump; the grass samples the ground's own noise texture (_MorionCloudTex) at the
    // same uv, so the two line up. Rain closes the sky in (CloudRainCover). Tunables: LookProfile.Cloud*.
    public class CloudShadows : MonoBehaviour
    {
        public static CloudShadows Instance { get; private set; }

        static readonly int CloudId = Shader.PropertyToID("_MorionCloud");
        static readonly int OffsetId = Shader.PropertyToID("_MorionCloudOffset");
        static readonly int ShadeId = Shader.PropertyToID("_MorionCloudShade");
        static readonly int SunId = Shader.PropertyToID("_MorionCloudSun");
        static readonly int TexId = Shader.PropertyToID("_MorionCloudTex");
        static readonly int FoliageId = Shader.PropertyToID("_MorionCloudFoliage");

        Vector2 _offset;
        Texture _tex;
        float _texScan;

        public Vector2 Offset => _offset;
        public Vector4 LastCloud { get; private set; }
        public bool HasTexture => _tex != null;
        public float LastFoliageShare { get; private set; }

        // Share of the cloud tint the foliage takes: none until the ground's texture is shared.
        public static float FoliageShare(LookProfile L, bool hasTexture) => L.CloudShadeEnabled && hasTexture ? Mathf.Clamp01(L.CloudFoliageShare) : 0f;

        static LookProfile Look => Morion.UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("CloudShadows").AddComponent<CloudShadows>();
            else { Instance._tex = null; Instance._texScan = 0f; }   // new scene: find its ground again at once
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

        // Where the shared noise came from ("ground", "resources" or "none") and what the last scan saw (self-test diagnostics).
        public string TextureSource { get; private set; } = "none";
        public string LastScan { get; private set; } = "";

        void FindTexture()
        {
            int grounds = 0, withTex = 0;
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                var m = r.sharedMaterial;
                if (m == null || m.shader == null || m.shader.name != "Morion/Ground") continue;
                grounds++;
                if (!m.HasProperty("_NoiseTex")) continue;
                var t = m.GetTexture("_NoiseTex");
                if (t == null) continue;
                withTex++;
                if (_tex == null) { _tex = t; TextureSource = "ground"; }
            }
            // fallback: a copy of the ground material kept in Resources (same noise asset), so the grass and trees
            // still get cloud shade when the scene's ground could not hand its texture over
            if (_tex == null && grounds > 0)
            {
                var refMat = Resources.Load<Material>("MorionFeel/CloudNoise");
                if (refMat != null && refMat.HasProperty("_NoiseTex")) _tex = refMat.GetTexture("_NoiseTex");
                if (_tex != null)
                {
                    TextureSource = "resources";
                    // the ground had no noise of its own: hand it the same one so its shade lines up with the grass
                    var mpb = new MaterialPropertyBlock();
                    foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                    {
                        var m = r.sharedMaterial;
                        if (m == null || m.shader == null || m.shader.name != "Morion/Ground") continue;
                        r.GetPropertyBlock(mpb); mpb.SetTexture("_NoiseTex", _tex); r.SetPropertyBlock(mpb);
                    }
                }
            }
            LastScan = $"grounds={grounds} withTex={withTex} src={TextureSource}";
        }

        void Update()
        {
            var L = Look;
            if (_tex == null)
            {
                _texScan -= Time.unscaledDeltaTime;
                if (_texScan <= 0f) { _texScan = 2f; FindTexture(); }
            }
            _offset += L.CloudWind * (Time.deltaTime * WindDirector.Current);   // shared wind: gusts and rain speed the clouds
            float wrap = Mathf.Max(1f, L.CloudScale) * 64f;   // the noise tiles every CloudScale m; keep the float small
            if (Mathf.Abs(_offset.x) > wrap) _offset.x -= Mathf.Sign(_offset.x) * wrap;
            if (Mathf.Abs(_offset.y) > wrap) _offset.y -= Mathf.Sign(_offset.y) * wrap;

            float wet = WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f;
            var g = CloudGlobal(L, wet);
            LastCloud = g;
            Shader.SetGlobalVector(CloudId, g);
            Shader.SetGlobalVector(OffsetId, new Vector4(_offset.x, _offset.y, 0f, 0f));
            Shader.SetGlobalColor(ShadeId, L.CloudShadeColor);
            Shader.SetGlobalColor(SunId, L.CloudSunColor);
            if (_tex != null) Shader.SetGlobalTexture(TexId, _tex);
            LastFoliageShare = FoliageShare(L, _tex != null);
            Shader.SetGlobalVector(FoliageId, new Vector4(LastFoliageShare, 0f, 0f, 0f));
        }
    }
}
