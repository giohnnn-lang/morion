using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Systems
{
    // LOOK_RAINBODY: in the rain, drops burst on top of the heroine and on the heads and backs of creatures near her,
    // not only on the ground: a few tiny droplets spring off the top of each body and fall away, more on bigger
    // bodies and in heavier rain, so characters read as standing out in the weather. Bodies are the heroine and the
    // live creatures within RainBodyRange of her; each one's top is the top of its collider. Shares the ground
    // splash's particles and colour. Numbers: LookProfile.RainBody*.
    public partial class RainSplash
    {
        readonly List<Combatant> _rbNear = new();
        readonly Dictionary<Combatant, float> _rbDebt = new();
        readonly List<Combatant> _rbGone = new();
        public int BodySplashes { get; private set; }
        public int BodiesWetLast { get; private set; }
        public Vector3 LastBodySplash { get; private set; }

        // ---- pure rules ----
        // The area drops can hit on a body whose top spans `ex` by `ez` half-widths (m), of which only the middle
        // `share` (across) counts, since drops on the curve of the shoulders run off unseen.
        public static float RainBodyArea(float ex, float ez, float share)
        {
            float s = Mathf.Clamp01(share);
            return 4f * Mathf.Max(0f, ex) * Mathf.Max(0f, ez) * s * s;
        }
        // Whole splashes due now from a running fraction, at `rate` per m² per s on `area` m² in rain `wet`; never
        // more than `cap` at once (the rest is dropped, not saved up).
        public static int RainBodyTake(ref float debt, float rate, float area, float wet, float dt, int cap)
        {
            debt += Mathf.Max(0f, rate) * Mathf.Max(0f, area) * Mathf.Clamp01(wet) * Mathf.Max(0f, dt);
            int n = Mathf.FloorToInt(debt);
            debt -= n;
            return Mathf.Clamp(n, 0, Mathf.Max(0, cap));
        }

        partial void StepBodies(float dt, float wet, Vector3 center)
        {
            var L = Look;
            BodiesWetLast = 0;
            if (L == null || !L.RainBodyEnabled || !L.RainSplashEnabled || wet <= 0.01f || dt <= 0f) return;
            MonsterAI.CollectLiveNear(center, Mathf.Max(0f, L.RainBodyRange), _rbNear);
            if (_player != null && _player.TryGetComponent<Combatant>(out var me) && !me.IsDead) _rbNear.Add(me);
            foreach (var c in _rbNear) if (c != null) SplashBody(c, wet, dt, L);
            // forget bodies no longer near, so the table does not grow
            _rbGone.Clear();
            foreach (var k in _rbDebt.Keys) if (k == null || !_rbNear.Contains(k)) _rbGone.Add(k);
            foreach (var k in _rbGone) _rbDebt.Remove(k);
        }

        void SplashBody(Combatant c, float wet, float dt, LookProfile L)
        {
            if (!BodyTop(c, out var b)) return;
            _rbDebt.TryGetValue(c, out float debt);
            float area = RainBodyArea(b.extents.x, b.extents.z, L.RainBodyTopShare);
            int n = RainBodyTake(ref debt, L.RainBodyRate, area, wet, dt, L.RainBodyMaxAtOnce);
            _rbDebt[c] = debt;
            if (n <= 0) return;
            BodiesWetLast++;
            float s = Mathf.Clamp01(L.RainBodyTopShare);
            for (int i = 0; i < n; i++)
            {
                var p = new Vector3(b.center.x + Random.Range(-1f, 1f) * b.extents.x * s, b.max.y, b.center.z + Random.Range(-1f, 1f) * b.extents.z * s);
                BodySplash(p, L);
            }
        }

        static bool BodyTop(Combatant c, out Bounds b)
        {
            b = default;
            if (c.TryGetComponent<Collider>(out var col) && col.enabled) { b = col.bounds; return b.size.y > 0.05f; }
            var r = c.GetComponentInChildren<Renderer>();
            if (r == null) return false;
            b = r.bounds;
            return b.size.y > 0.05f;
        }

        void BodySplash(Vector3 p, LookProfile L)
        {
            BodySplashes++;
            LastBodySplash = p;
            var hf = HitFeedback.Instance;
            var ps = hf != null ? hf.Sparks : null;
            if (ps == null) return;
            if (!ps.isPlaying) ps.Play();
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            int count = Random.Range(Mathf.Max(1, L.RainBodyDroplets.x), Mathf.Max(L.RainBodyDroplets.x, L.RainBodyDroplets.y) + 1);
            for (int i = 0; i < count; i++)
            {
                var d = Random.insideUnitCircle.normalized;
                ep.position = p + Vector3.up * 0.02f;
                ep.velocity = new Vector3(d.x * L.RainBodySpread, 1f, d.y * L.RainBodySpread) * L.RainBodyBounce * Random.Range(0.7f, 1.2f);
                ep.startLifetime = L.RainSplashLife * Random.Range(0.8f, 1.2f);
                ep.startSize = L.RainSplashSize * L.RainBodySizeShare * Random.Range(0.8f, 1.25f);
                ep.startColor = L.RainSplashColor;
                ps.Emit(ep, 1);
            }
        }

        internal void BodiesForTest(float dt, float wet, Vector3 center) => StepBodies(dt, wet, center);
        internal void BodiesResetForTest() { BodySplashes = 0; BodiesWetLast = 0; _rbDebt.Clear(); }
        internal void PlayerForTest(Transform t) { if (t != null) _player = t; }
    }
}
