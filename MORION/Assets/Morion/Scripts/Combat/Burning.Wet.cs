using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // COMBAT_RAINDOUSE: weather and water reach the fire. In the rain a burning creature burns shorter (fewer
    // ticks) the wetter it is, and little steam puffs hiss off it as the drops hit the flames; a burning creature
    // that runs into water is put out on the spot in a cloud of steam with the same "치익" the ice nova gives.
    // It changes how long a burn lasts, so it only runs in play (MonsterAI.AutoRuns) or when a test asks.
    // Tunables: HitFeelData.RainDouse*, RainBurnCut, RainHiss*, WaterDouse*.
    public partial class Burning
    {
        public static int RainHisses { get; private set; }
        public static int WaterDouses { get; private set; }
        public int HissesHere { get; private set; }
        public float SecondsNow { get; private set; }
        // share of the burn still to come (1 just lit .. 0 out); used by the status pip over its bar
        public float Left01 => _ended ? 0f : (SecondsNow > 0f ? Mathf.Clamp01(1f - _t / SecondsNow) : 1f);

        internal static bool RainDouseLiveForTest;
        internal static float WetOverrideForTest = -1f;
        internal static bool InWaterForTest;
        static bool RainDouseLive => MonsterAI.AutoRuns || RainDouseLiveForTest;

        float _hissT;

        // Rule: how long a burn of `seconds` lasts at this wetness.
        public static float RainSeconds(float seconds, float wet, float minWet, float cut)
            => wet < minWet || wet <= 0f ? seconds : seconds * (1f - Mathf.Clamp(cut, 0f, 0.95f) * Mathf.Clamp01(wet));

        // Rule: a hiss is due once the timer passes `every` while it is wet enough.
        public static bool HissDue(float timer, float every, float wet, float minWet) => every > 0f && wet >= minWet && wet > 0f && timer >= every;

        static float WetNow => WetOverrideForTest >= 0f ? WetOverrideForTest : (WeatherSystem.Instance != null ? WeatherSystem.Instance.Wet : 0f);

        partial void StepWet(float dt, ref float seconds)
        {
            SecondsNow = seconds;
            var D = F;
            if (!D.RainDouseEnabled || !RainDouseLive || _c == null) return;
            if (D.WaterDouseEnabled && (InWaterForTest || Wading.InWater(_c.transform.position)))
            {
                Douse();
                WaterDouses++;
                Vector3 mid = HitFeedback.HitPoint(_c);
                Steam.Puff(mid, Mathf.Max(0, D.WaterDousePuffs), D, 1.2f);
                if (!string.IsNullOrEmpty(D.SteamDouseText)) DamageNumber.Show(mid + Vector3.up * 1.1f, D.SteamDouseText, DamageNumber.NumberKind.Guard);
                return;
            }
            float wet = WetNow;
            seconds = RainSeconds(seconds, wet, D.RainDouseMinWet, D.RainBurnCut);
            SecondsNow = seconds;
            _hissT += dt;
            if (HissDue(_hissT, D.RainHissEvery, wet, D.RainDouseMinWet))
            {
                _hissT = 0f;
                RainHisses++; HissesHere++;
                Steam.Puff(HitFeedback.HitPoint(_c) + Vector3.up * 0.3f, Mathf.Max(0, D.RainHissPuffs), D, 0.5f);
            }
        }

        internal static void RainDouseClearForTest()
        {
            RainDouseLiveForTest = false;
            WetOverrideForTest = -1f;
            InWaterForTest = false;
        }
    }
}
