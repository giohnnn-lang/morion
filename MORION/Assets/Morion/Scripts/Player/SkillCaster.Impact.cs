using UnityEngine;
using Morion.Data;

namespace Morion
{
    // Per-skill impact looks on top of the shared ring and flash, hooked from ExecuteSkill (OnSkillImpact).
    // Nova (ice nova): crystals burst out of the ground across its radius (Combat.FrostBurst).
    // AoE (whirlwind): ribbons of wind spiral up around her and sweep out to its edge (Combat.WindVortex).
    // Single (power slash): a glowing crescent flies forward from her blade over a ground scar (Combat.SlashWave).
    public partial class SkillCaster
    {
        public int FrostBursts { get; private set; }
        public int Vortices { get; private set; }
        public int Waves { get; private set; }

        partial void OnSkillImpact(SkillData s)
        {
            if (s == null) return;
            try
            {
                if (s.Kind == SkillKind.Nova && Combat.FrostBurst.Spawn(transform.position, s.Radius, s.EffectColor) != null) FrostBursts++;
                if (s.Kind == SkillKind.AoE && Combat.WindVortex.Spawn(transform, s.Radius, s.EffectColor) != null) Vortices++;
                if (s.Kind == SkillKind.Single && Combat.SlashWave.Spawn(transform.position, transform.forward, s.EffectColor) != null) Waves++;
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop the skill
        }

        // Self-test: the impact look for a skill, without its damage.
        internal void ImpactForTest(SkillData s) => OnSkillImpact(s);
    }
}
