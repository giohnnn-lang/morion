using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class DamageSizeByHitTests
    {
        // DMG_SIZEBYHIT: a hit twice the running average shows larger and lives longer, a small chip shows
        // smaller, the rule stays inside its limits, labels with letters are not scaled, and the average
        // follows the hits. The running average is put back afterwards.
        [AddonSelfTest]
        static IEnumerator DamageSizeByHitTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            if (!L.DmgSkinEnabled || !L.DmgScaleEnabled) { results.Add("DMG_SIZEBYHIT off in profile PASS"); yield break; }

            float g = L.DmgScaleGain, lo = L.DmgScaleMin, hi = L.DmgScaleMax;
            bool rule = Mathf.Abs(DamageNumber.SizeByValue(10f, 10f, g, lo, hi) - Mathf.Clamp(1f, lo, hi)) < 0.001f
                     && DamageNumber.SizeByValue(20f, 10f, g, lo, hi) > DamageNumber.SizeByValue(10f, 10f, g, lo, hi)
                     && DamageNumber.SizeByValue(5f, 10f, g, lo, hi) < DamageNumber.SizeByValue(10f, 10f, g, lo, hi)
                     && DamageNumber.SizeByValue(10000f, 1f, g, lo, hi) <= hi + 0.001f
                     && DamageNumber.SizeByValue(1f, 10000f, g, lo, hi) >= lo - 0.001f;
            bool parse = DamageNumber.ParseHitValue("42") == 42f && DamageNumber.ParseHitValue("42" + L.DmgCritSuffix) == 42f
                      && DamageNumber.ParseHitValue("MISS") < 0f && DamageNumber.ParseHitValue("x2") < 0f && DamageNumber.ParseHitValue("12a") < 0f;
            bool avgRule = DamageNumber.NextAverage(0f, 30f, 0.2f) == 30f && DamageNumber.NextAverage(10f, 20f, 0.5f) == 15f;

            float saved = DamageNumber.HitAverage;
            bool big = false, small = false, longer = false, moved = false, label = false;
            float bigScale = 0f, smallScale = 0f;
            var spot = new Vector3(0f, 44f, 0f);   // high above the map, away from the fight
            try
            {
                DamageNumber.ResetHitAverageForTest(20f);
                DamageNumber.Spawn(spot, "20");
                var even = DamageNumber.Last;
                float evenPeak = even.PeakScale, evenLife = even.LifeForTest;

                DamageNumber.ResetHitAverageForTest(20f);
                DamageNumber.Spawn(spot + Vector3.right * 6f, "60");
                var heavy = DamageNumber.Last;
                bigScale = DamageNumber.LastHitScale;
                big = heavy.PeakScale > evenPeak * 1.1f && DamageNumber.LastHitBig;
                longer = L.DmgScaleBigLife <= 1f || heavy.LifeForTest > evenLife;
                moved = DamageNumber.HitAverage > 20f;

                DamageNumber.ResetHitAverageForTest(20f);
                DamageNumber.Spawn(spot + Vector3.forward * 6f, "4");
                var chip = DamageNumber.Last;
                smallScale = DamageNumber.LastHitScale;
                small = chip.PeakScale < evenPeak * 0.95f && !DamageNumber.LastHitBig;

                int before = DamageNumber.HitsScaled;
                DamageNumber.Spawn(spot + Vector3.back * 6f, "MISS");
                label = DamageNumber.HitsScaled == before;
            }
            finally { DamageNumber.ResetHitAverageForTest(saved); }
            yield return null;

            bool ok = rule && parse && avgRule && big && longer && small && moved && label;
            results.Add($"DMG_SIZEBYHIT rule={rule} parse={parse} avg={avgRule} big={big}({bigScale:0.00}) longer={longer} small={small}({smallScale:0.00}) moved={moved} label={label} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
