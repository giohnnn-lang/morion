using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Morion.Systems
{
    // Daytime high-key tone: around noon the grade gets a touch brighter, softer in saturation and a little
    // cooler, the darkest tones lift toward a soft lavender (no hard black shadows), and the horizon hazes in
    // a bit (linear fog distances). Night closes the fog in a little more. All on the runtime profile copy and
    // runtime RenderSettings; the scene and the PostProfile asset are untouched.
    public partial class LookDirector
    {
        ShadowsMidtonesHighlights _smh;
        Vector4 _bShadows = new Vector4(1f, 1f, 1f, 0f);
        float _bFogStart, _bFogEnd;
        bool _fogCaptured;
        float _bContrast;
        public float Contrast => _ca != null ? _ca.contrast.value : 0f;
        public float BaseContrast => _bContrast;
        UnityEngine.SceneManagement.Scene _fogScene;

        public Vector4 ShadowsValue => _smh != null ? _smh.shadows.value : Vector4.zero;
        public float FogStart => RenderSettings.fogStartDistance;
        public float FogEnd => RenderSettings.fogEndDistance;
        public float BaseExposure => _bExp;
        public float BaseSaturation => _bSat;

        partial void BindTone(VolumeProfile p)
        {
            _smh = Get<ShadowsMidtonesHighlights>(p);
            _bContrast = _ca != null ? _ca.contrast.value : 0f;
            _bShadows = _smh.shadows.overrideState ? _smh.shadows.value : new Vector4(1f, 1f, 1f, 0f);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();   // Scene compares by identity; no handle->int (obsolete in Unity 6.6)
            if (!_fogCaptured || scene != _fogScene)   // capture the scene's own fog once per scene
            {
                _fogScene = scene;
                _bFogStart = RenderSettings.fogStartDistance;
                _bFogEnd = RenderSettings.fogEndDistance;
                _fogCaptured = true;
            }
        }

        partial void ComposeTone(float noon, float night, ref float temperature, ref float saturation, ref float exposure, ref float vignette)
        {
            var D = Data;
            // MorionTone: pastel day, deeper cool night (off = no offsets)
            MorionTone.Grade(noon, night, D, out float mTemp, out float mSat, out float mExp, out float mVig, out float mCon, out float mLift);
            temperature += mTemp; saturation += mSat; exposure += mExp; vignette += mVig;
            if (_ca != null) _ca.contrast.Override(Mathf.Clamp(_bContrast + mCon, -100f, 100f));
            if (D.DayToneEnabled)
            {
                temperature += noon * D.NoonTemperature;
                saturation += noon * D.NoonSaturation;
                exposure += noon * D.NoonExposure;
                vignette += noon * D.NoonVignette;
                if (_smh != null)
                {
                    var tint = Color.Lerp(Color.white, D.NoonShadowTint, noon);
                    _smh.shadows.Override(new Vector4(_bShadows.x * tint.r, _bShadows.y * tint.g, _bShadows.z * tint.b, _bShadows.w + noon * D.NoonShadowLift + mLift));
                }
            }
            if (D.HazeEnabled && _fogCaptured && RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear && _bFogEnd > _bFogStart)
            {
                MorionTone.FogMul(noon, D, out float tsMul, out float teMul);
                float sMul = Mathf.Lerp(1f, D.NoonFogStartMul, noon) * Mathf.Lerp(1f, D.NightFogStartMul, night) * tsMul;
                float eMul = Mathf.Lerp(1f, D.NoonFogEndMul, noon) * Mathf.Lerp(1f, D.NightFogEndMul, night) * teMul;
                float start = _bFogStart * sMul, end = Mathf.Max(start + 5f, _bFogEnd * eMul);
                RenderSettings.fogStartDistance = start;
                RenderSettings.fogEndDistance = end;
            }
        }
    }
}
