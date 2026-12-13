using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    // UI_GEARCHIPS self-test: rules (each kind's fill: the moon by darkness, the fox burst by what is left, the leaf
    // full while it gathers, the spore ring by its rest; the row packs left to right). Live: with the hotbar up and
    // her in the scene, a pretended fox-charm burst puts the fox chip on screen with some fill; cleared, it goes
    // away. No hotbar, no heroine or the chips off: reported, not judged.
    public static class GearChipsTests
    {
        [AddonSelfTest]
        static IEnumerator GearChipsTest(List<string> results)
        {
            bool fill = GearChips.FillFor(GearChips.Kind.Moon, 0.6f, 0f, false, 0f) == 0.6f && GearChips.FillFor(GearChips.Kind.Fox, 0f, 0.3f, false, 0f) == 0.3f
                        && GearChips.FillFor(GearChips.Kind.Leaf, 0f, 0f, true, 0f) == 1f && GearChips.FillFor(GearChips.Kind.Leaf, 0f, 0f, false, 0f) == 0f
                        && GearChips.FillFor(GearChips.Kind.Spore, 0f, 0f, false, 2f) == 1f && GearChips.FillFor(GearChips.Kind.Moon, -1f, 0f, false, 0f) == 0f;
            bool pack = GearChips.ChipX(0, 10f, 26f, 4f) == 10f && GearChips.ChipX(2, 10f, 26f, 4f) == 70f;
            bool rules = fill && pack;

            string live = "(not judged)"; bool liveOk = true;
            var ui = GearChips.Instance;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            float r0 = Time.realtimeSinceStartup;
            while (ui != null && !ui.Attached && Time.realtimeSinceStartup - r0 < 2.5f) yield return null;
            if (ui == null || !ui.Attached || ctl == null || !UiSkin.Look.GearChipsEnabled || !ctl.FoxEnabledForTest || MenuState.AnyOpen)
                live = "(not judged: no hotbar, no heroine, chips or fox charm off, or a menu open)";
            else
            {
                bool on = false, filled = false, off = false;
                try
                {
                    PlayerController.AccessoryOverrideForTest = "fox_charm";
                    ctl.FoxDodgeForTest();
                    ctl.FoxStartNowForTest();
                    float t0 = Time.realtimeSinceStartup;
                    while (!ui.Shown(GearChips.Kind.Fox) && Time.realtimeSinceStartup - t0 < 0.5f) yield return null;
                    on = ui.Shown(GearChips.Kind.Fox) && ui.ShownCount >= 1;
                    filled = ui.FillOf(GearChips.Kind.Fox) > 0.05f || Time.timeScale <= 0f;
                    ctl.FoxClearForTest();
                    t0 = Time.realtimeSinceStartup;
                    while (ui.Shown(GearChips.Kind.Fox) && Time.realtimeSinceStartup - t0 < 0.5f) yield return null;
                    off = !ui.Shown(GearChips.Kind.Fox);
                }
                finally
                {
                    PlayerController.AccessoryOverrideForTest = null;
                    ctl.FoxClearForTest();
                }
                liveOk = on && filled && off;
                live = $"on={on} filled={filled} off={off}";
            }
            bool ok = rules && liveOk;
            results.Add($"UI_GEARCHIPS fill={fill} pack={pack} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
