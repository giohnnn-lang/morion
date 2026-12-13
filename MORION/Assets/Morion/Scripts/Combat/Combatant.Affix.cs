using UnityEngine;

namespace Morion.Combat
{
    // An ironhide elite (MonsterAI.EliteAffix) takes only a share of a hit's knockback.
    public partial class Combatant
    {
        MonsterAI _affixAi;
        bool _affixAiLooked;

        partial void KnockTaken(ref float knockback)
        {
            if (IsPlayer || knockback <= 0f) return;
            if (!_affixAiLooked) { _affixAi = GetComponent<MonsterAI>(); _affixAiLooked = true; }
            if (_affixAi != null) knockback *= _affixAi.AffixKnock;
        }
    }
}
