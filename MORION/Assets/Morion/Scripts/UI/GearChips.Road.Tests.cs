using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    // UI_ROADCHIP self-test: rules (the road chip fills by the walking rhythm's share; the older calls never show it;
    // the heat chip still reads its own share). Live (pretending the traveler's tunic, the calm stepped by hand): a
    // long calm walk shows the road chip within half a second, nearly full, and a swing that breaks the rhythm takes
    // it away. No heroine, no chip row yet, or the chips or the rhythm off: reported, not judged.
    public static class GearChipsRoadTests
    {
        [AddonSelfTest]
        static IEnumerator RoadChipTest(List<string> results)
        {
            bool rule = GearChips.FillFor(GearChips.Kind.Road, 0f, 0f, false, 0f, 0f, 0f, 0f, 0.6f) == 0.6f && GearChips.FillFor(GearChips.Kind.Road, 0f, 0f, false, 0f, 0f, 0f, 0f, -1f) == 0f
                        && GearChips.FillFor(GearChips.Kind.Road, 1f, 1f, true, 1f, 1f, 1f, 1f) == 0f && GearChips.FillFor(GearChips.Kind.Road, 1f, 1f, true, 1f) == 0f
                        && GearChips.FillFor(GearChips.Kind.Heat, 0f, 0f, false, 0f, 0f, 0f, 0.4f, 1f) == 0.4f;

            string live = "(not judged: no heroine)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var ui = GearChips.Instance;
            float r0 = Time.realtimeSinceStartup;
            while (ctl != null && ui != null && !ui.Attached && Time.realtimeSinceStartup - r0 < 2.5f) yield return null;
            if (ctl != null && (ui == null || !ui.Attached || !UiSkin.Look.GearChipsEnabled || MenuState.AnyOpen)) live = "(not judged: chip row not built yet, off, or a menu open)";
            else if (ctl != null && !ctl.WayfarerEnabledForTest) live = "(not judged: wayfarer off)";
            else if (ctl != null)
            {
                bool on = false, full = false, off = false;
                try
                {
                    PlayerController.TorsoOverrideForTest = "traveler_tunic";
                    ctl.WayfarerClearForTest();
                    ctl.WayfarerStepForTest(ctl.WayfarerQuietForTest + ctl.WayfarerBuildForTest + 5f, true, false);
                    float t0 = Time.realtimeSinceStartup;
                    while (!ui.Shown(GearChips.Kind.Road) && Time.realtimeSinceStartup - t0 < 0.5f) yield return null;
                    on = ui.Shown(GearChips.Kind.Road);
                    full = ui.FillOf(GearChips.Kind.Road) > 0.5f || Time.timeScale <= 0f;
                    ctl.WayfarerStepForTest(0.1f, true, true);
                    t0 = Time.realtimeSinceStartup;
                    while (ui.Shown(GearChips.Kind.Road) && Time.realtimeSinceStartup - t0 < 0.5f) yield return null;
                    off = !ui.Shown(GearChips.Kind.Road);
                }
                finally
                {
                    PlayerController.TorsoOverrideForTest = null;
                    if (ctl != null) ctl.WayfarerClearForTest();
                }
                liveOk = on && full && off;
                live = $"on={on} full={full} off={off}";
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"UI_ROADCHIP rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
