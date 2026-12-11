using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    public static class ShopJuiceTests
    {
        // LOOK_SHOP: in the shop the selected row slides out to the right while the others stay put, and a buy
        // refused for lack of gold shakes the row for a moment and settles. Gold is restored after.
        [AddonSelfTest]
        static IEnumerator ShopJuiceTest(List<string> results)
        {
            if (!UiSkin.On) { results.Add("LOOK_SHOP skin off in profile PASS"); yield break; }
            var keeper = Object.FindAnyObjectByType<Shopkeeper>();
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var cat = ItemCatalog.Load();
            if (keeper == null || keeper.Shop == null || ctl == null || ctl.State == null || cat == null || MenuState.AnyOpen) { results.Add("LOOK_SHOP no shop/heroine (skipped) PASS"); yield break; }
            var L = UiSkin.Look;
            var ui = ShopUI.Ensure();
            ui.Open(keeper.Shop, cat);
            if (ui.WareCount < 3) { ui.Close(); results.Add("LOOK_SHOP too few wares (skipped) PASS"); yield break; }
            ui.Select(2);
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 0.5f) yield return null;
            float sel = ui.RowOffset(2), other = Mathf.Abs(ui.RowOffset(0));
            bool slid = sel > L.UiRowSlide * 0.6f && other < 1.5f;

            int gold = ctl.State.Gold;
            ctl.State.Gold = 0;
            bool refused = !ui.BuySelected();
            yield return null;
            bool shook = ui.Shaking;
            t0 = Time.realtimeSinceStartup;
            while (ui.Shaking && Time.realtimeSinceStartup - t0 < L.UiDenyShakeTime + 0.5f) yield return null;
            bool settled = !ui.Shaking;
            ctl.State.Gold = gold;
            ui.Close();
            yield return null;

            bool ok = slid && refused && shook && settled;
            results.Add($"LOOK_SHOP slide={sel:0.0}/{L.UiRowSlide:0} others={other:0.0} refused={refused} shake={shook} settled={settled} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
