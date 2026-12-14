using UnityEngine;
using Morion.Data;
using Morion.Player;

namespace Morion.Combat
{
    // MMOTION_COPYHOP: when the heroine jumps, calm creatures near her join in, one after another: each crouches a
    // little, hops up with a stretch and lands with a small squash, as if playing along. She can set off a little
    // round of hopping across the field. Never the boss, nor one hunting her, dozing, frozen, knocked about, dead or
    // busy with something of its own. Pure look. Numbers: CreatureMotionProfile.CopyHop*.
    public partial class MonsterBounce
    {
        static int _chSerial, _chHerSeen = -1, _chFrame = -1;
        static Vector3 _chAt;
        static PlayerController _chPc;
        static float _chLookAt = -10f;

        int _chSeen = -1;
        float _chDelay = -1f, _chT = -1f;
        [System.NonSerialized] internal bool CopyHopFreeForTest;   // self-tests: ignore what would bar it and the chance

        public int CopyHops { get; private set; }
        public bool CopyHopping => _chT >= 0f;
        public bool CopyHopWaiting => _chDelay >= 0f;
        public float CopyHopLiftNow { get; private set; }

        // ---- pure rules ----
        public static bool CopyHopJoins(float dist, float radius, float seed01, float chance)
            => dist <= Mathf.Max(0f, radius) && Mathf.Clamp01(seed01) < Mathf.Clamp01(chance);
        // At k = 0..1 through the hop: the lift share (0 in the crouch, up and down after) and the squash (+) / stretch (-) share.
        public static float CopyHopLift(float k, float crouch)
        {
            float c = Mathf.Clamp(crouch, 0.05f, 0.5f);
            if (k <= c || k >= 1f) return 0f;
            return Mathf.Sin(Mathf.PI * (k - c) / (1f - c));
        }
        public static float CopyHopSquash(float k, float crouch)
        {
            float c = Mathf.Clamp(crouch, 0.05f, 0.5f);
            if (k <= 0f || k >= 1f) return 0f;
            if (k < c) return Mathf.Sin(Mathf.PI * k / c);                       // crouch: squash in and out
            float a = (k - c) / (1f - c);
            if (a > 0.85f) return Mathf.Sin(Mathf.PI * (a - 0.85f) / 0.15f);      // landing: a quick squash
            return -Mathf.Sin(Mathf.PI * Mathf.Clamp01(a / 0.85f));              // in the air: stretched
        }

        static void CopyHopWatch()
        {
            if (_chFrame == Time.frameCount) return;
            _chFrame = Time.frameCount;
            if (_chPc == null && Time.unscaledTime - _chLookAt > 1f) { _chLookAt = Time.unscaledTime; _chPc = Object.FindAnyObjectByType<PlayerController>(); }
            if (_chPc == null || !_chPc.isActiveAndEnabled) return;
            if (_chHerSeen < 0) { _chHerSeen = _chPc.Jumps; return; }
            if (_chPc.Jumps == _chHerSeen) return;
            _chHerSeen = _chPc.Jumps;
            _chAt = _chPc.transform.position;
            _chSerial++;
        }

        bool CopyHopBarred()
        {
            if (CopyHopFreeForTest) return _body != null && _body.IsDead;
            if (_body != null && _body.IsDead) return true;
            if (GetComponent<BossPulse>() != null) return true;
            if (_ai != null && (_ai.HasTarget || _ai.Vanished || _ai.FrozenNow || _ai.KnockedDown || _ai.Launching)) return true;
            if (Tumbling || DrowsyBusy() || _drowsy > 0.5f || Scratching || Grazing || HiccupPerking || Nuzzling || TailChasing
                || ChestCurious || FlyPouncing || CopyStretching || FireflyHopping) return true;
            return false;
        }

        partial void StepCopyHop(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            CopyHopLiftNow = 0f;
            CopyHopWatch();
            var P = Profile;
            if (_chSeen < 0) _chSeen = _chSerial;
            if (P == null || !P.CopyHopEnabled) { _chSeen = _chSerial; _chDelay = -1f; _chT = -1f; return; }
            bool barred = CopyHopBarred();
            if (_chSeen != _chSerial)
            {
                _chSeen = _chSerial;
                Vector3 d0 = _chAt - transform.position; d0.y = 0f;
                float seed = ScratchSeed(IdleSeedId + 809, _chSerial);
                if (!barred && _chT < 0f && CopyHopJoins(d0.magnitude, P.CopyHopRadius, CopyHopFreeForTest ? 0f : seed, P.CopyHopChance))
                    _chDelay = Mathf.Max(0f, P.CopyHopDelay) + Mathf.Max(0f, P.CopyHopLag) * ScratchSeed(IdleSeedId + 907, _chSerial);
            }
            if (barred) { _chDelay = -1f; _chT = -1f; return; }
            if (_chDelay >= 0f)
            {
                _chDelay -= dt;
                if (_chDelay > 0f) return;
                _chDelay = -1f; _chT = 0f; CopyHops++;
            }
            if (_chT < 0f) return;
            _chT += dt;
            float dur = Mathf.Max(0.15f, P.CopyHopSeconds);
            float k = _chT / dur;
            if (k >= 1f) { _chT = -1f; return; }
            CopyHopLiftNow = Mathf.Max(0f, P.CopyHopHeight) * CopyHopLift(k, P.CopyHopCrouchShare);
            pos.y += CopyHopLiftNow;
            float sq = CopyHopSquash(k, P.CopyHopCrouchShare);
            float st = sq >= 0f ? -Mathf.Max(0f, P.CopyHopSquash) * sq : Mathf.Max(0f, P.CopyHopStretch) * -sq;
            scale.y *= 1f + st;
            float side = 1f / Mathf.Sqrt(Mathf.Max(0.2f, 1f + st));
            scale.x *= side; scale.z *= side;
        }

        internal static void CopyHopRaiseForTest(Vector3 at) { _chAt = at; _chSerial++; }
        internal void CopyHopClearForTest() { CopyHopFreeForTest = false; _chSeen = _chSerial; _chDelay = -1f; _chT = -1f; CopyHopLiftNow = 0f; }
    }
}
