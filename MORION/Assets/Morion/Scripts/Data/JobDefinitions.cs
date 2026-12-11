using UnityEngine;
using Morion.Core;

namespace Morion.Data
{
    // Single source of truth for character jobs. Editor setup mirrors these into SO assets under Resources/MorionJobs.
    public static class JobDefinitions
    {
        public const string SwordfighterId = "swordfighter";
        public const string MageId = "mage";
        public const string ArcherId = "archer";

        public static JobData[] CreateAll()
        {
            var sword = ScriptableObject.CreateInstance<JobData>();
            sword.Id = SwordfighterId;
            sword.DisplayName = "검사";
            sword.Description = "검과 방패로 전선을 지키는 근접 전문가. 회오리 베기·파워 슬래시가 강하다.";
            sword.RequiredLevel = 1;
            sword.BaseStats = new StatBlock { MaxHP = 130f, MaxMP = 45f, Attack = 14f, Defense = 8f, CritChance = 0.07f, MoveSpeed = 2.6f, AttackSpeed = 1.15f };
            sword.GrowthPerLevel = new StatBlock { MaxHP = 15f, MaxMP = 2f, Attack = 3.2f, Defense = 1.6f, CritChance = 0.004f, MoveSpeed = 0f, AttackSpeed = 0.015f };
            sword.AllowedSkillIds = new[] { "whirlwind", "power_slash", "ice_nova", "shadow_strike", "barrier" };
            sword.BasicAttackMultiplier = 1.15f;
            sword.MeleeDamageMultiplier = 1.25f;
            sword.MagicDamageMultiplier = 0.75f;
            sword.HealMultiplier = 0.9f;
            sword.ShieldMultiplier = 1.15f;
            sword.MPCostMultiplier = 0.9f;
            sword.CooldownMultiplier = 0.95f;
            sword.AccentColor = new Color(0.55f, 0.9f, 1f);

            var mage = ScriptableObject.CreateInstance<JobData>();
            mage.Id = MageId;
            mage.DisplayName = "마법사";
            mage.Description = "원거리 마법과 회복에 특화됐다. 파이어볼·멀티 애로우·성스러운 빛이 강하다.";
            mage.RequiredLevel = 1;
            mage.BaseStats = new StatBlock { MaxHP = 95f, MaxMP = 110f, Attack = 8f, Defense = 4f, CritChance = 0.06f, MoveSpeed = 2.5f, AttackSpeed = 0.95f };
            mage.GrowthPerLevel = new StatBlock { MaxHP = 9f, MaxMP = 9f, Attack = 2.4f, Defense = 0.8f, CritChance = 0.005f, MoveSpeed = 0f, AttackSpeed = 0.01f };
            mage.AllowedSkillIds = new[] { "fireball", "multi_shot", "ice_nova", "holy_light", "barrier" };
            mage.BasicAttackMultiplier = 0.8f;
            mage.MeleeDamageMultiplier = 0.7f;
            mage.MagicDamageMultiplier = 1.55f;
            mage.HealMultiplier = 1.35f;
            mage.ShieldMultiplier = 1.0f;
            mage.MPCostMultiplier = 1.0f;
            mage.CooldownMultiplier = 0.9f;
            mage.AccentColor = new Color(1f, 0.75f, 0.45f);

            var archer = ScriptableObject.CreateInstance<JobData>();
            archer.Id = ArcherId;
            archer.DisplayName = "궁수";
            archer.Description = "빠른 연속 사격과 회피 기동이 특기다. 멀티 애로우·그림자 급습이 강하다. Lv.3부터 전환 가능.";
            archer.RequiredLevel = 3;
            archer.BaseStats = new StatBlock { MaxHP = 110f, MaxMP = 70f, Attack = 11f, Defense = 5f, CritChance = 0.10f, MoveSpeed = 2.8f, AttackSpeed = 1.30f };
            archer.GrowthPerLevel = new StatBlock { MaxHP = 11f, MaxMP = 4f, Attack = 2.8f, Defense = 1.0f, CritChance = 0.006f, MoveSpeed = 0f, AttackSpeed = 0.02f };
            archer.AllowedSkillIds = new[] { "multi_shot", "fireball", "shadow_strike", "ice_nova", "barrier" };
            archer.BasicAttackMultiplier = 1.30f;
            archer.MeleeDamageMultiplier = 0.85f;
            archer.MagicDamageMultiplier = 1.35f;
            archer.HealMultiplier = 0.9f;
            archer.ShieldMultiplier = 1.0f;
            archer.MPCostMultiplier = 0.95f;
            archer.CooldownMultiplier = 0.85f;
            archer.AccentColor = new Color(0.55f, 1f, 0.65f);

            return new[] { sword, mage, archer };
        }

        public static JobData FindById(JobData[] jobs, string id)
        {
            if (jobs == null || string.IsNullOrEmpty(id)) return null;
            foreach (var j in jobs) if (j != null && j.Id == id) return j;
            return null;
        }
    }
}
