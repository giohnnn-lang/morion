using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // BOSS_ROCKFALL: one rock the enraged boss brings down (MonsterAI.Rockfall). A disc glows on the ground where it
    // will land, its inner fill growing to the rim as the moment comes; then a craggy rock drops from above, lands
    // with a shake, a dust burst and a dusty dent (Footprints.Scorch), hurts her if she is inside the disc and does
    // not dodge, lies a moment and sinks away. The rock is a faceted, hash-displaced ball, so no two look alike.
    // Spark material for the glow, a lit stone material for the rock, game time. Numbers: CreatureMotionProfile.Rock*.
    public class FallingRock : MonoBehaviour
    {
        const int Seg = 40;
        CreatureMotionProfile _m;
        Combatant _victim;
        Vector3 _ground;
        float _t, _delay, _damage;
        Mesh _disc, _rockMesh;
        Vector3[] _dv; Color[] _dc;
        Transform _rock;
        Vector3 _spin;
        static Material _stone;

        public enum Phase { Waiting, Warn, Fall, Lie, Gone }
        public Phase Now { get; private set; } = Phase.Waiting;
        public bool Hit { get; private set; }
        public bool Dodged { get; private set; }
        public bool Landed { get; private set; }
        public Vector3 Ground => _ground;
        public float RockHeightShown => _rock != null ? _rock.position.y - _ground.y : 0f;
        public int RockVerts => _rockMesh != null ? _rockMesh.vertexCount : 0;

        public static int Spawned { get; private set; }
        public static int Hits { get; private set; }
        public static int Dodges { get; private set; }
        public static int LandedCount { get; private set; }

        // ---- pure rules -------------------------------------------------------------------------------------------
        // Where the rock is t seconds after its warning began: phase and 0..1 progress within it.
        public static Phase PhaseAt(CreatureMotionProfile M, float t, out float k)
        {
            float w = Mathf.Max(0.05f, M.RockWarn), f = Mathf.Max(0.05f, M.RockFallTime), l = Mathf.Max(0.05f, M.RockLinger);
            if (t < 0f) { k = 0f; return Phase.Waiting; }
            if (t < w) { k = t / w; return Phase.Warn; }
            if (t < w + f) { k = (t - w) / f; return Phase.Fall; }
            if (t < w + f + l) { k = (t - w - f) / l; return Phase.Lie; }
            k = 1f; return Phase.Gone;
        }

        // Height above the ground while falling (accelerating, like a drop).
        public static float FallHeight(CreatureMotionProfile M, float k) => Mathf.Max(0f, M.RockHeight) * (1f - Mathf.Clamp01(k) * Mathf.Clamp01(k));

        public static bool Inside(Vector3 ground, Vector3 who, float radius)
        {
            Vector3 g = who - ground; g.y = 0f;
            return g.magnitude <= Mathf.Max(0.05f, radius);
        }

        // ---- spawning ---------------------------------------------------------------------------------------------
        public static FallingRock Spawn(Vector3 ground, CreatureMotionProfile M, float damage, Combatant victim, float delay, int seed)
        {
            if (M == null) return null;
            var go = new GameObject("FallingRock");
            go.transform.position = ground + Vector3.up * 0.04f;
            var r = go.AddComponent<FallingRock>();
            r._m = M; r._ground = ground; r._damage = Mathf.Max(0f, damage); r._victim = victim; r._delay = Mathf.Max(0f, delay);
            r.Build(seed);
            Spawned++;
            return r;
        }

        void Build(int seed)
        {
            // ground disc: rim ring (2 rings of verts) + a fill disc (centre + ring) scaled by progress
            _dv = new Vector3[(Seg + 1) * 2 + 1 + (Seg + 1)];
            _dc = new Color[_dv.Length];
            var tris = new int[Seg * 6 + Seg * 3];
            int t = 0, fillC = (Seg + 1) * 2, fill0 = fillC + 1;
            for (int i = 0; i < Seg; i++)
            {
                int a = i * 2, b = (i + 1) * 2;
                tris[t++] = a; tris[t++] = b; tris[t++] = a + 1;
                tris[t++] = a + 1; tris[t++] = b; tris[t++] = b + 1;
                tris[t++] = fillC; tris[t++] = fill0 + i + 1; tris[t++] = fill0 + i;
            }
            _disc = new Mesh { name = "RockWarn" };
            _disc.MarkDynamic();
            _disc.vertices = _dv; _disc.colors = _dc; _disc.uv = new Vector2[_dv.Length]; _disc.triangles = MeshSides.Both(tris);
            gameObject.AddComponent<MeshFilter>().sharedMesh = _disc;
            var mr = gameObject.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            var hf = HitFeedback.Instance;
            if (hf != null && hf.Data != null) mr.sharedMaterial = hf.Data.SparkMaterial;

            _rockMesh = RockMesh(seed);
            var rg = new GameObject("Rock");
            rg.transform.SetParent(transform, false);
            rg.AddComponent<MeshFilter>().sharedMesh = _rockMesh;
            var rr = rg.AddComponent<MeshRenderer>();
            rr.sharedMaterial = Stone(_m.RockStoneColor);
            rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            _rock = rg.transform;
            _rock.localScale = Vector3.one * Mathf.Max(0.1f, _m.RockSize);
            var rnd = new System.Random(seed);
            _rock.localRotation = Quaternion.Euler((float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 360f);
            _spin = new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f) * 240f;
            _rock.gameObject.SetActive(false);
            Shape(0f, 0f);
        }

        // A craggy rock: an icosphere split once, each corner pushed in or out by a hash of its direction and the
        // seed, flattened a little underneath, faceted (no shared normals) so the light catches each face.
        static Mesh RockMesh(int seed)
        {
            float g = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var p = new System.Collections.Generic.List<Vector3>
            {
                new(-1, g, 0), new(1, g, 0), new(-1, -g, 0), new(1, -g, 0), new(0, -1, g), new(0, 1, g),
                new(0, -1, -g), new(0, 1, -g), new(g, 0, -1), new(g, 0, 1), new(-g, 0, -1), new(-g, 0, 1),
            };
            int[] f = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                        3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            var mid = new System.Collections.Generic.Dictionary<long, int>();
            int Mid(int u, int w)
            {
                long key = u < w ? ((long)u << 32) | (uint)w : ((long)w << 32) | (uint)u;
                if (mid.TryGetValue(key, out int m)) return m;
                p.Add((p[u] + p[w]) * 0.5f); mid[key] = p.Count - 1; return p.Count - 1;
            }
            var f2 = new System.Collections.Generic.List<int>();
            for (int i = 0; i < f.Length; i += 3)
            {
                int a = f[i], b = f[i + 1], c = f[i + 2], ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                f2.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
            float s = seed * 0.6180339f;
            for (int i = 0; i < p.Count; i++)
            {
                var d = p[i].normalized;
                float h = Mathf.Sin(d.x * 12.9898f + d.y * 78.233f + d.z * 37.719f + s) * 43758.5453f;
                h -= Mathf.Floor(h);
                float r = 0.5f * (0.78f + 0.36f * h);
                var v = d * r;
                if (v.y < -0.22f) v.y = -0.22f + (v.y + 0.22f) * 0.35f;   // a flatter underside to sit on
                p[i] = v;
            }
            var verts = new Vector3[f2.Count];
            var tris = new int[f2.Count];
            for (int i = 0; i < f2.Count; i++) { verts[i] = p[f2[i]]; tris[i] = i; }
            var mesh = new Mesh { name = "Rock" };
            mesh.vertices = verts; mesh.triangles = tris;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        static Material Stone(Color c)
        {
            if (_stone == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit");
                _stone = sh != null ? new Material(sh) { name = "Rock (runtime)" } : null;
                if (_stone != null) _stone.SetFloat("_Smoothness", 0.12f);
            }
            if (_stone != null) { _stone.SetColor("_BaseColor", c); _stone.color = c; }
            return _stone;
        }

        // fill: 0..1 how far the inner glow has grown; alpha: overall brightness.
        void Shape(float fill, float alpha)
        {
            float R = Mathf.Max(0.05f, _m.RockRadius);
            Color rim = _m.RockWarnColor * (Mathf.Max(0f, _m.RockWarnBright) * alpha);
            Color inner = _m.RockWarnColor * (Mathf.Max(0f, _m.RockWarnBright) * 0.45f * alpha);
            int fillC = (Seg + 1) * 2, fill0 = fillC + 1;
            float fr = R * Mathf.Clamp01(fill);
            for (int i = 0; i <= Seg; i++)
            {
                float a = i / (float)Seg * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                _dv[i * 2] = d * (R * 0.9f); _dc[i * 2] = rim;
                _dv[i * 2 + 1] = d * R; _dc[i * 2 + 1] = Color.black;
                _dv[fill0 + i] = d * fr; _dc[fill0 + i] = inner * 0.4f;
            }
            _dv[fillC] = Vector3.zero; _dc[fillC] = inner;
            _disc.vertices = _dv; _disc.colors = _dc;
            _disc.bounds = new Bounds(Vector3.zero, new Vector3(R * 2.2f, 0.2f, R * 2.2f));
        }

        void Update() => Step(Time.deltaTime);

        internal void StepForTest(float dt) => Step(dt);

        void Step(float dt)
        {
            if (Now == Phase.Gone || _m == null) return;
            _t += Mathf.Max(0f, dt);
            var ph = PhaseAt(_m, _t - _delay, out float k);
            if (ph == Phase.Waiting) return;
            if (ph >= Phase.Lie && !Landed) Land();   // even when a long step jumps past the fall
            Now = ph;
            switch (ph)
            {
                case Phase.Warn:
                    Shape(k, Mathf.Clamp01(k * 4f) * (0.7f + 0.3f * Mathf.Sin(_t * 18f)));
                    break;
                case Phase.Fall:
                    Shape(1f, 1f);
                    if (!_rock.gameObject.activeSelf) _rock.gameObject.SetActive(true);
                    _rock.position = _ground + Vector3.up * (FallHeight(_m, k) + Mathf.Max(0.1f, _m.RockSize) * 0.3f);
                    _rock.Rotate(_spin * dt, Space.Self);
                    break;
                case Phase.Lie:
                    Shape(1f, Mathf.Clamp01(1f - k * 2f));
                    if (!_rock.gameObject.activeSelf) _rock.gameObject.SetActive(true);
                    float sink = k > 0.5f ? (k - 0.5f) * 2f : 0f;
                    _rock.position = _ground + Vector3.up * (Mathf.Max(0.1f, _m.RockSize) * (0.3f - 0.7f * sink * sink));
                    break;
                case Phase.Gone:
                    Destroy(gameObject);
                    break;
            }
        }

        void Land()
        {
            Landed = true; LandedCount++;
            var hf = HitFeedback.Instance;
            if (hf != null)
            {
                if (_m.RockShake > 0f) hf.ShakeCamera(_m.RockShake);
                if (_m.RockDust > 0) hf.Burst(_ground + Vector3.up * 0.3f, _m.RockDust, new Color(0.78f, 0.7f, 0.56f));
            }
            Morion.Systems.Footprints.LeaveScorch(_ground, true);
            if (_victim == null || _victim.IsDead || !Inside(_ground, _victim.transform.position, _m.RockRadius)) return;
            if (_victim.TryEvade()) { Dodged = true; Dodges++; return; }
            Vector3 dir = _victim.transform.position - _ground; dir.y = 0f;
            _victim.TakeDamage(_damage, dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.forward, _m.RockKnockback);
            Hit = true; Hits++;
        }

        void OnDestroy()
        {
            if (_disc != null) Destroy(_disc);
            if (_rockMesh != null) Destroy(_rockMesh);
        }
    }
}
