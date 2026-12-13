using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // ELITE_AFFIX: each elite also carries one trait, rolled with it. Swift moves faster and bites sooner; Ironhide
    // has more defence and barely moves when struck; Vampiric heals a share of every bite it lands on her, with red
    // sparks drawn back into it. The trait shows in its name ("정예 질풍 여우") and tints its aura. Plain monsters and
    // the boss have none; in the automated runs no trait is rolled (a test sets one). Numbers:
    // CreatureMotionProfile.Affix*, Swift*, Stone*, Vamp*.
    public partial class MonsterAI
    {
        public enum EliteAffix { None, Swift, Stone, Vampiric }
        public EliteAffix Affix { get; private set; } = EliteAffix.None;
        public float AffixHealed { get; private set; }
        public static int AffixesRolled { get; private set; }

        // ---- pure rules ---------------------------------------------------------------------------------------
        public static EliteAffix RollAffix(CreatureMotionProfile M, bool elite, float roll)
        {
            if (M == null || !M.AffixEnabled || !elite) return EliteAffix.None;
            int i = Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp01(roll) * 3f), 0, 2);
            return (EliteAffix)(i + 1);
        }

        public static float AffixSpeedOf(CreatureMotionProfile M, EliteAffix a) => M != null && a == EliteAffix.Swift ? Mathf.Max(0.1f, M.SwiftSpeedMul) : 1f;
        public static float AffixAttackCdOf(CreatureMotionProfile M, EliteAffix a) => M != null && a == EliteAffix.Swift ? Mathf.Max(0.1f, M.SwiftAttackCdMul) : 1f;
        public static float AffixKnockOf(CreatureMotionProfile M, EliteAffix a) => M != null && a == EliteAffix.Stone ? Mathf.Clamp01(M.StoneKnockMul) : 1f;
        public static float AffixDefenseOf(CreatureMotionProfile M, EliteAffix a) => M != null && a == EliteAffix.Stone ? M.StoneDefenseAdd : 0f;
        public static float AffixHealOf(CreatureMotionProfile M, EliteAffix a, float dealt) => M != null && a == EliteAffix.Vampiric ? Mathf.Max(0f, dealt) * Mathf.Max(0f, M.VampHealShare) : 0f;

        public static string AffixName(CreatureMotionProfile M, EliteAffix a)
        {
            if (M == null) return "";
            switch (a)
            {
                case EliteAffix.Swift: return M.SwiftName ?? "";
                case EliteAffix.Stone: return M.StoneName ?? "";
                case EliteAffix.Vampiric: return M.VampName ?? "";
                default: return "";
            }
        }

        public static Color AffixColor(CreatureMotionProfile M, EliteAffix a, Color plain)
        {
            if (M == null) return plain;
            switch (a)
            {
                case EliteAffix.Swift: return M.SwiftColor;
                case EliteAffix.Stone: return M.StoneColor;
                case EliteAffix.Vampiric: return M.VampColor;
                default: return plain;
            }
        }

        // ---- live readouts used by the rest of the AI -----------------------------------------------------------
        public float AffixSpeed => IsElite ? AffixSpeedOf(Motion, Affix) : 1f;
        public float AffixAttackCd => IsElite ? AffixAttackCdOf(Motion, Affix) : 1f;
        public float AffixKnock => IsElite ? AffixKnockOf(Motion, Affix) : 1f;
        public Color AuraColor => Motion == null ? Color.white : IsElite ? AffixColor(Motion, Affix, Motion.EliteColor) : Motion.EliteColor;

        // Called from ApplyElite after an elite roll (a new life).
        void RollEliteAffix()
        {
            Affix = IsElite && AutoCharge ? RollAffix(Motion, true, Random.value) : EliteAffix.None;
            AffixHealed = 0f;
            if (Affix != EliteAffix.None) AffixesRolled++;
        }

        // A bite it landed on her for `dealt`: a vampiric elite drinks a share back.
        void AffixBite(float dealt)
        {
            if (!IsElite || _body == null || _body.IsDead) return;
            float heal = AffixHealOf(Motion, Affix, dealt);
            if (heal <= 0f) return;
            float before = _body.HP;
            _body.Heal(heal);
            AffixHealed += _body.HP - before;
            var hf = HitFeedback.Instance;
            if (hf != null && Motion.VampSparks > 0) hf.Burst(transform.position + Vector3.up * 0.7f, Motion.VampSparks, Motion.VampColor);
            EmitDrain(DrainFrom());   // MonsterAI.AffixFx: red motes drawn from her into it
        }

        // Self-test: give this elite a trait now (re-applies its defence), and land a bite's heal without a bite.
        public void SetAffixForTest(EliteAffix a) { Affix = a; AffixHealed = 0f; ApplyEliteBody(); }
        internal void AffixBiteForTest(float dealt) => AffixBite(dealt);
    }
}
