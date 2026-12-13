using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    public static class PotionPopTests
    {
        // UI_POTIONPOP: rules (the row's text with the usual colours and no number colours is exactly the old row; a
        // flash is 1 at once, a quarter halfway and gone at its time). Live on the status card: a potion gained flashes
        // gold and is counted, the flash is gone after its time, and an empty potion shows the grey dot; her potion
        // counts are put back. No status card: that part is reported, not judged.
        [AddonSelfTest]
        static IEnumerator PotionPopTest(List<string> results)
        {
            var L = UiSkin.Look;
            bool same = HudPanel.PotionLineText(3, 2, 5, L.PotionPopRedDot, L.PotionPopBlueDot, null, null)
                        == "<color=#F08070>●</color> 3 <size=11>R</size>   <color=#78B4F0>●</color> 2 <size=11>F</size>   가방 5";
            bool flash = HudPanel.PotionFlash(0f, 0.6f) == 1f && HudPanel.PotionFlash(0.6f, 0.6f) == 0f && HudPanel.PotionFlash(-1f, 0.6f) == 0f
                         && Mathf.Abs(HudPanel.PotionFlash(0.3f, 0.6f) - 0.25f) < 1e-4f;
            bool rules = same && flash;

            string live = "no status card (not judged)"; bool liveOk = true;
            var hud = Object.FindAnyObjectByType<HudController>();
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var card = hud != null ? hud.GetComponent<HudPanel>() : null;
            if (UiSkin.On && L.HudSkinEnabled && L.PotionPopEnabled && card != null && card.Root != null && ctl != null && ctl.State != null)
            {
                var st = ctl.State;
                int red0 = st.RedPotions, blue0 = st.BluePotions;
                bool gold = false, counted = false, gone = false, grey = false;
                try
                {
                    hud.Refresh(ctl);
                    int p0 = card.PotionPops;
                    st.RedPotions = red0 + 1;
                    hud.Refresh(ctl);
                    counted = card.PotionPops == p0 + 1;
                    gold = card.RedFlashNow > 0.5f && card.ItemsTextNow.Contains($">{red0 + 1}</color>");
                    float r0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - r0 < L.PotionPopSeconds + 0.3f) { hud.Refresh(ctl); yield return null; }
                    gone = card.RedFlashNow == 0f && !card.ItemsTextNow.Contains($">{red0 + 1}</color>");
                    st.BluePotions = 0;
                    float r1 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - r1 < L.PotionPopSeconds + 0.3f) { hud.Refresh(ctl); yield return null; }
                    grey = card.BlueFlashNow == 0f && card.ItemsTextNow.Contains("<color=#" + ColorUtility.ToHtmlStringRGB(L.PotionPopEmptyDot) + ">●</color> <color=#");
                }
                finally
                {
                    st.RedPotions = red0; st.BluePotions = blue0;
                    hud.Refresh(ctl);
                }
                liveOk = gold && counted && gone && grey;
                live = $"gold={gold} counted={counted} gone={gone} grey={grey}";
            }
            yield return null;
            bool ok = rules && liveOk;
            results.Add($"UI_POTIONPOP same={same} flash={flash} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
