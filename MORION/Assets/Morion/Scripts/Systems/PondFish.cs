using UnityEngine;
using UnityEngine.Rendering;
using Morion.Combat;
using Morion.Data;

namespace Morion.Systems
{
    // Now and then a small fish leaps out of the pond nearest the heroine and drops back in: a splash and a
    // small ring where it leaves, an arc with its body following the curve and its tail flicking, and a bigger
    // splash and ring where it falls back (Wading.Splash). One leap at a time, never right next to her, half as
    // often at night. The fish is three leaf-shaped quads (a dark-backed, pale-bellied side view, a thin top view
    // and a tail) drawn with the drifting-leaf material (Resources/MorionFeel/MoteLeaf), so there are no assets
    // or objects. Tunables: LookProfile.PondFish*. Boots itself; no scene edit.
    public class PondFish : MonoBehaviour
    {
        public static PondFish Instance { get; private set; }

        Mesh[] _bodies, _tails; PondFishLook[] _looks;
        Material _mat;
        Transform _player;
        float _playerScan, _next = -1f;

        // the leap in flight
        public bool Leaping { get; private set; }
        public Vector3 Start { get; private set; }
        public Vector3 End { get; private set; }
        public Vector3 Pos { get; private set; }
        public float Peak { get; private set; }       // highest point so far above the water, this leap
        public float Elapsed { get; private set; }
        public float Duration { get; private set; }
        float _height, _length; int _look;

        public int Leaps { get; private set; }
        // the last splash (leaving or falling back in): where, when, and a count of them
        public Vector3 LastSplashAt { get; private set; }
        public float LastSplashTime { get; private set; } = -99f;
        public int Splashes { get; private set; }
        public int Landed { get; private set; }
        public float Surface { get; private set; }
        public Transform Player => _player;
        // Tests: choose the pond as if the heroine stood here (she is still kept away from).
        public Vector3? FocusForTest;

        LookProfile Data => LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : (_fallback ??= LookProfile.LoadOrDefault());
        LookProfile _fallback;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("PondFish").AddComponent<PondFish>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _mat = Resources.Load<Material>("MorionFeel/MoteLeaf");
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            FreeMeshes();
        }

        void FreeMeshes()
        {
            if (_bodies != null) foreach (var m in _bodies) if (m != null) Destroy(m);
            if (_tails != null) foreach (var m in _tails) if (m != null) Destroy(m);
            _bodies = null; _tails = null;
        }

