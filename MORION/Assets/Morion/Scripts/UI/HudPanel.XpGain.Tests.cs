using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    public static class XpGainTests
    {
        // UI_XPGAIN: rules (XP earned counts across level ups and is 0 when it went down; gains within the join time
        // add up; the label fades in, holds, fades out and is gone after its time while it rises to its height).
        // Live on the status card: two gains close together show as one "+12" label with the bar's edge flashing,
        // and the label is gone after its time.
        [AddonSelfTest]
        static IEnumerator XpGainTest(List<string> results)
        {
            var L = UiSkin.Look;
            int need1 = Morion.Core.LevelCurve.XPToNext(1), need2 = Morion.Core.LevelCurve.XPToNext(2);
            bool gained = HudPanel.XpGained(1, 10, 1, 25) == 15 && HudPanel.XpGained(1, need1 - 10, 2, 5) == 15
                          && HudPanel.XpGained(1, need1 - 10, 3, 5) == 10 + need2 + 5
                          && HudPanel.XpGained(2, 5, 1, 50) == 0 && HudPanel.XpGained(1, 20, 1, 20) == 0;
            bool joins = HudPanel.XpJoins(0.1f, 0.6f) && !HudPanel.XpJoins(0.7f, 0.6f);
            float s = 1.2f;
            bool alpha = HudPanel.XpLabelAlpha(0f, s) == 0f && Mathf.Abs(HudPanel.XpLabelAlpha(0.4f, s) - 1f) < 1e-4f
                         && HudPanel.XpLabelAlpha(s * 0.9f, s) > 0f && HudPanel.XpLabelAlpha(s * 0.9f, s) < 1f && HudPanel.XpLabelAlpha(s, s) == 0f;
            bool rise = HudPanel.XpLabelRise(0f, s, 18f) == 0f && Mathf.Abs(HudPanel.XpLabelRise(s, s, 18f) - 18f) < 1e-4f
                        && HudPanel.XpLabelRise(s * 0.5f, s, 18f) > 9f;
            bool rules = gained && joins && alpha && rise;
            string ruleText = $"gained={gained} joins={joins} alpha={alpha} rise={rise}";

            string live = "no status card (not judged)"; bool liveOk = true;
            var hud = Object.FindAnyObjectByType<HudController>();
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var card = hud != null ? hud.GetComponent<HudPanel>() : null;
            if (UiSkin.On && L.HudSkinEnabled && L.XpGainEnabled && card != null && card.Root != null && ctl != null && ctl.State != null)
            {
                int g0 = card.XpGains;
                card.XpGainForTest(7);
                card.XpGainForTest(5);
                bool summed = card.XpGainShown >= 12 && card.XpGains >= g0 + 2;
                float peak = 0f, edge = 0f; string text = "";
                float r0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - r0 < 0.4f)
                {
                    hud.Refresh(ctl);
                    peak = Mathf.Max(peak, card.XpGainAlpha); edge = Mathf.Max(edge, card.XpEdgeAlpha);
                    if (card.XpGainAlpha > 0f) text = card.XpGainText;
                    yield return null;
                }
                float r1 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - r1 < L.XpGainSeconds + 0.4f) { hud.Refresh(ctl); yield return null; }
                bool gone = card.XpGainAlpha == 0f && card.XpEdgeAlpha == 0f;
                bool shows = peak > 0.5f && edge > 0.05f && text.Contains(card.XpGainShown.ToString());
                bool newGain = card.XpGains > g0 + 2;   // a real gain arrived meanwhile and restarted the label
                liveOk = summed && shows && (gone || newGain);
                live = $"summed={summed} shows={shows} gone={gone}{(newGain ? " (new gain meanwhile)" : "")}";
            }
            bool ok = rules && liveOk;
            results.Add($"UI_XPGAIN {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
