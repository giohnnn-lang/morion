using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Morion.Combat;
using Morion.Data;

namespace Morion.Systems
{
    // Petals knocked loose from the wildflowers (GrassField flowers). When she runs through a clump a few pop up
    // off its heads and take some of her pace; when a hit lands in flowers (anyone hit, on Combatant.AnyDamaged)
    // the clumps around the one hit shed a small burst along the hit, more on a kill. In the air a petal slows
    // to a gentle fall, takes up the wind, flutters side to side and tumbles; on the ground it lies flat for a
    // while, then shrinks away. One landing on a pond floats, drifts with the wind and leaves a small ring.
    // Colours use the grass shader's own per-clump pick, so the petals match their flower. One petal mesh drawn
    // instanced, one material per petal colour; no objects or assets. Tunables: LookProfile.Petals (Petal*).
    // Boots itself.
    public class PetalPuffs : MonoBehaviour
    {
        public static PetalPuffs Instance { get; private set; }

        public class Petal
        {
            public Vector3 Pos, Vel, SpinAxis, Base;
            public Quaternion Rot;
            public float Spin, Phase, Age, LandT, GroundY, Size, NextGround;
            public int Color;
            public bool Landed, OnWater;
        }

        readonly List<Petal> _petals = new();
        readonly List<Matrix4x4>[] _batch = { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() };
        readonly Material[] _mats = new Material[3];
        readonly Dictionary<Vector3Int, float> _clumpSeen = new();
        readonly List<Vector3Int> _stale = new();
        readonly List<Vector3> _bases = new();
        readonly List<float> _heads = new();
        Mesh _mesh;
        Transform _player;
        float _findPlayer;
        Vector3 _lastHer, _herVel;
        bool _hadHer;
        LookProfile _fallback;
        System.Random _rng = new System.Random(4242);

        internal bool IgnorePlayerForTest;     // self-test: the real heroine kicks nothing
        internal Vector3? HerForTest;          // self-test: treat this point as her feet
        internal float? RestForTest;           // self-test: seconds a landed petal stays
        internal float? KickChanceForTest;     // self-test: chance a clump sheds when she runs through it
        internal void ForgetClumpsForTest() => _clumpSeen.Clear();

        public IReadOnlyList<Petal> Petals => _petals;
        public int Kicks { get; private set; }
        public int HitBursts { get; private set; }
        public int Spawned { get; private set; }
        public int Landed { get; private set; }
        public int Faded { get; private set; }
        public int Drawn { get; private set; }

