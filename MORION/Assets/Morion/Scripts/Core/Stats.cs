using System;

namespace Morion.Core
{
    [Serializable]
    public struct StatBlock
    {
        public float MaxHP;
        public float MaxMP;
        public float Attack;
        public float Defense;
        public float CritChance;   // 0..1
        public float MoveSpeed;
        public float AttackSpeed;

        public static StatBlock operator +(StatBlock a, StatBlock b) => new StatBlock
        {
            MaxHP = a.MaxHP + b.MaxHP,
            MaxMP = a.MaxMP + b.MaxMP,
            Attack = a.Attack + b.Attack,
            Defense = a.Defense + b.Defense,
            CritChance = a.CritChance + b.CritChance,
            MoveSpeed = a.MoveSpeed + b.MoveSpeed,
            AttackSpeed = a.AttackSpeed + b.AttackSpeed
        };

        public static StatBlock operator *(StatBlock s, float f) => new StatBlock
        {
            MaxHP = s.MaxHP * f,
            MaxMP = s.MaxMP * f,
            Attack = s.Attack * f,
            Defense = s.Defense * f,
            CritChance = s.CritChance * f,
            MoveSpeed = s.MoveSpeed * f,
            AttackSpeed = s.AttackSpeed * f
        };
    }

    public static class LevelCurve
    {
        // XP needed to go from level L -> L+1
        public static int XPToNext(int level) => 40 + (level - 1) * 30 + (level - 1) * (level - 1) * 5;

        public static StatBlock GrowthPerLevel() => new StatBlock
        {
            MaxHP = 12f,
            MaxMP = 3f,
            Attack = 2.5f,
            Defense = 1.2f,
            CritChance = 0.004f,
            MoveSpeed = 0f,
            AttackSpeed = 0.01f
        };
    }
}
