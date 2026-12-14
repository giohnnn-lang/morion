using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // The moment of contact, drawn: a camera-facing star flash at the hit point (more points and bigger for a
    // critical or a killing blow; real time, so it reads during the hit stop) and a spray of sparks thrown in
    // the direction of the blow, on top of HitFeedback's round burst. Pooled stars; sparks go through
    // HitFeedback's particle system. Self-boots and listens to Combatant.AnyDamaged. Tunables: LookProfile.Impact*.
    public partial class HitImpact : MonoBehaviour
    {
        public static HitImpact Instance { get; private set; }

        class Star
        {
            public Transform T;
            public Mesh Mesh;
            public Color[] Base, Cols;
            public float Age, Life, Size, Roll;
            public int Points;
            public bool Live;
        }

        readonly List<Star> _stars = new();
        Material _mat;

        // read-outs for the self-test
        public int ActiveStars { get { int n = 0; foreach (var s in _stars) if (s.Live) n++; return n; } }
        public int PoolSize => _stars.Count;
        public int LastSprayCount { get; private set; }
        public float LastSprayMinDot { get; private set; }
        public int LastStarPoints { get; private set; }
        public float LastStarSize { get; private set; }

        static LookProfile Look => Morion.UiSkin.Look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("HitImpact").AddComponent<HitImpact>();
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
            foreach (var s in _stars) if (s.Mesh != null) Destroy(s.Mesh);
        }

        internal void OnAnyDamaged(Combatant c, float dmg, bool crit, bool killed)
        {
            if (c == null || dmg <= 0f || !Look.ImpactEnabled) return;
            var hf = HitFeedback.Instance;
            var feel = hf != null ? hf.Data : null;
            Vector3 at = HitFeedback.HitPoint(c);
            Vector3 dir = c.LastHitDirection;
            if (c.IsPlayer)
            {
                var L = Look;
                Spray(at, dir, Mathf.RoundToInt(L.ImpactSprayNormal * L.ImpactHeroineSpray), L.ImpactHeroineColor);
                return;
            }
            int tier = killed ? 2 : crit ? 1 : 0;
            Color col = feel == null ? Color.white : killed ? feel.KillColor : crit ? feel.CritColor : feel.SparkColor;
            int addPts = 0; float sizeMul = 1f, sprayMul = 1f;
            WeaponTouch(tier, ref col, ref addPts, ref sizeMul, ref sprayMul);   // HitImpact.Weapon: her weapon's spark look
            Hit(at, dir, tier, col, addPts, sizeMul, sprayMul);
        }

        partial void WeaponTouch(int tier, ref Color col, ref int addPoints, ref float sizeMul, ref float sprayMul);

        // tier: 0 normal, 1 critical, 2 killing blow.
        public void Hit(Vector3 at, Vector3 dir, int tier, Color col) => Hit(at, dir, tier, col, 0, 1f, 1f);

        internal void Hit(Vector3 at, Vector3 dir, int tier, Color col, int addPoints, float sizeMul, float sprayMul)
        {
            var L = Look;
            if (!L.ImpactEnabled) return;
            float size = (tier == 2 ? L.ImpactStarKillSize : tier == 1 ? L.ImpactStarCritSize : L.ImpactStarSize) * Mathf.Max(0.1f, sizeMul);
            int points = Mathf.Clamp((tier > 0 ? L.ImpactStarCritPoints : L.ImpactStarPoints) + addPoints, 3, 12);
            ShowStar(at, size, points, Color.Lerp(col, Color.white, Mathf.Clamp01(L.ImpactStarWhite)) * Mathf.Max(0f, L.ImpactStarBrightness));   // was 0.55: the star read as a white blot on bright ground
            int count = tier == 2 ? L.ImpactSprayKill : tier == 1 ? L.ImpactSprayCrit : L.ImpactSprayNormal;
            Spray(at, dir, Mathf.RoundToInt(count * Mathf.Max(0f, sprayMul)), col);
        }

        void Spray(Vector3 at, Vector3 dir, int count, Color col)
        {
            LastSprayCount = 0; LastSprayMinDot = 1f;
            var hf = HitFeedback.Instance;
            if (hf == null || count <= 0) return;
            var ps = hf.Sparks;
            if (ps == null) return;
            var L = Look;
            Vector3 flat = new Vector3(dir.x, 0f, dir.z);
            if (flat.sqrMagnitude < 1e-4f)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);   // no direction: spray anywhere around
                flat = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
            }
            flat.Normalize();
            if (!ps.isPlaying) ps.Play();
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            float cone = Mathf.Clamp(L.ImpactSprayCone, 1f, 89f);
            var feel = hf.Data;
            for (int i = 0; i < count; i++)
            {
                // a random direction inside the cone around the blow, nudged upward
                var q = Quaternion.AngleAxis(Random.Range(-cone, cone), Vector3.up) * Quaternion.AngleAxis(-Random.Range(0f, cone * 0.6f), Vector3.Cross(Vector3.up, flat));
                Vector3 v = (q * flat + Vector3.up * L.ImpactSprayLift).normalized;
                LastSprayMinDot = Mathf.Min(LastSprayMinDot, Vector3.Dot(new Vector3(v.x, 0f, v.z).normalized, flat));
                ep.position = at;
                ep.velocity = v * L.ImpactSpraySpeed * Random.Range(0.7f, 1.25f);
                ep.startLifetime = (feel != null ? feel.SparkLifetime : 0.35f) * Random.Range(0.5f, 0.9f);
                ep.startSize = (feel != null ? feel.SparkSize : 0.12f) * Random.Range(0.6f, 1.0f);
                ep.startColor = col;
                ps.Emit(ep, 1);
                LastSprayCount++;
            }
        }

        Material SparkMat()
        {
            if (_mat != null) return _mat;
            var hf = HitFeedback.Instance;
            if (hf != null && hf.Data != null && hf.Data.SparkMaterial != null) _mat = hf.Data.SparkMaterial;
            return _mat;
        }

        void ShowStar(Vector3 at, float size, int points, Color col)
        {
            Star s = null;
            foreach (var x in _stars) if (!x.Live && x.Points == points) { s = x; break; }
            if (s == null) foreach (var x in _stars) if (!x.Live) { s = x; break; }
            if (s == null)
            {
                if (_stars.Count >= 12) { s = _stars[0]; foreach (var x in _stars) if (x.Age / x.Life > s.Age / s.Life) s = x; }
                else { s = NewStar(); _stars.Add(s); }
            }
            if (s.Points != points) BuildStarMesh(s, points);
            for (int i = 0; i < s.Base.Length; i++) s.Base[i] = StarWeight(i) * col;
            s.Age = 0f; s.Life = Mathf.Max(0.03f, Look.ImpactStarLife); s.Size = size; s.Roll = Random.Range(0f, 360f);
            s.Live = true;
            s.T.position = at;
            s.T.gameObject.SetActive(true);
            LastStarPoints = points; LastStarSize = size;
            Animate(s, 0f);
        }

        // centre bright, short notches dimmer, long tips fade to nothing (the additive glow tapers)
        static float StarWeight(int i) => i == 0 ? 1f : (i % 2 == 1 ? 0f : 0.45f);

        Star NewStar()
        {
            var go = new GameObject("ImpactStar");
            go.transform.SetParent(transform, false);
            var s = new Star { T = go.transform, Mesh = new Mesh { name = "ImpactStar" } };
            s.Mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = s.Mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.sharedMaterial = SparkMat();
            go.SetActive(false);
            return s;
        }

        void BuildStarMesh(Star s, int points)
        {
            s.Points = points;
            float inner = Mathf.Clamp(Look.ImpactStarInner, 0.05f, 0.6f);
            int ring = points * 2;
            var v = new Vector3[ring + 1];
            var tris = new int[ring * 6];
            v[0] = Vector3.zero;
            for (int i = 0; i < ring; i++)
            {
                float a = i / (float)ring * Mathf.PI * 2f;
                float r = i % 2 == 0 ? 1f : inner;   // i even: long tip (vertex 1, 3, ...)
                v[i + 1] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
            }
            int t = 0;
            for (int i = 0; i < ring; i++)
            {
                int a = i + 1, b = (i + 1) % ring + 1;
                tris[t++] = 0; tris[t++] = a; tris[t++] = b;
                tris[t++] = 0; tris[t++] = b; tris[t++] = a;
            }
            s.Mesh.Clear();
            s.Mesh.vertices = v;
            s.Mesh.uv = new Vector2[v.Length];
            s.Mesh.triangles = tris;
            s.Mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2.5f);
            s.Base = new Color[v.Length];
            s.Cols = new Color[v.Length];
        }

        void Animate(Star s, float dt)
        {
            s.Age += dt;
            float k = Mathf.Clamp01(s.Age / s.Life);
            if (k >= 1f) { s.Live = false; s.T.gameObject.SetActive(false); return; }
            // snaps open in the first third, then keeps swelling a little while it fades
            float open = 1f - Mathf.Pow(1f - Mathf.Clamp01(k / 0.3f), 3f);
            float scale = s.Size * (0.35f + 0.65f * open + 0.15f * k);
            float fade = k < 0.3f ? 1f : 1f - (k - 0.3f) / 0.7f;
            fade *= fade;
            var cam = UnityEngine.Camera.main;
            if (cam != null) s.T.rotation = Quaternion.LookRotation(s.T.position - cam.transform.position, cam.transform.up) * Quaternion.Euler(0f, 0f, s.Roll);
            s.T.localScale = new Vector3(scale, scale, scale);
            for (int i = 0; i < s.Cols.Length; i++) s.Cols[i] = s.Base[i] * fade;
            s.Mesh.colors = s.Cols;
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            foreach (var s in _stars) if (s.Live) Animate(s, dt);
        }

        internal void ClearForTest() { foreach (var s in _stars) { s.Live = false; s.T.gameObject.SetActive(false); } }
    }
}
