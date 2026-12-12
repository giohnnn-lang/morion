using System.Collections.Generic;
using UnityEngine;

namespace Morion.Systems
{
    // Day/night cycle on the Sun directional light: elevation arc over a full cycle,
    // warm horizon tint at dawn/dusk, dim blue night; dungeon torches brighten + flicker at night.
    // Time01: 0 = sunrise, 0.25 = noon, 0.5 = sunset, 0.75 = midnight.
    public class DayNightCycle : MonoBehaviour
    {
        public static DayNightCycle Instance { get; private set; }

        public float Time01 { get; private set; }
        public const float DayLengthSeconds = 420f;
        const float StartTime01 = 0.08f;

        Light _sun;
        readonly List<Light> _torches = new List<Light>();
        readonly List<float> _torchBase = new List<float>();
        float _torchBoost = 1f;

        void Awake()
        {
            Instance = this;
            _sun = GetComponent<Light>();
            if (_sun == null)
            {
                var sunGo = GameObject.Find("Sun");
                if (sunGo != null) _sun = sunGo.GetComponent<Light>();
            }
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include))
                if (l.type == LightType.Point && l.gameObject.name == "TorchLight")
                {
                    _torches.Add(l);
                    _torchBase.Add(l.intensity);
                }
            Time01 = StartTime01;
        }

        void Start() => Apply(Time01);

        void Update()
        {
            Time01 = Mathf.Repeat(Time01 + Time.deltaTime / DayLengthSeconds, 1f);
            Apply(Time01);
            // torch flicker on top of the cycle-driven base
            for (int i = 0; i < _torches.Count; i++)
            {
                float t = Time.time;
                var Lf = Morion.UiSkin.Look;
                float flick = 1f + Lf.TorchFlickerA * Mathf.Sin(t * 13f + i * 2.1f) + Lf.TorchFlickerB * Mathf.Sin(t * 29f + i * 4.7f);
                _torches[i].intensity = _torchBase[i] * _torchBoost * flick;
            }
        }

        public void Apply(float t01)
        {
            Time01 = Mathf.Repeat(t01, 1f);
            if (_sun == null)
            {
                var sunGo = GameObject.Find("Sun");
                if (sunGo != null) _sun = sunGo.GetComponent<Light>();
            }
            if (_torches.Count == 0)
                foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include))
                    if (l.type == LightType.Point && l.gameObject.name == "TorchLight")
                    {
                        _torches.Add(l);
                        _torchBase.Add(l.intensity);
                    }
            var L = Morion.UiSkin.Look;
            float elev = Mathf.Sin(Time01 * Mathf.PI * 2f);   // -1..1
            LookDirector.Bands(Time01, out float dayFactor, out float duskBand);   // same band math as the grade
            var sunCol = L.SunNoonColor;
            if (_sun != null)
            {
                float elevDeg = elev * L.SunElevationMax;
                _sun.transform.rotation = Quaternion.Euler(elevDeg, L.SunYaw, 0f);
                _sun.intensity = L.SunIntensityNight + dayFactor * L.SunIntensityDayAdd;
                sunCol = Color.Lerp(L.SunNoonColor, L.SunDuskColor, duskBand * L.SunDuskShare);
                if (dayFactor < 0.25f) sunCol = Color.Lerp(L.SunNightColor, sunCol, dayFactor / 0.25f);
                sunCol = MorionTone.Moon(sunCol, dayFactor, L);   // MorionTone: cooler moonlight (off = unchanged)
                _sun.color = sunCol;
            }
            var fogCol = MorionTone.Fog(Color.Lerp(L.FogNightColor, L.FogDayColor, dayFactor), dayFactor, L);   // MorionTone: pastel haze / cool night
            RenderSettings.fogColor = fogCol;
            _torchBoost = L.TorchBoostDay + (1f - dayFactor) * L.TorchBoostNightAdd;
            for (int i = 0; i < _torches.Count; i++) _torches[i].intensity = _torchBase[i] * _torchBoost;
            RenderSettings.ambientIntensity = (L.AmbientNight + dayFactor * L.AmbientDayAdd) * MorionTone.AmbientMul(dayFactor, L);

            // Gradient sky (GOAL 14): colors follow the same sun math; stars fade in at night.
            var sky = RuntimeSky();
            if (sky != null && sky.shader != null && sky.shader.name == "Morion/GradientSky")
            {
                var zen = MorionTone.Zenith(Color.Lerp(L.SkyZenithNight, L.SkyZenithDay, dayFactor), dayFactor, L);
                zen = Color.Lerp(zen, L.SkyZenithDusk, duskBand * L.SkyZenithDuskShare * dayFactor);
                var hor = MorionTone.Horizon(Color.Lerp(L.SkyHorizonNight, L.SkyHorizonDay, dayFactor), fogCol, dayFactor, L);
                hor = Color.Lerp(hor, L.SkyHorizonDusk, duskBand * L.SkyHorizonDuskShare);
                var gnd = Color.Lerp(L.SkyGroundNight, L.SkyGroundDay, dayFactor);
                sky.SetColor("_ZenithColor", zen);
                sky.SetColor("_HorizonColor", hor);
                sky.SetColor("_GroundColor", gnd);
                sky.SetColor("_SunColor", sunCol * (L.SkySunDiscNight + dayFactor * L.SkySunDiscDayAdd));
                sky.SetVector("_SunDirection", _sun != null ? -_sun.transform.forward : Vector3.up);
                sky.SetFloat("_StarFade", Mathf.Clamp01((L.SkyStarsBelowDay - dayFactor) / Mathf.Max(0.01f, L.SkyStarsBelowDay)));
            }
        }

        // The scene's skybox is a material asset; writing the cycle's colours into it in play mode would change
        // the asset file itself (editor) every frame. Work on a runtime copy instead (made once per skybox).
        Material _skyAsset, _skyCopy;
        public Material SkyCopy => _skyCopy;
        Material RuntimeSky()
        {
            var cur = RenderSettings.skybox;
            if (cur == null) return null;
            if (cur == _skyCopy) return _skyCopy;
            if (cur != _skyAsset || _skyCopy == null)
            {
                if (_skyCopy != null) Destroy(_skyCopy);
                _skyAsset = cur;
                _skyCopy = new Material(cur) { name = cur.name + " (runtime)" };
            }
            RenderSettings.skybox = _skyCopy;
            return _skyCopy;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_skyCopy != null)
            {
                if (RenderSettings.skybox == _skyCopy && _skyAsset != null) RenderSettings.skybox = _skyAsset;
                Destroy(_skyCopy);
            }
        }
    }
}
