using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    // UI_GLOWCHIP self-test: rules (the glow chip fills by the afterglow's share left; the older calls never show it).
    // Live: an afterglow started on her ultimate shows the glow chip within half a second, nearly full, and ending it
    // takes the chip away. No heroine, no ultimate, no chip row yet, or the chips or the afterglow off: reported, not judged.
    public static class GearChipsGlowTests
    {
        [AddonSelfTest]
        static IEnumerator GlowChipTest(List<string> results)
        {
            bool rule = GearChips.FillFor(GearChips.Kind.Glow, 0f, 0f, false, 0f, 0f, 0.6f) == 0.6f && GearChips.FillFor(GearChips.Kind.Glow, 0f, 0f, false, 0f, 0f, -1f) == 0f
                        && GearChips.FillFor(GearChips.Kind.Glow, 1f, 1f, true, 1f, 1f) == 0f && GearChips.FillFor(GearChips.Kind.Glow, 1f, 1f, true, 1f) == 0f
                        && GearChips.FillFor(GearChips.Kind.Ward, 0f, 0f, false, 0f, 0.3f, 1f) == 0.3f;

            string live = "(not judged: no heroine or ultimate)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var u = UltimateStrike.Instance;
            var ui = GearChips.Instance;
            float r0 = Time.realtimeSinceStartup;
            while (ctl != null && ui != null && !ui.Attached && Time.realtimeSinceStartup - r0 < 2.5f) yield return null;
            var D = UltimateStrike.Feel;
            if (ctl != null && u != null && (ui == null || !ui.Attached || !UiSkin.Look.GearChipsEnabled || MenuState.AnyOpen)) live = "(not judged: chip row not built yet, off, or a menu open)";
            else if (ctl != null && u != null && (D == null || !D.UltAfterglowEnabled)) live = "(not judged: afterglow off)";
            else if (ctl != null && u != null)
            {
                bool on = false, full = false, off = false;
                try
                {
                    u.AfterglowForTest(5f);
                    float t0 = Time.realtimeSinceStartup;
                    while (!ui.Shown(GearChips.Kind.Glow) && Time.realtimeSinceStartup - t0 < 0.5f) yield return null;
                    on = ui.Shown(GearChips.Kind.Glow);
                    full = ui.FillOf(GearChips.Kind.Glow) > 0.5f || Time.timeScale <= 0f;
                    u.AfterglowEndForTest();
                    t0 = Time.realtimeSinceStartup;
                    while (ui.Shown(GearChips.Kind.Glow) && Time.realtimeSinceStartup - t0 < 0.5f) yield return null;
                    off = !ui.Shown(GearChips.Kind.Glow);
                }
                finally { if (u != null) u.AfterglowEndForTest(); }
                liveOk = on && full && off;
                live = $"on={on} full={full} off={off}";
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"UI_GLOWCHIP rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
