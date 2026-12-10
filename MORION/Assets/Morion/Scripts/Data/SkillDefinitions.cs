using UnityEngine;
using Morion.Data;

namespace Morion.Data
{
    // Single source of truth for the 8-skill roster. Editor setup mirrors these into SO assets.
    public static class SkillDefinitions
    {
        public static SkillData[] CreateAll()
        {
            SkillData Make(string id, string name, SkillKind kind, int slot, int reqLv, float mult, float cd, float mp, float radius, float range, float dur, float slow = 1f, float heal = 0f, Color? col = null)
            {
                var s = ScriptableObject.CreateInstance<SkillData>();
                s.Id = id; s.DisplayName = name; s.Kind = kind; s.Slot = slot;
                s.RequiredLevel = reqLv; s.DamageMultiplier = mult; s.CooldownSeconds = cd;
                s.MPCost = mp; s.Radius = radius; s.Range = range; s.Duration = dur;
                s.SlowFactor = slow; s.HealBase = heal;
                s.EffectColor = col ?? Color.cyan;
                return s;
            }
            return new[]
            {
                Make("whirlwind",   "회오리 베기",  SkillKind.AoE,             1, 1, 1.8f, 6f, 10f, 3.5f, 0f,  0f, col: new Color(0.6f, 0.9f, 1f)),
                Make("power_slash", "파워 슬래시",  SkillKind.Single,          2, 1, 3.0f, 5f, 8f,  1.8f, 0f,  0f, col: new Color(1f, 0.85f, 0.4f)),
                Make("fireball",    "파이어볼",     SkillKind.Projectile,      3, 2, 2.2f, 4f, 12f, 1.2f, 18f, 0f, col: new Color(1f, 0.45f, 0.15f)),
                Make("multi_shot",  "멀티 애로우",  SkillKind.MultiProjectile, 4, 2, 1.1f, 5f, 10f, 1.0f, 18f, 0f, col: new Color(0.9f, 0.8f, 0.5f)),
                Make("ice_nova",    "아이스 노바",  SkillKind.Nova,            5, 3, 1.6f, 9f, 16f, 4.0f, 0f,  3f, slow: 0.4f, col: new Color(0.55f, 0.85f, 1f)),
                Make("holy_light",  "성스러운 빛",  SkillKind.Heal,            6, 3, 0f,   10f,15f, 0f,   0f,  0f, heal: 30f, col: new Color(1f, 1f, 0.75f)),
                Make("shadow_strike","그림자 급습", SkillKind.DashStrike,      7, 4, 2.8f, 7f, 12f, 1.6f, 9f,  0f, col: new Color(0.7f, 0.5f, 1f)),
                Make("barrier",     "가드 배리어",  SkillKind.Shield,          8, 5, 0f,   12f,10f, 0f,   0f,  5f, heal: 25f, col: new Color(0.6f, 1f, 0.8f)),
            };
        }
    }
}
