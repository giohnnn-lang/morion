using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBAT_ELITEBREAK: an elite has the boss's break gauge too (MonsterAI.Break). Her hits fill it a little slower;
    // full, the elite reels groggy for a shorter spell with dizzy stars while her hits land harder, and its break is
    // a smaller event (half the shake, sparks and ring). A thin gauge under its HP bar shows the fill (MonsterBars
    // .EliteBreak). Off in the automated runs (tests turn it on), since it changes damage. Numbers:
    // CreatureMotionProfile.EliteBreak* on top of Break*.
    public partial class MonsterAI
    {
        internal static bool EliteBreakLiveForTest;
        internal static bool EliteBreakLive => AutoRuns || EliteBreakLiveForTest;

        internal bool EliteBreakable => IsElite && Motion != null && Motion.EliteBreakEnabled && EliteBreakLive && !Heavy && GetComponent<BossPulse>() == null;

        // Pure rules: the gauge gain, groggy time and break size for a boss (elite = false) or an elite.
        public static float BreakGainMulFor(CreatureMotionProfile M, bool elite) => elite && M != null ? Mathf.Max(0f, M.EliteBreakFillMul) : 1f;
        public static float BreakSecondsFor(CreatureMotionProfile M, bool elite)
            => M == null ? 1f : Mathf.Max(0.1f, M.BreakSeconds * (elite ? Mathf.Max(0.1f, M.EliteBreakSecondsMul) : 1f));
        public static float BreakFxMulFor(CreatureMotionProfile M, bool elite) => elite && M != null ? Mathf.Clamp01(M.EliteBreakFxMul) : 1f;

        bool BreakIsElite => IsElite && !Heavy && GetComponent<BossPulse>() == null;
        float BreakGainMul => BreakGainMulFor(Motion, BreakIsElite);
        float BreakLen => BreakSecondsFor(Motion, BreakIsElite);
        float BreakFxMul => BreakFxMulFor(Motion, BreakIsElite);
    }
}
