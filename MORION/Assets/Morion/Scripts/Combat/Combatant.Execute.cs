using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBAT_EXECUTE: her combo finisher (third swing) on a creature already at or below ExecuteHpShare of its
    // health lands ExecuteBonus harder; ExecuteFx shows the gold burst on the kill and the cue at its feet.
    // PlayerController sets FinisherBlow around her finisher's hit. Numbers: HitFeelData.Execute*.
    public partial class Combatant
    {
        internal static bool FinisherBlow;          // true only while her finisher's blade is landing
        internal static bool ExecuteLiveForTest;
        internal static bool ExecuteLive => MonsterAI.AutoRuns || ExecuteLiveForTest;

        public static Combatant LastExecuted { get; private set; }
        public static int Executes { get; private set; }
        public static float LastExecuteMul { get; private set; } = 1f;
        internal static bool ExecutePending;        // read and cleared by ExecuteFx on this hit's AnyDamaged

        // Pure rules.
        public static bool ExecuteDue(HitFeelData F, bool finisher, bool boss, float hp, float maxHp)
            => F != null && F.ExecuteEnabled && finisher && (!boss || F.ExecuteBossAllowed)
               && maxHp > 0f && hp > 0f && hp / maxHp <= F.ExecuteHpShare + 1e-5f;
        public static float ExecuteMul(HitFeelData F) => F != null ? 1f + Mathf.Max(0f, F.ExecuteBonus) : 1f;

        bool _exLooked, _exBoss;

        partial void Execute(ref float raw, ref bool crit)
        {
            LastExecuteMul = 1f;
            ExecutePending = false;
            if (IsPlayer || !ExecuteLive || !FinisherBlow) return;
            if (!_exLooked) LookExecuteBoss();
            var F = Feel;
            if (!ExecuteDue(F, true, _exBoss, HP, MaxHP)) return;
            float mul = ExecuteMul(F);
            raw *= mul;
            LastExecuteMul = mul;
            LastExecuted = this;
            ExecutePending = true;
            Executes++;
        }

        // Whether this creature counts as a boss for the finishing blow (looked up once).
        public static bool BossForExecute(Combatant c) { if (c == null) return false; if (!c._exLooked) c.LookExecuteBoss(); return c._exBoss; }
        void LookExecuteBoss()
        {
            _exLooked = true;
            var ai = GetComponent<MonsterAI>();
            _exBoss = (ai != null && ai.Heavy) || GetComponent<BossPulse>() != null;
        }
    }
}
