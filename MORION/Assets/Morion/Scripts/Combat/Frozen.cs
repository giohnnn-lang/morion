using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBAT_FREEZE: a second ice nova on a creature still chilled by the first freezes it solid. A shell of ice
    // crystals grows round its body (built in code, like FrostBurst's crystals: six-sided spikes, additive glow);
    // it neither moves nor attacks (MonsterAI.StepFrozen) and its bounce holds still (MonsterBounce). It thaws after
    // FreezeSeconds (a boss sooner) as the crystals melt away. A hit while it is frozen shatters the shell: the hit is
    // raised by ShatterShare and counts as critical, shards fly, the camera shakes and "산산조각" pops; the chill
    // ends. Either way it cannot be frozen again for FreezeCooldown. Numbers: HitFeelData.Freeze* / Shatter*.
    public class Frozen : MonoBehaviour
    {
        public static int Freezes { get; private set; }
        public static int Shatters { get; private set; }
        public static int Thaws { get; private set; }
        public static Frozen Last { get; private set; }

        const int Sides = 6, PerCrystal = 13;
        struct Crystal { public Vector3 Pos; public Quaternion Rot; public float Height, Width, Delay; }

        Combatant _c;
        MonsterAI _ai;
        HitFeelData _d;
        float _start, _until = -1f, _thawStart = -1f;
        GameObject _shell;
        Mesh _mesh;
        Crystal[] _cr;
        Vector3[] _v;
        Color[] _col;

        public float ReadyAt { get; private set; } = -99f;
        public bool Holding => _until > 0f && _thawStart < 0f && _c != null && !_c.IsDead;
        public bool Thawing => _thawStart >= 0f;
        public bool ShellUp => _shell != null;
        public int CrystalCount => _cr != null ? _cr.Length : 0;
        public float GrowNow { get; private set; }

        static HitFeelData F
        {
            get
            {
                var hf = HitFeedback.Instance;
                if (hf != null && hf.Data != null) return hf.Data;
                if (_fallback == null) _fallback = ScriptableObject.CreateInstance<HitFeelData>();
                return _fallback;
            }
        }
        static HitFeelData _fallback;

        // Pure rules.
        public static bool FreezeDue(bool enabled, bool wasChilled, bool alive, bool busy, float now, float readyAt)
            => enabled && wasChilled && alive && !busy && now >= readyAt;
        public static float SecondsFor(float seconds, bool heavy, float bossShare)
            => Mathf.Max(0f, seconds) * (heavy ? Mathf.Clamp01(bossShare) : 1f);
        public static float ShatterRaw(float raw, float share) => raw * (1f + Mathf.Max(0f, share));
        public static float GrowAt(float t, float delay, float grow)
        {
            if (t <= delay) return 0f;
            if (grow <= 0f) return 1f;
            float k = Mathf.Clamp01((t - delay) / grow);
            return 1f - (1f - k) * (1f - k) * (1f - k);
        }

        // The ice nova reached `c`, which was already chilled when it did (`wasChilled`). Frozen, or null.
        public static Frozen TryFreeze(Combatant c, bool wasChilled)
        {
            var D = F;
            if (c == null || c.IsPlayer) return null;
            var fz = c.Ice != null ? c.Ice : c.GetComponent<Frozen>();
            if (fz != null && fz.Holding) return null;   // already frozen: the nova only renews the chill
            var ai = c.GetComponent<MonsterAI>();
            float ready = fz != null ? fz.ReadyAt : -99f;
            if (!FreezeDue(D.FreezeEnabled, wasChilled, !c.IsDead, ai != null && ai.FreezeBusy, Time.time, ready)) return null;
            if (fz == null) fz = c.gameObject.AddComponent<Frozen>();
            fz.Begin(c, ai, D, SecondsFor(D.FreezeSeconds, ai != null && ai.Heavy, D.FreezeBossShare));
            return fz;
        }

        void Begin(Combatant c, MonsterAI ai, HitFeelData D, float seconds)
        {
            _c = c; c.Ice = this; _ai = ai; _d = D;
            _start = Time.time; _until = _start + Mathf.Max(0.05f, seconds); _thawStart = -1f;
            Freezes++; Last = this;
            if (ai != null) ai.Freeze(this);
            BuildShell(D);
            Vector3 mid = HitFeedback.HitPoint(c);
            CombatFx.Ring(c.transform.position, D.FreezeColor, D.FreezeRingRadius);
            if (D.FreezeLight > 0f) CombatFx.ImpactLight(mid, D.FreezeColor, D.FreezeLight);
            var hf = HitFeedback.Instance;
            if (hf != null) hf.Burst(mid, 10, D.FreezeColor);
            if (!string.IsNullOrEmpty(D.FreezeText))
                DamageNumber.Show(mid + Vector3.up * 1.2f, D.FreezeText, DamageNumber.NumberKind.Guard)?.Tint(D.FreezeColor, 1f);
        }

        // A hit landed while it was frozen (Combatant.TakeDamage): raise it and break the ice.
        internal void Shatter(ref float raw, ref bool crit)
        {
            var D = _d != null ? _d : F;
            Shatters++;
            raw = ShatterRaw(raw, D.ShatterShare);
            crit = true;
            ReadyAt = Time.time + Mathf.Max(0f, D.FreezeCooldown);
            if (_c != null)
            {
                Vector3 mid = HitFeedback.HitPoint(_c);
                var hf = HitFeedback.Instance;
                if (hf != null)
                {
                    int n = Mathf.Max(0, D.ShatterShards);
                    if (n > 0) { hf.Burst(mid, n - n / 3, D.FreezeColor); hf.Burst(mid + Vector3.up * 0.2f, n / 3, Color.white); }
                    if (D.ShatterShake > 0f) hf.ShakeCamera(D.ShatterShake);
                    if (D.ShatterStop > 0f) hf.HitStop(D.ShatterStop);
                }
                CombatFx.Ring(_c.transform.position, D.FreezeColor, D.ShatterRingRadius);
                if (!string.IsNullOrEmpty(D.ShatterText))
                    DamageNumber.Show(mid + Vector3.up * 1.3f, D.ShatterText, DamageNumber.NumberKind.Crit)?.Tint(D.FreezeColor, 1.1f);
            }
            if (_ai != null) _ai.SlowUntil = Time.time;   // the ice is gone, and the chill with it
            End();
        }

        void Update()
        {
            if (_until < 0f) return;
            if (_c == null || _c.IsDead) { End(); return; }
            if (_thawStart < 0f && Time.time >= _until)
            {
                _thawStart = Time.time;
                Thaws++;
                ReadyAt = Time.time + Mathf.Max(0f, _d.FreezeCooldown);
            }
            if (_thawStart >= 0f && Time.time - _thawStart >= Mathf.Max(0f, _d.FreezeThawSeconds))
            {
                End();
                var mb = GetComponent<MonsterBounce>();
                if (mb != null) mb.StartThawShake();   // MMOTION_THAWSHAKE: it shakes the last of the ice off
            }
        }

        void LateUpdate()
        {
            if (_shell == null) return;
            _shell.transform.position = transform.position;
            Rebuild();
        }

        void End()
        {
            _until = -1f; _thawStart = -1f; GrowNow = 0f;
            DropShell();
        }

        void DropShell()
        {
            if (_mesh != null) { Destroy(_mesh); _mesh = null; }
            if (_shell != null) { Destroy(_shell); _shell = null; }
            _cr = null;
        }

        internal void ThawNowForTest() { if (_until > 0f && _thawStart < 0f) _until = Time.time; }
        internal void ForceThawForTest() { End(); ReadyAt = -99f; }
        internal void ClearCooldownForTest() { ReadyAt = -99f; }

        void OnDestroy()
        {
            DropShell();
            if (_c != null && _c.Ice == this) _c.Ice = null;
            if (Last == this) Last = null;
        }

        // The body the shell wraps: its renderers' bounds (particles and trails left out), as an offset from the feet.
        void Measure(out Vector3 center, out float radius, out float height, out float bottom)
        {
            Vector3 p = transform.position;
            bool any = false; var b = new Bounds();
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any) b = new Bounds(p + Vector3.up * 0.5f, Vector3.one);
            center = b.center - p; center.y = 0f;
            radius = Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z), 0.25f, 3f);
            height = Mathf.Clamp(b.size.y, 0.4f, 6f);
            bottom = b.min.y - p.y;
        }

        void BuildShell(HitFeelData D)
        {
            DropShell();
            Measure(out Vector3 center, out float radius, out float height, out float bottom);
            float size = Mathf.Clamp(Mathf.Max(radius, height * 0.5f) / 0.5f, 0.6f, 3f);
            int n = Mathf.Clamp(D.FreezeCrystals, 1, 48);
            _cr = new Crystal[n];
            float golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < n; i++)
            {
                float hf = i == 0 ? 1f : Mathf.Lerp(0.05f, 0.85f, Mathf.Repeat(i * 0.618034f, 1f));
                float a = i * golden + Random.Range(-0.2f, 0.2f);
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                // low crystals stand up out of the ground round it; higher ones jut outward from its sides; one crowns it
                Vector3 pos = i == 0
                    ? center + Vector3.up * (bottom + height * 0.92f)
                    : center + dir * radius * Random.Range(0.72f, 0.95f) + Vector3.up * (bottom + hf * height);
                float tilt = i == 0 ? Random.Range(0f, 8f) : Mathf.Lerp(18f, 72f, hf) * Random.Range(0.85f, 1.1f);
                var lean = Quaternion.AngleAxis(tilt, Vector3.Cross(Vector3.up, dir));
                float tall = Mathf.Lerp(1f, 0.7f, hf) * (i == 0 ? 0.8f : 1f);
                _cr[i] = new Crystal
                {
                    Pos = pos,
                    Rot = lean * Quaternion.Euler(0f, Random.Range(0f, 60f), 0f),
                    Height = D.FreezeCrystalHeight * size * tall * Random.Range(0.8f, 1.2f),
                    Width = D.FreezeCrystalWidth * size * Random.Range(0.8f, 1.2f),
                    Delay = D.FreezeGrowSeconds * 0.6f * i / n,
                };
            }
            _v = new Vector3[n * PerCrystal];
            _col = new Color[_v.Length];
            var tri = new List<int>(n * Sides * 9);
            for (int i = 0; i < n; i++)
            {
                int b = i * PerCrystal;   // 0..5 base ring, 6..11 shoulder ring, 12 tip
                for (int s = 0; s < Sides; s++)
                {
                    int s1 = (s + 1) % Sides;
                    tri.AddRange(new[] { b + s, b + Sides + s, b + Sides + s1, b + s, b + Sides + s1, b + s1 });
                    tri.AddRange(new[] { b + Sides + s, b + 2 * Sides, b + Sides + s1 });
                }
            }
            _shell = new GameObject("FrozenShell");
            _shell.transform.position = transform.position;
            _mesh = new Mesh { name = "FrozenShell" };
            _mesh.vertices = _v; _mesh.colors = _col; _mesh.uv = new Vector2[_v.Length];
            _mesh.SetTriangles(tri, 0);
            _mesh.MarkDynamic();
            _shell.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var mr = _shell.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            var hfb = HitFeedback.Instance;
            if (hfb != null && hfb.Data != null) mr.sharedMaterial = hfb.Data.SparkMaterial;
            Rebuild();
        }

        void Rebuild()
        {
            if (_cr == null || _mesh == null) return;
            var D = _d != null ? _d : F;
            float t = Time.time - _start;
            float melt = _thawStart >= 0f && D.FreezeThawSeconds > 0f ? 1f - Mathf.Clamp01((Time.time - _thawStart) / D.FreezeThawSeconds) : 1f;
            float flash = t < 0.25f ? 1f - t / 0.25f : 0f;
            float sum = 0f;
            Color ice = D.FreezeColor;
            for (int i = 0; i < _cr.Length; i++)
            {
                var c = _cr[i];
                float g = GrowAt(t, c.Delay, D.FreezeGrowSeconds);
                sum += g;
                float shimmer = 1f + 0.15f * Mathf.Sin(t * 5f + i * 1.7f);
                float bright = D.FreezeBrightness * (1f + flash) * shimmer * melt * (g > 0f ? 1f : 0f);
                float w = c.Width * Mathf.Clamp01(g * 1.4f) * Mathf.Lerp(0.4f, 1f, melt);
                float h = c.Height * g * melt;
                int b = i * PerCrystal;
                for (int s = 0; s < Sides; s++)
                {
                    float a = s * Mathf.PI * 2f / Sides;
                    var ring = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * w;
                    _v[b + s] = c.Pos + c.Rot * ring;
                    _v[b + Sides + s] = c.Pos + c.Rot * (ring * 0.85f + Vector3.up * h * 0.72f);
                    _col[b + s] = ice * (0.25f * bright);
                    _col[b + Sides + s] = (ice * 0.7f + Color.white * 0.3f) * (0.75f * bright * (s % 2 == 0 ? 1f : 0.7f));
                }
                _v[b + 2 * Sides] = c.Pos + c.Rot * (Vector3.up * h);
                _col[b + 2 * Sides] = (ice * 0.4f + Color.white * 0.6f) * bright;
            }
            GrowNow = _cr.Length > 0 ? sum / _cr.Length : 0f;
            _mesh.vertices = _v;
            _mesh.colors = _col;
            _mesh.RecalculateBounds();
        }
    }
}
