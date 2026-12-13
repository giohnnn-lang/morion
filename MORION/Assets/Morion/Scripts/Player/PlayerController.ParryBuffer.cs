using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // COMBAT_PARRYBUFFER: a parry press that comes a hair before the button is ready again (inside the last
    // ParryBufferSeconds of the cooldown) is remembered and fires the moment the cooldown ends, instead of being
    // swallowed. A press earlier than that is still ignored, so mashing gains nothing. Numbers:
    // HeroineMotionProfile.ParryBuffer*.
    public partial class PlayerController
    {
        float _parryBufUntil = -99f;
        public bool ParryBuffered => Time.time < _parryBufUntil;
        public int ParryBufferedFires { get; private set; }

        // Rule: whether a press during the cooldown is kept: only inside its last `buffer` seconds.
        public static bool ParryBufferTakes(float cooldownLeft, float buffer) => cooldownLeft > 0f && cooldownLeft <= Mathf.Max(0f, buffer);

        // Turns this frame's press into the press that counts: a real one, or a kept one whose wait is over.
        bool ParryBufferStep(HeroineMotionProfile P, bool pressed)
        {
            if (!P.ParryBufferEnabled) { _parryBufUntil = -99f; return pressed; }
            if (pressed && ParryBufferTakes(_parryCd, P.ParryBufferSeconds))
            {
                _parryBufUntil = Time.time + _parryCd + 0.05f;   // kept until just past the cooldown's end
                return false;
            }
            if (!pressed && ParryBuffered && _parryCd <= 0f)
            {
                _parryBufUntil = -99f;
                ParryBufferedFires++;
                return true;
            }
            if (pressed) _parryBufUntil = -99f;
            return pressed;
        }

        internal void ParryCooldownForTest(float seconds) => _parryCd = seconds;
    }
}
