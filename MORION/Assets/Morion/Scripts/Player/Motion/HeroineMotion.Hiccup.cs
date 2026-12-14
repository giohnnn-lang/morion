using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // HMOTION_HICCUP: gulp potions back to back (PlayerController.PotionUsed, several within a short window) and,
    // once the last swig is down, she hiccups a few times: each one a quick jolt where her chest pops back, her
    // shoulders hop up and her head bobs up with a small tilt to alternating sides, then eases off before the next.
    // A single potion never does it. Walking keeps it going; a dodge or falling ends it. Game time. Bones only.
    // Numbers: HeroineMotionProfile.Hiccup*.
    public partial class HeroineMotion
    {
        float _hiccupT = -1f;
        float _hiccupLastDrink = float.NegativeInfinity;
        int _hiccupStreak, _hiccupLastIdx = -1;
        bool _hiccupHooked;
        // Each hiccup as it pops (MonsterBounce.HiccupPerk: creatures close by perk up at the sound): who, and where
        // her head is. Only the heroine's own fit raises it.
        public static event System.Action<HeroineMotion, Vector3> HiccupJolted;
        public static int HiccupJoltsRaised { get; private set; }
        public int Hiccups { get; private set; }               // hiccup fits started
        public bool Hiccuping => _hiccupT >= 0f;
        public int HiccupStreakNow => _hiccupStreak;
        public float HiccupPulseNow { get; private set; }       // 0..1 strength of the jolt this frame
        public float HiccupChestNow { get; private set; }       // chest popped back (deg)
        public float HiccupShoulderNow { get; private set; }    // shoulders up (deg)
        public float HiccupTiltNow { get; private set; }        // head tilt (deg, sign alternates per hiccup)

        // Rules. Drinks in a row: one more if this drink came within `window` s of the last, else a fresh count of 1.
        public static int HiccupStreak(int prev, float gap, float window)
            => gap >= 0f && gap <= Mathf.Max(0f, window) ? Mathf.Max(0, prev) + 1 : 1;

        // One jolt u s after it starts: up to 1 over `attack`, back to 0 over `decay`; 0 before and after.
        public static float HiccupPulse(float u, float attack, float decay)
        {
            float a = Mathf.Max(0.01f, attack), d = Mathf.Max(0.01f, decay);
            if (u <= 0f || u >= a + d) return 0f;
            if (u < a) return Mathf.SmoothStep(0f, 1f, u / a);
            float k = (u - a) / d;
            return (1f - k) * (1f - k);
        }

        // Which hiccup is playing t s into the fit (first at `delay`, then every `gap`): -1 before the first,
        // otherwise 0..count-1.
        public static int HiccupIndex(float t, int count, float delay, float gap)
        {
            if (count <= 0 || t < delay) return -1;
            int i = gap > 0.01f ? Mathf.FloorToInt((t - delay) / gap) : 0;
            return Mathf.Clamp(i, 0, count - 1);
        }

        // Strength of the fit t s in: the pulse of the hiccup playing then.
        public static float HiccupFit(float t, int count, float delay, float gap, float attack, float decay)
        {
            int i = HiccupIndex(t, count, delay, gap);
            return i < 0 ? 0f : HiccupPulse(t - delay - i * Mathf.Max(0f, gap), attack, decay);
        }

        // How long the whole fit lasts.
        public static float HiccupLength(int count, float delay, float gap, float attack, float decay)
            => count <= 0 ? 0f : Mathf.Max(0f, delay) + (count - 1) * Mathf.Max(0f, gap) + Mathf.Max(0.01f, attack) + Mathf.Max(0.01f, decay);

        void OnHiccupDrink(PlayerController who, bool red, float restored)
        {
            if (this == null) { PlayerController.PotionUsed -= OnHiccupDrink; return; }
            if (who == null || _ctl == null || who != _ctl) return;
            NoteHiccupDrink(Time.time);
        }

        // A potion went down at game time `now`: count the run, and once it is long enough start a fit.
        bool NoteHiccupDrink(float now)
        {
            var P = Profile;
            if (P == null || !P.HiccupEnabled || (_body != null && _body.IsDead)) return false;
            _hiccupStreak = HiccupStreak(_hiccupStreak, now - _hiccupLastDrink, P.HiccupWindow);
            _hiccupLastDrink = now;
            if (_hiccupStreak < Mathf.Max(2, P.HiccupDrinks)) return false;
            _hiccupStreak = 0;
            _hiccupT = 0f;
            _hiccupLastIdx = -1;
            Hiccups++;
            return true;
        }

        partial void StepHiccup(float dt)
        {
            if (!_hiccupHooked) { PlayerController.PotionUsed += OnHiccupDrink; _hiccupHooked = true; }
            if (_hiccupT < 0f) { HiccupZero(); return; }
            var P = Profile;
            bool down = _body != null && _body.IsDead;
            bool dodging = _ctl != null && _ctl.IsDodging;
            _hiccupT += dt;
            float len = HiccupLength(P.HiccupCount, P.HiccupDelay, P.HiccupGap, P.HiccupAttack, P.HiccupDecay);
            if (!P.HiccupEnabled || down || dodging || _hiccupT >= len) { _hiccupT = -1f; HiccupZero(); return; }

            int i = HiccupIndex(_hiccupT, P.HiccupCount, P.HiccupDelay, P.HiccupGap);
            if (i >= 0 && i != _hiccupLastIdx) { _hiccupLastIdx = i; RaiseHiccupJolt(); }
            float p = HiccupFit(_hiccupT, P.HiccupCount, P.HiccupDelay, P.HiccupGap, P.HiccupAttack, P.HiccupDecay);
            HiccupPulseNow = p;
            HiccupChestNow = P.HiccupChestDeg * p;
            HiccupShoulderNow = P.HiccupShoulderDeg * p;
            HiccupTiltNow = (i % 2 == 0 ? 1f : -1f) * P.HiccupTiltDeg * p;
            if (p <= 0f) return;

            Vector3 up = Vector3.up, right = Right;
            var chest = _spine2 != null ? _spine2 : _spine1;
            if (chest != null) chest.rotation = Quaternion.AngleAxis(-HiccupChestNow, right) * chest.rotation;   // pops back
            // shoulders hop up: a quick shrug
            if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(HiccupShoulderNow, Vector3.Cross(-right, up)) * _lClav.rotation;
            if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(HiccupShoulderNow, Vector3.Cross(right, up)) * _rClav.rotation;
            if (_head != null)
            {
                _head.rotation = Quaternion.AngleAxis(-P.HiccupHeadDeg * p, right) * _head.rotation;   // bobs up
                _head.rotation = Quaternion.AngleAxis(HiccupTiltNow, Fwd) * _head.rotation;
            }
        }

        void RaiseHiccupJolt()
        {
            if (_ctl == null) return;
            HiccupJoltsRaised++;
            Vector3 at = _head != null ? _head.position : transform.position + Vector3.up * 1.4f;
            try { HiccupJolted?.Invoke(this, at); }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        void HiccupZero()
        {
            HiccupPulseNow = 0f; HiccupChestNow = 0f; HiccupShoulderNow = 0f; HiccupTiltNow = 0f;
        }

        internal bool HiccupDrinkForTest(float now) => NoteHiccupDrink(now);
        internal void HiccupHookForTest(PlayerController who) => OnHiccupDrink(who, true, 10f);
        internal void HiccupClearForTest() { _hiccupT = -1f; _hiccupStreak = 0; _hiccupLastIdx = -1; _hiccupLastDrink = float.NegativeInfinity; HiccupZero(); }
        internal PlayerController HiccupCtlForTest => _ctl;
    }
}
