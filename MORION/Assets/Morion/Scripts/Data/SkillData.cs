using UnityEngine;
using Morion.Core;

namespace Morion.Data
{
    public enum SkillKind { AoE, Single, Projectile, Nova, MultiProjectile, DashStrike, Heal, Shield }

    [CreateAssetMenu(menuName = "Morion/Skill", fileName = "Skill_")]
    public class SkillData : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public SkillKind Kind;
        public int Slot;
        public int RequiredLevel = 1;
        public float DamageMultiplier = 1.8f;
        public float CooldownSeconds = 6f;
        public float MPCost = 10f;
        public float Radius = 3.5f;
        public float Range = 9f;
        public float Duration = 0f;
        public float SlowFactor = 1f;
        public float HealBase = 30f;
        public Color EffectColor = Color.cyan;
        public Texture2D Icon;

        public static float ComputeDamage(SkillData skill, StatBlock stats, bool crit)
            => stats.Attack * skill.DamageMultiplier * (crit ? 1.8f : 1f);
        public static bool IsUnlocked(SkillData skill, int playerLevel) => skill != null && playerLevel >= skill.RequiredLevel;
    }
}