        LookProfile Data => LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : (_fallback ??= LookProfile.LoadOrDefault());

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("PetalPuffs").AddComponent<PetalPuffs>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnEnable() { Combatant.AnyDamaged += OnAnyDamaged; }
        void OnDisable() { Combatant.AnyDamaged -= OnAnyDamaged; }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_mesh != null) Destroy(_mesh);
            foreach (var m in _mats) if (m != null) Destroy(m);
        }

        float R(float a, float b) => Mathf.Lerp(Mathf.Min(a, b), Mathf.Max(a, b), (float)_rng.NextDouble());
        int Count(Vector2 range) => Mathf.Max(0, Mathf.RoundToInt(R(range.x, range.y)));

        // ---- pure rules ---------------------------------------------------------------------------------------
        // Which of the three petal colours the grass shader gives the clump rooted at `root` (same hash and mix).
        public static int PetalColorIndex(Vector3 root, Vector3 weights)
        {
            float rnd = Frac(Mathf.Sin(root.x * 12.9898f + root.z * 78.233f) * 43758.5453f);
            float sum = Mathf.Max(weights.x + weights.y + weights.z, 1e-3f);
            float pick = Frac(rnd * 7.31f + 0.17f) * sum;
            return pick < weights.x ? 0 : pick < weights.x + weights.y ? 1 : 2;
        }

        static float Frac(float v) => v - Mathf.Floor(v);

        // One step of a petal's flight velocity: sideways it eases toward the wind (drag, 1/s); upward speed
        // eases toward a slow fall, starting at `gravity` when still.
        public static Vector3 FlightStep(Vector3 vel, Vector3 wind, float dt, float drag, float gravity, float fall)
        {
            float k = Mathf.Exp(-Mathf.Max(0f, drag) * dt);
            float vx = wind.x + (vel.x - wind.x) * k, vz = wind.z + (vel.z - wind.z) * k;
            fall = Mathf.Max(0.01f, fall);
            float g = Mathf.Exp(-Mathf.Max(0f, gravity) / fall * dt);
            float vy = -fall + (vel.y + fall) * g;
            return new Vector3(vx, vy, vz);
        }

        // Size factor of a landed petal `t` seconds after landing: whole while it rests, then shrinking to 0.
        public static float RestScale(float t, float rest, float fade)
        {
            if (t <= rest) return 1f;
            return fade <= 0f ? 0f : Mathf.Clamp01(1f - (t - rest) / fade);
        }

        // Lying flat: the same heading, tilted back to level, `u` = 0..1 of the way.
        public static Quaternion Flatten(Quaternion rot, float u)
        {
            Vector3 f = rot * Vector3.forward; f.y = 0f;
            var flat = f.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(f.normalized, Vector3.up) : Quaternion.identity;
            return Quaternion.Slerp(rot, flat, Mathf.Clamp01(u));
        }

        public static Vector3 WindVelocity(LookProfile D, float strength)
        {
            var d = new Vector3(D.PetalWindDir.x, 0f, D.PetalWindDir.y);
            if (d.sqrMagnitude < 1e-6f) return Vector3.zero;
            return d.normalized * (D.PetalWindSpeed * Mathf.Max(0f, strength));
        }

        // ---- spawning ------------------------------------------------------------------------------------------
        void Spawn(LookProfile D, Vector3 root, float head, Vector3 push, int n, float up)
        {
            if (n <= 0) return;
            int max = Mathf.Max(1, D.PetalMax);
            int color = PetalColorIndex(root, D.PetalWeights);
            for (int i = 0; i < n; i++)
            {
                while (_petals.Count >= max) _petals.RemoveAt(0);
                float a = R(0f, Mathf.PI * 2f), rr = R(0f, D.FlowerPetalRadius * 2f);
                var p = new Petal
                {
                    Base = root,
                    Pos = root + Vector3.up * head * R(0.8f, 1.05f) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rr,
                    Rot = Quaternion.Euler(R(0f, 360f), R(0f, 360f), R(0f, 360f)),
                    SpinAxis = new Vector3(R(-1f, 1f), R(-0.4f, 0.4f), R(-1f, 1f)),
                    Spin = D.PetalSpinDeg * R(0.6f, 1f) * (_rng.NextDouble() < 0.5 ? -1f : 1f),
                    Phase = R(0f, Mathf.PI * 2f),
                    Size = D.PetalSize * R(0.8f, 1.2f),
                    Color = color,
                    GroundY = root.y,
                };
                if (p.SpinAxis.sqrMagnitude < 1e-4f) p.SpinAxis = Vector3.right;
                p.SpinAxis.Normalize();
                float sa = R(0f, Mathf.PI * 2f), sp = R(0f, D.PetalSpread);
                p.Vel = push + Vector3.up * (up * R(0.6f, 1f)) + new Vector3(Mathf.Cos(sa), 0f, Mathf.Sin(sa)) * sp;
                _petals.Add(p);
                Spawned++;
            }
        }

        static Vector3Int ClumpKey(Vector3 b) => new Vector3Int(Mathf.RoundToInt(b.x * 20f), Mathf.RoundToInt(b.y * 20f), Mathf.RoundToInt(b.z * 20f));

        // Her feet moving through flowers: each clump within reach sheds (with chance), then rests a while.
        int Kick(LookProfile D, Vector3 her, Vector3 vel, float now)
        {
            var g = GrassField.Instance;
            if (g == null || g.FlowersNear(her, D.PetalKickRadius, _bases, _heads) == 0) return 0;
            int shed = 0;
            for (int i = 0; i < _bases.Count; i++)
            {
                Vector3 b = _bases[i];
                if (Mathf.Abs(her.y - b.y) > _heads[i] + 0.5f) continue;   // jumping over it
                var key = ClumpKey(b);
                if (_clumpSeen.TryGetValue(key, out float t) && now - t < D.PetalClumpCooldown) continue;
                _clumpSeen[key] = now;
                if (_rng.NextDouble() > (KickChanceForTest ?? D.PetalKickChance)) continue;
                Spawn(D, b, _heads[i], new Vector3(vel.x, 0f, vel.z) * D.PetalKickCarry, Count(D.PetalKickCount), D.PetalKickUp);
                shed++;
            }
            if (shed > 0) Kicks++;
            return shed;
        }

        void OnAnyDamaged(Combatant c, float dmg, bool crit, bool killed)
        {
            if (c == null || dmg <= 0f) return;
            HitBurst(c.transform.position, c.LastHitDirection, killed);
        }

        // A hit at `at` (pushed along `dir`): the nearest clumps around it shed a burst. Returns clumps that shed.
        public int HitBurst(Vector3 at, Vector3 dir, bool killed)
        {
            var D = Data;
            var g = GrassField.Instance;
            if (D == null || !D.PetalPuffsEnabled || !D.FlowersEnabled || g == null) return 0;
            if (g.FlowersNear(at, D.PetalHitRadius, _bases, _heads) == 0) return 0;
            dir.y = 0f;
            Vector3 push = dir.sqrMagnitude > 1e-6f ? dir.normalized * D.PetalHitPush : Vector3.zero;
            float now = Time.time;
            int shed = 0, want = Mathf.Max(0, D.PetalHitClumps);
            while (shed < want && _bases.Count > 0)
            {
                int best = 0; float bd = float.MaxValue;
                for (int i = 0; i < _bases.Count; i++)
                {
                    float dx = _bases[i].x - at.x, dz = _bases[i].z - at.z, d = dx * dx + dz * dz;
                    if (d < bd) { bd = d; best = i; }
                }
                Vector3 b = _bases[best];
                Spawn(D, b, _heads[best], push, Count(D.PetalHitCount) + (killed ? Mathf.Max(0, D.PetalKillExtra) : 0), D.PetalHitUp);
                _clumpSeen[ClumpKey(b)] = now;
                _bases.RemoveAt(best); _heads.RemoveAt(best);
                shed++;
            }
            if (shed > 0) HitBursts++;
            return shed;
        }

        // ---- update ---------------------------------------------------------------------------------------------
        void Update()
        {
            var D = Data;
            if (D == null || !D.PetalPuffsEnabled || !D.FlowersEnabled)
            {
                if (_petals.Count > 0) _petals.Clear();
                Drawn = 0;
                return;
            }
            float dt = Time.deltaTime, now = Time.time;

            _findPlayer -= Time.unscaledDeltaTime;
            if (_player == null && _findPlayer <= 0f)
            {
                _findPlayer = 2f;
                var pc = FindAnyObjectByType<Morion.Player.PlayerController>();
                if (pc != null) _player = pc.transform;
            }
            Vector3? her = HerForTest ?? (!IgnorePlayerForTest && _player != null ? _player.position : (Vector3?)null);
            if (her.HasValue && dt > 1e-4f)
            {
                Vector3 h = her.Value;
                if (_hadHer)
                {
                    Vector3 v = (h - _lastHer) / dt;
                    _herVel = v.magnitude > 20f ? Vector3.zero : Vector3.Lerp(_herVel, v, 1f - Mathf.Exp(-12f * dt));
                }
                _lastHer = h; _hadHer = true;
                float speed = new Vector2(_herVel.x, _herVel.z).magnitude;
                if (speed >= D.PetalKickSpeed) Kick(D, h, _herVel, now);
            }
            else if (!her.HasValue) { _hadHer = false; _herVel = Vector3.zero; }

            if (_clumpSeen.Count > 256)
            {
                _stale.Clear();
                foreach (var kv in _clumpSeen) if (now - kv.Value > D.PetalClumpCooldown) _stale.Add(kv.Key);
                foreach (var k in _stale) _clumpSeen.Remove(k);
            }

            if (dt > 0f) StepPetals(D, dt, now);
            Draw(D);
        }

        void StepPetals(LookProfile D, float dt, float now)
        {
            Vector3 wind = WindVelocity(D, WindDirector.Current);
            Vector3 side = wind.sqrMagnitude > 1e-6f ? Vector3.Cross(Vector3.up, wind.normalized) : Vector3.right;
            float rest = RestForTest ?? D.PetalRestSeconds;
            for (int i = _petals.Count - 1; i >= 0; i--)
            {
                var p = _petals[i];
                p.Age += dt;
                if (!p.Landed)
                {
                    p.Vel = FlightStep(p.Vel, wind, dt, D.PetalDrag, D.PetalGravity, D.PetalFallSpeed);
                    float flutter = Mathf.Sin(p.Age * D.PetalFlutterHz * Mathf.PI * 2f + p.Phase) * D.PetalFlutterAmp * (p.Vel.y < 0f ? 1f : 0.3f);
                    p.Pos += (p.Vel + side * flutter) * dt;
                    p.Rot = Quaternion.AngleAxis(p.Spin * dt, p.SpinAxis) * p.Rot;
                    if (now >= p.NextGround && p.Pos.y - p.GroundY < 0.6f)
                    {
                        p.NextGround = now + 0.2f;
                        float gy = WaterPonds.GroundHeight(p.Pos.x, p.Pos.z, out float y) && Mathf.Abs(y - p.Base.y) < 0.6f ? y : p.GroundY;   // not the top of a crate or a passer-by
                        p.OnWater = D.WaterEnabled && WaterPonds.Covers(p.Pos.x, p.Pos.z, -0.03f);
                        p.GroundY = p.OnWater ? Wading.SurfaceY(p.Pos, gy) : gy;
                    }
                    if (p.Pos.y <= p.GroundY + 0.004f && p.Vel.y <= 0f)
                    {
                        p.Pos.y = p.GroundY + 0.004f;
                        p.Landed = true; p.LandT = 0f; p.Vel = Vector3.zero;
                        Landed++;
                        if (p.OnWater && Wading.Instance != null) Wading.Instance.AddRing(p.Pos, D.PetalRingScale);
                    }
                    else if (p.Age > 30f) { _petals.RemoveAt(i); continue; }
                }
                else
                {
                    p.LandT += dt;
                    float settle = D.PetalSettleSeconds > 0f ? dt / D.PetalSettleSeconds : 1f;
                    p.Rot = Flatten(p.Rot, Mathf.Clamp01(settle * 3f));   // level within about the settle time
                    if (p.OnWater)
                    {
                        Vector3 next = p.Pos + wind * D.PetalFloatDrift * dt;
                        if (WaterPonds.Covers(next.x, next.z, -0.03f)) p.Pos = next;
                    }
                    if (p.LandT >= rest + Mathf.Max(0f, D.PetalFadeSeconds)) { _petals.RemoveAt(i); Faded++; }
                }
            }
        }

        // ---- drawing ----------------------------------------------------------------------------------------------
        void Draw(LookProfile D)
        {
            Drawn = 0;
            if (_petals.Count == 0) return;
            if (_mesh == null) _mesh = BuildPetal();
            Color[] cols = { D.PetalA, D.PetalB, D.PetalC };
            for (int c = 0; c < 3; c++)
            {
                if (_mats[c] == null) _mats[c] = PetalMat("PetalPuff" + c, D.PetalSmoothness);
                if (_mats[c] != null) { _mats[c].SetColor("_BaseColor", cols[c]); _mats[c].color = cols[c]; }
                _batch[c].Clear();
            }
            float rest = RestForTest ?? D.PetalRestSeconds;
            foreach (var p in _petals)
            {
                float s = p.Size * (p.Landed ? RestScale(p.LandT, rest, D.PetalFadeSeconds) : 1f);
                if (s <= 1e-4f) continue;
                _batch[Mathf.Clamp(p.Color, 0, 2)].Add(Matrix4x4.TRS(p.Pos, p.Rot, Vector3.one * s));
            }
            var cam = UnityEngine.Camera.main;
            for (int c = 0; c < 3; c++)
            {
                if (_batch[c].Count == 0 || _mats[c] == null) continue;
                var rp = new RenderParams(_mats[c]) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, layer = gameObject.layer, camera = cam };
                if (SystemInfo.supportsInstancing) Graphics.RenderMeshInstanced(rp, _mesh, 0, _batch[c]);
                else foreach (var m in _batch[c]) Graphics.RenderMesh(rp, _mesh, 0, m);   // no instancing (headless runs, old GPUs)
                Drawn += _batch[c].Count;
            }
        }

        static Material PetalMat(string name, float smooth)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit");
            if (sh == null) return null;
            var m = new Material(sh) { name = name, enableInstancing = true };
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Cull", 0f);
            return m;
        }

        // A teardrop petal 1 long (along z, centred), cupped a little at its edges, lying in the xz plane.
        public static Mesh BuildPetal()
        {
            const int rows = 6;
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= rows; i++)
            {
                float u = i / (float)rows;
                float w = 0.3f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Lerp(0.02f, 1f, u))), 0.8f) * Mathf.Lerp(0.7f, 1f, u);   // Sin(PI) is a hair below 0 in float: Pow would give NaN
                float z = u - 0.5f, lift = 0.25f * w;
                v.Add(new Vector3(-w, lift, z));
                v.Add(new Vector3(0f, 0f, z));
                v.Add(new Vector3(w, lift, z));
            }
            for (int i = 0; i < rows; i++)
            {
                int a = i * 3, b = a + 3;
                t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1, a + 1, b + 1, a + 2, a + 2, b + 1, b + 2 });
            }
            var m = new Mesh { name = "PetalPuff" };
            m.SetVertices(v); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }
}
