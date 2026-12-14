using UnityEngine;
using Morion.Data;
using Morion.Player;

namespace Morion.Combat
{
    // MMOTION_HUMSWAY: when the heroine, standing about, taps her toe and hums (HeroineMotion foot tap, FX_HUMNOTES),
    // calm creatures close by bop along: on each of her taps they rock to one side and bob up a touch, stretching a
    // little tall, the other side on the next tap, so a field of slimes keeps time with her. They fall into the beat
    // gently and out of it when she stops or walks off. Never the boss, nor one hunting her, dozing, frozen, knocked
    // about, busy scratching, grazing or perking up, or dead. Pure look. Numbers: CreatureMotionProfile.HumSway*.
    public partial class MonsterBounce
    {
        float _hsW;
        public float HumSwayWeight => _hsW;
        public float HumSwayRollNow { get; private set; }   // roll (deg)
        public float HumSwayBobNow { get; private set; }    // lift (m)
        [System.NonSerialized] internal bool HumSwayFreeForTest;   // self-tests: ignore what would bar it

        // the heroine, found once for all creatures
        static HeroineMotion _hsHer;
        static float _hsLookAt = -10f;
        // self-tests: drive the beat by hand (lift 0..1, taps counted, where she stands, how far into tapping she is)
        internal static bool HumSwayDriveForTest;
        internal static float HumSwayLiftForTest, HumSwayHerWeightForTest;
        internal static int HumSwayTapsForTest;
        internal static Vector3 HumSwayAtForTest;

        // ---- pure rules ----
        // The beat now (0..1): her toes' lift over the most they lift.
        public static float HumSwayBeat(float toeNow, float toeDeg) => toeDeg > 1e-3f ? Mathf.Clamp01(toeNow / toeDeg) : 0f;
        // Which way this tap rocks it: +1 on even taps, -1 on odd ones.
        public static float HumSwaySide(int taps) => (taps & 1) == 0 ? 1f : -1f;
        // Whether it should be keeping time: her tapping well under way and she is close enough.
        public static bool HumSwayIn(float dist, float radius, float herWeight, float minWeight)
            => herWeight > 0f && herWeight >= minWeight && dist <= Mathf.Max(0f, radius);
        // Its own weight eased toward 1 while in, toward 0 when not, at `rate` per s.
        public static float HumSwayFade(float w, bool keep, float rate, float dt)
            => Mathf.MoveTowards(Mathf.Clamp01(w), keep ? 1f : 0f, Mathf.Max(0.1f, rate) * Mathf.Max(0f, dt));

        bool HumSwayBarred()
        {
            if (HumSwayFreeForTest) return _body != null && _body.IsDead;
            if (_body != null && _body.IsDead) return true;
            if (GetComponent<BossPulse>() != null) return true;
            if (_ai != null && (_ai.HasTarget || _ai.Vanished || _ai.FrozenNow || _ai.KnockedDown || _ai.Launching)) return true;
            if (Tumbling || DrowsyBusy() || _drowsy > 0.5f || Scratching || Grazing || HiccupPerking) return true;
            return false;
        }

        static HeroineMotion HumSwayHer()
        {
            if (_hsHer == null && Time.unscaledTime - _hsLookAt > 1f)
            {
                _hsLookAt = Time.unscaledTime;
                var pc = Object.FindAnyObjectByType<PlayerController>();
                _hsHer = pc != null ? pc.GetComponent<HeroineMotion>() : null;
            }
            return _hsHer;
        }

        partial void StepHumSway(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            HumSwayRollNow = 0f; HumSwayBobNow = 0f;
            var P = Profile;
            if (P == null || !P.HumSwayEnabled) { _hsW = 0f; return; }
            float lift = 0f, herW = 0f; int taps = 0; Vector3 at = default; bool have = false;
            if (HumSwayDriveForTest) { lift = Mathf.Clamp01(HumSwayLiftForTest); herW = HumSwayHerWeightForTest; taps = HumSwayTapsForTest; at = HumSwayAtForTest; have = true; }
            else
            {
                var her = HumSwayHer();
                if (her != null && her.isActiveAndEnabled && her.Profile != null)
                {
                    lift = HumSwayBeat(her.FootTapToeNow, her.Profile.FootTapToeDeg);
                    herW = her.FootTapWeight; taps = her.FootTaps; at = her.transform.position; have = true;
                }
            }
            bool keep = false;
            if (have && herW > 0f && !HumSwayBarred())
            {
                Vector3 d = at - transform.position; d.y = 0f;
                keep = HumSwayIn(d.magnitude, P.HumSwayRadius, herW, P.HumSwayMinWeight);
            }
            _hsW = HumSwayFade(_hsW, keep, P.HumSwayFadeRate, dt);
            if (_hsW <= 0f || lift <= 0f) return;
            float k = lift * _hsW;
            HumSwayRollNow = HumSwaySide(taps) * P.HumSwayRollDeg * k;
            HumSwayBobNow = Mathf.Max(0f, P.HumSwayBob) * k;
            euler.z += HumSwayRollNow;
            pos.y += HumSwayBobNow;
            float st = Mathf.Max(0f, P.HumSwayStretch) * k;
            scale.y *= 1f + st;
            float side = 1f / Mathf.Sqrt(1f + st);
            scale.x *= side; scale.z *= side;
        }

        internal void HumSwayClearForTest() { HumSwayFreeForTest = false; _hsW = 0f; HumSwayRollNow = 0f; HumSwayBobNow = 0f; }
        internal static void HumSwayDriveOffForTest() { HumSwayDriveForTest = false; HumSwayLiftForTest = 0f; HumSwayHerWeightForTest = 0f; HumSwayTapsForTest = 0; }
        internal bool HumSwayBarredForTest => HumSwayBarred();
    }
}
