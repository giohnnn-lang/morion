using UnityEngine;

namespace Morion.Player
{
    // HMOTION_JUSTTWIRL: a just parry (PlayerController.JustParry) is worth a little show, so right after one she
    // spins her sword once in hand, the same wheel-and-catch spin she gives at a fight's end (HeroineMotion.Twirl),
    // with its glint at the tip. Any swing, roll or hit cuts it short as usual. Numbers: HeroineMotionProfile.JustTwirl*.
    public partial class HeroineMotion
    {
        int _jtSeen = -1;
        public int JustTwirls { get; private set; }

        partial void StepJustTwirl(float dt)
        {
            if (_ctl == null) return;
            int n = _ctl.JustParries;
            if (_jtSeen < 0) { _jtSeen = n; return; }
            if (n == _jtSeen) return;
            _jtSeen = n;
            if (!Profile.JustTwirlEnabled || !Profile.TwirlEnabled || _twT >= 0f) return;
            StartTwirl();
            if (_twT >= 0f) JustTwirls++;
        }

        internal void TwirlStopForTest() { if (_twT >= 0f) EndTwirl(false); }
    }
}
