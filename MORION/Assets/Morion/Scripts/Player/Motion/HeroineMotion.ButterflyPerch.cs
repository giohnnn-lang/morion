using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    // HMOTION_BUTTERFLYPERCH: standing still a long while, off guard, now and then she asks for a butterfly to land on
    // her (Systems.Butterflies.Perch): on a shoulder or on top of her head. Once it has settled she looks at it: head
    // turned and tipped down toward the shoulder, or eyes-up with the head tipped back for one on her head, with a small
    // fond tilt; she holds still while it sits. When she moves, guards, falls or starts a stretch or toe-tap, or after
    // a few seconds, she lets it go and it flies off away from her; then not again for a while. Bones only.
    // Numbers: HeroineMotionProfile.Perch*.
    public partial class HeroineMotion
    {
        float _pcTry, _pcLast = -1000f, _pcLeft, _pcW, _pcSide = 1f;
        bool _pcAsked, _pcOnHead;

        public int ButterflyPerches { get; private set; }      // landings she asked for that a butterfly took
        public bool ButterflyPerching => _pcAsked;
        public bool ButterflyPerchOnHead => _pcOnHead;
        public float ButterflyPerchLookNow => _pcW;            // 0..1 how much she is looking at it

        // ---- pure rules ----
        public static bool PerchDue(bool enabled, float idleT, float delay, float guardW, float maxGuard, float now, float last, float cooldown)
            => enabled && idleT >= Mathf.Max(0f, delay) && guardW <= maxGuard && now - last >= Mathf.Max(0f, cooldown);
        // Whether she lets it go now.
        public static bool PerchLetGo(bool idle, float guardW, float maxGuard, bool dead, float stretch, float footTap, float left)
            => !idle || guardW > maxGuard || dead || Mathf.Abs(stretch) > 0.02f || footTap > 0.2f || left <= 0f;

        Vector3 PerchPoint()
        {
            var P = Profile;
            if (_pcOnHead && _head != null) return _head.position + Vector3.up * P.PerchHeadUp;
            Transform clav = _pcSide > 0f ? _rClav : _lClav;
            Vector3 c = clav != null ? clav.position : (_head != null ? _head.position : _root.position);
            return c + Right * (_pcSide * P.PerchShoulderOut) + Vector3.up * P.PerchShoulderUp;
        }

        bool PerchAsk(bool onHead, float side)
        {
            var bf = Butterflies.Instance;
            if (bf == null) return false;
            _pcOnHead = onHead; _pcSide = side >= 0f ? 1f : -1f;
            if (!bf.PerchBegin(PerchPoint())) return false;
            var P = Profile;
            _pcAsked = true;
            _pcLeft = Random.Range(Mathf.Min(P.PerchSeconds.x, P.PerchSeconds.y), Mathf.Max(P.PerchSeconds.x, P.PerchSeconds.y));
            ButterflyPerches++;
            return true;
        }

        void PerchRelease()
        {
            var bf = Butterflies.Instance;
            if (_pcAsked && bf != null) bf.PerchEnd(_pcOnHead ? -Fwd : Right * _pcSide + Fwd * 0.3f);
            if (_pcAsked) _pcLast = Time.time;
            _pcAsked = false;
        }

        partial void StepButterflyPerch(float dt)
        {
            var P = Profile;
            var bf = Butterflies.Instance;
            bool dead = _body != null && _body.IsDead;
            bool idle = _idleT > 0f && !(_ctl != null && _ctl.IsDodging);
            bool sat = false;
            if (_pcAsked)
            {
                if (bf == null || bf.PerchedFly == null || !P.PerchEnabled) { _pcAsked = false; _pcLast = Time.time; }
                else
                {
                    bf.PerchMove(PerchPoint());
                    sat = bf.PerchSat;
                    if (sat) _pcLeft -= dt;
                    if (PerchLetGo(idle, _guardW, P.PerchMaxGuard, dead, StretchAmount, FootTapWeight, _pcLeft)) { PerchRelease(); sat = false; }
                }
            }
            else if (P.PerchEnabled && !dead && bf != null && PerchDue(true, _idleT, P.PerchIdleDelay, _guardW, P.PerchMaxGuard, Time.time, _pcLast, P.PerchCooldown)
                     && Mathf.Abs(StretchAmount) <= 0.02f && FootTapWeight <= 0.2f)
            {
                _pcTry -= dt;
                if (_pcTry <= 0f)
                {
                    _pcTry = Mathf.Max(0.5f, P.PerchTryEvery);
                    if (Random.value < P.PerchChance) PerchAsk(Random.value < P.PerchHeadShare, Random.value < 0.5f ? -1f : 1f);
                }
            }
            else _pcTry = Mathf.Max(0.5f, P.PerchTryEvery) * 0.5f;

            _pcW = Mathf.MoveTowards(_pcW, sat ? 1f : 0f, dt / Mathf.Max(0.05f, P.PerchEase));
            if (_pcW <= 0f || _head == null) return;
            float w = Mathf.SmoothStep(0f, 1f, _pcW);
            // A butterfly she is already watching by eye (HeroineMotion.LookFly) has her gaze turned already.
            if (WatchingFly && bf != null && _flyWatched == bf.PerchedFly) w *= 0.4f;
            Quaternion turn;
            if (_pcOnHead)
                turn = Quaternion.AngleAxis(-P.PerchLookUp * w, Right) * Quaternion.AngleAxis(P.PerchFondTilt * w, Fwd);
            else
                turn = Quaternion.AngleAxis(P.PerchLookYaw * _pcSide * w, Vector3.up)
                       * Quaternion.AngleAxis(P.PerchLookDown * w, Quaternion.AngleAxis(P.PerchLookYaw * _pcSide * w, Vector3.up) * Right)
                       * Quaternion.AngleAxis(-P.PerchFondTilt * _pcSide * w, Fwd);
            _head.rotation = turn * _head.rotation;
        }

        internal bool PerchAskForTest(bool onHead, float side) { _pcLast = -1000f; return PerchAsk(onHead, side); }
        internal Vector3 PerchPointForTest() => PerchPoint();
        internal void PerchLetGoForTest() => PerchRelease();
        internal void PerchClearForTest() { PerchRelease(); _pcLast = Time.time; _pcW = 0f; _pcTry = 0f; }   // cooldown restarted so none lands during later tests
    }
}
