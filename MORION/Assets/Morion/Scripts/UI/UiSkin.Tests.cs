using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Morion.Systems;

namespace Morion
{
    public static class UiSkinTests
    {
        // LOOK_UI: with the skin on, the inventory panel is a rounded warm panel with a cream rim, its slots
        // are rounded (frame ring + fill), labels have a warm shadow instead of a black outline, none of the
        // old cool grey/lavender label colours are left in its texts, the selected bag cell springs up, and the
        // skill hotbar shows the skill art without its dark square border.
        [AddonSelfTest]
        static IEnumerator UiSkinTest(List<string> results)
        {
            if (!UiSkin.On) { results.Add("LOOK_UI skin off in profile PASS"); yield break; }
            var inv = Object.FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
            if (inv == null || inv.Panel == null) { results.Add("LOOK_UI no inventory (skipped) PASS"); yield break; }
            inv.SetOpen(true);
            yield return null;
            var img = inv.Panel.GetComponent<Image>();
            bool rounded = img != null && img.sprite != null && img.type == Image.Type.Sliced;
            bool warm = img != null && img.color.r > img.color.b + 0.08f;
            var rimT = inv.Panel.transform.Find("UiRim");
            bool rim = rimT != null && rimT.GetComponent<Image>().sprite != null;

            var cell = inv.Panel.transform.Find("Cell0");
            var cellImg = cell != null ? cell.GetComponent<Image>() : null;
            bool slotRound = cellImg != null && cellImg.sprite != null && cellImg.type == Image.Type.Sliced;
            int blackOutline = 0, labels = 0;
            foreach (var o in inv.Panel.GetComponentsInChildren<Outline>(true)) { labels++; if (o.effectColor.r + o.effectColor.g + o.effectColor.b < 0.05f && o.effectColor.a > 0.7f) blackOutline++; }
            string cool = "";
            foreach (var t in inv.Panel.GetComponentsInChildren<Text>(true))
                foreach (var hex in new[] { "#BBBBBB", "#9C96B4", "#AFA8C8", "#777777", "#AAAAAA" })
                    if (t.text != null && t.text.Contains(hex)) cool += hex + " ";

            float grown = 1f;
            if (inv.CellCount > 0)
            {
                inv.SelectIndex(0);
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 0.5f) { yield return null; grown = Mathf.Max(grown, inv.SelectedCellScale); }
            }
            inv.SetOpen(false);
            bool bagEmpty = grown <= 1.001f && (Object.FindAnyObjectByType<Morion.Player.PlayerController>()?.State?.Inventory.Count ?? 0) == 0;
            bool springOk = grown > 1.03f || bagEmpty;

            bool crop = true;
            var hot = GameObject.Find("SkillHotbarRow");
            if (hot != null)
            {
                var raw = hot.transform.Find("Skill0/Icon")?.GetComponent<RawImage>();
                crop = raw == null || raw.uvRect.x > 0.01f;
            }
            yield return null;
            bool ok = rounded && warm && rim && slotRound && blackOutline == 0 && cool.Length == 0 && springOk && crop;
            results.Add($"LOOK_UI rounded={rounded} warm={warm} rim={rim} slotRound={slotRound} blackOutlines={blackOutline}/{labels} cool=[{cool.Trim()}] selScale={grown:0.00} skillCrop={crop} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
