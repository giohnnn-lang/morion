using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Morion.Combat;
using Morion.Data;

namespace Morion.Systems
{
    // A few butterflies flutter between spots near the heroine by day, preferring the flower meadows
    // (GrassField.InMeadow), bobbing with each wing beat and scattering when she comes close. Each wing pair is
    // two leaf-shaped quads (fore and hind wing) drawn with the drifting-leaf material (Resources/MorionFeel/
    // MoteLeaf, Art/Shaders/MorionMote, alpha blended); the left side is the right side mirrored. Count fades
    // with AmbientMotes.Night. Tunables: LookProfile.Butterfly*. Boots itself; no scene edit.
    public partial class Butterflies : MonoBehaviour
    {
        public static Butterflies Instance { get; private set; }

        public partial class Fly
        {
            public Vector3 Pos, Vel, Target;
            public float Phase, Flap, Scale, BaseY;
            public int Colour;
            public bool Fleeing;
        }

        readonly List<Fly> _flies = new List<Fly>();
        Mesh[] _wings;
        Color[] _wingColours;
        Material _mat;
        Transform _player;
        float _playerScan;

        public IReadOnlyList<Fly> Flies => _flies;
        public int ActiveCount { get; private set; }
        public Transform Player => _player;

        LookProfile Data => LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : (_fallback ??= LookProfile.LoadOrDefault());
        LookProfile _fallback;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("Butterflies").AddComponent<Butterflies>();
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
            if (_wings != null) foreach (var m in _wings) if (m != null) Destroy(m);
        }

