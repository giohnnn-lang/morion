using UnityEngine;

namespace Morion.Combat
{
    // COMBAT_JUSTDODGE hooks: when the evade window opened (a perfect dodge is one reached soon after), the perfect
    // dodge itself, and her counter on the next monster she hits (Combat/JustDodge).
    public partial class Combatant
    {
        public float EvadeOpenedAt { get; private set; } = -100f;

        partial void EvadeOpened() { EvadeOpenedAt = Time.time; }

        partial void JustEvaded(ref bool perfect)
        {
            if (IsPlayer) perfect = JustDodge.Judge(this);
        }

        partial void JustDodgeBonus(ref float raw, ref bool crit) { JustDodge.Bonus(this, ref raw, ref crit); }
    }
}
