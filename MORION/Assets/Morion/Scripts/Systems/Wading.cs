using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Morion.Combat;
using Morion.Data;

namespace Morion.Systems
{
    // Pond water reacts to whoever walks in it. Each of the heroine's footfalls in the water (HeroineMotion asks
    // TakeStep) throws up a little crown of droplets, leaves a ripple ring on the surface and plays a soft splash
    // instead of the dusty step; monsters ripple once per WadeStride of travel; anyone standing still in the
    // water sends out a slow ring now and then. Rings are drawn flat on the water with the additive spark
    // material. Tunables: LookProfile.Wade*, SfxProfile.Wade.
    public partial class Wading : MonoBehaviour
    {
        public static Wading Instance { get; private set; }

        class Ring { public Vector3 At; public float T, Scale; }
        class Walker { public Combatant C; public Vector3 Last; public float Travel, Idle, SinceStep = 99f; public bool In; }

        readonly List<Ring> _rings = new();
        readonly List<Walker> _walkers = new();
        Mesh _ring;
        Material _ringMat;
        float _rescan;

        // read-outs for the self-test
        public int Steps { get; private set; }
        public int RingsMade { get; private set; }
        public int ActiveRings => _rings.Count;
        public int LastDroplets { get; private set; }
        public int StrikeSplashes { get; private set; }
        public bool HeroInWater { get; private set; }
        public float RingRadius(int i) => i >= 0 && i < _rings.Count ? RadiusAt(_rings[i].T) * _rings[i].Scale : 0f;

