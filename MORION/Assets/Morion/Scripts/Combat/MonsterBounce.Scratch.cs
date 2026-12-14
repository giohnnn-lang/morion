using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_SCRATCH: a creature left standing still with nothing to do now and then has a quick scratch, as an animal
    // with an itch does: it tips over to one side, its body jiggles fast with the scratching leg and squishes a little
    // in time, then rights itself. Bouts come at uneven gaps (each creature keeps its own rhythm, so a herd never
    // scratches in step) and alternate sides. Never the boss, never while it has her as a target, is busy, dozing,
    // frozen, knocked about or dead; anything like that ends a bout at once. Pure look; position and facing are the
    // AI's. Numbers: CreatureMotionProfile.Scratch*.
    public partial class MonsterBounce
    {
        float _scStill, _scNextAt = -1f, _scT = -1f, _scSide = 1f;
        int _scN;
        [System.NonSerialized] internal bool ScratchStillForTest;   // self-tests: pretend it is standing idle

        public int Scratches { get; private set; }
        public bool Scratching => _scT >= 0f;
        public float ScratchRollNow { get; private set; }
        public float ScratchJiggleNow { get; private set; }

        // ---- pure rules ----
        // A steady 0..1 number from this creature and the bout count, so each keeps its own uneven rhythm.
        public static float ScratchSeed(int id, int n)
        {
            float s = Mathf.Sin(id * 12.9898f + n * 78.233f) * 43758.5453f;
            return Mathf.Repeat(s, 1f);
        }
        // Gap (s of standing still) to the next bout: `every` scaled 0.6..1.4 by the seed.
        public static float ScratchGap(float every, float seed01) => Mathf.Max(0.5f, every) * (0.6f + 0.8f * Mathf.Clamp01(seed01));
        // When the first bout comes after it stops: `after` plus up to 40% of `every`.
        public static float ScratchFirstAt(float after, float every, float seed01) => Mathf.Max(0f, after) + Mathf.Max(0f, every) * 0.4f * Mathf.Clamp01(seed01);
        // How strongly it leans into the scratch u = 0..1 through the bout: quick in, held, eased out; 0 at both ends.
        public static float ScratchEnvelope(float u)
        {
            if (u <= 0f || u >= 1f) return 0f;
            float a = Mathf.Clamp01(u / 0.18f), b = Mathf.Clamp01((1f - u) / 0.25f);
            return Mathf.SmoothStep(0f, 1f, Mathf.Min(a, b));
        }
        // The scratching jiggle t s into the bout, both ways at `hz`.
        public static float ScratchJiggle(float t, float hz) => Mathf.Sin(t * Mathf.Max(0.1f, hz) * Mathf.PI * 2f);

        bool ScratchBarred()
        {
            if (_body != null && _body.IsDead) return true;
            if (GetComponent<BossPulse>() != null) return true;
            if (_ai != null && (_ai.HasTarget || _ai.Vanished || _ai.FrozenNow || _ai.KnockedDown || _ai.Launching)) return true;
            if (Tumbling || DrowsyBusy() || _drowsy > 0.5f) return true;
            return false;
        }

        partial void StepScratch(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            var P = Profile;
            ScratchRollNow = 0f; ScratchJiggleNow = 0f;
            if (P == null || !P.ScratchEnabled) { _scT = -1f; _scStill = 0f; _scNextAt = -1f; return; }
            bool barred = ScratchBarred();
            bool still = ScratchStillForTest || (_energy < 0.15f && !barred);
            if (barred && !ScratchStillForTest) { _scT = -1f; _scStill = 0f; _scNextAt = -1f; return; }
            int id = GetInstanceID();
            if (!still) { _scStill = 0f; _scNextAt = -1f; }
            else
            {
                if (_scNextAt < 0f) _scNextAt = ScratchFirstAt(P.ScratchAfter, P.ScratchEvery, ScratchSeed(id, _scN));
                _scStill += dt;
                if (_scT < 0f && _scStill >= _scNextAt) StartScratch(id);
            }
            if (_scT < 0f) return;
            _scT += dt;
            float dur = Mathf.Max(0.1f, P.ScratchSeconds);
            if (_scT >= dur) { _scT = -1f; return; }
            float e = ScratchEnvelope(_scT / dur);
            float j = ScratchJiggle(_scT, P.ScratchHz);
            ScratchRollNow = _scSide * P.ScratchTiltDeg * e;
            ScratchJiggleNow = j * P.ScratchJiggleDeg * e;
            euler.z += ScratchRollNow;
            euler.x += ScratchJiggleNow;
            float sq = Mathf.Abs(j) * Mathf.Max(0f, P.ScratchSquish) * e;
            scale = Vector3.Scale(scale, new Vector3(1f + sq * 0.5f, 1f - sq, 1f + sq * 0.5f));
        }

        void StartScratch(int id)
        {
            var P = Profile;
            _scT = 0f;
            _scSide = (_scN & 1) == 0 ? 1f : -1f;
            _scN++;
            Scratches++;
            _scNextAt = _scStill + Mathf.Max(0.1f, P.ScratchSeconds) + ScratchGap(P.ScratchEvery, ScratchSeed(id, _scN));
        }

        internal void ScratchForTest() => StartScratch(GetInstanceID());
        internal void ScratchDueSoonForTest() { ScratchStillForTest = true; _scT = -1f; if (_scNextAt < 0f) _scNextAt = 1f; _scStill = Mathf.Max(0f, _scNextAt - 0.05f); }
        internal void ScratchClearForTest() { ScratchStillForTest = false; _scT = -1f; _scStill = 0f; _scNextAt = -1f; ScratchRollNow = 0f; ScratchJiggleNow = 0f; }
        internal bool ScratchBarredForTest => ScratchBarred();
    }
}
