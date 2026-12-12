using UnityEngine;
using Morion.Data;

namespace Morion
{
    // Skill wind-up anticipation: a cast starts a glowing sigil under her feet that lasts its cast delay
    // (Combat.SkillSigil). Hooked from TryCast through OnCastBegin.
    public partial class SkillCaster
    {
        public int SigilsBegun { get; private set; }

        partial void OnCastBegin(SkillData s, float delay)
        {
            if (s == null) return;
            if (Combat.SkillSigil.Begin(transform, s.EffectColor, delay, s.Radius) != null) SigilsBegun++;
        }
    }
}
