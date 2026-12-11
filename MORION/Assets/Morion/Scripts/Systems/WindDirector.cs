using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Shared wind. One strength that rises and falls in slow gusts (two layered noise waves, so it never repeats
    // in an obvious beat) and picks up in rain. Sent to the shaders as _MorionWind (MorionWind.hlsl: grass and
    // tree/bush sway) and read by the chimney smoke (drift) and the cloud shade (drift speed), so everything
    // in the scene picks up and settles together. Tunables: LookProfile.Wind*.
    public class WindDirector : MonoBehaviour
    {
        public static WindDirector Instance { get; private set; }
        static readonly int WindId = Shader.PropertyToID("_MorionWind");

        float _t;
        public float Strength { get; private set; } = 1f;
        public float Gust01 { get; private set; } = 0.5f;

        // Strength for other systems: 1 when there is no wind director (each system's own tuned amount).
        public static float Current => Instance != null ? Instance.Strength : 1f;

        static LookProfile Look => Morion.UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("WindDirector").AddComponent<WindDirector>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _t = Random.Range(0f, 100f);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // gust01 in 0..1 (0.5 = average); wet 0..1.
        public static float StrengthFor(LookProfile L, float gust01, float wet)
        {
            if (!L.WindEnabled) return 1f;
            float s = L.WindBase * (1f + L.WindGustAmount * (Mathf.Clamp01(gust01) - 0.5f) * 2f) * (1f + L.WindRainBoost * Mathf.Clamp01(wet));
            return Mathf.Max(L.WindBase * L.WindFloor, s);
        }

        void Update()
        {
            var L = Look;
            _t += Time.deltaTime / Mathf.Max(0.5f, L.WindGustPeriod);
            Gust01 = Mathf.Clamp01(Mathf.PerlinNoise(_t, 0.37f) * 0.7f + Mathf.PerlinNoise(_t * 2.3f, 4.1f) * 0.3f);
            float wet = WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f;
            Strength = StrengthFor(L, Gust01, wet);
            Shader.SetGlobalVector(WindId, new Vector4(Strength, L.WindEnabled ? 1f : 0f, 0f, 0f));
        }
    }
}