        static LookProfile Look => Morion.UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("Wading").AddComponent<Wading>();
            else Instance.ClearForScene();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _ring = RingMesh(40, Mathf.Clamp(Look.WadeRingWidth, 0.02f, 0.6f));
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_ring != null) Destroy(_ring);
            if (_ringMat != null) Destroy(_ringMat);
        }

        void ClearForScene() { _rings.Clear(); _walkers.Clear(); _rescan = 0f; }

        // True when (x, z) is on pond water at least WadeInset inside its shore.
        public static bool InWater(Vector3 p)
        {
            var L = Look;
            return L.WadeEnabled && WaterPonds.Covers(p.x, p.z, -Mathf.Max(0f, L.WadeInset));
        }

        // Called for each of the heroine's footfalls. Returns true when the foot landed in water (the splash,
        // ring and sound were made here, so the caller skips its dust and normal step sound).
        public static bool TakeStep(Vector3 foot, float speed, float groundY)
        {
            if (!InWater(foot)) return false;
            var w = Instance;
            if (w == null) return false;
            var L = Look;
            bool run = speed >= Mathf.Max(0.1f, Sfx.Profile.StepRunSpeed);
            w.Steps++;
            w.Splash(new Vector3(foot.x, groundY, foot.z), run ? L.WadeRunDroplets : L.WadeDroplets, 1f);
            Sfx.PlayWade(run ? 1f : 0.8f, Random.Range(0.92f, 1.1f) * (run ? 1.05f : 1f));
            foreach (var k in w._walkers) if (k.C != null && k.C.IsPlayer) { k.SinceStep = 0f; k.Travel = 0f; k.Idle = 0f; }
            return true;
        }

        // A swing's blade point over pond water: droplets and a ring there. `swing` 2 = finisher, -1 = skill burst.
        // `groundY` = the swinger's feet. Returns the droplets thrown (0 = not over water / off).
        public static int StrikeSplash(Vector3 point, int swing, float groundY)
        {
            var L = Look;
            var w = Instance;
            if (w == null || !L.WadeStrikeEnabled || !InWater(point)) return 0;
            StrikeSize(L, swing, out int drops, out float scale);
            w.Splash(new Vector3(point.x, groundY, point.z), drops, scale);
            w.StrikeSplashes++;
            Sfx.PlayWade(Mathf.Min(1f, 0.7f + 0.2f * scale), Random.Range(0.85f, 0.95f));
            return Mathf.Max(0, drops);
        }

        public static void StrikeSize(LookProfile L, int swing, out int droplets, out float scale)
        {
            droplets = swing < 0 ? L.WadeStrikeSkillDroplets : swing == 2 ? L.WadeStrikeFinisherDroplets : L.WadeStrikeDroplets;
            scale = swing < 0 ? L.WadeStrikeSkillScale : swing == 2 ? L.WadeStrikeFinisherScale : L.WadeStrikeScale;
        }

        // Height to draw on: the water surface of the pond under p (its disc sits at the ground height of its
        // centre plus WaterLift), else the given ground height plus WaterLift.
        public static float SurfaceY(Vector3 p, float groundY)
        {
            var L = Look;
            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : L;
            float lift = D.WaterLift + 0.012f;
            if (D.Ponds != null)
                foreach (var s in D.Ponds)
                {
                    if (s == null) continue;
                    float dx = p.x - s.Center.x, dz = p.z - s.Center.y;
                    if (Mathf.Sqrt(dx * dx + dz * dz) > WaterPonds.ShoreRadius(s, Mathf.Atan2(dz, dx))) continue;
                    if (WaterPonds.GroundHeight(s.Center.x, s.Center.y, out float gy)) return gy + lift;
                    break;
                }
            return groundY + lift;
        }

        public void Splash(Vector3 ground, int droplets, float scale)
        {
            var L = Look;
            float surface = SurfaceY(ground, ground.y);
            AddRing(new Vector3(ground.x, surface, ground.z), scale);
            LastDroplets = 0;
            var hf = HitFeedback.Instance;
            var ps = hf != null ? hf.Sparks : null;
            if (ps == null || droplets <= 0) return;
            if (!ps.isPlaying) ps.Play();
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < droplets; i++)
            {
                // a little crown: thrown out round the foot and up, falling back under the spark gravity
                float a = (i / (float)droplets + Random.Range(-0.06f, 0.06f)) * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                ep.position = new Vector3(ground.x, surface + 0.03f, ground.z) + d * 0.1f * scale;
                ep.velocity = d * L.WadeDropletSpread * Random.Range(0.55f, 1.15f) * scale + Vector3.up * L.WadeDropletUp * Random.Range(0.65f, 1.1f) * Mathf.Sqrt(scale);
                ep.startLifetime = L.WadeDropletLife * Random.Range(0.75f, 1.2f);
                ep.startSize = L.WadeDropletSize * Random.Range(0.7f, 1.3f) * scale;
                ep.startColor = L.WadeDropletColor;
                ps.Emit(ep, 1);
                LastDroplets++;
            }
        }

        public void AddRing(Vector3 surfacePoint, float scale)
        {
            var L = Look;
            while (_rings.Count >= Mathf.Max(1, L.WadeMaxRings)) _rings.RemoveAt(0);
            _rings.Add(new Ring { At = surfacePoint, T = 0f, Scale = Mathf.Max(0.1f, scale) });
            RingsMade++;
        }

        float RadiusAt(float t)
        {
            var L = Look;
            float u = Mathf.Clamp01(t / Mathf.Max(0.05f, L.WadeRingSeconds));
            return Mathf.Lerp(L.WadeRingStart, L.WadeRingEnd, 1f - (1f - u) * (1f - u));
        }

        // flat ring at radius 1 with soft edges (vertex alpha 0 at both edges), facing up; scaled per draw
        static Mesh RingMesh(int seg, float half)
        {
            var v = new List<Vector3>(); var col = new List<Color>(); var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v.Add(d * (1f - half)); v.Add(d); v.Add(d * (1f + half));
                col.Add(new Color(1f, 1f, 1f, 0f)); col.Add(Color.white); col.Add(new Color(1f, 1f, 1f, 0f));
            }
            for (int i = 0; i < seg; i++)
            {
                int a0 = i * 3, b0 = (i + 1) * 3;
                for (int k = 0; k < 2; k++)
                {
                    t.Add(a0 + k); t.Add(b0 + k); t.Add(a0 + k + 1);
                    t.Add(a0 + k + 1); t.Add(b0 + k); t.Add(b0 + k + 1);
                }
            }
            var m = new Mesh { name = "WadeRing" };
            m.SetVertices(v); m.SetColors(col); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        Material RingMat()
        {
            if (_ringMat != null) return _ringMat;
            var hf = HitFeedback.Instance;
            var src = hf != null && hf.Data != null ? hf.Data.SparkMaterial : null;
            if (src == null) return null;
            _ringMat = new Material(src) { name = "WadeRing" };
            return _ringMat;
        }

        void Rescan()
        {
            foreach (var c in FindObjectsByType<Combatant>(FindObjectsSortMode.None))
            {
                bool known = false;
                foreach (var k in _walkers) if (k.C == c) { known = true; break; }
                if (!known) _walkers.Add(new Walker { C = c, Last = c.transform.position });
            }
            _walkers.RemoveAll(k => k.C == null);
        }

        void Update()
        {
            var L = Look;
            float dt = Time.deltaTime;
            _rescan -= Time.unscaledDeltaTime;
            if (_rescan <= 0f) { _rescan = 1f; Rescan(); }

            HeroInWater = false;
            if (L.WadeEnabled && L.WaterEnabled && L.Ponds != null && L.Ponds.Count > 0)
                foreach (var k in _walkers) Track(k, L, dt);
            StepDrip(L, dt);

            Age(Time.unscaledDeltaTime);
            Draw(L);
        }

        void Track(Walker k, LookProfile L, float dt)
        {
            if (k.C == null) return;
            var tr = k.C.transform;
            Vector3 p = tr.position;
            Vector3 move = p - k.Last; move.y = 0f;
            k.Last = p;
            var ai = k.C.IsPlayer ? null : k.C.GetComponent<MonsterAI>();
            bool hidden = k.C.IsDead || (ai != null && ai.Vanished);
            bool inside = !hidden && InWater(p);
            if (k.C.IsPlayer) { HeroInWater = inside; _hero = tr; }
            if (!inside) { k.In = false; k.Travel = 0f; k.Idle = 0f; return; }
            float scale = k.C.IsPlayer ? 1f : Mathf.Max(0.1f, L.WadeMonsterScale);
            float step = move.magnitude;
            if (step > 2f) step = 0f;   // a teleport or respawn is not a wade
            k.SinceStep += dt;
            if (!k.In) { k.In = true; Splash(p, Mathf.Max(3, L.WadeDroplets / 2), scale); k.Travel = 0f; k.Idle = 0f; return; }

            bool moving = dt > 1e-5f && step / dt > 0.4f;
            // her own footfalls make her splashes; only fall back to travel when they stop coming
            bool feetTracked = k.C.IsPlayer && k.SinceStep < 0.6f;
            if (moving)
            {
                k.Idle = 0f;
                if (feetTracked) return;
                k.Travel += step;
                if (k.Travel >= Mathf.Max(0.2f, L.WadeStride))
                {
                    k.Travel = 0f;
                    Splash(p, Mathf.Max(2, Mathf.RoundToInt(L.WadeDroplets * 0.5f)), scale);
                    if (k.C.IsPlayer) Sfx.PlayWade(0.7f, Random.Range(0.92f, 1.08f));
                }
            }
            else
            {
                k.Idle += dt;
                if (k.Idle >= Mathf.Max(0.3f, L.WadeIdleRingEvery))
                {
                    k.Idle = 0f;
                    AddRing(new Vector3(p.x, SurfaceY(p, p.y), p.z), scale * 0.85f);
                }
            }
        }

        partial void StepDrip(LookProfile L, float dt);

        void Age(float dt)
        {
            var L = Look;
            for (int i = _rings.Count - 1; i >= 0; i--)
            {
                _rings[i].T += dt;
                if (_rings[i].T >= L.WadeRingSeconds) _rings.RemoveAt(i);
            }
        }

        void Draw(LookProfile L)
        {
            if (_rings.Count == 0 || _ring == null) return;
            var mat = RingMat();
            if (mat == null) return;
            foreach (var r in _rings)
            {
                var mpb = new MaterialPropertyBlock();
                float u = r.T / Mathf.Max(0.05f, L.WadeRingSeconds);
                var c = L.WadeRingColor;
                c.a = L.WadeRingAlpha * Mathf.Clamp01(r.T / 0.05f) * (1f - u) * (1f - u);
                mpb.SetColor("_BaseColor", c);
                float rad = RadiusAt(r.T) * r.Scale;
                var rp = new RenderParams(mat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, matProps = mpb };
                Graphics.RenderMesh(rp, _ring, 0, Matrix4x4.TRS(r.At, Quaternion.identity, new Vector3(rad, 1f, rad)));
            }
        }

        internal void AgeForTest(float dt) => Age(dt);
        internal void ClearForTest() { _rings.Clear(); }
    }
}
