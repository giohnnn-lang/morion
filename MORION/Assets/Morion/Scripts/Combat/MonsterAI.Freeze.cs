using UnityEngine;

namespace Morion.Combat
{
    // COMBAT_FREEZE: frozen solid by a second ice nova (Combat/Frozen) it stands still: no chase, no bite, no move of
    // its own. Freezing breaks off a feint, a flank or a spore puff; a creature in the middle of a charge, a slam or a
    // glob volley is too worked up to freeze (FreezeBusy). The boss (Heavy) thaws sooner.
    public partial class MonsterAI
    {
        Frozen _ice;

        public bool FrozenNow => _ice != null && _ice.Holding;
        internal bool Heavy => Data != null && Data.XPReward >= 100;
        internal bool FreezeBusy => ChargeNow != ChargePhase.None || SlamNow != SlamPhase.None || GlobNow != GlobPhase.None;

        internal void Freeze(Frozen ice)
        {
            _ice = ice;
            if (Feinting) EndFeint(false);
            if (Flanking) EndFlank(false);
            if (SporeNow != SporePhase.None) EndSporePuff();
            _attackStart = -1f;
            _moveVel = Vector3.zero;
        }

        // Called first thing each frame; true while it is frozen (Update stops there).
        bool StepFrozen()
        {
            if (!FrozenNow) return false;
            _moveVel = Vector3.zero;
            return true;
        }
    }
}
