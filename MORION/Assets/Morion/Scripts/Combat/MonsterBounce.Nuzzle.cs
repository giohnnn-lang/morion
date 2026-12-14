using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_NUZZLE: calm creatures standing close together keep each other company: now and then one leans over to
    // its nearest calm neighbour, turns its face to it and rubs against it with a little side-to-side sway and squish,
    // and the neighbour leans back into it, the way two animals greet. Each creature keeps its own uneven rhythm, so a
    // herd never nuzzles in step. Never the boss, never one hunting her, dozing, frozen, knocked about, busy scratching,
    // grazing or perking up, or dead; anything like that, or the two drifting apart, ends it at once. Pure look;
    // position and facing are the AI's. Numbers: CreatureMotionProfile.Nuzzle*.
    public partial class MonsterBounce
    {
        float _nzStill, _nzNextAt = -1f, _nzT = -1f, _nzShare = 1f;
        int _nzN;
        MonsterBounce _nzWith;
        [System.NonSerialized] internal bool NuzzleFreeForTest;   // self-tests: ignore what would bar it, and how far apart they are

        public int Nuzzles { get; private set; }
        public bool Nuzzling => _nzT >= 0f;
        public bool NuzzleAnswering => _nzT >= 0f && _nzShare < 1f;
        public MonsterBounce NuzzlePartner => _nzT >= 0f ? _nzWith : null;
        public Vector3 NuzzleLeanWorld { get; private set; }   // the way it leans (unit, flat), times how far in it is (0..1)
        public float NuzzleTurnNow { get; private set; }       // face turned toward the neighbour (deg)

        // ---- pure rules ----
        // Gap (s of standing still) to the next nuzzle: `every` scaled 0.6..1.4 by the seed.
        public static float NuzzleGap(float every, float seed01) => Mathf.Max(0.5f, every) * (0.6f + 0.8f * Mathf.Clamp01(seed01));
        // How far into the nuzzle it leans at u = 0..1: eased in, held, eased out; 0 at both ends.
        public static float NuzzleEnvelope(float u)
        {
            if (u <= 0f || u >= 1f) return 0f;
            float a = Mathf.Clamp01(u / 0.25f), b = Mathf.Clamp01((1f - u) / 0.3f);
            return Mathf.SmoothStep(0f, 1f, Mathf.Min(a, b));
        }
        // How far it turns its face toward a neighbour at local (x, z): the angle to it, held within +-`maxDeg`.
        public static float NuzzleTurn(float lx, float lz, float maxDeg)
        {
            if (lx * lx + lz * lz < 1e-8f) return 0f;
            float m = Mathf.Max(0f, maxDeg);
            return Mathf.Clamp(Mathf.Atan2(lx, lz) * Mathf.Rad2Deg, -m, m);
        }
        // The rub t s into the nuzzle: both ways at `hz`.
        public static float NuzzleRub(float t, float hz) => Mathf.Sin(t * Mathf.Max(0.1f, hz) * Mathf.PI * 2f);
        // Whether a neighbour `dist` m away counts, and beats the best so far.
        public static bool NuzzleCloser(float dist, float best, float radius) => dist > 0.05f && dist <= Mathf.Max(0f, radius) && dist < best;

        bool NuzzleBarred()
        {
            if (NuzzleFreeForTest) return _body != null && _body.IsDead;
            if (_body != null && _body.IsDead) return true;
            if (GetComponent<BossPulse>() != null) return true;
            if (_ai != null && (_ai.HasTarget || _ai.Vanished || _ai.FrozenNow || _ai.KnockedDown || _ai.Launching)) return true;
            if (Tumbling || DrowsyBusy() || _drowsy > 0.5f || Scratching || Grazing || HiccupPerking) return true;
            return false;
        }

        bool NuzzleCalm() => !NuzzleBarred() && (NuzzleFreeForTest || _energy < 0.15f);

        MonsterBounce NuzzleFind(float radius)
        {
            var live = MonsterAI.LiveForFx;
            if (live == null) return null;
            Vector3 me = transform.position;
            MonsterBounce best = null; float bestD = float.MaxValue;
            for (int i = 0; i < live.Count; i++)
            {
                var m = live[i];
                if (m == null || m == _ai || !m.isActiveAndEnabled) continue;
                Vector3 d = m.transform.position - me;
                if (Mathf.Abs(d.y) > 1f) continue;
                d.y = 0f;
                float dist = d.magnitude;
                if (!NuzzleCloser(dist, bestD, radius)) continue;
                var b = m.GetComponent<MonsterBounce>();
                if (b == null || !b.isActiveAndEnabled || b.Nuzzling || !b.NuzzleCalm()) continue;
                best = b; bestD = dist;
            }
            return best;
        }

        partial void StepNuzzle(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            var P = Profile;
            NuzzleLeanWorld = Vector3.zero; NuzzleTurnNow = 0f;
            if (P == null || !P.NuzzleEnabled) { NuzzleEnd(); _nzStill = 0f; _nzNextAt = -1f; return; }
            bool barred = NuzzleBarred();
            if (barred) { NuzzleEnd(); _nzStill = 0f; _nzNextAt = -1f; return; }
            int id = IdleSeedId;
            if (_nzT < 0f)
            {
                if (_energy >= 0.15f && !NuzzleFreeForTest) { _nzStill = 0f; _nzNextAt = -1f; return; }
                if (_nzNextAt < 0f) _nzNextAt = Mathf.Max(0f, P.NuzzleAfter) + Mathf.Max(0f, P.NuzzleEvery) * 0.4f * ScratchSeed(id + 101, _nzN);
                _nzStill += dt;
                if (_nzStill < _nzNextAt) return;
                var other = NuzzleFind(P.NuzzleRadius);
                _nzNextAt = _nzStill + NuzzleGap(P.NuzzleEvery, ScratchSeed(id + 101, ++_nzN));
                if (other == null) return;
                NuzzleBegin(other, 1f);
                other.NuzzleBegin(this, Mathf.Clamp01(P.NuzzleAnswerShare));
                PlayCue();   // MonsterBounce.PlayCue: she may find it sweet
            }
            if (_nzWith == null || !_nzWith.isActiveAndEnabled) { NuzzleEnd(); return; }
            Vector3 d = _nzWith.transform.position - transform.position; d.y = 0f;
            if (!NuzzleFreeForTest && d.magnitude > Mathf.Max(0.5f, P.NuzzleRadius) * 1.5f) { NuzzleEnd(); return; }   // drifted apart
            _nzT += dt;
            float dur = Mathf.Max(0.2f, P.NuzzleSeconds);
            if (_nzT >= dur) { NuzzleEnd(); return; }
            float e = NuzzleEnvelope(_nzT / dur) * _nzShare;
            if (e <= 0f || d.sqrMagnitude < 1e-6f) return;
            Transform frame = Visual != null && Visual.parent != null ? Visual.parent : transform;
            Vector3 l = frame.InverseTransformDirection(d.normalized);
            Vector2 u = new Vector2(l.x, l.z);
            if (u.sqrMagnitude < 1e-8f) return;
            u.Normalize();
            NuzzleLeanWorld = d.normalized * e;
            float lean = Mathf.Max(0f, P.NuzzleLeanDeg) * e;
            euler.x += u.y * lean;    // a positive pitch tips the top toward local +z
            euler.z += -u.x * lean;   // a positive roll tips the top toward local -x
            NuzzleTurnNow = NuzzleTurn(u.x, u.y, P.NuzzleTurnDeg) * e;
            euler.y += NuzzleTurnNow;
            float rub = NuzzleRub(_nzT, P.NuzzleRubHz);
            float r = rub * Mathf.Max(0f, P.NuzzleRubDeg) * e;   // sways across the lean
            euler.x += -u.x * r;
            euler.z += -u.y * r;
            float sq = Mathf.Abs(rub) * Mathf.Max(0f, P.NuzzleSquish) * e;
            scale = Vector3.Scale(scale, new Vector3(1f + sq * 0.5f, 1f - sq, 1f + sq * 0.5f));
        }

        void NuzzleBegin(MonsterBounce with, float share)
        {
            if (with == null || with == this) return;
            _nzWith = with; _nzT = 0f; _nzShare = Mathf.Clamp01(share);
            Nuzzles++;
        }

        void NuzzleEnd() { _nzT = -1f; _nzWith = null; }

        internal bool NuzzleWithForTest(MonsterBounce other)
        {
            if (other == null || other == this || Profile == null) return false;
            NuzzleBegin(other, 1f);
            other.NuzzleBegin(this, Mathf.Clamp01(Profile.NuzzleAnswerShare));
            return true;
        }
        internal float NuzzleAgeForTest => _nzT;
        internal void NuzzleClearForTest() { NuzzleFreeForTest = false; NuzzleEnd(); _nzStill = 0f; _nzNextAt = -1f; NuzzleLeanWorld = Vector3.zero; NuzzleTurnNow = 0f; }
        internal bool NuzzleBarredForTest => NuzzleBarred();
    }
}
