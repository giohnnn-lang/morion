using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    // UI_WARDCHIP self-test: rules (the ward chip fills by the ward's share left, 0 when there is none; the older
    // five-number call never shows it). Live: a ward started on her (pretending the guardian shield) shows the ward chip
    // within half a second, full or nearly so, and clearing the ward takes it away. No heroine, no chip row yet, or
    // the chips or the ward off: reported, not judged.
    public static class GearChipsWardTests
    {
        [AddonSelfTest]
        static IEnumerator WardChipTest(List<string> results)
        {
            bool rule = GearChips.FillFor(GearChips.Kind.Ward, 0f, 0f, false, 0f, 0.7f) == 0.7f && GearChips.FillFor(GearChips.Kind.Ward, 0f, 0f, false, 0f, -1f) == 0f
                        && GearChips.FillFor(GearChips.Kind.Ward, 1f, 1f, true, 1f) == 0f && GearChips.FillFor(GearChips.Kind.Spore, 0f, 0f, false, 0.4f, 1f) == 0.4f;

            string live = "(not judged: no heroine)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var ui = GearChips.Instance;
            float r0 = Time.realtimeSinceStartup;
            while (ctl != null && ui != null && !ui.Attached && Time.realtimeSinceStartup - r0 < 2.5f) yield return null;
            if (ctl != null && (ui == null || !ui.Attached || !UiSkin.Look.GearChipsEnabled || MenuState.AnyOpen)) live = "(not judged: chip row not built yet, off, or a menu open)";
            else if (ctl != null && !ctl.WardEnabledForTest) live = "(not judged: guardian ward off)";
            else if (ctl != null)
            {
                bool on = false, full = false, off = false;
                try
                {
                    PlayerController.ShieldOverrideForTest = "guardian_shield";
                    ctl.WardClearForTest();
                    ctl.GuardianWardForTest(false);
                    float t0 = Time.realtimeSinceStartup;
                    while (!ui.Shown(GearChips.Kind.Ward) && Time.realtimeSinceStartup - t0 < 0.5f) yield return null;
                    on = ui.Shown(GearChips.Kind.Ward);
                    full = ui.FillOf(GearChips.Kind.Ward) > 0.5f || Time.timeScale <= 0f;
                    ctl.WardClearForTest();
                    t0 = Time.realtimeSinceStartup;
                    while (ui.Shown(GearChips.Kind.Ward) && Time.realtimeSinceStartup - t0 < 0.5f) yield return null;
                    off = !ui.Shown(GearChips.Kind.Ward);
                }
                finally
                {
                    PlayerController.ShieldOverrideForTest = null;
                    if (ctl != null) ctl.WardClearForTest();
                }
                liveOk = on && full && off;
                live = $"on={on} full={full} off={off}";
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"UI_WARDCHIP rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
