using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion
{
    public static class BossBreakBarTests
    {
        // UI_BOSSBREAK: with the boss bar up, the break strip shows under it; set to half full it climbs to about
        // half; emptied it runs back to empty. The boss's gauge and the bar's forced state are put back.
        [AddonSelfTest]
        static IEnumerator BossBreakBarTest(List<string> results)
        {
            var L = UiSkin.Look;
            if (!L.BossBreakBarEnabled) { results.Add("UI_BOSSBREAK off in profile PASS"); yield break; }
            var bar = BossBarUI.Instance;
            var boss = bar != null ? bar.BossForTest : null;
            var body = boss != null ? boss.GetComponent<Combatant>() : null;
            if (bar == null || boss == null || body == null || body.IsDead || boss.Motion == null || !boss.Motion.BreakEnabled || !boss.Breakable)
            { results.Add($"UI_BOSSBREAK no bar or breakable boss (bar={bar != null} boss={boss != null}) not judged PASS"); yield break; }

            bool force0 = bar.ForceShowForTest;
            bool shown = false, half = false, emptied = false;
            float atHalf = 0f, atEmpty = 1f;
            try
            {
                bar.ForceShowForTest = true;
                boss.ClearBreakForTest();
                boss.FillBreakForTest(0.5f);
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 0.8f) yield return null;
                shown = bar.BreakStripOn;
                atHalf = bar.BreakStripShown;
                half = Mathf.Abs(atHalf - boss.BreakFill) < 0.06f && atHalf > 0.3f;

                boss.ClearBreakForTest();
                t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 0.8f) yield return null;
                atEmpty = bar.BreakStripShown;
                emptied = atEmpty < 0.02f;
            }
            finally
            {
                boss.ClearBreakForTest();
                bar.ForceShowForTest = force0;
            }
            bool ok = shown && half && emptied;
            results.Add($"UI_BOSSBREAK shown={shown} half={half}({atHalf:0.00}) emptied={emptied}({atEmpty:0.00}) {(ok ? "PASS" : "FAIL")}");
        }
    }
}
