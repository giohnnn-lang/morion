using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // GROUND_DEBRIS: wherever the ground splits (GroundCrack: the boss's slam, her ultimate, her charged slash) solid
    // chips of earth and stone burst up out of it: each a small faceted rock, lit like the world around it, thrown up
    // and out from the centre and tumbling as it flies. Each lands, bounces once or twice losing most of its speed,
    // rests a moment and sinks into the ground. Rocks are a few shared meshes built once (an icosahedron pushed in
    // and out per corner, flat shaded); pieces are pooled, so a blow makes no garbage. Game time, so hit stop holds
    // them in the air. Numbers: LookProfile.Debris*.
    public class GroundDebris : MonoBehaviour
    {
        class Chip
        {
            public Transform T; public MeshRenderer R; public MeshFilter F;
            public Vector3 Pos, Vel, SpinAxis; public float Spin, Age, Life, Ground, Size;
            public int Bounces; public bool Resting; public Quaternion Rot;
        }

        public static GroundDebris Instance { get; private set; }
        public static int Thrown { get; private set; }        // chips thrown in all
        public static int Throws { get; private set; }        // blows that threw any
        public static int BouncesSeen { get; private set; }   // landings that bounced
        public static int Settled { get; private set; }       // chips that came to rest
        public int LiveCount => _live.Count;

        readonly List<Chip> _live = new();
        readonly Stack<Chip> _pool = new();
        static Mesh[] _rocks;
        static Material _mat;
        MaterialPropertyBlock _mpb;

        static LookProfile Look => Morion.UiSkin.Look;

        // ---- pure rules ----
        // How many chips a crack of `radius` m throws.
        public static int DebrisCount(float radius, float perMeter, int min, int max)
        {
            int lo = Mathf.Max(0, min), hi = Mathf.Max(lo, max);
            return Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(0f, radius) * Mathf.Max(0f, perMeter)), lo, hi);
        }

        // One step of flight: gravity, then the ground at `ground`. Landing moving down bounces it back up at `bounce`
        // of its speed with `friction` of its sideways speed kept; too slow a bounce (below `restSpeed`) leaves it
        // lying there. Returns 1 for a bounce, 2 for coming to rest, 0 otherwise.
        public static int DebrisStep(ref Vector3 pos, ref Vector3 vel, float dt, float gravity, float ground, float bounce, float friction, float restSpeed)
        {
            vel.y -= Mathf.Max(0f, gravity) * dt;
            pos += vel * dt;
            if (pos.y > ground || vel.y > 0f) return 0;
            pos.y = ground;
            float up = -vel.y * Mathf.Clamp01(bounce);
            float keep = Mathf.Clamp01(friction);
            vel = new Vector3(vel.x * keep, up, vel.z * keep);
            if (up < Mathf.Max(0f, restSpeed)) { vel = Vector3.zero; return 2; }
            return 1;
        }

        // Its size share at `age` of `life`: whole until the last `sink` s, then shrinking into the ground to 0.
        public static float DebrisShrink(float age, float life, float sink)
        {
            float s = Mathf.Max(0.01f, sink);
            float k = (age - (life - s)) / s;
            if (k <= 0f) return 1f;
            if (k >= 1f) return 0f;
            return 1f - k * k;
        }

        // Launch velocity for a chip going out along `dir` (flat, unit): `outSpeed` sideways and `upSpeed` up.
        public static Vector3 DebrisLaunch(Vector3 dir, float outSpeed, float upSpeed)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-6f) dir = Vector3.forward;
            dir.Normalize();
            return dir * Mathf.Max(0f, outSpeed) + Vector3.up * Mathf.Max(0f, upSpeed);
        }

        // ---- throwing ----
        // A crack opened at `point` on ground facing `normal`, reaching `radius`: throw its chips. Returns how many.
        public static int Throw(Vector3 point, Vector3 normal, float radius)
        {
            var L = Look;
            if (L == null || !L.DebrisEnabled) return 0;
            int n = DebrisCount(radius, L.DebrisPerMeter, L.DebrisMin, L.DebrisMax);
            if (n <= 0) return 0;
            var self = Ensure();
            if (self == null) return 0;
            return self.Spawn(L, point, normal, radius, n);
        }

        static GroundDebris Ensure()
        {
            if (Instance != null) return Instance;
            if (Rocks() == null || Mat() == null) return null;
            var go = new GameObject("GroundDebris");
            return Instance = go.AddComponent<GroundDebris>();
        }

        int Spawn(LookProfile L, Vector3 point, Vector3 normal, float radius, int n)
        {
            int cap = Mathf.Max(1, L.DebrisCap);
            int made = 0;
            float seed = Mathf.Repeat(point.x * 0.731f + point.z * 0.377f, 1f) * 360f;
            for (int i = 0; i < n; i++)
            {
                while (_live.Count >= cap) Retire(0);
                var c = _pool.Count > 0 ? _pool.Pop() : NewChip();
                if (c == null) break;
                float a = (seed + i * (360f / n) + Random.Range(-18f, 18f)) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float from = Random.Range(0.1f, 0.45f) * Mathf.Max(0.2f, radius);
                c.Pos = point + dir * from + normal * 0.05f;
                c.Ground = point.y;
                c.Vel = DebrisLaunch(dir, Random.Range(L.DebrisOutSpeed.x, L.DebrisOutSpeed.y), Random.Range(L.DebrisUpSpeed.x, L.DebrisUpSpeed.y));
                c.SpinAxis = Random.onUnitSphere;
                c.Spin = Random.Range(0.4f, 1f) * L.DebrisSpinDeg;
                c.Rot = Random.rotation;
                c.Size = Random.Range(L.DebrisSize.x, L.DebrisSize.y);
                c.Age = 0f; c.Bounces = 0; c.Resting = false;
                c.Life = Mathf.Max(0.3f, L.DebrisLife * Random.Range(0.85f, 1.15f));
                c.F.sharedMesh = _rocks[(i + Mathf.FloorToInt(seed)) % _rocks.Length];
                float j = Random.Range(-1f, 1f) * L.DebrisColorJitter;
                Color col = L.DebrisColor * (1f + j); col.a = 1f;
                if (Random.value < Mathf.Clamp01(L.DebrisStoneShare)) col = Color.Lerp(col, L.DebrisStoneColor, 0.8f);
                _mpb ??= new MaterialPropertyBlock();
                _mpb.SetColor("_BaseColor", col);
                _mpb.SetColor("_Color", col);
                c.R.SetPropertyBlock(_mpb);
                c.T.gameObject.SetActive(true);
                Place(c, 1f);
                _live.Add(c);
                made++;
            }
            if (made > 0) { Thrown += made; Throws++; }
            return made;
        }

        Chip NewChip()
        {
            var go = new GameObject("DebrisChip");
            go.transform.SetParent(transform, false);
            var c = new Chip { T = go.transform, F = go.AddComponent<MeshFilter>(), R = go.AddComponent<MeshRenderer>() };
            c.R.sharedMaterial = _mat;
            c.R.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            c.R.receiveShadows = true;
            go.SetActive(false);
            return c;
        }

        void Retire(int i)
        {
            var c = _live[i];
            _live.RemoveAt(i);
            if (c.T != null) { c.T.gameObject.SetActive(false); _pool.Push(c); }
        }

        void Place(Chip c, float share)
        {
            float s = c.Size * share;
            c.T.SetPositionAndRotation(c.Pos + Vector3.up * s * 0.5f, c.Rot);
            c.T.localScale = Vector3.one * s;
        }

        void Update()
        {
            var L = Look;
            float dt = Time.deltaTime;
            if (dt <= 0f || L == null) return;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var c = _live[i];
                if (c.T == null) { _live.RemoveAt(i); continue; }
                c.Age += dt;
                if (c.Age >= c.Life || !L.DebrisEnabled) { Retire(i); continue; }
                if (!c.Resting)
                {
                    int r = DebrisStep(ref c.Pos, ref c.Vel, dt, L.DebrisGravity, c.Ground, L.DebrisBounce, L.DebrisFriction, L.DebrisRestSpeed);
                    if (r == 1) { c.Bounces++; BouncesSeen++; c.Spin *= 0.55f; }
                    else if (r == 2) { c.Resting = true; Settled++; c.Spin = 0f; }
                    if (c.Spin > 0f) c.Rot = Quaternion.AngleAxis(c.Spin * dt, c.SpinAxis) * c.Rot;
                }
                Place(c, DebrisShrink(c.Age, c.Life, L.DebrisSink));
            }
        }

        // ---- shared rock meshes and material ----
        static Mesh[] Rocks()
        {
            if (_rocks != null) return _rocks;
            var L = Look;
            int kinds = L != null ? Mathf.Clamp(L.DebrisShapes, 1, 6) : 3;
            float bump = L != null ? Mathf.Clamp01(L.DebrisBump) : 0.3f;
            _rocks = new Mesh[kinds];
            for (int k = 0; k < kinds; k++) _rocks[k] = RockMesh(1000 + k * 37, bump);
            return _rocks;
        }

        // A unit-sized faceted rock: the 12 corners of an icosahedron pushed in and out by up to `bump`, squashed a
        // little in height, every face flat shaded.
        public static Mesh RockMesh(int seed, float bump)
        {
            var rng = new System.Random(seed);
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var p = new Vector3[]
            {
                new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0),
                new(0, -1, t), new(0, 1, t), new(0, -1, -t), new(0, 1, -t),
                new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1)
            };
            float squash = 0.65f + 0.2f * (float)rng.NextDouble();
            for (int i = 0; i < p.Length; i++)
            {
                float r = 1f + ((float)rng.NextDouble() * 2f - 1f) * bump;
                var v = p[i].normalized * r * 0.5f;
                v.y *= squash;
                p[i] = v;
            }
            int[] f =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };
            var verts = new Vector3[f.Length];
            var tris = new int[f.Length];
            for (int i = 0; i < f.Length; i++) { verts[i] = p[f[i]]; tris[i] = i; }
            var m = new Mesh { name = "DebrisRock" };
            m.vertices = verts;
            m.triangles = tris;
            m.RecalculateNormals();   // no shared corners: each face keeps its own normal
            m.RecalculateBounds();
            return m;
        }

        static Material Mat()
        {
            if (_mat != null) return _mat;
            var sh = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) return null;
            _mat = new Material(sh) { name = "DebrisRock", enableInstancing = true };
            if (_mat.HasProperty("_Smoothness")) _mat.SetFloat("_Smoothness", 0.08f);
            if (_mat.HasProperty("_SpecularHighlights")) _mat.SetFloat("_SpecularHighlights", 0f);
            return _mat;
        }

        // read-outs for the self-test
        internal float LowestChipForTest(out float highest)
        {
            float lo = float.MaxValue; highest = float.MinValue;
            foreach (var c in _live) { lo = Mathf.Min(lo, c.Pos.y - c.Ground); highest = Mathf.Max(highest, c.Pos.y - c.Ground); }
            return _live.Count > 0 ? lo : 0f;
        }
        internal int ShapesForTest => _rocks != null ? _rocks.Length : 0;
        internal void ClearForTest() { while (_live.Count > 0) Retire(0); }
    }
}
