using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    // Chimney smoke. Every village house (objects named LookProfile.SmokeHostPrefix) gets a small particle emitter
    // on its chimney top: soft puffs rise, grow, drift with the breeze, wobble a little and fade. The chimney top
    // is a point in the house mesh's own space (SmokeChimneyLocal), so it follows the house however it is placed,
    // turned or scaled. Drawn with the Morion/Smoke shader (alpha-blended soft puffs lit by the sun's colour).
    // Rain thins the smoke a little.
    public class ChimneySmoke : MonoBehaviour
    {
        public static ChimneySmoke Instance { get; private set; }

        readonly List<ParticleSystem> _emitters = new();
        readonly List<Transform> _hosts = new();
        Material _mat;
        float _rescanAt;

        public int Emitters => _emitters.Count;
        public bool HasMaterial => _mat != null;
        public Vector3 EmitterPosition(int i) => i >= 0 && i < _emitters.Count && _emitters[i] != null ? _emitters[i].transform.position : Vector3.zero;
        public Transform HostOf(int i) => i >= 0 && i < _hosts.Count ? _hosts[i] : null;
        public int AliveParticles(int i) => i >= 0 && i < _emitters.Count && _emitters[i] != null ? _emitters[i].particleCount : 0;
        public float RateOf(int i) => i >= 0 && i < _emitters.Count && _emitters[i] != null ? _emitters[i].emission.rateOverTime.constant : 0f;

        static LookProfile Look => Morion.UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("ChimneySmoke").AddComponent<ChimneySmoke>();
            else Instance.Rebuild();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            var asset = Resources.Load<Material>("MorionFeel/Smoke");
            if (asset != null) _mat = new Material(asset);
            else { var sh = Shader.Find("Morion/Smoke"); if (sh != null) _mat = new Material(sh); }
            Rebuild();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_mat != null) Destroy(_mat);
        }

        // Chimney top in world space for a house: the mesh-space point through the house mesh's own transform.
        public static bool ChimneyTop(Transform host, Vector3 local, out Vector3 world)
        {
            world = Vector3.zero;
            if (host == null) return false;
            MeshFilter best = null; float bestSize = -1f;
            foreach (var f in host.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null) continue;
                float size = f.sharedMesh.bounds.size.sqrMagnitude;
                if (size > bestSize) { bestSize = size; best = f; }
            }
            if (best == null) return false;
            world = best.transform.TransformPoint(local);
            return true;
        }

        public void Rebuild()
        {
            foreach (var e in _emitters) if (e != null) Destroy(e.gameObject);
            _emitters.Clear(); _hosts.Clear();
            var L = Look;
            if (!L.SmokeEnabled || _mat == null || string.IsNullOrEmpty(L.SmokeHostPrefix)) return;
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith(L.SmokeHostPrefix) || !t.gameObject.activeInHierarchy) continue;
                if (t.parent != null && t.parent.name.StartsWith(L.SmokeHostPrefix)) continue;   // one per house
                if (!ChimneyTop(t, L.SmokeChimneyLocal, out var top)) continue;
                _emitters.Add(MakeEmitter(t, top));
                _hosts.Add(t);
            }
            _rescanAt = Time.unscaledTime + 2f;
        }

        ParticleSystem MakeEmitter(Transform host, Vector3 top)
        {
            var L = Look;
            var go = new GameObject("Smoke_" + host.name);
            go.transform.SetParent(transform, false);
            go.transform.position = top;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(L.SmokeLife.x, L.SmokeLife.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(L.SmokeRise.x, L.SmokeRise.y);
            main.startSize = new ParticleSystem.MinMaxCurve(L.SmokeSize.x, L.SmokeSize.y);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = L.SmokeColor;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 48;
            main.gravityModifier = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 8f;
            shape.radius = 0.08f;
            shape.rotation = new Vector3(-90f, 0f, 0f);   // cone points up

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(L.SmokeWind.x);
            vel.y = new ParticleSystem.MinMaxCurve(0f);
            vel.z = new ParticleSystem.MinMaxCurve(L.SmokeWind.y);

            var noise = ps.noise;
            noise.enabled = L.SmokeWobble > 0f;
            noise.strength = L.SmokeWobble;
            noise.frequency = 0.45f;
            noise.scrollSpeed = 0.2f;
            noise.quality = ParticleSystemNoiseQuality.Low;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, Mathf.Max(1f, L.SmokeGrow))));

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(L.SmokeAlpha, 0.15f), new GradientAlphaKey(L.SmokeAlpha * 0.6f, 0.55f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var em = ps.emission;
            em.rateOverTime = L.SmokeRate;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortMode = ParticleSystemSortMode.Distance;
            r.material = _mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            ps.Play();
            return ps;
        }

        void Update()
        {
            var L = Look;
            if (_mat != null)
            {
                _mat.SetFloat("_Softness", L.SmokeSoftness);
                _mat.SetFloat("_Lumps", L.SmokeLumps);
                _mat.SetFloat("_SunLit", L.SmokeSunLit);
            }
            // a house may load after us; look again for a little while if none were found
            if (_emitters.Count == 0 && L.SmokeEnabled && Time.unscaledTime >= _rescanAt && Time.unscaledTime < 30f) Rebuild();
            float wet = WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f;
            float rate = L.SmokeEnabled ? L.SmokeRate * Mathf.Lerp(1f, L.SmokeRainScale, wet) : 0f;
            for (int i = 0; i < _emitters.Count; i++)
            {
                var e = _emitters[i];
                if (e == null) continue;
                var em = e.emission;
                if (!Mathf.Approximately(em.rateOverTime.constant, rate)) em.rateOverTime = rate;
                // shared wind: the plume leans further in a gust
                var vel = e.velocityOverLifetime;
                float ws = WindDirector.Current;
                vel.x = new ParticleSystem.MinMaxCurve(L.SmokeWind.x * ws);
                vel.z = new ParticleSystem.MinMaxCurve(L.SmokeWind.y * ws);
                // keep the emitter on its chimney if the house moved
                if (i < _hosts.Count && _hosts[i] != null && ChimneyTop(_hosts[i], L.SmokeChimneyLocal, out var top) && (top - e.transform.position).sqrMagnitude > 0.0001f)
                    e.transform.position = top;
            }
        }
    }
}
