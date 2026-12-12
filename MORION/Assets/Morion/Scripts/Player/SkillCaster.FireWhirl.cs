using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;

namespace Morion
{
    // COMBAT_FIREWHIRL: the whirlwind's hits are handed here (HitSphere); when one of them burns the whirl kindles
    // (Combat/FireWhirl) and the vortex spawned right after (SkillCaster.Impact) is tinted the fire colour.
    public partial class SkillCaster
    {
        bool _whirlKindled;
        public int FireWhirls { get; private set; }

        partial void OnWhirlHits(List<Combatant> hits)
        {
            try
            {
                var hf = HitFeedback.Instance;
                _whirlKindled = hf != null && hf.Data != null && FireWhirl.Kindle(hits, transform.position, hf.Data) >= 0;
                if (_whirlKindled) FireWhirls++;
            }
            catch (System.Exception e) { Debug.LogException(e); _whirlKindled = false; }
        }

        partial void WhirlTint(ref Color c)
        {
            if (!_whirlKindled) return;
            _whirlKindled = false;
            var hf = HitFeedback.Instance;
            if (hf != null && hf.Data != null) c = hf.Data.FireWhirlColor;
        }

        internal Color WhirlTintForTest(bool kindled, Color baseColor)
        {
            _whirlKindled = kindled;
            Color c = baseColor;
            WhirlTint(ref c);
            return c;
        }
        internal bool WhirlKindledForTest => _whirlKindled;
    }
}
