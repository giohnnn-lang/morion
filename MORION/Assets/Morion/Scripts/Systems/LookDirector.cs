using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Morion.Data;

namespace Morion.Systems
{
    // Runtime colour grade. Works on the global Volume's runtime copy (Volume.profile), never on the
    // Art/PostProfile asset, and never edits the scene: it boots itself after the scene loads.
    // - Adds Neutral tone mapping when the profile has none (soft highlight roll-off for bloom and sparks).
    // - Follows DayNightCycle: golden, slightly richer at dawn/dusk; cooler, a little darker, glowier at night.
    // Feature files (LookDirector.<Feature>.cs) plug in through the partial hooks below.
    public partial class LookDirector : MonoBehaviour
    {
        public static LookDirector Instance { get; private set; }
        public LookProfile Data;

        public Volume Volume { get; private set; }
        public VolumeProfile RuntimeProfile { get; private set; }
        public float Temperature => _wb != null ? _wb.temperature.value : 0f;
        public float BloomIntensity => _bloom != null ? _bloom.intensity.value : 0f;
        public float Saturation => _ca != null ? _ca.saturation.value : 0f;
        public float Exposure => _ca != null ? _ca.postExposure.value : 0f;
        public float VignetteIntensity => _vig != null ? _vig.intensity.value : 0f;
        public Color VignetteColor => _vig != null ? _vig.color.value : Color.black;
        public bool HasTonemapping => _tm != null && _tm.active && _tm.mode.value != TonemappingMode.None;

        Bloom _bloom; Vignette _vig; ColorAdjustments _ca; WhiteBalance _wb; Tonemapping _tm;
        float _bBloom, _bVig, _bExp, _bSat, _bTemp;
        Color _bVigColor = Color.black;
        float _dusk, _night;
        bool _snap = true;
        float? _previewTime;
        float _rebindTimer;

        partial void BindCombat(VolumeProfile p);
        partial void BindTone(VolumeProfile p);
        partial void BindDof(VolumeProfile p);
        partial void ComposeSeason(ref float temperature, ref float saturation, ref float exposure);
        partial void ComposeWeather(ref float temperature, ref float saturation, ref float exposure, ref float bloom);
        partial void ComposeThunder(float unscaledDt, ref float temperature, ref float saturation, ref float exposure);
        partial void StepDof(float unscaledDt);
        partial void ComposeTone(float noon, float night, ref float temperature, ref float saturation, ref float exposure, ref float vignette);
        partial void ComposeCombat(float unscaledDt, ref float exposure, ref float saturation, ref float vignette, ref Color vignetteColor);
        partial void ComposeUltimate(ref float exposure, ref float saturation, ref float vignette, ref Color vignetteColor);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("LookDirector").AddComponent<LookDirector>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (Data == null) Data = LookProfile.LoadOrDefault();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // Self-tests / tuning: hold the grade at a time of day (0 sunrise, .25 noon, .5 sunset, .75 midnight); null = follow the clock.
        public void PreviewTime(float? t01) { _previewTime = t01; _snap = true; }

        void Bind()
        {
            Volume best = null;
            foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
                if (v.isGlobal && v.isActiveAndEnabled && (best == null || v.priority > best.priority)) best = v;
            if (best == null)
            {
                var go = new GameObject("LookVolume");
                go.transform.SetParent(transform, false);
                best = go.AddComponent<Volume>();
                best.isGlobal = true;
            }
            Volume = best;
            RuntimeProfile = best.profile;   // runtime copy: the asset is never written
            var p = RuntimeProfile;
            _bloom = Get<Bloom>(p); _vig = Get<Vignette>(p); _ca = Get<ColorAdjustments>(p); _wb = Get<WhiteBalance>(p);
            _bBloom = _bloom.intensity.value; _bVig = _vig.intensity.value; _bVigColor = _vig.color.value;
            _bExp = _ca.postExposure.value; _bSat = _ca.saturation.value; _bTemp = _wb.temperature.value;
            if (!p.TryGet(out _tm) && Data.AddTonemapping && Data.Tonemap != TonemappingMode.None)
            {
                _tm = p.Add<Tonemapping>(false);
                _tm.mode.Override(Data.Tonemap);
            }
            BindCombat(p);
            BindTone(p);
            BindDof(p);
            _snap = true;
        }

        static T Get<T>(VolumeProfile p) where T : VolumeComponent
        {
            if (!p.TryGet(out T c)) c = p.Add<T>(false);
            c.active = true;
            return c;
        }

        // Same sun math as DayNightCycle.Apply: day 0..1, dusk band strongest at the horizon.
        public static void Bands(float t01, out float day, out float dusk)
        {
            float elev = Mathf.Sin(Mathf.Repeat(t01, 1f) * Mathf.PI * 2f);
            day = Mathf.Clamp01(elev * 1.7f + 0.12f);
            dusk = 1f - Mathf.Clamp01(Mathf.Abs(elev) * 3.2f);
        }

        void LateUpdate()
        {
            if (Volume == null)
            {
                _rebindTimer -= Time.unscaledDeltaTime;
                if (_rebindTimer > 0f) return;
                _rebindTimer = 1f;
                Bind();
                if (Volume == null) return;
            }
            var D = Data;
            float t = _previewTime ?? (DayNightCycle.Instance != null ? DayNightCycle.Instance.Time01 : 0.25f);
            Bands(t, out float day, out float dusk);
            float night = (1f - day) * (1f - dusk);   // the horizon band belongs to dusk, not night
            if (!D.TimeGradeEnabled) { dusk = 0f; night = 0f; }
            float k = _snap ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime * Mathf.Max(0.01f, D.GradeSmoothing));
            _dusk = Mathf.Lerp(_dusk, dusk, k);
            _night = Mathf.Lerp(_night, night, k);
            _snap = _previewTime.HasValue;

            float temp = _bTemp + _dusk * D.DuskTemperature + _night * D.NightTemperature;
            float sat = _bSat + _dusk * D.DuskSaturation + _night * D.NightSaturation;
            float exp = _bExp + _dusk * D.DuskExposure + _night * D.NightExposure;
            float bloom = _bBloom + _dusk * D.DuskBloom + _night * D.NightBloom;
            float vig = _bVig + _night * D.NightVignette;
            Color vigColor = _bVigColor;
            ComposeTone(Mathf.Clamp01(1f - _dusk - _night), _night, ref temp, ref sat, ref exp, ref vig);
            ComposeSeason(ref temp, ref sat, ref exp);
            ComposeWeather(ref temp, ref sat, ref exp, ref bloom);
            ComposeThunder(Time.unscaledDeltaTime, ref temp, ref sat, ref exp);   // LookDirector.Thunder
            ComposeCombat(Time.unscaledDeltaTime, ref exp, ref sat, ref vig, ref vigColor);
            ComposeUltimate(ref exp, ref sat, ref vig, ref vigColor);

            _wb.temperature.Override(Mathf.Clamp(temp, -100f, 100f));
            _ca.saturation.Override(Mathf.Clamp(sat, -100f, 100f));
            _ca.postExposure.Override(exp);
            _bloom.intensity.Override(Mathf.Max(0f, bloom));
            _vig.intensity.Override(Mathf.Clamp01(vig));
            _vig.color.Override(vigColor);
            StepDof(Time.unscaledDeltaTime);
        }
    }
}
