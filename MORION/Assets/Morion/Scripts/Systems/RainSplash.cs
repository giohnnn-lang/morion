using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Systems
{
    // While it rains, drops bounce off the ground around the heroine (two or three tiny droplets each) and
    // dimple every pond in view with small rings (drawn by Wading). Both scale with WeatherSystem.Wet, so they
    // build up and die away with the shower. Tunables: LookProfile.RainSplash*.
    public partial class RainSplash : MonoBehaviour
    {
        public static RainSplash Instance { get; private set; }

        Transform _player;
        float _scan, _groundDebt;
        float[] _pondDebt = new float[0];

        // read-outs for the self-test
        public int GroundSplashes { get; private set; }
        public int PondDimples { get; private set; }
        public int SkippedOnWater { get; private set; }

        static LookProfile Look => Morion.UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("RainSplash").AddComponent<RainSplash>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            _scan -= Time.unscaledDeltaTime;
            if (_player == null && _scan <= 0f)
            {
                _scan = 1f;
                foreach (var c in FindObjectsByType<Combatant>(FindObjectsSortMode.None)) if (c.IsPlayer) { _player = c.transform; break; }
            }
            var w = WeatherSystem.Instance;
            if (_player == null || w == null || w.Wet <= 0.01f) return;
            Step(Time.deltaTime, w.Wet, _player.position);
            StepBodies(Time.deltaTime, w.Wet, _player.position);   // RainSplash.Bodies: drops bursting on heads and backs
        }

        public void Step(float dt, float wet, Vector3 center)
        {
            var L = Look;
            if (!L.RainSplashEnabled || wet <= 0f || dt <= 0f) return;

            // ground: Poisson-ish by carrying the fractional count over
            _groundDebt += L.RainSplashRate * wet * dt;
            int n = Mathf.Min(64, Mathf.FloorToInt(_groundDebt));
            _groundDebt -= n;
            for (int i = 0; i < n; i++)
            {
                var r = Random.insideUnitCircle * L.RainSplashRadius;
                var p = new Vector3(center.x + r.x, center.y, center.z + r.y);
                if (WaterPonds.Covers(p.x, p.z, 0f)) { SkippedOnWater++; continue; }   // the ponds get rings instead
                Splash(p, L);
            }

            // ponds: dimples spread over each pond's area
            var wd = Wading.Instance;
            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : L;
            if (wd == null || D.Ponds == null || !D.WaterEnabled) return;
            if (_pondDebt.Length != D.Ponds.Count) _pondDebt = new float[D.Ponds.Count];
            for (int k = 0; k < D.Ponds.Count; k++)
            {
                var s = D.Ponds[k];
                if (s == null) continue;
                float dx = s.Center.x - center.x, dz = s.Center.y - center.z;
                if (dx * dx + dz * dz > (L.RainPondRange + s.Radius) * (L.RainPondRange + s.Radius)) continue;
                _pondDebt[k] += L.RainPondRingRate * Mathf.PI * s.Radius * s.Radius * wet * dt;
                int m = Mathf.Min(16, Mathf.FloorToInt(_pondDebt[k]));
                _pondDebt[k] -= m;
                for (int j = 0; j < m; j++)
                {
                    float a = Random.value * Mathf.PI * 2f;
                    float rr = Mathf.Sqrt(Random.value) * WaterPonds.ShoreRadius(s, a) * 0.9f;
                    var q = new Vector3(s.Center.x + Mathf.Cos(a) * rr, center.y, s.Center.y + Mathf.Sin(a) * rr);
                    wd.AddRing(new Vector3(q.x, Wading.SurfaceY(q, center.y), q.z), L.RainPondRingScale * Random.Range(0.8f, 1.2f));
                    PondDimples++;
                }
            }
        }

        void Splash(Vector3 p, LookProfile L)
        {
            GroundSplashes++;
            var hf = HitFeedback.Instance;
            var ps = hf != null ? hf.Sparks : null;
            if (ps == null) return;
            if (!ps.isPlaying) ps.Play();
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            int count = Random.Range(Mathf.Max(1, L.RainSplashDroplets.x), Mathf.Max(L.RainSplashDroplets.x, L.RainSplashDroplets.y) + 1);
            for (int i = 0; i < count; i++)
            {
                var d = Random.insideUnitCircle.normalized;
                ep.position = p + Vector3.up * 0.03f;
                ep.velocity = new Vector3(d.x * 0.35f, 1f, d.y * 0.35f) * L.RainSplashBounce * Random.Range(0.7f, 1.2f);
                ep.startLifetime = L.RainSplashLife * Random.Range(0.8f, 1.2f);
                ep.startSize = L.RainSplashSize * Random.Range(0.8f, 1.25f);
                ep.startColor = L.RainSplashColor;
                ps.Emit(ep, 1);
            }
        }

        partial void StepBodies(float dt, float wet, Vector3 center);

        internal void ResetCountsForTest() { GroundSplashes = 0; PondDimples = 0; SkippedOnWater = 0; _groundDebt = 0f; for (int i = 0; i < _pondDebt.Length; i++) _pondDebt[i] = 0f; }
    }
}
