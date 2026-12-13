using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // COMBAT_JUSTPARRY: a bite caught in the first moment of the raise (JustParrySeconds) is a just parry. On top of
    // the parry's own look she gets gold sparks, a slightly longer freeze, a gold ring and "완벽!" in place of "팅!"
    // (the chain count still follows), a little more ultimate gauge, and the creature reels and stays open to her
    // counter longer (MonsterAI.JustParry). Numbers: HeroineMotionProfile.JustParry*, CreatureMotionProfile.JustParryStretch.
    public partial class PlayerController
    {
        float _parryOpenedAt = -99f;
        public bool LastParryJust { get; private set; }
        public int JustParries { get; private set; }

        // Rule: a catch is a just parry when the window is really open and the raise was at most `justSeconds` ago.
        public static bool JustParryHit(bool enabled, bool windowOpen, float sinceRaise, float justSeconds)
            => enabled && windowOpen && sinceRaise >= 0f && sinceRaise <= Mathf.Max(0f, justSeconds);

        bool JustParryNote(HeroineMotionProfile P)
        {
            LastParryJust = JustParryHit(P.JustParryEnabled, Time.time < _parryUntil, Time.time - _parryOpenedAt, P.JustParrySeconds);
            if (!LastParryJust) return false;
            JustParries++;
            var ult = UltimateStrike.Instance;
            if (ult != null && P.JustParryUltBonus > 0f) ult.Feed(P.JustParryUltBonus);
            return true;
        }

        void JustParryFx(HeroineMotionProfile P, Vector3 mid)
        {
            var hf = HitFeedback.Instance;
            if (hf != null)
            {
                if (P.JustParrySparks > 0) hf.Burst(mid, P.JustParrySparks, P.JustParryColor);
                if (P.JustParryStop > 0f) hf.HitStop(P.ParryStop + P.JustParryStop);
            }
            if (P.JustParryRing > 0f) CombatFx.Ring(transform.position, P.JustParryColor, P.JustParryRing);
        }

        // for tests: pretend the blade was raised `ago` seconds back (window still open)
        internal void JustParryRaiseForTest(float ago) { _parryOpenedAt = Time.time - ago; _parryUntil = Time.time + 1f; }
    }
}
