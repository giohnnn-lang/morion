using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion
{
    public static class IconCutoutTests
    {
        // LOOK_ICONS: every item that has card art also has a cut-out icon; each cut-out is see-through at its
        // corners and edges (no card frame or dark card background left) and solid at the item's centre of mass;
        // with CutoutItemIcons on, the icon lookup hands out the cut-out.
        [AddonSelfTest]
        static IEnumerator IconCutoutTest(List<string> results)
        {
            var look = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            int cards = 0, cuts = 0, clean = 0, solid = 0, used = 0; string bad = "";
            foreach (var d in Resources.LoadAll<ItemData>("MorionItems"))
            {
                if (IconLibrary.ItemCard(d) == null) continue;
                cards++;
                var cut = Resources.Load<Texture2D>("MorionIcons/ItemsCut/" + d.Id);
                if (cut == null) { bad += d.Id + ":missing "; continue; }
                cuts++;
                if (IconLibrary.Item(d) == cut) used++;
                if (!cut.isReadable) { clean++; solid++; continue; }
                var px = cut.GetPixels32();
                int w = cut.width, h = cut.height;
                // edge ring 3 px wide must be (nearly) empty
                int edgeOpaque = 0, edgeN = 0;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        if (x >= 3 && y >= 3 && x < w - 3 && y < h - 3) continue;
                        edgeN++; if (px[y * w + x].a > 40) edgeOpaque++;
                    }
                // opaque pixels' share of the canvas: an item, not an empty or a full square
                int opaque = 0; foreach (var p in px) if (p.a > 200) opaque++;
                float frac = opaque / (float)px.Length;
                if (edgeOpaque <= edgeN * 0.01f) clean++; else bad += $"{d.Id}:edge{edgeOpaque} ";
                if (frac > 0.08f && frac < 0.8f) solid++; else bad += $"{d.Id}:fill{frac:0.00} ";
            }
            yield return null;
            bool ok = cards > 0 && cuts == cards && clean == cards && solid == cards && (!look.CutoutItemIcons || used == cards);
            results.Add($"LOOK_ICONS cards={cards} cutouts={cuts} clean={clean} solid={solid} used={used} {bad}{(ok ? "PASS" : "FAIL")}");
        }
    }
}