        // One side's wings in the XZ plane, x outward from the body, z forward: a big forewing swept forward and
        // a smaller hindwing swept back. uv.x runs along each wing so the leaf shape points outward.
        static Mesh WingMesh(Color c)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var col = new List<Color>(); var t = new List<int>();
            void Wing(float len, float width, float sweepDeg)
            {
                var rot = Quaternion.Euler(0f, -sweepDeg, 0f);
                int i0 = v.Count;
                v.Add(rot * new Vector3(0f, 0f, -width * 0.5f)); v.Add(rot * new Vector3(len, 0f, -width * 0.5f));
                v.Add(rot * new Vector3(0f, 0f, width * 0.5f)); v.Add(rot * new Vector3(len, 0f, width * 0.5f));
                uv.Add(new Vector2(0.12f, 0f)); uv.Add(new Vector2(1f, 0f)); uv.Add(new Vector2(0.12f, 1f)); uv.Add(new Vector2(1f, 1f));
                for (int k = 0; k < 4; k++) col.Add(c);
                t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 1); t.Add(i0 + 1); t.Add(i0 + 2); t.Add(i0 + 3);
            }
            Wing(1f, 0.8f, 28f);                         // forewing, swept forward
            Wing(0.72f, 0.62f, -32f);                    // hindwing, swept back
            var m = new Mesh { name = "ButterflyWings" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(col); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 2.5f);
            return m;
        }

        void EnsureWings(LookProfile D)
        {
            var cols = D.ButterflyColors != null && D.ButterflyColors.Length > 0 ? D.ButterflyColors : new[] { Color.white };
            bool same = _wingColours != null && _wingColours.Length == cols.Length;
            if (same) for (int i = 0; i < cols.Length; i++) if (_wingColours[i] != cols[i]) { same = false; break; }
            if (same && _wings != null) return;
            if (_wings != null) foreach (var m in _wings) if (m != null) Destroy(m);
            _wingColours = (Color[])cols.Clone();
            _wings = new Mesh[cols.Length];
            for (int i = 0; i < cols.Length; i++) _wings[i] = WingMesh(cols[i]);
        }

        // A spot near the heroine, in a meadow if one of a few tries lands in one, on dry ground.
        public static bool PickSpot(Vector3 around, LookProfile D, out Vector3 spot, out float groundY)
        {
            spot = around; groundY = around.y;
            Vector3 fallback = default; float fallbackY = 0f; bool haveFallback = false;
            for (int i = 0; i < 12; i++)
            {
                Vector2 c = Random.insideUnitCircle * D.ButterflyRadius;
                float x = around.x + c.x, z = around.z + c.y;
                if (WaterPonds.Covers(x, z, 0.5f)) continue;
                if (!WaterPonds.GroundHeight(x, z, out float gy)) continue;
                var p = new Vector3(x, gy + Random.Range(D.ButterflyHeight.x, D.ButterflyHeight.y), z);
                if (GrassField.InMeadow(x, z, D)) { spot = p; groundY = gy; return true; }
                if (!haveFallback) { fallback = p; fallbackY = gy; haveFallback = true; }
            }
            if (haveFallback) { spot = fallback; groundY = fallbackY; return true; }
            return false;
        }

        void Update()
        {
            var D = Data;
            _playerScan -= Time.unscaledDeltaTime;
            if (_player == null && _playerScan <= 0f)
            {
                _playerScan = 1f;
                foreach (var c in FindObjectsByType<Combatant>(FindObjectsSortMode.None)) if (c.IsPlayer) { _player = c.transform; break; }
            }
            if (_player == null || !D.ButterfliesEnabled || _mat == null) { _flies.Clear(); ActiveCount = 0; return; }
            EnsureWings(D);

            var motes = AmbientMotes.Instance;
            float day = 1f - (motes != null ? motes.Night : 0f);
            int want = Mathf.RoundToInt(D.ButterflyCount * Mathf.SmoothStep(0f, 1f, (day - 0.4f) / 0.4f));
            Vector3 hp = _player.position;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            while (_flies.Count < D.ButterflyCount)
            {
                if (!PickSpot(hp, D, out var at, out float gy)) break;
                var f = new Fly { Pos = at, Target = at, BaseY = gy, Phase = Random.value * 10f, Colour = _flies.Count, Scale = 0f };
                PickSpot(hp, D, out f.Target, out f.BaseY);
                _flies.Add(f);
            }
            while (_flies.Count > D.ButterflyCount) _flies.RemoveAt(_flies.Count - 1);

            ActiveCount = 0;
            float r = D.ButterflyRadius;
            for (int i = 0; i < _flies.Count; i++)
            {
                var f = _flies[i];
                bool shown = i < want;
                f.Scale = Mathf.MoveTowards(f.Scale, shown ? 1f : 0f, dt * 1.5f);
                if (f.Scale > 0.01f) ActiveCount++;
                EaseRest(f, D, dt);

                // left behind: reappear near the heroine (while folded away, so nobody sees the jump)
                Vector3 off = f.Pos - hp; off.y = 0f;
                if (off.magnitude > r * 1.4f && PickSpot(hp, D, out var re, out float rgy)) { f.Pos = re; f.Target = re; f.BaseY = rgy; f.Scale = 0f; }

                Vector3 toHero = f.Pos - hp; toHero.y = 0f;
                bool darting = DartStep(f, D, dt);              // Butterflies.Dart: a creature sprang at it
                f.Fleeing = (toHero.magnitude < D.ButterflyFleeRadius && !f.Perched) || darting;   // Butterflies.Perch: not from her while on her
                if (f.Fleeing)
                {
                    f.RestLeft = 0f;                             // startled off its flower
                    if (f.Perched) PerchDrop(f);                 // Butterflies.Perch: startled off her too
                    Vector3 away = toHero.sqrMagnitude > 1e-4f ? toHero.normalized : Random.insideUnitSphere;
                    if (darting) away = f.DartAway;
                    f.Target = f.Pos + away * (darting ? D.ButterflyDartDistance : 4f) + Vector3.up * (darting ? D.ButterflyDartLift : 0.8f);
                    if (WaterPonds.GroundHeight(f.Target.x, f.Target.z, out float tgy)) f.BaseY = tgy;
                }
                else if (PerchStep(f, D, dt)) continue;          // landing on / sitting on the heroine (Butterflies.Perch)
                else if (RestStep(f, D, dt)) continue;           // sitting on a flower (Butterflies.Rest)
                else if ((f.Target - f.Pos).magnitude < 0.4f || Random.value < dt * 0.15f)
                {
                    if ((f.Target - f.Pos).magnitude >= 0.4f || !StartRest(f, D)) PickSpot(hp, D, out f.Target, out f.BaseY);
                }

                // steer: smooth turn toward the target, faster when fleeing, little up-bob with each wing beat
                float speed = D.ButterflySpeed * (f.Fleeing ? 2.4f : 1f);
                Vector3 desired = (f.Target - f.Pos).normalized * speed;
                f.Vel = Vector3.Lerp(f.Vel, desired, 1f - Mathf.Exp(-D.ButterflyTurn * dt));
                f.Phase += dt * D.ButterflyFlapHz * Mathf.PI * 2f;
                f.Flap = Mathf.Sin(f.Phase);
                Vector3 bob = Vector3.up * (Mathf.Max(0f, f.Flap) * 0.6f - 0.25f) * dt;
                Vector3 prev = f.Pos;
                f.Pos += f.Vel * dt + bob;
                // BaseY is the ground under the target. On the way there the ground right below can be higher (a
                // slope, a low rock): rise over it. Something taller than its band (a trunk, a wall): don't fly
                // into it; turn back and pick another spot.
                float floor = float.NegativeInfinity;
                if (WaterPonds.GroundHeight(f.Pos.x, f.Pos.z, out float under))
                {
                    floor = under + Mathf.Max(0.15f, D.ButterflyHeight.x * 0.6f);
                    if (floor > f.BaseY + D.ButterflyHeight.y + 1.2f)
                    {
                        f.Pos.x = prev.x; f.Pos.z = prev.z;
                        f.Vel = -f.Vel * 0.5f;
                        PickSpot(hp, D, out f.Target, out f.BaseY);
                        floor = WaterPonds.GroundHeight(f.Pos.x, f.Pos.z, out float back) ? back + Mathf.Max(0.15f, D.ButterflyHeight.x * 0.6f) : float.NegativeInfinity;
                    }
                }
                float lo = Mathf.Max(f.BaseY + D.ButterflyHeight.x * 0.6f, floor);
                float hi = Mathf.Max(f.BaseY + D.ButterflyHeight.y + 1.2f, lo);
                f.Pos.y = Mathf.Clamp(f.Pos.y, lo, hi);
            }
            Draw(D);
        }

        void Draw(LookProfile D)
        {
            var rp = new RenderParams(_mat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
            foreach (var f in _flies)
            {
                if (f.Scale <= 0.01f) continue;
                Vector3 fwd = f.Vel; fwd.y *= 0.3f;
                if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
                var body = Quaternion.LookRotation(fwd.normalized, Vector3.up);
                float s = D.ButterflySize * 0.5f * f.Scale;
                float fold = FoldOf(f, D);                   // Butterflies.Rest
                var mesh = _wings[f.Colour % _wings.Length];
                var right = Matrix4x4.TRS(f.Pos, body * Quaternion.Euler(0f, 0f, fold), new Vector3(s, s, s));
                var left = Matrix4x4.TRS(f.Pos, body * Quaternion.Euler(0f, 0f, -fold), new Vector3(-s, s, s));
                Graphics.RenderMesh(rp, mesh, 0, right);
                Graphics.RenderMesh(rp, mesh, 0, left);
            }
        }
    }
}
