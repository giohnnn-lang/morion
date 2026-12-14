using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    public static class GoldPopTests
    {
        // UI_GOLDPOP: rules (the coin starts a gain at its full pop, swings under 1 a third of the way, a spend starts at
        // its dip and eases back, both exactly 1 from their time on; a change joins the label only going the same way
        // and soon enough). Live on the status card: gold gained shows "+N" and is counted, a second gain soon after
        // adds into the same label, the coin pops and the count brightens; after its time the label is gone and the coin
        // is back to 1; gold spent shows "-N" with the coin dipped. Her gold is put back. No status card: that part is
        // reported, not judged.
        [AddonSelfTest]
        static IEnumerator GoldPopTest(List<string> results)
        {
            var L = UiSkin.Look;
            bool coin = Mathf.Abs(HudPanel.GoldCoinScale(0f, 0.5f, true, 1.35f, 0.85f) - 1.35f) < 1e-4f
                        && HudPanel.GoldCoinScale(0.5f, 0.5f, true, 1.35f, 0.85f) == 1f
                        && HudPanel.GoldCoinScale(-0.1f, 0.5f, true, 1.35f, 0.85f) == 1f
                        && Mathf.Abs(HudPanel.GoldCoinScale(0.5f / 3f, 0.5f, true, 1.35f, 0.85f) - (1f - 0.35f * 4f / 9f)) < 1e-3f
                        && Mathf.Abs(HudPanel.GoldCoinScale(0f, 0.5f, false, 1.35f, 0.85f) - 0.85f) < 1e-4f
                        && Mathf.Abs(HudPanel.GoldCoinScale(0.25f, 0.5f, false, 1.35f, 0.85f) - 0.9625f) < 1e-4f;
            bool joins = HudPanel.GoldJoins(true, 0.3f, 0.6f) && !HudPanel.GoldJoins(false, 0.3f, 0.6f) && !HudPanel.GoldJoins(true, 0.7f, 0.6f);
            bool rules = coin && joins;

            string live = "no status card (not judged)"; bool liveOk = true;
            var hud = Object.FindAnyObjectByType<HudController>();
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var card = hud != null ? hud.GetComponent<HudPanel>() : null;
            if (UiSkin.On && L.HudSkinEnabled && L.GoldPopEnabled && card != null && card.Root != null && ctl != null && ctl.State != null)
            {
                var st = ctl.State;
                int gold0 = st.Gold;
                bool counted = false, shown = false, joined = false, popped = false, gone = false, spent = false;
                string gainFmt = string.IsNullOrEmpty(L.GoldPopGainFormat) ? "+{0}" : L.GoldPopGainFormat;
                string spendFmt = string.IsNullOrEmpty(L.GoldPopSpendFormat) ? "-{0}" : L.GoldPopSpendFormat;
                float coinNow = 1f;
                try
                {
                    hud.Refresh(ctl);
                    yield return null;
                    hud.Refresh(ctl);
                    int p0 = card.GoldPops;
                    st.Gold = gold0 + 25;
                    hud.Refresh(ctl);
                    counted = card.GoldPops == p0 + 1 && card.GoldPopGain;
                    shown = card.GoldPopText == string.Format(gainFmt, 25);
                    yield return null;
                    st.Gold = gold0 + 35;
                    hud.Refresh(ctl);
                    joined = card.GoldPopText == string.Format(gainFmt, 35) && card.GoldPops == p0 + 2;
                    coinNow = card.GoldCoinScaleNow;
                    popped = L.GoldPopCoinScale <= 1.05f || coinNow > 1f + (L.GoldPopCoinScale - 1f) * 0.6f;
                    float r0 = Time.realtimeSinceStartup;
                    float wait = Mathf.Max(L.GoldPopSeconds, L.GoldPopCoinSeconds) + 0.3f;
                    while (Time.realtimeSinceStartup - r0 < wait) { hud.Refresh(ctl); yield return null; }
                    gone = card.GoldPopAlpha == 0f && Mathf.Abs(card.GoldCoinScaleNow - 1f) < 1e-4f;
                    st.Gold = gold0;
                    hud.Refresh(ctl);
                    spent = !card.GoldPopGain && card.GoldPopText == string.Format(spendFmt, 35)
                            && (L.GoldPopSpendDip >= 0.98f || card.GoldCoinScaleNow < 1f);
                }
                finally
                {
                    st.Gold = gold0;
                    hud.Refresh(ctl);
                }
                liveOk = counted && shown && joined && popped && gone && spent;
                live = $"counted={counted} shown={shown} joined={joined} popped={popped}({coinNow:0.00}) gone={gone} spent={spent}";
            }
            yield return null;
            bool ok = rules && liveOk;
            results.Add($"UI_GOLDPOP coin={coin} joins={joins} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
