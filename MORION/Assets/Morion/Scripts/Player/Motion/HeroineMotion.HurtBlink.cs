using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // A hit makes her squeeze her eyes shut for a moment, longer on a critical hit: a reflex blink that starts at
    // once (or holds a blink already closing) and stays shut a little longer than an ordinary blink. Uses the same
    // eyelid shapes as HeroineMotion.Blink. Numbers: HeroineMotionProfile.HurtBlink.
    public partial class HeroineMotion
    {
        float _blinkExtraHold;

        public int HurtBlinks { get; private set; }
        public float BlinkExtraHold => _blinkExtraHold;

        // Where a blink at time t (negative = none under way) restarts on a hit: from the start, or held where it shuts.
        public static float HurtBlinkStart(float blinkT, float close)
            => blinkT < 0f ? 0f : Mathf.Min(blinkT, Mathf.Max(0f, close));

        public void HurtBlinkNowForTest(bool crit) => HurtBlink(1f, crit);

        partial void HurtBlink(float dmg, bool crit)
        {
            var P = Profile;
            if (!P.HurtBlinkEnabled || !P.BlinkEnabled) return;
            if (_blinkT < 0f) Blinks++;
            _blinkT = HurtBlinkStart(_blinkT, P.BlinkClose);
            _blinkExtraHold = Mathf.Max(_blinkExtraHold, Mathf.Max(0f, crit ? P.HurtBlinkHoldCrit : P.HurtBlinkHold));
            _blinkTwice = false;
            HurtBlinks++;
        }
    }
}
