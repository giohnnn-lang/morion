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
                float flick = 1f + 0.16f * Mathf.Sin(t * 13f + i * 2.1f) + 0.11f * Mathf.Sin(t * 29f + i * 4.7f);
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
            float ang = Time01 * Mathf.PI * 2f;
            float elev = Mathf.Sin(ang); // -1..1 (0 sunrise, 1 noon-ish peak at .25 handled below via sin curve)
            float dayFactor = Mathf.Clamp01(elev * 1.7f + 0.12f);
            float duskBand = 1f - Mathf.Clamp01(Mathf.Abs(elev) * 3.2f); // strongest near horizon
            var sunCol = new Color(1f, 0.95f, 0.82f);
            if (_sun != null)
            {
                float elevDeg = elev * 62f;
                _sun.transform.rotation = Quaternion.Euler(elevDeg, -30f, 0f);
                _sun.intensity = 0.10f + dayFactor * 1.08f;
                var dusk = new Color(1f, 0.58f, 0.30f);
                var noon = new Color(1f, 0.95f, 0.82f);
                sunCol = Color.Lerp(noon, dusk, duskBand * 0.75f);
                if (dayFactor < 0.25f) sunCol = Color.Lerp(new Color(0.45f, 0.55f, 0.85f), sunCol, dayFactor / 0.25f);
                _sun.color = sunCol;
            }
            RenderSettings.fogColor = Color.Lerp(new Color(0.06f, 0.09f, 0.16f), new Color(0.74f, 0.85f, 0.93f), dayFactor);
            _torchBoost = 0.55f + (1f - dayFactor) * 1.15f;
            for (int i = 0; i < _torches.Count; i++) _torches[i].intensity = _torchBase[i] * _torchBoost;
            RenderSettings.ambientIntensity = 0.35f + dayFactor * 0.65f;

            // Gradient sky (GOAL 14): colors follow the same sun math; stars fade in at night.
            var sky = RenderSettings.skybox;
            if (sky != null && sky.shader != null && sky.shader.name == "Morion/GradientSky")
            {
                var zen = Color.Lerp(new Color(0.015f, 0.03f, 0.09f), new Color(0.22f, 0.48f, 0.88f), dayFactor);
                zen = Color.Lerp(zen, new Color(0.35f, 0.30f, 0.55f), duskBand * 0.35f * dayFactor);
                var hor = Color.Lerp(new Color(0.05f, 0.08f, 0.16f), new Color(0.74f, 0.85f, 0.95f), dayFactor);
                hor = Color.Lerp(hor, new Color(1f, 0.55f, 0.25f), duskBand * 0.75f);
                var gnd = Color.Lerp(new Color(0.05f, 0.07f, 0.10f), new Color(0.45f, 0.55f, 0.40f), dayFactor);
                sky.SetColor("_ZenithColor", zen);
                sky.SetColor("_HorizonColor", hor);
                sky.SetColor("_GroundColor", gnd);
                sky.SetColor("_SunColor", sunCol * (0.25f + dayFactor * 0.95f));
                sky.SetVector("_SunDirection", _sun != null ? -_sun.transform.forward : Vector3.up);
                sky.SetFloat("_StarFade", Mathf.Clamp01((0.35f - dayFactor) / 0.35f));
            }
        }

        void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
