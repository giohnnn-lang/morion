using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Morion.Data;

namespace Morion.Systems
{
    // Now and then a strong gust (WindDirector.Gust01) lifts a little whirl of leaves off the open ground a few
    // metres from the heroine: the leaves lying there are picked up, circle faster and climb in a loose spiral
    // while the whirl wanders off with the wind, then it dies down, the leaves fly out and flutter down, lie flat
    // a while and shrink away. Leaf colours follow the season like the falling leaves. Not in rain or at night.
    // One leaf mesh drawn instanced (RenderMesh per leaf where instancing is not supported); no objects or assets.
    // Tunables: LookProfile.LeafSwirl (Swirl*). Boots itself.
    public class LeafSwirls : MonoBehaviour
    {
        public static LeafSwirls Instance { get; private set; }

        public class Leaf
        {
            public Vector3 Start, Pos, Vel, SpinAxis;
            public Quaternion Rot;
            public float Angle, Turn, Radius, Height, Spin, Size, Phase, GroundY, LandT, NextGround;
            public int Color;
            public bool Released, Landed, Gone;
        }

        public class Swirl
        {
            public Vector3 Center, Start;
            public float Age, Life, GroundY;
            public bool Test, Done;
            public readonly List<Leaf> Leaves = new List<Leaf>();
        }

        readonly List<Swirl> _swirls = new();
        readonly List<Matrix4x4>[] _batch = { new List<Matrix4x4>(), new List<Matrix4x4>() };
        readonly Material[] _mats = new Material[2];
        readonly RaycastHit[] _hits = new RaycastHit[16];
        Mesh _mesh;
        Transform _player;
        float _findPlayer, _cooldownUntil, _lastGust;
        LookProfile _fallback;
        System.Random _rng = new System.Random(9091);

        internal Vector3? HerForTest;        // self-test: treat this point as her and start no swirls of its own
        internal float? RestForTest;         // self-test: seconds a landed leaf stays

        public IReadOnlyList<Swirl> Swirls => _swirls;
        public int Started { get; private set; }
        public int Released { get; private set; }
        public int Landed { get; private set; }
        public int Faded { get; private set; }
        public int Drawn { get; private set; }

