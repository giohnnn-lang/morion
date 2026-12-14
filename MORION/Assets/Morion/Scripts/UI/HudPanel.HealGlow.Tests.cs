using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    public static class HealGlowTests
    {
        // UI_HEALGLOW: rules (a rise of at least the minimum counts as healed, a smaller one or a fall does not;
        // heals within the join time join; the glow rises, holds, fades and is gone after its time). Live on the
        // status card: a shown heal lights a band over exactly the healed part with the glow round the bar, both
        // gone after their time; and a real rise in her HP is caught as a heal. Her HP is restored after.
        [AddonSelfTest]
        static IEnumerator HealGlowTest(List<string> results)
        {
            var L = UiSkin.Look;
            bool gain = Mathf.Abs(HudPanel.HealGain(0.3f, 0.6f, 0.01f) - 0.3f) < 1e-4f && HudPanel.HealGain(0.3f, 0.305f, 0.01f) == 0f
                        && HudPanel.HealGain(0.6f, 0.3f, 0.01f) == 0f;
            bool joins = HudPanel.HealJoins(0.2f, 0.5f) && !HudPanel.HealJoins(0.8f, 0.5f);
            float s = 1f, h = 0.45f;
            bool fade = HudPanel.HealFade(0f, s, h) == 0f && Mathf.Abs(HudPanel.HealFade(0.3f, s, h) - 1f) < 1e-4f
                        && HudPanel.HealFade(0.8f, s, h) > 0f && HudPanel.HealFade(0.8f, s, h) < 1f
                        && HudPanel.HealFade(0.7f, s, h) > HudPanel.HealFade(0.9f, s, h) && HudPanel.HealFade(s, s, h) == 0f;
            bool rules = gain && joins && fade;
            string ruleText = $"gain={gain} joins={joins} fade={fade}";

            string live = "no status card (not judged)"; bool liveOk = true;
            var hud = Object.FindAnyObjectByType<HudController>();
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var body = ctl != null ? ctl.GetComponent<Morion.Combat.Combatant>() : null;
            var card = hud != null ? hud.GetComponent<HudPanel>() : null;
            if (UiSkin.On && L.HudSkinEnabled && L.HealGlowEnabled && card != null && card.Root != null && ctl != null && ctl.State != null && body != null)
            {
                float max = Mathf.Max(1f, body.MaxHP), keep = body.HP;
                try
                {
                    // shown heal: band over 0.25..0.7
                    hud.Refresh(ctl);
                    int g0 = card.HealGlows;
                    card.HealGlowForTest(0.25f, 0.7f);
                    float peakBand = 0f, peakGlow = 0f, bandFrom = -1f, bandTo = -1f;
                    float r0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - r0 < 0.35f)
                    {
                        hud.Refresh(ctl);
                        if (card.HealBandAlpha > peakBand) { peakBand = card.HealBandAlpha; bandFrom = card.HealBandFrom; bandTo = card.HealBandTo; }
                        peakGlow = Mathf.Max(peakGlow, card.HealGlowAlpha);
                        yield return null;
                    }
                    bool shown = card.HealGlows >= g0 + 1 && peakGlow > 0.05f
                                 && (card.HpShown < 0.25f + 0.01f || (peakBand > 0.3f && Mathf.Abs(bandFrom - 0.25f) < 0.02f && Mathf.Abs(bandTo - 0.7f) < 0.02f));
                    float r1 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - r1 < L.HealGlowSeconds + 0.3f) { hud.Refresh(ctl); yield return null; }
                    bool gone = card.HealBandAlpha == 0f && card.HealGlowAlpha == 0f;

                    // a real heal: drop her to 30 %, settle, then back to 80 %
                    body.SetHealth(max * 0.3f, max);
                    for (int i = 0; i < 3; i++) { hud.Refresh(ctl); yield return null; }
                    int g2 = card.HealGlows;
                    body.SetHealth(max * 0.8f, max);
                    hud.Refresh(ctl); yield return null; hud.Refresh(ctl);
                    bool hpHeld = Mathf.Abs(body.HP - max * 0.8f) < 0.5f;
                    bool caught = card.HealGlows > g2 && card.HealBandTo > 0.7f;
                    liveOk = shown && (gone || card.HealGlows > g0 + 1) && (caught || !hpHeld);
                    live = $"shown={shown}(band {peakBand:0.##} {bandFrom:0.00}-{bandTo:0.00} glow {peakGlow:0.##}) gone={gone} caught={caught}{(hpHeld ? "" : " (HP moved by something else: not judged)")}";
                }
                finally { body.SetHealth(keep, max); }
                hud.Refresh(ctl);
            }
            yield return null;
            bool ok = rules && liveOk;
            results.Add($"UI_HEALGLOW {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
