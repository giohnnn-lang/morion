using UnityEngine;
using Morion.Combat;

namespace Morion.Player
{
    // HMOTION_RAINDRY: after standing out in a proper shower, a moment after the rain stops she shakes herself dry like
    // a wet puppy: a quick twist of the chest back and forth that dies away (hips the other way, head shaking against
    // it), shoulders shrugged up at the start, and a few droplets flung off at each turn of the twist. If she is
    // fighting when the rain stops she waits until she is off guard (only so long). Dodging or going down ends it.
    // Presentation only. Numbers: HeroineMotionProfile.RainDry*.
    public partial class HeroineMotion
    {
        float _rdSoak, _rdIn = -1f, _rdWait, _rdT = -1f;
        int _rdFlick = -1;

        public int RainDries { get; private set; }
        public int RainDryFlicks { get; private set; }
        public bool RainDryPending => _rdIn >= 0f;
        public bool RainDrying => _rdT >= 0f;
        public float RainDryTwistNow { get; private set; }   // chest twist (deg)
        public float RainDryShrugNow { get; private set; }   // shoulders up (deg)

        // ---- pure rules ----
        // Should she shake now that the rain is at `wet`, after `soaked` s of a soaking?
        public static bool RainDryDue(bool enabled, float soaked, float minSeconds, float wet, float dryBelow)
            => enabled && soaked >= Mathf.Max(0f, minSeconds) && wet <= dryBelow;
        // The twist t s into a shake of `dur` s at `hz`: back and forth, full at first, dying away to 0 at the end.
        public static float RainDryTwist(float t, float dur, float hz, float deg)
        {
            float d = Mathf.Max(0.05f, dur);
            if (t <= 0f || t >= d) return 0f;
            float u = t / d;
            float fall = (1f - u) * (1f - u);
            float rise = Mathf.Clamp01(t / 0.06f);
            return Mathf.Sin(t * Mathf.Max(0.1f, hz) * Mathf.PI * 2f) * Mathf.Max(0f, deg) * fall * rise;
        }
        // Which turn of the twist t s in is on (a turn every half cycle at `hz`); droplets fly at each new one.
        public static int RainDryTurn(float t, float hz) => t < 0f ? -1 : Mathf.FloorToInt(t * Mathf.Max(0.1f, hz) * 2f + 0.5f);
        // The shrug at u = 0..1: up quickly, down by halfway.
        public static float RainDryShrug(float u)
        {
            if (u <= 0f || u >= 0.5f) return 0f;
            return Mathf.Sin(u / 0.5f * Mathf.PI);
        }

        partial void StepRainDry(float dt)
        {
            var P = Profile;
            RainDryTwistNow = 0f; RainDryShrugNow = 0f;
            if (P == null || !P.RainDryEnabled) { _rdSoak = 0f; _rdIn = -1f; _rdT = -1f; return; }
            bool down = _body != null && _body.IsDead, dodging = _ctl != null && _ctl.IsDodging;
            float wet = RainWetOverride ?? (Morion.Systems.WeatherSystem.Instance != null ? Morion.Systems.WeatherSystem.Instance.Wet : 0f);
            if (_rdT < 0f)
            {
                if (wet >= P.RainDryWetFrom) { _rdSoak += dt; _rdIn = -1f; }
                else if (_rdIn < 0f && RainDryDue(true, _rdSoak, P.RainDryMinSeconds, wet, P.RainDryDryBelow))
                {
                    _rdSoak = 0f; _rdWait = 0f;
                    _rdIn = Random.Range(Mathf.Max(0f, P.RainDryDelay.x), Mathf.Max(P.RainDryDelay.x, P.RainDryDelay.y)) + 1e-4f;
                }
                else if (wet <= P.RainDryDryBelow) _rdSoak = 0f;   // dried off without a real soaking
                if (_rdIn >= 0f)
                {
                    if (down) { _rdIn = -1f; return; }
                    if (_guardW > P.RainDryMaxGuard || dodging)
                    {
                        _rdWait += dt;
                        if (_rdWait > Mathf.Max(0f, P.RainDryWaitMax)) _rdIn = -1f;   // too long in the fight: forget it
                        return;
                    }
                    _rdIn -= dt;
                    if (_rdIn > 0f) return;
                    RainDryBegin();
                }
                else return;
            }
            if (down || dodging) { _rdT = -1f; return; }
            _rdT += dt;
            float dur = Mathf.Max(0.2f, P.RainDrySeconds);
            if (_rdT >= dur) { _rdT = -1f; return; }
            RainDryTwistNow = RainDryTwist(_rdT, dur, P.RainDryHz, P.RainDryTwistDeg);
            RainDryShrugNow = RainDryShrug(_rdT / dur) * P.RainDryShrugDeg;
            int turn = RainDryTurn(_rdT, P.RainDryHz);
            if (turn > _rdFlick) { _rdFlick = turn; if (turn > 0) RainDryFling(); }
            Vector3 up = Vector3.up, right = Right;
            Transform chest = _spine2 != null ? _spine2 : _spine1;
            if (chest != null) chest.rotation = Quaternion.AngleAxis(RainDryTwistNow, up) * chest.rotation;
            if (_hip != null) _hip.rotation = Quaternion.AngleAxis(-RainDryTwistNow * Mathf.Clamp01(P.RainDryHipShare), up) * _hip.rotation;
            if (_head != null && P.RainDryTwistDeg > 1e-3f)
                _head.rotation = Quaternion.AngleAxis(-RainDryTwistNow / P.RainDryTwistDeg * P.RainDryHeadDeg - RainDryTwistNow, up) * _head.rotation;
            if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(RainDryShrugNow, Vector3.Cross(-right, up)) * _lClav.rotation;
            if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(RainDryShrugNow, Vector3.Cross(right, up)) * _rClav.rotation;
        }

        void RainDryBegin()
        {
            _rdIn = -1f; _rdT = 0f; _rdFlick = 0;
            RainDries++;
        }

        void RainDryFling()
        {
            var P = Profile;
            var fx = HitFeedback.Instance;
            if (fx == null || P.RainDryDrops <= 0 || _head == null) return;
            fx.Burst(_head.position, P.RainDryDrops, P.RainDryDropColor);
            Transform chest = _spine2 != null ? _spine2 : _spine1;
            if (chest != null) fx.Burst(chest.position, Mathf.Max(1, P.RainDryDrops / 2), P.RainDryDropColor);
            RainDryFlicks++;
        }

        internal void RainDrySoakForTest(float seconds) { _rdSoak = seconds; _rdIn = -1f; _rdT = -1f; }
        internal void RainDryStartForTest() => RainDryBegin();
        internal void RainDryClearForTest() { _rdSoak = 0f; _rdIn = -1f; _rdT = -1f; _rdWait = 0f; RainDryTwistNow = 0f; RainDryShrugNow = 0f; }
    }
}