        LookProfile Data => LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : (_fallback ??= LookProfile.LoadOrDefault());

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("LeafSwirls").AddComponent<LeafSwirls>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_mesh != null) Destroy(_mesh);
            foreach (var m in _mats) if (m != null) Destroy(m);
        }

        float R(float a, float b) => Mathf.Lerp(Mathf.Min(a, b), Mathf.Max(a, b), (float)_rng.NextDouble());
        float R(Vector2 r) => R(r.x, r.y);

        // ---- pure rules ---------------------------------------------------------------------------------------
        // Strength of the whirl (0..1) at age t of `life`: spins up over `rise`, dies down over the last `fade`.
        public static float Envelope(float t, float life, float rise, float fade)
        {
            if (t <= 0f || t >= life) return 0f;
            float up = rise > 0f ? Mathf.Clamp01(t / rise) : 1f;
            float down = fade > 0f ? Mathf.Clamp01((life - t) / fade) : 1f;
            return Mathf.SmoothStep(0f, 1f, Mathf.Min(up, down));
        }

        // A gust starts a swirl only as it rises through the threshold, not while it stays above it.
        public static bool GustRose(float before, float now, float threshold) => before < threshold && now >= threshold;

        // Where a leaf is in the whirl: from where it lay (`start`) toward its place on the spiral as the whirl
        // grows (strength `e`), around `center` at `angle` (deg), `radius` out and `height` up.
        public static Vector3 OrbitPoint(Vector3 start, Vector3 center, float angle, float radius, float height, float e)
        {
            float a = angle * Mathf.Deg2Rad;
            Vector3 orbit = center + new Vector3(Mathf.Cos(a) * radius, height * e, Mathf.Sin(a) * radius);
            return Vector3.Lerp(start, orbit, Mathf.Clamp01(e * 1.6f));
        }

        // ---- ground -----------------------------------------------------------------------------------------------
        bool GroundBelow(Vector3 from, float depth, out Vector3 point, out Vector3 normal)
        {
            point = from; normal = Vector3.up;
            int n = Physics.RaycastNonAlloc(from, Vector3.down, _hits, depth, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; bool found = false;
            for (int i = 0; i < n; i++)
            {
                var h = _hits[i];
                if (h.collider.GetComponentInParent<Morion.Combat.Combatant>() != null) continue;
                if (h.distance < best) { best = h.distance; point = h.point; normal = h.normal; found = true; }
            }
            return found;
        }

        bool TryPickSpot(LookProfile D, Vector3 her, out Vector3 spot)
        {
            spot = her;
            for (int i = 0; i < 8; i++)
            {
                float a = R(0f, Mathf.PI * 2f), d = R(D.SwirlRange);
                Vector3 p = her + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * d;
                if (!GroundBelow(new Vector3(p.x, her.y + 3f, p.z), 4f + D.SwirlStep, out Vector3 g, out Vector3 nrm)) continue;
                if (nrm.y < 0.85f || Mathf.Abs(g.y - her.y) > D.SwirlStep) continue;
                if (WaterPonds.Covers(g.x, g.z, 1f)) continue;
                spot = g;
                return true;
            }
            return false;
        }

        Swirl Spawn(LookProfile D, Vector3 center, bool test)
        {
            var s = new Swirl { Center = center, Start = center, GroundY = center.y, Life = Mathf.Max(0.5f, D.SwirlSeconds), Test = test };
            int n = Mathf.Max(1, Mathf.RoundToInt(R(D.SwirlLeaves)));
            for (int i = 0; i < n; i++)
            {
                float a = R(0f, 360f), r = R(D.SwirlRadius);
                var l = new Leaf
                {
                    Angle = a,
                    Turn = R(0.8f, 1.2f),
                    Radius = r,
                    Height = R(0.1f, 1f) * D.SwirlHeight,
                    Spin = R(200f, 420f) * (_rng.NextDouble() < 0.5 ? -1f : 1f),
                    Size = D.SwirlLeafSize * R(0.8f, 1.2f),
                    Phase = R(0f, Mathf.PI * 2f),
                    Color = _rng.NextDouble() < 0.5 ? 0 : 1,
                    GroundY = center.y,
                    Rot = Quaternion.Euler(0f, R(0f, 360f), 0f),
                    SpinAxis = new Vector3(R(-1f, 1f), R(-0.3f, 0.3f), R(-1f, 1f)),
                };
                if (l.SpinAxis.sqrMagnitude < 1e-4f) l.SpinAxis = Vector3.right;
                l.SpinAxis.Normalize();
                float sa = a * Mathf.Deg2Rad, sr = r * R(0.8f, 1.6f);
                l.Start = center + new Vector3(Mathf.Cos(sa) * sr, 0.004f, Mathf.Sin(sa) * sr);
                l.Pos = l.Start;
                s.Leaves.Add(l);
            }
            _swirls.Add(s);
            Started++;
            return s;
        }

        internal Swirl SpawnForTest(Vector3 center) => Spawn(Data, center, true);
        internal void DropTestSwirlsForTest() => _swirls.RemoveAll(s => s.Test);

        // ---- update ---------------------------------------------------------------------------------------------
        void Update()
        {
            var D = Data;
            Drawn = 0;
            if (D == null || !D.LeafSwirlsEnabled) { if (_swirls.Count > 0) _swirls.Clear(); return; }
            float dt = Time.deltaTime, now = Time.time;

            _findPlayer -= Time.unscaledDeltaTime;
            if (_player == null && _findPlayer <= 0f)
            {
                _findPlayer = 2f;
                var pc = FindAnyObjectByType<Morion.Player.PlayerController>();
                if (pc != null) _player = pc.transform;
            }

            var wd = WindDirector.Instance;
            float gust = wd != null ? wd.Gust01 : 0f;
            bool rose = GustRose(_lastGust, gust, D.SwirlGust);
            _lastGust = gust;
            if (rose && HerForTest == null && _player != null && now >= _cooldownUntil)
            {
                _cooldownUntil = now + Mathf.Max(0f, D.SwirlCooldown);
                bool natural = false;
                foreach (var s in _swirls) if (!s.Test) natural = true;
                var weather = WeatherSystem.Instance;
                bool rain = weather != null && weather.State == WeatherSystem.WeatherState.Rain;
                var motes = AmbientMotes.Instance;
                float night = motes != null ? motes.Night : 0f;
                if (!natural && !rain && night < D.SwirlNightLimit && _rng.NextDouble() < D.SwirlChance
                    && TryPickSpot(D, _player.position, out Vector3 spot))
                    Spawn(D, spot, false);
            }

            if (dt > 0f) Step(D, dt, now);
            Draw(D);
        }

        void Step(LookProfile D, float dt, float now)
        {
            Vector3 wind = PetalPuffs.WindVelocity(D, WindDirector.Current);
            Vector3 windDir = wind.sqrMagnitude > 1e-6f ? wind.normalized : Vector3.zero;
            float rest = RestForTest ?? D.SwirlRest;
            for (int si = _swirls.Count - 1; si >= 0; si--)
            {
                var s = _swirls[si];
                s.Age += dt;
                float e = Envelope(s.Age, s.Life, D.SwirlRise, D.SwirlFade);
                s.Center += windDir * (D.SwirlDrift * WindDirector.Current * e) * dt;
                bool releaseNow = !s.Done && s.Age >= s.Life - D.SwirlFade * 0.5f;
                if (releaseNow) s.Done = true;
                bool allGone = true;
                foreach (var l in s.Leaves)
                {
                    if (l.Gone) continue;
                    allGone = false;
                    if (!l.Released)
                    {
                        if (releaseNow)
                        {
                            // fly out along the turn and up a little
                            float a = l.Angle * Mathf.Deg2Rad;
                            Vector3 tangent = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * Mathf.Sign(l.Turn);
                            float speed = D.SwirlSpinDeg * l.Turn * Mathf.Deg2Rad * l.Radius;
                            l.Vel = tangent * speed * D.SwirlThrow + wind + Vector3.up * R(0.2f, 0.6f);
                            l.Released = true;
                            l.GroundY = s.GroundY;
                            Released++;
                        }
                        else
                        {
                            l.Angle += D.SwirlSpinDeg * l.Turn * e * dt;
                            float bob = Mathf.Sin(s.Age * 3f + l.Phase) * 0.08f * e;
                            float radius = l.Radius * (0.6f + 0.4f * Mathf.Clamp01(l.Height / Mathf.Max(0.01f, D.SwirlHeight)));
                            l.Pos = OrbitPoint(l.Start, s.Center, l.Angle, radius, l.Height + bob, e);
                            if (l.Pos.y < s.GroundY + 0.004f) l.Pos.y = s.GroundY + 0.004f;
                            l.Rot = Quaternion.AngleAxis(l.Spin * e * dt, l.SpinAxis) * l.Rot;
                            continue;
                        }
                    }
                    if (!l.Landed)
                    {
                        l.Vel = PetalPuffs.FlightStep(l.Vel, wind, dt, 2f, 2f, D.SwirlLeafFall);
                        l.Pos += l.Vel * dt;
                        l.Rot = Quaternion.AngleAxis(l.Spin * dt, l.SpinAxis) * l.Rot;
                        if (!s.Test && now >= l.NextGround && l.Pos.y - l.GroundY < 0.6f)
                        {
                            l.NextGround = now + 0.2f;
                            if (GroundBelow(l.Pos + Vector3.up * 0.5f, 2f, out Vector3 g, out _) && Mathf.Abs(g.y - s.GroundY) < 0.8f) l.GroundY = g.y;
                        }
                        if (l.Pos.y <= l.GroundY + 0.004f && l.Vel.y <= 0f)
                        {
                            l.Pos.y = l.GroundY + 0.004f; l.Vel = Vector3.zero;
                            l.Landed = true; l.LandT = 0f;
                            Landed++;
                        }
                        else if (s.Age > s.Life + 20f) { l.Gone = true; }
                    }
                    else
                    {
                        l.LandT += dt;
                        l.Rot = PetalPuffs.Flatten(l.Rot, Mathf.Clamp01(dt * 10f));
                        if (l.LandT >= rest + Mathf.Max(0f, D.SwirlLeafFadeSeconds)) { l.Gone = true; Faded++; }
                    }
                }
                if (allGone) _swirls.RemoveAt(si);
            }
        }

        // ---- drawing ----------------------------------------------------------------------------------------------
        void Draw(LookProfile D)
        {
            if (_swirls.Count == 0) return;
            if (_mesh == null) _mesh = PetalPuffs.BuildPetal();
            Color a = D.LeafColorA, b = D.LeafColorB;
            var L = LookDirector.Instance;
            if (L != null && L.Data != null && L.AutumnWeight > 0f)
            {
                a = LookDirector.SeasonLerp(a, L.Data.AutumnLeafA, L.AutumnWeight);
                b = LookDirector.SeasonLerp(b, L.Data.AutumnLeafB, L.AutumnWeight);
            }
            Color[] cols = { a, b };
            for (int c = 0; c < 2; c++)
            {
                if (_mats[c] == null) _mats[c] = LeafMat("LeafSwirl" + c, D.SwirlSmoothness);
                if (_mats[c] != null) { _mats[c].SetColor("_BaseColor", cols[c]); _mats[c].color = cols[c]; }
                _batch[c].Clear();
            }
            float rest = RestForTest ?? D.SwirlRest;
            foreach (var s in _swirls)
                foreach (var l in s.Leaves)
                {
                    if (l.Gone) continue;
                    float k = l.Landed ? PetalPuffs.RestScale(l.LandT, rest, D.SwirlLeafFadeSeconds) : 1f;
                    if (k <= 1e-4f) continue;
                    _batch[l.Color & 1].Add(Matrix4x4.TRS(l.Pos, l.Rot, new Vector3(0.8f, 1f, 1f) * (l.Size * k)));
                }
            var cam = UnityEngine.Camera.main;
            for (int c = 0; c < 2; c++)
            {
                if (_batch[c].Count == 0 || _mats[c] == null) continue;
                var rp = new RenderParams(_mats[c]) { shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, layer = gameObject.layer, camera = cam };
                if (SystemInfo.supportsInstancing) Graphics.RenderMeshInstanced(rp, _mesh, 0, _batch[c]);
                else foreach (var m in _batch[c]) Graphics.RenderMesh(rp, _mesh, 0, m);   // no instancing (headless runs, old GPUs)
                Drawn += _batch[c].Count;
            }
        }

        static Material LeafMat(string name, float smooth)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit");
            if (sh == null) return null;
            var m = new Material(sh) { name = name, enableInstancing = true };
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Cull", 0f);
            return m;
        }
    }
}
