using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // FX_CHARGEPEBBLES: while she winds up a charged slash (PlayerController.ChargeSlash), small stones around her
    // feet tremble on the ground and then lift into the air, a little higher as the charge fills, bobbing and slowly
    // turning; once it is full they rise a touch more and circle her. Let the slash go and they are flung outward
    // and bounce away across the ground; break the wind-up (let go early, a dodge) and they simply drop back down.
    // Either way they settle, sink and are gone after a moment. The stones use the same faceted rock shapes as the
    // ground debris; no shadows, no colliders, nothing on the water. Pure look. Numbers: LookProfile.ChargePebble*.
    public class ChargePebbles : MonoBehaviour
    {
        public static ChargePebbles Instance { get; private set; }

        class Pebble
        {
            public Transform T; public MeshRenderer R; public MeshFilter F;
            public Vector3 Home, Pos, Vel, SpinAxis;
            public Quaternion Rot;
            public float Ground, Size, Phase, Spin, Age, Life, Angle, Radius;
            public int State;   // 0 off, 1 lifting with the charge, 2 flung, 3 dropping
        }

        // read-outs for the self-test
        public int Lifts { get; private set; }     // wind-ups that raised stones
        public int Flings { get; private set; }    // released slashes that flung them
        public int Drops { get; private set; }     // broken wind-ups that dropped them
        public int Live { get; private set; }
        public int Lifting { get; private set; }
        public float LiftNow { get; private set; } // mean height of the lifted stones above their ground (m)

        // self-tests: drive it without the controller
        [System.NonSerialized] internal bool OverrideForTest;
        [System.NonSerialized] internal bool TestCharging, TestReady;
        [System.NonSerialized] internal float TestLevel;
        [System.NonSerialized] internal int TestReleases;
        [System.NonSerialized] internal Vector3 TestCenter;

        readonly List<Pebble> _all = new();
        readonly List<Mesh> _shapes = new();
        Material _mat;
        MaterialPropertyBlock _mpb;
        PlayerController _pc;
        float _findAt;
        bool _wasCharging;
        int _lastReleases;
        float _t;

        static LookProfile Look => UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("ChargePebbles").AddComponent<ChargePebbles>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // ---- pure rules ----
        // How high a lifted stone floats (m) at charge `level`: up to `maxLift` with the charge, `readyLift` more once
        // full, plus a bob of `bob` m at `hz` (scaled by the level) at time t with its own phase; never below 0.
        public static float PebbleLift(float level, bool ready, float t, float phase, float maxLift, float readyLift, float bob, float hz)
        {
            float k = Mathf.Clamp01(level);
            float h = k * Mathf.Max(0f, maxLift) + (ready ? Mathf.Max(0f, readyLift) : 0f);
            h += Mathf.Sin((t * Mathf.Max(0f, hz) + phase) * Mathf.PI * 2f) * Mathf.Max(0f, bob) * k;
            return Mathf.Max(0f, h);
        }
        // How hard it trembles (m) at charge `level`: strongest early, while it is still tugging free of the ground.
        public static float PebbleTremble(float level, float amp)
        {
            float k = Mathf.Clamp01(level);
            return Mathf.Max(0f, amp) * Mathf.Lerp(1f, 0.35f, k) * Mathf.Clamp01(k * 6f);
        }
        // Where stone i of n sits around her (angle in degrees and distance), spread evenly with a little jitter
        // from `jitter01` (0..1) between `inner` and `outer` m.
        public static Vector2 PebbleSpot(int i, int n, float inner, float outer, float jitter01, float seedDeg)
        {
            int m = Mathf.Max(1, n);
            float a = seedDeg + i * (360f / m) + (jitter01 - 0.5f) * (240f / m);
            float r = Mathf.Lerp(Mathf.Max(0f, inner), Mathf.Max(inner, outer), Mathf.Clamp01(jitter01));
            return new Vector2(a, r);
        }
        // How much of its size a stone shows as it comes up out of the ground at the start of a wind-up.
        public static float PebbleEmerge(float level, float by) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(level / Mathf.Max(0.01f, by)));

        void ReadCharge(out bool charging, out float level, out bool ready, out int releases, out Vector3 center)
        {
            if (OverrideForTest)
            {
                charging = TestCharging; level = TestLevel; ready = TestReady; releases = TestReleases; center = TestCenter;
                return;
            }
            if (_pc == null && Time.unscaledTime >= _findAt) { _pc = FindAnyObjectByType<PlayerController>(); _findAt = Time.unscaledTime + 1f; }
            if (_pc == null) { charging = false; level = 0f; ready = false; releases = _lastReleases; center = Vector3.zero; return; }
            charging = _pc.Charging; level = _pc.ChargeLevel; ready = _pc.ChargeReady; releases = _pc.ChargeReleases; center = _pc.transform.position;
        }

        void Update()
        {
            var L = Look;
            float dt = Time.deltaTime;
            if (L == null || dt <= 0f) return;
            _t += dt;
            ReadCharge(out bool charging, out float level, out bool ready, out int releases, out Vector3 center);
            bool on = L.ChargePebblesEnabled && charging && level >= Mathf.Max(0.001f, L.ChargePebbleStart);
            if (on && !_wasCharging) Arm(L, center);
            if (!on && _wasCharging)
            {
                if (releases > _lastReleases) Let(L, true);
                else Let(L, false);
            }
            if (!on) _lastReleases = releases;
            _wasCharging = on;

            int live = 0, lifting = 0; float sum = 0f;
            for (int i = 0; i < _all.Count; i++)
            {
                var p = _all[i];
                if (p.State == 0) continue;
                if (p.State == 1)
                {
                    float h = PebbleLift(level, ready, _t, p.Phase, L.ChargePebbleLift, L.ChargePebbleReadyLift, L.ChargePebbleBob, L.ChargePebbleBobHz);
                    float tr = PebbleTremble(level, L.ChargePebbleTremble);
                    Vector3 jit = new Vector3(Mathf.Sin(_t * 47f + p.Phase * 13f), 0f, Mathf.Cos(_t * 53f + p.Phase * 7f)) * tr;
                    if (ready && L.ChargePebbleOrbitDeg != 0f)
                    {
                        p.Angle += L.ChargePebbleOrbitDeg * dt;
                        float a = p.Angle * Mathf.Deg2Rad;
                        p.Home = new Vector3(center.x + Mathf.Cos(a) * p.Radius, p.Ground, center.z + Mathf.Sin(a) * p.Radius);
                    }
                    p.Pos = p.Home + Vector3.up * h + jit;
                    p.Rot = Quaternion.AngleAxis(p.Spin * 0.15f * dt * Mathf.Clamp01(level), p.SpinAxis) * p.Rot;
                    Place(p, PebbleEmerge(level, L.ChargePebbleEmergeBy));
                    lifting++; sum += h;
                }
                else
                {
                    p.Age += dt;
                    if (p.Age >= p.Life) { Retire(p); continue; }
                    GroundDebris.DebrisStep(ref p.Pos, ref p.Vel, dt, L.DebrisGravity, p.Ground, L.DebrisBounce, L.DebrisFriction, L.DebrisRestSpeed);
                    if (p.Spin > 0f && p.Vel.sqrMagnitude > 0.01f) p.Rot = Quaternion.AngleAxis(p.Spin * dt, p.SpinAxis) * p.Rot;
                    Place(p, GroundDebris.DebrisShrink(p.Age, p.Life, L.DebrisSink));
                }
                live++;
            }
            Live = live; Lifting = lifting; LiftNow = lifting > 0 ? sum / lifting : 0f;
        }

        void Arm(LookProfile L, Vector3 center)
        {
            if (!EnsureLook()) return;
            foreach (var p in _all) if (p.State != 0) Retire(p);   // a fresh wind-up gathers its own stones
            int n = Mathf.Clamp(L.ChargePebbleCount, 0, 24);
            float seed = Mathf.Repeat(center.x * 0.517f + center.z * 0.291f, 1f) * 360f;
            int made = 0;
            for (int i = 0; i < n; i++)
            {
                var spot = PebbleSpot(i, n, L.ChargePebbleInner, L.ChargePebbleOuter, Random.value, seed);
                float a = spot.x * Mathf.Deg2Rad;
                Vector3 at = center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * spot.y;
                if (WaterPonds.Covers(at.x, at.z, 0.1f)) continue;
                float ground = center.y;
                if (Physics.Raycast(at + Vector3.up * 1.2f, Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore)
                    && hit.collider.GetComponentInParent<PlayerController>() == null && hit.collider.GetComponentInParent<MonsterAI>() == null)
                    ground = hit.point.y;
                var p = Take(i);
                p.Ground = ground; p.Home = new Vector3(at.x, ground, at.z); p.Pos = p.Home;
                p.Angle = spot.x; p.Radius = spot.y;
                p.Phase = Random.value; p.SpinAxis = Random.onUnitSphere; p.Spin = Random.Range(0.4f, 1f) * L.DebrisSpinDeg;
                p.Rot = Random.rotation; p.Size = Random.Range(L.ChargePebbleSize.x, L.ChargePebbleSize.y);
                p.Age = 0f; p.Life = Mathf.Max(0.3f, L.DebrisLife * Random.Range(0.85f, 1.15f)); p.Vel = Vector3.zero;
                p.State = 1;
                Color col = L.DebrisColor * (1f + Random.Range(-1f, 1f) * L.DebrisColorJitter); col.a = 1f;
                if (Random.value < Mathf.Clamp01(L.DebrisStoneShare)) col = Color.Lerp(col, L.DebrisStoneColor, 0.8f);
                _mpb ??= new MaterialPropertyBlock();
                _mpb.SetColor("_BaseColor", col); _mpb.SetColor("_Color", col);
                p.R.SetPropertyBlock(_mpb);
                p.T.gameObject.SetActive(true);
                Place(p, 0f);
                made++;
            }
            if (made > 0) Lifts++;
        }

        // The wind-up ended: flung outward with the slash, or dropped where they hung.
        void Let(LookProfile L, bool fling)
        {
            bool any = false;
            foreach (var p in _all)
            {
                if (p.State != 1) continue;
                any = true;
                p.Age = 0f;
                if (fling)
                {
                    float a = p.Angle * Mathf.Deg2Rad;
                    Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));   // straight out from her
                    p.Vel = GroundDebris.DebrisLaunch(dir, Random.Range(L.ChargePebbleFlingOut.x, L.ChargePebbleFlingOut.y), Random.Range(L.ChargePebbleFlingUp.x, L.ChargePebbleFlingUp.y));
                    p.State = 2;
                }
                else { p.Vel = Vector3.zero; p.State = 3; }
            }
            if (any) { if (fling) Flings++; else Drops++; }
        }

        Pebble Take(int i)
        {
            foreach (var p in _all) if (p.State == 0) { p.F.sharedMesh = _shapes[i % _shapes.Count]; return p; }
            var go = new GameObject("ChargePebble");
            go.transform.SetParent(transform, false);
            var q = new Pebble { T = go.transform, F = go.AddComponent<MeshFilter>(), R = go.AddComponent<MeshRenderer>() };
            q.R.sharedMaterial = _mat;
            q.R.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            q.R.receiveShadows = true;
            q.F.sharedMesh = _shapes[i % _shapes.Count];
            _all.Add(q);
            return q;
        }

        void Retire(Pebble p)
        {
            p.State = 0;
            if (p.T != null) p.T.gameObject.SetActive(false);
        }

        void Place(Pebble p, float share)
        {
            float s = p.Size * Mathf.Max(0f, share);
            p.T.SetPositionAndRotation(p.Pos + Vector3.up * s * 0.5f, p.Rot);
            p.T.localScale = Vector3.one * s;
        }

        bool EnsureLook()
        {
            var L = Look;
            if (_shapes.Count == 0)
            {
                int kinds = Mathf.Clamp(L.DebrisShapes, 1, 6);
                float bump = Mathf.Clamp01(L.DebrisBump);
                for (int k = 0; k < kinds; k++) _shapes.Add(GroundDebris.RockMesh(2000 + k * 41, bump));
            }
            if (_mat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Simple Lit");
                if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) return false;
                _mat = new Material(sh) { name = "ChargePebble", enableInstancing = true };
                if (_mat.HasProperty("_Smoothness")) _mat.SetFloat("_Smoothness", 0.08f);
                if (_mat.HasProperty("_SpecularHighlights")) _mat.SetFloat("_SpecularHighlights", 0f);
            }
            return _shapes.Count > 0;
        }

        internal void ClearForTest()
        {
            foreach (var p in _all) Retire(p);
            OverrideForTest = false; TestCharging = false; TestReady = false; TestLevel = 0f;
            _wasCharging = false; Live = 0; Lifting = 0; LiftNow = 0f;
        }
        internal float LowestForTest()
        {
            float lo = float.MaxValue;
            foreach (var p in _all) if (p.State != 0) lo = Mathf.Min(lo, p.Pos.y - p.Ground);
            return lo == float.MaxValue ? 0f : lo;
        }
        internal int OutwardForTest(Vector3 center)
        {
            int n = 0;
            foreach (var p in _all)
            {
                if (p.State != 2) continue;
                Vector3 o = p.Pos - center; o.y = 0f;
                Vector3 v = p.Vel; v.y = 0f;
                if (Vector3.Dot(o, v) > 0f) n++;
            }
            return n;
        }
        internal int StateCountForTest(int state)
        {
            int n = 0;
            foreach (var p in _all) if (p.State == state) n++;
            return n;
        }
    }
}
