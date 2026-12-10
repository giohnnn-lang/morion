using UnityEngine;

namespace Morion.Systems
{
    // Weather: Clear/Rain states on a random timer. Rain = particle streaks following the player
    // + looping procedural noise audio. ForceState for tests/captures.
    public class WeatherSystem : MonoBehaviour
    {
        public enum WeatherState { Clear, Rain }

        public static WeatherSystem Instance { get; private set; }
        public WeatherState State { get; private set; } = WeatherState.Clear;
        public ParticleSystem RainParticles { get; private set; }
        public AudioSource RainAudio { get; private set; }

        float _nextChangeIn = 50f;
        Transform _follow;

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
            BuildRain();
            _nextChangeIn = Random.Range(35f, 75f);
            Apply();
        }

        void BuildRain()
        {
            var go = new GameObject("Rain");
            go.transform.SetParent(transform, false);
            RainParticles = go.AddComponent<ParticleSystem>();
            var main = RainParticles.main;
            main.duration = 4f;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.3f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
            main.gravityModifier = 2.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;
            var emission = RainParticles.emission;
            emission.rateOverTime = 240f;
            var shape = RainParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(16f, 1f, 16f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 2.0f;
            renderer.velocityScale = 0.045f;
            var rainMat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            rainMat.SetColor("_BaseColor", new Color(0.65f, 0.78f, 1f, 0.45f));
            renderer.material = rainMat;
            var color = RainParticles.colorOverLifetime;
            color.enabled = true;
            var grad = new ParticleSystem.MinMaxGradient(new Color(0.65f, 0.78f, 1f, 0.5f));
            color.color = grad;

            RainAudio = go.AddComponent<AudioSource>();
            RainAudio.clip = MakeRainClip();
            RainAudio.loop = true;
            RainAudio.volume = 0.13f;
            RainAudio.playOnAwake = false;
            RainAudio.spatialBlend = 0f;
        }

        static AudioClip MakeRainClip()
        {
            const int rate = 22050;
            const float dur = 2f;
            int n = Mathf.RoundToInt(dur * rate);
            var data = new float[n];
            float last = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float white = Random.value * 2f - 1f;
                last = last * 0.72f + white * 0.28f; // pinkish lowpass
                float fade = Mathf.Min(1f, Mathf.Min(t, dur - t) * 6f); // seamless-ish loop ends
                data[i] = last * 0.55f * fade;
            }
            var clip = AudioClip.Create("rain_loop", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void Update()
        {
            if (_follow != null) RainParticles?.transform.SetPositionAndRotation(
                _follow.position + new Vector3(0f, 13f, 0f), Quaternion.identity);
            _nextChangeIn -= Time.deltaTime;
            if (_nextChangeIn <= 0f)
            {
                ForceState(State == WeatherState.Clear && Random.value < 0.4f ? WeatherState.Rain : WeatherState.Clear);
                _nextChangeIn = Random.Range(40f, 90f);
            }
        }

        public void ForceState(WeatherState next)
        {
            State = next;
            Apply();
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
            }
            else
            {
                RainParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                RainAudio?.Stop();
            }
        }
    }
}
