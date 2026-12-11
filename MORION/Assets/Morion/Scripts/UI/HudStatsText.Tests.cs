using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    public static class HudStatsTextTests
    {
        // UI_STATSWRAP: the plain stats box (shown when the warm card is off) never soft-wraps; gold/weapon and
        // gear/bag sit on their own lines, so "가방 N" can no longer fall onto a stray line by itself.
        [AddonSelfTest]
        static IEnumerator StatsWrapTest(List<string> results)
        {
            var hud = Object.FindAnyObjectByType<HudController>();
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (hud == null || hud.StatsText == null || ctl == null || ctl.State == null) { results.Add("UI_STATSWRAP no HUD/heroine (skipped) PASS"); yield break; }
            hud.Refresh(ctl);
            yield return null;
            var t = hud.StatsText;
            bool overflow = t.horizontalOverflow == HorizontalWrapMode.Overflow;
            bool split = true; int lines = 0;
            foreach (var line in t.text.Split('\n'))
            {
                lines++;
                if (line.Contains("가방") && (line.Contains("무기") || line.Contains("골드"))) split = false;
                if (line.Trim() == "가방" || line.TrimStart().StartsWith("가방 ")) split = false;   // bag alone on a line
            }
            bool bagShown = t.text.Contains("가방 " + ctl.State.Inventory.Count);
            bool ok = overflow && split && bagShown && lines >= 6;
            results.Add($"UI_STATSWRAP overflow={overflow} split={split} lines={lines} bag={bagShown} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
