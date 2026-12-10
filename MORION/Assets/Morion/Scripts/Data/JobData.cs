using UnityEngine;
using Morion.Core;

namespace Morion.Data
{
    [CreateAssetMenu(menuName = "Morion/Job", fileName = "Job_")]
    public class JobData : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public string Description;
        public int RequiredLevel = 1;

        public StatBlock BaseStats;
        public StatBlock GrowthPerLevel;

        // Empty = all skills allowed. Otherwise only these skill Ids can be cast.
        public string[] AllowedSkillIds;

        public float BasicAttackMultiplier = 1f;
        public float MeleeDamageMultiplier = 1f;
        public float MagicDamageMultiplier = 1f;
        public float HealMultiplier = 1f;
        public float ShieldMultiplier = 1f;
        public float MPCostMultiplier = 1f;
        public float CooldownMultiplier = 1f;

        public Color AccentColor = Color.white;

        public bool AllowsSkill(SkillData skill) => skill != null && AllowsSkill(skill.Id);
        public bool AllowsSkill(string skillId)
        {
            if (AllowedSkillIds == null || AllowedSkillIds.Length == 0) return true;
            for (int i = 0; i < AllowedSkillIds.Length; i++)
                if (AllowedSkillIds[i] == skillId) return true;
            return false;
        }

        public float GetDamageMultiplier(SkillData skill)
        {
            if (skill == null) return 1f;
            switch (skill.Kind)
            {
                case SkillKind.AoE:
                case SkillKind.Single:
                case SkillKind.DashStrike:
                    return MeleeDamageMultiplier;
                case SkillKind.Projectile:
                case SkillKind.MultiProjectile:
                case SkillKind.Nova:
                    return MagicDamageMultiplier;
                case SkillKind.Heal:
                    return HealMultiplier;
                case SkillKind.Shield:
                    return ShieldMultiplier;
                default:
                    return 1f;
            }
        }

        public float GetEffectiveMPCost(SkillData skill) => skill != null ? skill.MPCost * MPCostMultiplier : 0f;
        public float GetEffectiveCooldown(SkillData skill) => skill != null ? skill.CooldownSeconds * CooldownMultiplier : 0f;
    }
}
