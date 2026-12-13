using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion
{
    // COMBAT_WETFREEZE: water freezes. A creature soaked by heavy rain, or standing in a pond, is frozen solid by
    // the first ice nova instead of the second: the water on it flashes to ice with a burst of icy sparkles, a pale
    // ring and a small "꽁꽁". The boss is left out unless the profile says otherwise. It changes the fight, so it
    // only runs in play (MonsterAI.AutoRuns) or when a test asks. Numbers: HitFeelData.WetFreeze*.
    public partial class SkillCaster
    {
        public int WetFreezes { get; private set; }

        internal static bool WetFreezeLiveForTest;
        internal static float WetFreezeWetForTest = -1f;
        internal static bool WetFreezeInWaterForTest;
        static bool WetFreezeLive => MonsterAI.AutoRuns || WetFreezeLiveForTest;

        // Rule: is a creature soaked enough for the first nova to freeze it?
        public static bool Soaked(HitFeelData D, float wet, bool inWater, bool boss)
            => D != null && D.WetFreezeEnabled && (!boss || D.WetFreezeBoss)
               && ((wet >= D.WetFreezeMinWet && wet > 0f) || (inWater && D.WetFreezeInWater));

        partial void WetFreeze(Combatant c, MonsterAI ai)
        {
            if (c == null || c.IsDead || !WetFreezeLive) return;
            var D = MonsterAI.Feel;
            float wet = WetFreezeWetForTest >= 0f ? WetFreezeWetForTest : (WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f);
            bool inWater = WetFreezeInWaterForTest || Wading.InWater(c.transform.position);
            bool boss = ai != null && (ai.Heavy || ai.GetComponent<BossPulse>() != null);
            if (!Soaked(D, wet, inWater, boss)) return;
            if (Frozen.TryFreeze(c, true) == null) return;
            WetFreezes++;
            Vector3 mid = HitFeedback.HitPoint(c);
            var hf = HitFeedback.Instance;
            if (hf != null && D.WetFreezeSparkles > 0) hf.Burst(mid, D.WetFreezeSparkles, D.WetFreezeColor);
            if (D.WetFreezeRing > 0f) CombatFx.Ring(c.transform.position, D.WetFreezeColor, D.WetFreezeRing);
            if (!string.IsNullOrEmpty(D.WetFreezeText)) DamageNumber.Show(mid + Vector3.up * 1.2f, D.WetFreezeText, DamageNumber.NumberKind.Guard);
        }

        internal void WetFreezeForTest(Combatant c) => WetFreeze(c, c != null ? c.GetComponent<MonsterAI>() : null);
        internal static void WetFreezeClearForTest() { WetFreezeLiveForTest = false; WetFreezeWetForTest = -1f; WetFreezeInWaterForTest = false; }
    }
}
