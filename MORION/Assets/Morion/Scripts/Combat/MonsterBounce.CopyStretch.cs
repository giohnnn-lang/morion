using UnityEngine;
using Morion.Data;
using Morion.Player;

namespace Morion.Combat
{
    // MMOTION_COPYSTRETCH: when the heroine, standing about, has a good stretch (HeroineMotion.Stretch), calm creatures
    // near her catch it and stretch too, one after another: each grows tall and thin, lifts a touch and tips its top
    // back, trembles a little while it holds, then lets go with a small squash and settles, on the same rise-hold-let-go
    // curve as hers. Never the boss, nor one hunting her, dozing, frozen, knocked about, dead or busy with something
    // else of its own; anything like that fades it out. Pure look. Numbers: CreatureMotionProfile.CopyStretch*.
    public partial class MonsterBounce
    {
        // her latest stretch, for every creature to pick up (counted so each reacts once per stretch)
        static int _cstSerial, _cstHerSeen = -1, _cstFrame = -1;
        static Vector3 _cstAt;

        int _cstSeen = -1;
        float _cstDelay = -1f, _cstT = -1f, _cstW;
        [System.NonSerialized] internal bool CopyStretchFreeForTest;   // self-tests: ignore what would bar it and the chance

        public int CopyStretches { get; private set; }
        public bool CopyStretching => _cstT >= 0f;
        public bool CopyStretchWaiting => _cstDelay >= 0f;
        public float CopyStretchNow { get; private set; }   // the curve times its weight, -0.15..1

        // ---- pure rules ----
        public static bool CopyStretchJoins(float dist, float radius, float seed01, float chance)
            => dist <= Mathf.Max(0f, radius) && Mathf.Clamp01(seed01) < Mathf.Clamp01(chance);
        public static float CopyStretchWait(float delay, float lag, float seed01) => Mathf.Max(0f, delay) + Mathf.Max(0f, lag) * Mathf.Clamp01(seed01);

        // Once a frame, for all creatures: has she started a new stretch?
        static void CopyStretchWatch()
        {
            if (_cstFrame == Time.frameCount) return;
            _cstFrame = Time.frameCount;
            var her = HumSwayHer();
            if (her == null || !her.isActiveAndEnabled) return;
            if (_cstHerSeen < 0) { _cstHerSeen = her.Stretches; return; }   // one before we were watching is old news
            if (her.Stretches == _cstHerSeen) return;
            _cstHerSeen = her.Stretches;
            _cstAt = her.transform.position;
            _cstSerial++;
        }

        bool CopyStretchBarred()
        {
            if (CopyStretchFreeForTest) return _body != null && _body.IsDead;
            if (_body != null && _body.IsDead) return true;
            if (GetComponent<BossPulse>() != null) return true;
            if (_ai != null && (_ai.HasTarget || _ai.Vanished || _ai.FrozenNow || _ai.KnockedDown || _ai.Launching)) return true;
            if (Tumbling || DrowsyBusy() || _drowsy > 0.5f || Scratching || Grazing || HiccupPerking || Nuzzling || TailChasing || ChestCurious) return true;
            return false;
        }

        partial void StepCopyStretch(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            CopyStretchNow = 0f;
            CopyStretchWatch();
            var P = Profile;
            if (_cstSeen < 0) _cstSeen = _cstSerial;
            if (P == null || !P.CopyStretchEnabled) { _cstSeen = _cstSerial; _cstDelay = -1f; _cstT = -1f; _cstW = 0f; return; }
            bool barred = CopyStretchBarred();
            if (_cstSeen != _cstSerial)
            {
                _cstSeen = _cstSerial;
                Vector3 d0 = _cstAt - transform.position; d0.y = 0f;
                float seed = ScratchSeed(IdleSeedId + 307, _cstSerial);
                if (!barred && _cstT < 0f && CopyStretchJoins(d0.magnitude, P.CopyStretchRadius, CopyStretchFreeForTest ? 0f : seed, P.CopyStretchChance))
                    _cstDelay = CopyStretchWait(P.CopyStretchDelay, P.CopyStretchLag, ScratchSeed(IdleSeedId + 401, _cstSerial));
            }
            if (barred) _cstDelay = -1f;
            if (_cstDelay >= 0f)
            {
                _cstDelay -= dt;
                if (_cstDelay > 0f) return;
                _cstDelay = -1f; _cstT = 0f; _cstW = 1f; CopyStretches++;
            }
            if (_cstT < 0f) return;
            _cstT += dt;
            float dur = Mathf.Max(0.3f, P.CopyStretchSeconds);
            if (barred) _cstW = Mathf.MoveTowards(_cstW, 0f, dt * 4f);
            if (_cstT >= dur || _cstW <= 0f) { _cstT = -1f; _cstW = 0f; return; }
            float s = HeroineMotion.StretchCurve(_cstT / dur) * _cstW;
            CopyStretchNow = s;
            float up = Mathf.Max(0f, s);
            float st = P.CopyStretchTall * s;
            scale.y *= 1f + st;
            float side = 1f / Mathf.Sqrt(Mathf.Max(0.2f, 1f + st));
            scale.x *= side; scale.z *= side;
            pos.y += Mathf.Max(0f, P.CopyStretchLift) * up;
            euler.x -= Mathf.Max(0f, P.CopyStretchBackDeg) * up;   // a positive pitch tips the top toward local +z: back is negative
            if (up > 0.95f) euler.z += P.CopyStretchShakeDeg * Mathf.Sin(_cstT * Mathf.Max(0.1f, P.CopyStretchShakeHz) * Mathf.PI * 2f) * (up - 0.95f) / 0.05f;
        }

        internal static void CopyStretchRaiseForTest(Vector3 at) { _cstAt = at; _cstSerial++; }
        internal void CopyStretchClearForTest() { CopyStretchFreeForTest = false; _cstSeen = _cstSerial; _cstDelay = -1f; _cstT = -1f; _cstW = 0f; CopyStretchNow = 0f; }
    }
}
