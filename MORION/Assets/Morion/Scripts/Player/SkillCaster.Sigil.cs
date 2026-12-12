using UnityEngine;
using Morion.Data;

namespace Morion
{
    // Skill wind-up anticipation: a cast starts a glowing sigil under her feet that lasts its cast delay
    // (Combat.SkillSigil), and tells listeners (CastBegan: HeroineMotion's cast pose) with the delay.
    // Hooked from TryCast through OnCastBegin.
    public partial class SkillCaster
    {
        public int SigilsBegun { get; private set; }
        public static event System.Action<SkillCaster, SkillData, float> CastBegan;

        partial void OnCastBegin(SkillData s, float delay)
        {
            if (s == null) return;
            if (Combat.SkillSigil.Begin(transform, s.EffectColor, delay, s.Radius) != null) SigilsBegun++;
            try { CastBegan?.Invoke(this, s, delay); }
            catch (System.Exception e) { Debug.LogException(e); }   // a listener must never stop the cast
        }
    }
}