        // Length 1 along +z: a side view (back colour on top, belly below) and a thin top view, crossed.
        static Mesh BodyMesh(PondFishLook k)
        {
            var m = new Mesh { name = "PondFishBody" };
            Color back = k.Back, belly = k.Belly; back.a = belly.a = 1f;
            m.SetVertices(new[]
            {
                new Vector3(0f, -0.13f, -0.5f), new Vector3(0f, -0.13f, 0.5f), new Vector3(0f, 0.13f, -0.5f), new Vector3(0f, 0.13f, 0.5f),
                new Vector3(-0.07f, 0.02f, -0.5f), new Vector3(-0.07f, 0.02f, 0.5f), new Vector3(0.07f, 0.02f, -0.5f), new Vector3(0.07f, 0.02f, 0.5f),
            });
            // uv.x runs along the leaf so its points sit at nose and tail
            m.SetUVs(0, new[]
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f),
            });
            m.SetColors(new[] { belly, belly, back, back, back, back, back, back });
            m.SetTriangles(new[] { 0, 2, 1, 1, 2, 3, 4, 6, 5, 5, 6, 7 }, 0);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 2f);
            return m;
        }

        // A tail fin behind the body: a short upright leaf from z=0 back to z=-1.
        static Mesh TailMesh(Color c)
        {
            c.a = 1f;
            var m = new Mesh { name = "PondFishTail" };
            m.SetVertices(new[] { new Vector3(0f, -0.3f, 0f), new Vector3(0f, -0.3f, -1f), new Vector3(0f, 0.3f, 0f), new Vector3(0f, 0.3f, -1f) });
            m.SetUVs(0, new[] { new Vector2(0.35f, 0f), new Vector2(1f, 0f), new Vector2(0.35f, 1f), new Vector2(1f, 1f) });
            m.SetColors(new[] { c, c, c, c });
            m.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 2f);
            return m;
        }

        void EnsureMeshes(LookProfile D)
        {
            var looks = D.PondFishLooks != null && D.PondFishLooks.Length > 0 ? D.PondFishLooks
                      : new[] { new PondFishLook { Back = new Color(0.3f, 0.38f, 0.42f), Belly = new Color(0.85f, 0.9f, 0.88f) } };
            bool same = _bodies != null && _tails != null && _looks != null && _looks.Length == looks.Length;
            if (same) for (int i = 0; i < looks.Length; i++) if (_looks[i].Back != looks[i].Back || _looks[i].Belly != looks[i].Belly) { same = false; break; }
            if (same) return;
            FreeMeshes();
            _looks = (PondFishLook[])looks.Clone();
            _bodies = new Mesh[looks.Length];
            _tails = new Mesh[looks.Length];
            for (int i = 0; i < looks.Length; i++) { _bodies[i] = BodyMesh(looks[i]); _tails[i] = TailMesh(looks[i].Back); }
        }

        // The pond whose shore is nearest the point, within PondFishRange.
        public static int NearestPond(Vector3 p, LookProfile D)
        {
            if (!D.WaterEnabled || D.Ponds == null) return -1;
            int best = -1; float bestD = D.PondFishRange;
            for (int i = 0; i < D.Ponds.Count; i++)
            {
                var s = D.Ponds[i];
                if (s == null) continue;
                float d = new Vector2(p.x - s.Center.x, p.z - s.Center.y).magnitude - s.Radius;
                if (d <= bestD) { bestD = d; best = i; }
            }
            return best;
        }

        static float SurfaceOf(PondSpec s, LookProfile D) =>
            (WaterPonds.GroundHeight(s.Center.x, s.Center.y, out float gy) ? gy : 0f) + D.WaterLift + 0.012f;

        // Is (x, z) at least `inset` inside this pond's shore?
        static bool Inside(PondSpec s, float x, float z, float inset)
        {
            float dx = x - s.Center.x, dz = z - s.Center.y;
            return Mathf.Sqrt(dx * dx + dz * dz) <= WaterPonds.ShoreRadius(s, Mathf.Atan2(dz, dx)) - inset;
        }

        // Starts a leap in this pond: a start and an end both inside the shore and away from her. False if none fits.
        bool TryLeap(PondSpec s, Vector3 hero, LookProfile D)
        {
            float surface = SurfaceOf(s, D);
            float inset = Mathf.Max(0f, D.PondFishInset), keep = Mathf.Max(0f, D.PondFishKeepAway);
            for (int i = 0; i < 10; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                float r = Mathf.Sqrt(Random.value) * Mathf.Max(0f, s.Radius - inset);
                var st = new Vector3(s.Center.x + Mathf.Cos(a) * r, surface, s.Center.y + Mathf.Sin(a) * r);
                float h = Random.value * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(h), 0f, Mathf.Sin(h));
                var en = st + dir * Random.Range(D.PondFishDistance.x, D.PondFishDistance.y);
                if (!Inside(s, st.x, st.z, inset) || !Inside(s, en.x, en.z, inset)) continue;
                if (new Vector2(st.x - hero.x, st.z - hero.z).magnitude < keep || new Vector2(en.x - hero.x, en.z - hero.z).magnitude < keep) continue;
                Begin(st, en, surface, D);
                return true;
            }
            return false;
        }

        void Begin(Vector3 st, Vector3 en, float surface, LookProfile D)
        {
            Surface = surface;
            Start = st; End = en; Pos = st;
            _height = Random.Range(D.PondFishHeight.x, D.PondFishHeight.y);
            _length = Random.Range(D.PondFishLength.x, D.PondFishLength.y);
            Duration = Mathf.Max(0.1f, Random.Range(D.PondFishTime.x, D.PondFishTime.y));
            _look = Random.Range(0, 1 << 16);
            Elapsed = 0f; Peak = 0f;
            Leaping = true;
            Leaps++;
            MarkSplash(st);
            if (Wading.Instance != null) Wading.Instance.Splash(st, Mathf.Max(0, D.PondFishDropletsOut), Mathf.Max(0.1f, D.PondFishRingOut));
        }

        // Tests: leap now in this pond, if a leap fits away from her; or make the next scheduled leap due now.
        public bool LeapForTest(int pond)
        {
            var D = Data;
            if (D.Ponds == null || pond < 0 || pond >= D.Ponds.Count || D.Ponds[pond] == null || _player == null || Leaping) return false;
            return TryLeap(D.Ponds[pond], _player.position, D);
        }
        public void DueNowForTest() => _next = Time.time;
        // Tests: a splash here now (no fish drawn), as if one had just leapt.
        public void SplashForTest(Vector3 at) => MarkSplash(at);

        void MarkSplash(Vector3 at) { LastSplashAt = at; LastSplashTime = Time.time; Splashes++; }

        // Where the fish is at u (0..1) of the leap, and which way its body points.
        public Vector3 ArcAt(float u, out Vector3 tangent)
        {
            Vector3 run = End - Start;
            tangent = run + Vector3.up * (4f * _height * (1f - 2f * u));
            return Start + run * u + Vector3.up * (4f * _height * u * (1f - u));
        }
        public float LeapHeight => _height;

        void Update()
        {
            var D = Data;
            _playerScan -= Time.unscaledDeltaTime;
            if (_player == null && _playerScan <= 0f)
            {
                _playerScan = 1f;
                foreach (var c in FindObjectsByType<Combatant>(FindObjectsSortMode.None)) if (c.IsPlayer) { _player = c.transform; break; }
            }
            if (_player == null || !D.PondFishEnabled || _mat == null) { Leaping = false; return; }
            EnsureMeshes(D);
            float now = Time.time;
            var motes = AmbientMotes.Instance;
            float night = motes != null ? motes.Night : 0f;
            if (_next < 0f) _next = now + Random.Range(D.PondFishInterval.x, D.PondFishInterval.y);

            if (!Leaping && now >= _next)
            {
                _next = now + Random.Range(D.PondFishInterval.x, D.PondFishInterval.y) * (1f + night);
                int pond = NearestPond(FocusForTest ?? _player.position, D);
                if (pond >= 0) TryLeap(D.Ponds[pond], _player.position, D);
            }
            if (!Leaping) return;

            Elapsed += Time.deltaTime;
            float u = Mathf.Clamp01(Elapsed / Duration);
            Pos = ArcAt(u, out var tangent);
            Peak = Mathf.Max(Peak, Pos.y - Surface);
            if (u >= 1f)
            {
                Leaping = false;
                Landed++;
                MarkSplash(End);
                if (Wading.Instance != null) Wading.Instance.Splash(End, Mathf.Max(0, D.PondFishDropletsIn), Mathf.Max(0.1f, D.PondFishRingIn));
                return;
            }
            Draw(D, u, tangent);
        }

        void Draw(LookProfile D, float u, Vector3 tangent)
        {
            if (tangent.sqrMagnitude < 1e-6f) return;
            var rp = new RenderParams(_mat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
            var rot = Quaternion.LookRotation(tangent.normalized, Vector3.up);   // the run keeps it from pointing straight up
            // a little bend in the air: body flicks, tail flicks against it
            float flick = Mathf.Sin(u * Mathf.PI * 2f * Mathf.Max(0.5f, D.PondFishFlicks)) * D.PondFishFlickDeg;
            var bodyRot = rot * Quaternion.Euler(0f, flick * 0.3f, 0f);
            float len = _length;
            Graphics.RenderMesh(rp, _bodies[_look % _bodies.Length], 0, Matrix4x4.TRS(Pos, bodyRot, Vector3.one * len));
            Vector3 tailRoot = Pos + bodyRot * new Vector3(0f, 0f, -0.42f) * len;
            var tailRot = bodyRot * Quaternion.Euler(0f, -flick, 0f);
            Graphics.RenderMesh(rp, _tails[_look % _tails.Length], 0, Matrix4x4.TRS(tailRoot, tailRot, Vector3.one * len * 0.38f));
        }
    }
}
