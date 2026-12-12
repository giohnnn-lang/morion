using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Morion.Data;

namespace Morion.Systems
{
    // A couple of small frogs sit on each pond's lily pads (PondPlants), riding the pad's bob and turn. Now and
    // then one croaks, its pale throat puffing out twice (more often at night), or hops to a free pad nearby.
    // When she comes close it leaps away from her into the water with a splash and stays under a while, then
    // surfaces on a free pad away from her with a ripple. Procedural meshes drawn with RenderMesh; no objects
    // or assets. Tunables: LookProfile.PondFrogs (Frog*). Boots itself.
    public class PondFrogs : MonoBehaviour
    {
        public static PondFrogs Instance { get; private set; }

        public enum State { Sit, Jump, Hidden }

        public class Frog
        {
            public State State;
            public int Pad = -1, ToPad = -1, Pond;
            public float Yaw, JumpT, JumpDur, JumpHeight, HideLeft, NextCroak, CroakT = -1f, NextHop, Pop = 1f, Breath;
            public Vector3 Pos, From, To;
            public float Pitch, Throat = 1f;
        }

        readonly List<Frog> _frogs = new();
        Mesh _body, _eyes, _throat;
        Material _bodyMat, _eyeMat, _throatMat;
        int _layoutSeen = -1;
        Transform _player;
        float _findPlayer;
        LookProfile _fallback;
        System.Random _rng = new System.Random(77);
        internal Vector3? ThreatForTest;   // self-test: treat this point as her

        public IReadOnlyList<Frog> Frogs => _frogs;
        public int Croaks { get; private set; }
        public int Dives { get; private set; }
        public int Hops { get; private set; }
        public int Surfaced { get; private set; }
        public int Drawn { get; private set; }

        LookProfile Data => LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : (_fallback ??= LookProfile.LoadOrDefault());

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("PondFrogs").AddComponent<PondFrogs>();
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
            foreach (var m in new[] { _body, _eyes, _throat }) if (m != null) Destroy(m);
            foreach (var m in new[] { _bodyMat, _eyeMat, _throatMat }) if (m != null) Destroy(m);
        }

        float R(float a, float b) => Mathf.Lerp(Mathf.Min(a, b), Mathf.Max(a, b), (float)_rng.NextDouble());
        float R(Vector2 r) => R(r.x, r.y);

        // ---- pure rules ---------------------------------------------------------------------------------------
        // Leap arc: straight from `from` to `to` with a parabola of `height` on top; u = 0..1.
        public static Vector3 ArcAt(Vector3 from, Vector3 to, float height, float u)
        {
            u = Mathf.Clamp01(u);
            return Vector3.Lerp(from, to, u) + Vector3.up * (height * 4f * u * (1f - u));
        }

        // Throat size (x its rest size) u = 0..1 into a croak: two puffs, back to 1 at both ends.
        public static float ThroatAt(float u, float puff)
        {
            if (u <= 0f || u >= 1f) return 1f;
            float w = Mathf.Sin(u * Mathf.PI * 4f);
            return 1f + Mathf.Max(0f, puff) * Mathf.Max(0f, w);
        }

        // Where a startled frog lands: `leap` m straight away from her, or toward the pond centre when that
        // would leave the water. centre/shoreAt describe its pond.
        public static Vector3 DiveSpot(Vector3 frog, Vector3 her, float leap, Vector2 centre, System.Func<Vector2, bool> onWater)
        {
            Vector3 away = frog - her; away.y = 0f;
            away = away.sqrMagnitude > 1e-4f ? away.normalized : Vector3.forward;
            Vector3 to = frog + away * leap;
            if (onWater == null || onWater(new Vector2(to.x, to.z))) return to;
            Vector3 inward = new Vector3(centre.x - frog.x, 0f, centre.y - frog.z);
            if (inward.sqrMagnitude < 1e-4f) return frog;
            return frog + inward.normalized * Mathf.Min(leap, inward.magnitude * 0.8f);
        }

