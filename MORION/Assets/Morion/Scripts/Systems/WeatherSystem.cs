using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Weather: Clear/Rain states on a random timer. Rain = particle streaks following the player plus a looping
    // procedural rain sound. A change from the timer builds up or dies away over RainFadeIn / RainFadeOut (the
    // streaks already in the air keep falling), and Wet (0..1) also greys the grade (LookDirector.Weather).
    // ForceState switches at once, for tests/captures. Tunables: LookProfile (Weather*, Rain*).
    public class WeatherSystem : MonoBehaviour
    {
        public enum WeatherState { Clear, Rain }

        public static WeatherSystem Instance { get; private set; }
        public WeatherState State { get; private set; } = WeatherState.Clear;
        public ParticleSystem RainParticles { get; private set; }
        public AudioSource RainAudio { get; private set; }
        // 0 = dry .. 1 = full rain (follows State over the fade times)
        public float Wet { get; private set; }

        float _nextChangeIn = 50f;
        Transform _follow;
        // Off in self-test / capture / benchmark runs (their command-line flags), so a random shower never
        // shifts a measured grade or a capture; ForceState still works there.
        public bool AutoChange { get; set; } = true;

        static LookProfile Look => Morion.UiSkin.Look;

        public static WeatherSystem Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("WeatherSystem");
            return go.AddComponent<WeatherSystem>();
        }

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            var player = GameObject.Find("Player");
            if (player != null) _follow = player.transform;
            foreach (var a in System.Environment.GetCommandLineArgs())
                if (a == "-morionSelfTest" || a == "-morionShots" || a == "-morionPlaytest" || a == "-morionBench") AutoChange = false;
            if (RainParticles == null) BuildRain();
            var L = Look;
            _nextChangeIn = Random.Range(L.WeatherFirstChange.x, L.WeatherFirstChange.y);
            Apply();
        }

        void BuildRain()
        {
            var L = Look;
            var go = new GameObject("Rain");
            go.transform.SetParent(transform, false);
            RainParticles = go.AddComponent<ParticleSystem>();
            RainParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = RainParticles.main;
            main.duration = 4f;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.3f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
            main.gravityModifier = 2.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(100, Mathf.CeilToInt(L.RainRate * 1.4f) + 60);
            var emission = RainParticles.emission;
            emission.rateOverTime = L.RainRate;
            var shape = RainParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(L.RainArea, 1f, L.RainArea);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 2.0f;
            renderer.velocityScale = 0.045f;
            var rainMat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            rainMat.SetColor("_BaseColor", L.RainColor);
            renderer.material = rainMat;
            var color = RainParticles.colorOverLifetime;
            color.enabled = true;
            var c = L.RainColor; c.a = Mathf.Min(1f, c.a * 1.1f);
            color.color = new ParticleSystem.MinMaxGradient(c);

            RainAudio = go.AddComponent<AudioSource>();
            RainAudio.clip = MakeRainClip();
            RainAudio.loop = true;
            RainAudio.volume = L.RainVolume;
            RainAudio.playOnAwake = false;
            RainAudio.spatialBlend = 0f;
        }

        // Six seconds of soft rain: pink-ish hiss with a slow swell and sparse tiny drips. The last second is
        // folded over the first with an equal-power blend, so the loop has no seam and no level dip.
        public static AudioClip MakeRainClip()
        {
            const int rate = 22050;
            const float dur = 6f, fold = 1f;
            int n = Mathf.RoundToInt(dur * rate), f = Mathf.RoundToInt(fold * rate);
            var raw = new float[n + f];
            float last = 0f, body = 0f;
            var rng = new System.Random(4242);
            float dripT = 1f, dripHz = 3000f, dripAmp = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float t = i / (float)rate;
                float white = (float)rng.NextDouble() * 2f - 1f;
                last = last * 0.72f + white * 0.28f;          // hiss
                body = body * 0.985f + white * 0.015f;        // low patter
                float swell = 0.85f + 0.15f * Mathf.Sin(t * 0.9f) * Mathf.Sin(t * 0.37f + 1f);
                if (rng.NextDouble() < 7.0 / rate) { dripT = 0f; dripHz = 2200f + (float)rng.NextDouble() * 2600f; dripAmp = 0.06f + (float)rng.NextDouble() * 0.08f; }
                float drip = dripT < 0.05f ? Mathf.Sin(2f * Mathf.PI * dripHz * dripT) * Mathf.Exp(-dripT / 0.008f) * dripAmp : 0f;
                dripT += 1f / rate;
                raw[i] = (last * 0.5f + body * 2.2f) * swell + drip;
            }
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                if (i < f)
                {
                    float k = i / (float)f;
                    data[i] = raw[i] * Mathf.Sqrt(k) + raw[n + i] * Mathf.Sqrt(1f - k);
                }
                else data[i] = raw[i];
            }
            float peak = 0f;
            foreach (var v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
            float gain = peak > 1e-4f ? 0.6f / peak : 1f;
            for (int i = 0; i < n; i++) data[i] *= gain;
            var clip = AudioClip.Create("rain_loop", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void Update()
        {
            if (_follow != null && RainParticles != null)
                RainParticles.transform.SetPositionAndRotation(_follow.position + new Vector3(0f, Look.RainHeight, 0f), Quaternion.identity);
            if (AutoChange) _nextChangeIn -= Time.deltaTime;
            if (AutoChange && _nextChangeIn <= 0f)
            {
                var L = Look;
                ChangeTo(State == WeatherState.Clear && Random.value < L.WeatherRainChance ? WeatherState.Rain : WeatherState.Clear);
                _nextChangeIn = Random.Range(L.WeatherChangeEvery.x, L.WeatherChangeEvery.y);
            }
            Step(Time.deltaTime);
        }

        // Gradual change (the timer's): rain builds up / dies away over the fade time.
        public void ChangeTo(WeatherState next)
        {
            State = next;
            if (RainParticles == null) BuildRain();
            if (next == WeatherState.Rain)
            {
                if (!RainParticles.isPlaying) RainParticles.Play();
                if (RainAudio != null && !RainAudio.isPlaying) RainAudio.Play();
            }
            Level();
        }

        // Instant change (tests / captures): the old behaviour, streaks cleared at once.
        public void ForceState(WeatherState next)
        {
            State = next;
            Wet = next == WeatherState.Rain ? 1f : 0f;
            Apply();
        }

        internal void Step(float dt)
        {
            var L = Look;
            float target = State == WeatherState.Rain ? 1f : 0f;
            float time = State == WeatherState.Rain ? L.RainFadeIn : L.RainFadeOut;
            Wet = Mathf.MoveTowards(Wet, target, dt / Mathf.Max(0.05f, time));
            Level();
        }

        // Emission and volume follow Wet; once dry, emission and sound stop (streaks in the air finish falling).
        void Level()
        {
            if (RainParticles == null) return;
            var L = Look;
            var emission = RainParticles.emission;
            // a little rain from the first frame of a shower, so it starts right away
            emission.rateOverTime = State == WeatherState.Rain ? L.RainRate * Mathf.Max(Wet, 0.05f) : L.RainRate * Wet;
            if (RainAudio != null) RainAudio.volume = L.RainVolume * Wet;
            if (State == WeatherState.Clear && Wet <= 0f)
            {
                if (RainParticles.isEmitting) RainParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                if (RainAudio != null && RainAudio.isPlaying) RainAudio.Stop();
            }
        }

        void Apply()
        {
            if (RainParticles == null)
            {
                if (_follow == null) { var p = GameObject.Find("Player"); if (p != null) _follow = p.transform; }
                BuildRain();
            }
            if (State == WeatherState.Rain)
            {
                if (!RainParticles.isPlaying) RainParticles.Play();
                if (RainAudio != null && !RainAudio.isPlaying) RainAudio.Play();
                Level();
            }
            else
            {
                RainParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                RainAudio?.Stop();
                Level();
            }
        }
    }
}
