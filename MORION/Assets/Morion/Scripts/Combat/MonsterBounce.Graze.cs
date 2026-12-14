using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_GRAZE: a creature left standing idle out on the meadow now and then lowers its face to the grass and
    // takes a few quick nibbles, as a grazing animal does: it dips forward, bobs down on each bite with a small
    // squish, and on every bite a couple of green bits fly up from in front of it; then it lifts its head again.
    // Only on the grass ground, off the dirt path and away from the ponds. Bouts come at uneven gaps per creature
    // (a herd never grazes in step). Never the boss, never while it has her as a target, is busy, dozing, frozen,
    // knocked about or dead, and it gives way to a scratch; anything like that ends a bout at once. Pure look;
    // position and facing are the AI's. Numbers: CreatureMotionProfile.Graze*.
    public partial class MonsterBounce
    {
        float _gzStill, _gzNextAt = -1f, _gzT = -1f, _gzGroundAt = -1f;
        bool _gzGround;
        int _gzN, _gzBit = -1;
        Collider _gzCol;
        [System.NonSerialized] internal bool GrazeStillForTest;   // self-tests: pretend it is standing idle on grass

        public int Grazes { get; private set; }
        public int GrazeBites { get; private set; }
        public int GrazeBits { get; private set; }
        public bool Grazing => _gzT >= 0f;
        public float GrazeDipNow { get; private set; }

        // ---- pure rules ----
        // Is a spot fit for grazing: on the grass ground, `margin` m clear of the dirt path, and not by the water.
        public static bool GrazeSpot(bool onGrassGround, float pathDistance, float margin, bool byWater)
            => onGrassGround && !byWater && pathDistance > Mathf.Max(0f, margin);
        // How far its face is down u = 0..1 through the bout: lowered, held, lifted; 0 at both ends.
        public static float GrazeEnvelope(float u)
        {
            if (u <= 0f || u >= 1f) return 0f;
            float a = Mathf.Clamp01(u / 0.2f), b = Mathf.Clamp01((1f - u) / 0.22f);
            return Mathf.SmoothStep(0f, 1f, Mathf.Min(a, b));
        }
        // The bite bob t s into the bout: `count` quick bites at `hz` spread over the held middle of a `length` s
        // bout (a short dip each, 0..1), 0 outside them. Bite k is centred at length * (0.3 + 0.4 * k / max(1, count-1)).
        public static float GrazeBite(float t, float length, int count, float hz, out int index)
        {
            index = -1;
            int n = Mathf.Max(1, count);
            float half = 0.5f / Mathf.Max(0.1f, hz);
            for (int k = 0; k < n; k++)
            {
                float c = length * (n == 1 ? 0.5f : 0.3f + 0.4f * k / (n - 1));
                float d = Mathf.Abs(t - c);
                if (d < half) { index = k; return Mathf.Sin((1f - d / half) * Mathf.PI * 0.5f); }
            }
            return 0f;
        }

        bool GrazeGroundHere()
        {
            var gf = GrassField.Instance;
            if (gf == null || !gf.HasGround) return false;
            var p = transform.position;
            bool grass = false;
            if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore))
                grass = gf.IsGroundCollider(hit.collider);
            var P = Profile;
            return GrazeSpot(grass, gf.PathDistance(p), P != null ? P.GrazePathMargin : 0.3f, WaterPonds.Covers(p.x, p.z, P != null ? P.GrazeWaterMargin : 0.5f));
        }

        partial void StepGraze(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            var P = Profile;
            GrazeDipNow = 0f;
            if (P == null || !P.GrazeEnabled) { _gzT = -1f; _gzStill = 0f; _gzNextAt = -1f; return; }
            bool barred = ScratchBarred() || Scratching;
            if (barred && !GrazeStillForTest) { _gzT = -1f; _gzStill = 0f; _gzNextAt = -1f; return; }
            if (!GrazeStillForTest && (_gzGroundAt < 0f || Time.time - _gzGroundAt > 1f)) { _gzGround = GrazeGroundHere(); _gzGroundAt = Time.time; }
            bool still = GrazeStillForTest || (_energy < 0.15f && _gzGround);
            int id = GetInstanceID();
            if (!still) { _gzStill = 0f; _gzNextAt = -1f; if (!GrazeStillForTest) _gzT = -1f; }
            else
            {
                if (_gzNextAt < 0f) _gzNextAt = ScratchFirstAt(P.GrazeAfter, P.GrazeEvery, ScratchSeed(id + 7919, _gzN));
                _gzStill += dt;
                if (_gzT < 0f && _gzStill >= _gzNextAt) StartGraze(id);
            }
            if (_gzT < 0f) return;
            _gzT += dt;
            float dur = Mathf.Max(0.3f, P.GrazeSeconds);
            if (_gzT >= dur) { _gzT = -1f; _gzBit = -1; return; }
            float e = GrazeEnvelope(_gzT / dur);
            float bite = GrazeBite(_gzT, dur, P.GrazeBites, P.GrazeBiteHz, out int k);
            GrazeDipNow = (P.GrazeDipDeg + P.GrazeBiteDeg * bite) * e;
            euler.x += GrazeDipNow;   // a positive pitch tips the face forward
            float sq = Mathf.Max(0f, P.GrazeSquish) * bite * e;
            scale = Vector3.Scale(scale, new Vector3(1f + sq * 0.5f, 1f - sq, 1f + sq * 0.5f));
            if (k >= 0 && k != _gzBit) { _gzBit = k; GrazeBites++; EmitGrazeBits(); }
        }

        void StartGraze(int id)
        {
            var P = Profile;
            _gzT = 0f; _gzBit = -1;
            _gzN++;
            Grazes++;
            _gzNextAt = _gzStill + Mathf.Max(0.3f, P.GrazeSeconds) + ScratchGap(P.GrazeEvery, ScratchSeed(id + 7919, _gzN));
        }

        void EmitGrazeBits()
        {
            var P = Profile;
            var hf = HitFeedback.Instance;
            var ps = hf != null ? hf.Sparks : null;
            if (ps == null || P == null) return;
            if (_gzCol == null) _gzCol = GetComponentInChildren<Collider>();
            Vector3 fwd = transform.forward; fwd.y = 0f; if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward; fwd.Normalize();
            Vector3 front;
            if (_gzCol != null)
            {
                var b = _gzCol.bounds;
                float reach = Mathf.Max(b.extents.x, b.extents.z) * 0.9f;
                front = new Vector3(b.center.x, b.min.y + 0.04f, b.center.z) + fwd * reach;
            }
            else front = transform.position + fwd * 0.4f + Vector3.up * 0.04f;
            int lo = Mathf.Max(0, P.GrazeBitCount.x), hi = Mathf.Max(lo, P.GrazeBitCount.y);
            int count = Random.Range(lo, hi + 1);
            var ep = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                var d = Random.insideUnitCircle * 0.6f;
                ep.position = front + new Vector3(d.x, 0f, d.y) * 0.08f;
                ep.velocity = (Vector3.up * P.GrazeBitUp + (fwd * 0.4f + new Vector3(d.x, 0f, d.y)) * P.GrazeBitSpread) * Random.Range(0.75f, 1.2f);
                ep.startLifetime = P.GrazeBitLife * Random.Range(0.8f, 1.2f);
                ep.startSize = P.GrazeBitSize * Random.Range(0.8f, 1.25f);
                ep.startColor = Color.Lerp(P.GrazeBitColor, P.GrazeBitTip, Random.value);
                ps.Emit(ep, 1);
                GrazeBits++;
            }
        }

        internal void GrazeForTest() => StartGraze(GetInstanceID());
        internal void GrazeClearForTest() { GrazeStillForTest = false; _gzT = -1f; _gzStill = 0f; _gzNextAt = -1f; _gzBit = -1; GrazeDipNow = 0f; }
        internal bool GrazeGroundForTest() => GrazeGroundHere();
    }
}
