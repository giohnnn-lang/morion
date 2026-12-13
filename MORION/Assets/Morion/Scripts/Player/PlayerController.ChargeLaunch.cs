using UnityEngine;
using Morion.Combat;

namespace Morion.Player
{
    // COMBAT_CHARGELAUNCH: a creature that takes her charged slash and lives is popped into the air (MonsterAI.Launch:
    // the arc, the backflip, the squash landing and the daze), the way her power slash does, so the big wind-up
    // pays off with a moment of breathing room. Never the boss, and the creature's own launch cooldown still holds.
    // Numbers: HeroineMotionProfile.ChargeLaunchEnabled; the flight itself is CreatureMotionProfile.Launch*.
    public partial class PlayerController
    {
        bool _chargeLanding;   // true only while the charged slash's blade is landing (PlayerController.ChargeSlash)
        public int ChargeLaunched { get; private set; }
        int _chargeHits;

        // Rule: whether a creature hit by her blade goes up.
        public static bool ChargeLaunchDue(bool chargeLanding, bool enabled, bool targetAlive) => chargeLanding && enabled && targetAlive;

        partial void BladeLanded(Combatant c, float dealt)
        {
            if (_chargeLanding && c != null) _chargeHits++;   // PlayerController.PerfectStop counts what the charged slash struck
            if (c == null || !ChargeLaunchDue(_chargeLanding, MP.ChargeLaunchEnabled, !c.IsDead)) return;
            var ai = c.GetComponent<MonsterAI>();
            if (ai != null && ai.TryLaunch()) ChargeLaunched++;
        }

        // self-test: as if the charged slash had just landed on `c`
        internal void ChargeLandForTest(Combatant c)
        {
            _chargeLanding = true;
            try { BladeLanded(c, 1f); }
            finally { _chargeLanding = false; }
        }
        internal void BladeLandedForTest(Combatant c) => BladeLanded(c, 1f);
    }
}
