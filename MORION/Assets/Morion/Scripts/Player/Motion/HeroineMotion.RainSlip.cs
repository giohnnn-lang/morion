using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // HMOTION_RAINSLIP: in real rain, when she stops short after a proper run, her feet slide for a moment: her upper
    // body tips back and wobbles side to side while her head stays steadier, both shoulders come up as she catches
    // her balance, and a spray of droplets kicks up at her feet; then she is steady again. A short lunge or a dodge is
    // not a run, so attacks don't slip. Game time. Bones only. Shares the creatures' skid shape
    // (MonsterBounce.RainSkidEnv/Wobble). Numbers: HeroineMotionProfile.RainSlip*.
    public partial class HeroineMotion
    {
        float _rsRunFor, _rsLastRun, _rsSince = 99f, _rslT = -1f, _rslNext;
        [System.NonSerialized] public float? RainSlipWetOverride;     // self-tests: pretend the rain is this wet
        [System.NonSerialized] public float? RainSlipSpeedOverride;   // self-tests: pretend she moves this fast (m/s)
        public int RainSlips { get; private set; }
        public bool RainSlipping => _rslT >= 0f;
        public float RainSlipBackNow { get; private set; }       // upper body back (deg)
        public float RainSlipWobbleNow { get; private set; }     // upper body roll (deg, both ways)
        public float RainSlipShoulderNow { get; private set; }   // shoulders up (deg)

        // Rules. Does she slip now? Wet enough, alive, the last run long enough and only just over, now all but
        // stopped, past the wait.
        public static bool RainSlipDue(bool enabled, float wet, float wetFrom, float lastRun, float minRun, float sinceRun, float window,
                                       float speed, float stopSpeed, bool dead, float now, float next)
            => enabled && !dead && wet >= wetFrom && lastRun >= minRun && sinceRun <= window && speed <= stopSpeed && now >= next;

        partial void StepRainSlip(float dt)
        {
            var P = Profile;
            if (P == null) return;
            bool dead = _body != null && _body.IsDead;
            float speed = RainSlipSpeedOverride ?? PlanarSpeed;
            if (speed >= P.RainSlipRunSpeed) { _rsRunFor += dt; _rsLastRun = _rsRunFor; _rsSince = 0f; }
            else { _rsRunFor = 0f; _rsSince += dt; }
            if (_rslT < 0f)
            {
                RainSlipZero();
                float wet = RainSlipWetOverride ?? (WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f);
                if (!RainSlipDue(P.RainSlipEnabled, wet, P.RainSlipWetFrom, _rsLastRun, P.RainSlipMinRun, _rsSince, P.RainSlipWindow,
                                 speed, P.RainSlipStopSpeed, dead, Time.time, _rslNext)) return;
                _rslT = 0f;
                _rsLastRun = 0f;   // this stop is spent
                _rslNext = Time.time + Mathf.Max(0f, P.RainSlipCooldown);
                RainSlips++;
                var fx = HitFeedback.Instance;
                if (fx != null && P.RainSlipDrops > 0 && _root != null) fx.Burst(_root.position + Vector3.up * 0.1f, P.RainSlipDrops, P.RainSlipDropColor);
            }
            _rslT += dt;
            float k = _rslT / Mathf.Max(0.05f, P.RainSlipSeconds);
            if (k >= 1f || dead || !P.RainSlipEnabled) { _rslT = -1f; RainSlipZero(); return; }
            float e = MonsterBounce.RainSkidEnv(k);
            RainSlipBackNow = P.RainSlipBackDeg * e;
            RainSlipWobbleNow = P.RainSlipWobbleDeg * MonsterBounce.RainSkidWobble(k, P.RainSlipWobbles);
            RainSlipShoulderNow = P.RainSlipShoulderDeg * e;
            Vector3 right = Right, up = Vector3.up, fwd = Fwd;
            Transform chest = _spine2 != null ? _spine2 : _spine1;
            if (chest != null)
            {
                chest.rotation = Quaternion.AngleAxis(-RainSlipBackNow, right) * chest.rotation;   // about Right, - tips it back
                chest.rotation = Quaternion.AngleAxis(RainSlipWobbleNow, fwd) * chest.rotation;
            }
            if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(RainSlipShoulderNow, Vector3.Cross(-right, up)) * _lClav.rotation;
            if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(RainSlipShoulderNow, Vector3.Cross(right, up)) * _rClav.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(-RainSlipWobbleNow * Mathf.Clamp01(P.RainSlipHeadSteady), fwd) * _head.rotation;
        }

        void RainSlipZero() { RainSlipBackNow = 0f; RainSlipWobbleNow = 0f; RainSlipShoulderNow = 0f; }
        internal void RainSlipClearForTest()
        {
            _rslT = -1f; _rslNext = 0f; _rsRunFor = 0f; _rsLastRun = 0f; _rsSince = 99f;
            RainSlipWetOverride = null; RainSlipSpeedOverride = null; RainSlipZero();
        }
    }
}
