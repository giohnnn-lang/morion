using UnityEngine;

namespace Morion.Combat
{
    // Her barrier answering a blow (BarrierFx): a ripple across the shell where it struck, or, when the blow uses the
    // barrier up, the bubble shatters and goes. Only for her; the shield amounts themselves are unchanged.
    public partial class Combatant
    {
        public int ShieldBlows { get; private set; }
        public int ShieldBreaks { get; private set; }

        partial void BarrierBurst();

        partial void ShieldTook(float absorbed, bool broke)
        {
            if (!IsPlayer || absorbed <= 0f) return;
            ShieldBlows++;
            if (broke) { Shield = 0f; ShieldBreaks++; }
            try
            {
                if (broke) { BarrierFx.Shatter(transform); BarrierBurst(); }   // Combatant.BarrierBurst: the shell bursts outward
                else BarrierFx.Ripple(transform, LastHitDirection);
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop a hit
        }
    }
}
