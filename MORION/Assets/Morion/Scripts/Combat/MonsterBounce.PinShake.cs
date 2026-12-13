using UnityEngine;

namespace Morion.Combat
{
    // MMOTION_PINSHAKE: when the pin of her arrows (MonsterAI.VolleyPin) wears off, the creature shakes itself free
    // with the quick side-to-side twist and squish it gives coming out of a pond (MonsterBounce.ShakeOff), so the end
    // of the pin reads as a moment and not just a stop. Not if it fell while pinned, and not on top of a shake under
    // way. Numbers: CreatureMotionProfile.PinShakeEnabled and ShakeOff*.
    public partial class MonsterBounce
    {
        bool _pinSeen;
        public int PinShakes { get; private set; }

        public static bool PinShakeDue(bool enabled, bool wasPinned, bool pinnedNow, bool alive, bool shaking)
            => enabled && wasPinned && !pinnedNow && alive && !shaking;

        partial void StepPinShake(float dt)
        {
            bool now = _ai != null && _ai.Pinned;
            bool alive = _body == null || !_body.IsDead;
            var P = Profile;
            if (P != null && PinShakeDue(P.PinShakeEnabled && P.ShakeOffEnabled, _pinSeen, now, alive, _shakeT >= 0f))
            {
                _shakeT = 0f; ShakeOffs++; PinShakes++;   // MonsterBounce.ShakeOff plays the twist
            }
            _pinSeen = now;
        }
    }
}