        // ---- meshes -------------------------------------------------------------------------------------------
        static void Ellipsoid(List<Vector3> v, List<int> t, Vector3 c, Vector3 r, int lat, int lon)
        {
            int s = v.Count;
            for (int i = 0; i <= lat; i++)
            {
                float th = Mathf.PI * i / lat;
                for (int j = 0; j <= lon; j++)
                {
                    float ph = Mathf.PI * 2f * j / lon;
                    v.Add(c + new Vector3(Mathf.Sin(th) * Mathf.Cos(ph) * r.x, Mathf.Cos(th) * r.y, Mathf.Sin(th) * Mathf.Sin(ph) * r.z));
                }
            }
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    int a = s + i * (lon + 1) + j, b = a + lon + 1;
                    t.Add(a); t.Add(a + 1); t.Add(b); t.Add(a + 1); t.Add(b + 1); t.Add(b);
                }
        }

        static Mesh Make(string name, List<Vector3> v, List<int> t)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // unit frog: body length 1 along +z, sitting on y = 0
        void BuildMeshes()
        {
            var v = new List<Vector3>(); var t = new List<int>();
            Ellipsoid(v, t, new Vector3(0f, 0.26f, 0f), new Vector3(0.36f, 0.25f, 0.5f), 7, 12);          // body
            Ellipsoid(v, t, new Vector3(0f, 0.3f, 0.36f), new Vector3(0.3f, 0.17f, 0.26f), 6, 10);        // head
            Ellipsoid(v, t, new Vector3(0.3f, 0.14f, -0.12f), new Vector3(0.14f, 0.13f, 0.3f), 5, 8);     // folded hind legs
            Ellipsoid(v, t, new Vector3(-0.3f, 0.14f, -0.12f), new Vector3(0.14f, 0.13f, 0.3f), 5, 8);
            Ellipsoid(v, t, new Vector3(0.16f, 0.06f, 0.36f), new Vector3(0.07f, 0.06f, 0.1f), 4, 6);     // front feet
            Ellipsoid(v, t, new Vector3(-0.16f, 0.06f, 0.36f), new Vector3(0.07f, 0.06f, 0.1f), 4, 6);
            _body = Make("FrogBody", v, t);
            v = new List<Vector3>(); t = new List<int>();
            Ellipsoid(v, t, new Vector3(0.15f, 0.47f, 0.4f), Vector3.one * 0.085f, 5, 8);
            Ellipsoid(v, t, new Vector3(-0.15f, 0.47f, 0.4f), Vector3.one * 0.085f, 5, 8);
            _eyes = Make("FrogEyes", v, t);
            v = new List<Vector3>(); t = new List<int>();
            Ellipsoid(v, t, Vector3.zero, new Vector3(1f, 0.85f, 1f), 6, 10);   // placed and sized per draw
            _throat = Make("FrogThroat", v, t);
        }

        static Material LitMat(string name, float smooth)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit");
            if (sh == null) return null;
            var m = new Material(sh) { name = name };
            m.SetFloat("_Smoothness", smooth);
            return m;
        }

        static void Tint(Material m, Color c) { if (m != null) { m.SetColor("_BaseColor", c); m.color = c; } }

        // ---- behaviour ----------------------------------------------------------------------------------------
        bool PadTaken(int pad, Frog except)
        {
            foreach (var f in _frogs) if (f != except && (f.Pad == pad || f.ToPad == pad)) return true;
            return false;
        }

        void Reset(PondPlants pp, LookProfile D)
        {
            _frogs.Clear();
            _layoutSeen = pp.Layouts;
            if (!D.PondFrogsEnabled || D.Ponds == null) return;
            for (int pond = 0; pond < D.Ponds.Count; pond++)
            {
                var mine = new List<int>();
                for (int i = 0; i < pp.Pads.Count; i++) if (pp.Pads[i].Pond == pond) mine.Add(i);
                int n = Mathf.Min(Mathf.Max(0, D.FrogsPerPond), mine.Count / 2);
                for (int k = 0; k < n; k++)
                {
                    int pad = mine[(k * 3 + 1) % mine.Count];
                    if (PadTaken(pad, null)) continue;
                    _frogs.Add(new Frog
                    {
                        Pond = pond, Pad = pad, Yaw = R(0f, 360f), NextCroak = Time.time + R(D.FrogCroakEvery),
                        NextHop = Time.time + R(D.FrogHopEvery), Breath = R(0f, 10f),
                    });
                }
            }
        }

        void StartJump(Frog f, Vector3 to, int toPad, float height, float dur)
        {
            f.State = State.Jump; f.From = f.Pos; f.To = to; f.ToPad = toPad; f.Pad = -1;
            f.JumpT = 0f; f.JumpHeight = height; f.JumpDur = Mathf.Max(0.1f, dur); f.CroakT = -1f; f.Throat = 1f;
            Vector3 d = to - f.Pos; d.y = 0f;
            if (d.sqrMagnitude > 1e-4f) f.Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        int FreePadNear(PondPlants pp, LookProfile D, Frog f, Vector3 near, float reach, Vector3? her, float keepAway)
        {
            int best = -1; float bestD = float.MaxValue;
            for (int i = 0; i < pp.Pads.Count; i++)
            {
                var p = pp.Pads[i];
                if (p.Pond != f.Pond || i == f.Pad || PadTaken(i, f)) continue;
                var at = new Vector3(p.Home.x, near.y, p.Home.y);
                float d = Vector3.Distance(at, near);
                if (reach > 0f && d > reach) continue;
                if (her.HasValue) { Vector3 h = her.Value - at; h.y = 0f; if (h.magnitude < keepAway) continue; }
                float score = reach > 0f ? d : -d;   // a hop takes the nearest; surfacing takes the farthest from where it hid
                if (score < bestD) { bestD = score; best = i; }
            }
            return best;
        }

        void Dive(Frog f, LookProfile D, Vector3 her)
        {
            var s = D.Ponds != null && f.Pond < D.Ponds.Count ? D.Ponds[f.Pond] : null;
            Vector2 centre = s != null ? s.Center : new Vector2(f.Pos.x, f.Pos.z);
            Vector3 to = DiveSpot(f.Pos, her, D.FrogDiveLeap, centre, p => WaterPonds.Covers(p.x, p.y, -0.15f));
            to.y = f.Pos.y - 0.02f;
            StartJump(f, to, -1, D.FrogDiveHeight, D.FrogDiveSeconds);
            Dives++;
        }

        void Land(Frog f, PondPlants pp, LookProfile D)
        {
            var w = Wading.Instance;
            if (f.ToPad < 0)
            {
                f.State = State.Hidden; f.HideLeft = R(D.FrogHide);
                if (w != null) { w.Splash(f.To, 6, 0.6f); w.AddRing(f.To + Vector3.up * 0.01f, 0.45f); }
            }
            else
            {
                f.State = State.Sit; f.Pad = f.ToPad;
                f.NextHop = Time.time + R(D.FrogHopEvery);
                if (w != null) w.AddRing(f.To, 0.3f);
            }
            f.ToPad = -1;
        }

        bool Surface(Frog f, PondPlants pp, LookProfile D, Vector3? her)
        {
            int pad = FreePadNear(pp, D, f, f.To, 0f, her, D.FrogStartle + 1f);
            if (pad < 0) return false;
            f.State = State.Sit; f.Pad = pad; f.Pop = 0f; f.Yaw = R(0f, 360f);
            f.NextHop = Time.time + R(D.FrogHopEvery); f.NextCroak = Time.time + R(D.FrogCroakEvery);
            var p = pp.Pads[pad];
            if (Wading.Instance != null) Wading.Instance.AddRing(new Vector3(p.Home.x, p.Y, p.Home.y), 0.4f);
            Surfaced++;
            return true;
        }

        void LateUpdate()
        {
            var D = Data;
            Drawn = 0;
            var pp = PondPlants.Instance;
            if (pp == null || !D.PondFrogsEnabled || !D.PondPlantsEnabled || !D.WaterEnabled || pp.Pads.Count == 0) { if (_frogs.Count > 0) _frogs.Clear(); _layoutSeen = -1; return; }
            if (_layoutSeen != pp.Layouts) Reset(pp, D);
            if (_frogs.Count == 0) return;

            _findPlayer -= Time.unscaledDeltaTime;
            if (_player == null && _findPlayer <= 0f)
            {
                _findPlayer = 2f;
                var pc = FindAnyObjectByType<Morion.Player.PlayerController>();
                if (pc != null) _player = pc.transform;
            }
            Vector3? her = ThreatForTest ?? (_player != null ? _player.position : (Vector3?)null);
            float dt = Time.deltaTime, now = Time.time;
            var motes = AmbientMotes.Instance;
            float night = motes != null ? motes.Night : 0f;

            foreach (var f in _frogs)
            {
                switch (f.State)
                {
                    case State.Sit:
                    {
                        if (f.Pad < 0 || f.Pad >= pp.Pads.Count) { f.State = State.Hidden; f.HideLeft = R(D.FrogHide); break; }
                        var pos = PondPlants.PadPose(pp.Pads[f.Pad], D, now, out _);
                        f.Pos = pos + Vector3.up * 0.004f;
                        f.Pop = Mathf.Min(1f, f.Pop + dt / 0.3f);
                        f.Pitch = Mathf.Lerp(f.Pitch, 0f, 1f - Mathf.Exp(-10f * dt));
                        Vector3 toHer = her.HasValue ? her.Value - f.Pos : Vector3.one * 999f; toHer.y = 0f;
                        if (toHer.magnitude < D.FrogStartle) { Dive(f, D, her.Value); break; }
                        if (f.CroakT >= 0f)
                        {
                            f.CroakT += dt;
                            float u = f.CroakT / Mathf.Max(0.1f, D.FrogCroakSeconds);
                            f.Throat = ThroatAt(u, D.FrogCroakPuff);
                            if (u >= 1f) { f.CroakT = -1f; f.Throat = 1f; f.NextCroak = now + R(D.FrogCroakEvery) / (1f + night); }
                        }
                        else if (now >= f.NextCroak) { f.CroakT = 0f; Croaks++; }
                        else if (now >= f.NextHop)
                        {
                            int to = FreePadNear(pp, D, f, f.Pos, D.FrogHopReach, her, D.FrogStartle);
                            if (to >= 0)
                            {
                                var target = PondPlants.PadPose(pp.Pads[to], D, now + D.FrogHopSeconds, out _) + Vector3.up * 0.004f;
                                StartJump(f, target, to, D.FrogHopHeight, D.FrogHopSeconds);
                                Hops++;
                            }
                            else f.NextHop = now + R(D.FrogHopEvery) * 0.5f;
                        }
                        break;
                    }
                    case State.Jump:
                    {
                        f.JumpT += dt;
                        float u = f.JumpT / f.JumpDur;
                        f.Pos = ArcAt(f.From, f.To, f.JumpHeight, u);
                        f.Pitch = Mathf.Lerp(-35f, 30f, Mathf.Clamp01(u));
                        if (u >= 1f) Land(f, pp, D);
                        break;
                    }
                    case State.Hidden:
                        f.HideLeft -= dt;
                        if (f.HideLeft <= 0f && !Surface(f, pp, D, her)) f.HideLeft = 1.5f;
                        break;
                }
            }
            Draw(D, now);
        }

        void Draw(LookProfile D, float now)
        {
            if (_body == null) BuildMeshes();
            if (_bodyMat == null) _bodyMat = LitMat("FrogMat", 0.55f);
            if (_eyeMat == null) _eyeMat = LitMat("FrogEyeMat", 0.85f);
            if (_throatMat == null) _throatMat = LitMat("FrogThroatMat", 0.4f);
            if (_bodyMat == null) return;
            Tint(_bodyMat, D.FrogColor); Tint(_eyeMat, D.FrogEyeColor); Tint(_throatMat, D.FrogThroatColor);
            var cam = UnityEngine.Camera.main;
            var rpB = new RenderParams(_bodyMat) { shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, layer = gameObject.layer, camera = cam };
            var rpE = new RenderParams(_eyeMat ?? _bodyMat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, layer = gameObject.layer, camera = cam };
            var rpT = new RenderParams(_throatMat ?? _bodyMat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, layer = gameObject.layer, camera = cam };
            float size = Mathf.Max(0.02f, D.FrogSize);
            foreach (var f in _frogs)
            {
                if (f.State == State.Hidden) continue;
                float breath = f.State == State.Sit ? 1f + 0.03f * Mathf.Sin((now + f.Breath) * 3.1f) : 1f;
                float stretch = f.State == State.Jump ? 1f + 0.3f * Mathf.Sin(Mathf.Clamp01(f.JumpT / f.JumpDur) * Mathf.PI) : 1f;
                float pop = Mathf.Lerp(0.6f, 1f, f.Pop);
                var rot = Quaternion.Euler(f.Pitch, f.Yaw, 0f);
                var scale = new Vector3(size / stretch * pop, size * breath / stretch * pop, size * stretch * pop);
                var m = Matrix4x4.TRS(f.Pos, rot, scale);
                Graphics.RenderMesh(rpB, _body, 0, m);
                Graphics.RenderMesh(rpE, _eyes, 0, m);
                Drawn += 2;
                if (f.State == State.Sit && f.Throat > 1.01f)
                {
                    float r = 0.13f * f.Throat;
                    var tm = m * Matrix4x4.TRS(new Vector3(0f, 0.17f, 0.52f), Quaternion.identity, Vector3.one * r);
                    Graphics.RenderMesh(rpT, _throat, 0, tm);
                    Drawn++;
                }
            }
        }

        // ---- self-test hooks ----------------------------------------------------------------------------------
        internal void CroakForTest(Frog f) { if (f.State == State.Sit) { f.CroakT = 0f; Croaks++; } }
        internal bool HopForTest(Frog f)
        {
            var pp = PondPlants.Instance; var D = Data;
            if (pp == null || f.State != State.Sit) return false;
            int to = FreePadNear(pp, D, f, f.Pos, D.FrogHopReach, null, 0f);
            if (to < 0) return false;
            StartJump(f, PondPlants.PadPose(pp.Pads[to], D, Time.time + D.FrogHopSeconds, out _) + Vector3.up * 0.004f, to, D.FrogHopHeight, D.FrogHopSeconds);
            Hops++;
            return true;
        }
        internal bool SurfaceForTest(Frog f)
        {
            var pp = PondPlants.Instance;
            return pp != null && f.State == State.Hidden && Surface(f, pp, Data, ThreatForTest);
        }
    }
}
