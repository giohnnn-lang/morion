using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    public static class MpShortTests
    {
        // UI_MPSHORT: rules (the shake swings both ways inside its time and stops after; the blink is 0 at both ends
        // and pulses the set number of times; the missing span runs from her mana to the cost and is empty when she
        // has enough). Hook: a skill tried with no mana is turned down and says so, once, and the status card catches
        // it. Live on the card: a shortfall shakes the MP bar both ways within the set reach, blinks a ghost over
        // exactly the missing part, flushes the numbers red, and all of it settles back after its time.
        // No status card / no usable skill / cue off: that part is reported, not judged. Her mana is restored after.
        [AddonSelfTest]
        static IEnumerator MpShortTest(List<string> results)
        {
            const float eps = 1e-3f;
            var L = UiSkin.Look;
            bool rule = Mathf.Abs(HudPanel.MpShortShake(0f, 0.75f, 5f, 13f)) < eps && Mathf.Abs(HudPanel.MpShortShake(0.75f, 0.75f, 5f, 13f)) < eps
                        && Mathf.Abs(HudPanel.MpShortShake(0.9f, 0.75f, 5f, 13f)) < eps;
            float hi = 0f, lo = 0f;
            for (int i = 1; i < 30; i++) { float v = HudPanel.MpShortShake(i * 0.01f, 0.75f, 5f, 13f); hi = Mathf.Max(hi, v); lo = Mathf.Min(lo, v); }
            rule &= hi > 2f && lo < -2f && hi <= 5f + eps && lo >= -5f - eps;
            rule &= HudPanel.MpShortBlink(0f, 0.75f, 2) < eps && HudPanel.MpShortBlink(0.75f, 0.75f, 2) < eps
                    && Mathf.Abs(HudPanel.MpShortBlink(0.1875f, 0.75f, 2) - 1f) < eps && Mathf.Abs(HudPanel.MpShortBlink(0.5625f, 0.75f, 2) - 1f) < eps
                    && HudPanel.MpShortBlink(0.375f, 0.75f, 2) < 0.05f;
            var sp = HudPanel.MpShortSpan(20f, 60f, 100f);
            var full = HudPanel.MpShortSpan(80f, 60f, 100f);
            var over = HudPanel.MpShortSpan(20f, 160f, 100f);
            rule &= Mathf.Abs(sp.x - 0.2f) < eps && Mathf.Abs(sp.y - 0.6f) < eps && Mathf.Abs(full.y - full.x) < eps && Mathf.Abs(over.y - 1f) < eps;

            var hud = Object.FindAnyObjectByType<HudController>();
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var caster = Object.FindAnyObjectByType<SkillCaster>();
            var card = hud != null ? hud.GetComponent<HudPanel>() : null;
            if (!UiSkin.On || !L.HudSkinEnabled || !L.MpShortEnabled || card == null || card.Root == null || ctl == null || ctl.State == null)
            {
                results.Add($"UI_MPSHORT rule={rule} hook/live=(not judged: no status card or cue off) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var st = ctl.State;
            hud.Refresh(ctl); yield return null;   // the card has shown once and listens

            // hook
            string hook = "hook=(not judged: no usable skill that costs mana)"; bool hookOk = true;
            SkillData skill = null;
            if (caster != null && caster.Skills != null)
                foreach (var s in caster.Skills)
                {
                    if (s == null || !SkillData.IsUnlocked(s, st.Level) || (st.CurrentJob != null && !st.CurrentJob.AllowsSkill(s)) || caster.CooldownRemaining(s) > 0f) continue;
                    float cost = st.CurrentJob != null ? st.CurrentJob.GetEffectiveMPCost(s) : s.MPCost;
                    if (cost < 1f) continue;
                    skill = s; break;
                }
            if (skill != null)
            {
                float keep = st.CurrentMP;
                bool refused = false, raised = false, caught = false;
                try
                {
                    st.CurrentMP = 0f;
                    int r0 = SkillCaster.ManaShortsRaised, c0 = card.MpShorts;
                    refused = !caster.TryCast(skill);
                    raised = SkillCaster.ManaShortsRaised == r0 + 1;
                    caught = card.MpShorts == c0 + 1;
                }
                finally { st.CurrentMP = keep; card.MpShortClearForTest(); }
                hookOk = refused && raised && caught;
                hook = $"refused={refused} raised={raised} caught={caught}";
            }
            yield return null;

            // live
            float max = 100f;
            bool shook, ghostOk, red, settled;
            float sHi = 0f, sLo = 0f, gMax = 0f, rMax = 0f, gFrom = -1f, gTo = -1f;
            float secs = Mathf.Max(0.05f, L.MpShortSeconds);
            Vector2 rest = card.MpShortRestForTest;
            try
            {
                card.MpShortForTest(0.2f * max, 0.6f * max);
                float g = Time.unscaledTime, r = Time.realtimeSinceStartup;
                while (Time.unscaledTime - g < secs + 0.2f && Time.realtimeSinceStartup - r < secs + 5f)
                {
                    hud.Refresh(ctl);
                    sHi = Mathf.Max(sHi, card.MpShortShakeNow); sLo = Mathf.Min(sLo, card.MpShortShakeNow);
                    if (card.MpShortGhostAlpha > gMax) { gMax = card.MpShortGhostAlpha; gFrom = card.MpShortGhostFrom; gTo = card.MpShortGhostTo; }
                    rMax = Mathf.Max(rMax, card.MpShortTextRed);
                    yield return null;
                }
                hud.Refresh(ctl);
                settled = Mathf.Abs(card.MpShortShakeNow) < eps && card.MpShortGhostAlpha < eps && card.MpShortTextRed < eps
                          && (card.MpShortPosForTest - rest).sqrMagnitude < 1e-4f;
            }
            finally { card.MpShortClearForTest(); }
            float px = L.MpShortShakePx;
            // the card turns her real max into shares, so judge the ghost against that max
            float realMax = Mathf.Max(1f, ctl.State.ComputeStats().MaxMP);
            var want = HudPanel.MpShortSpan(0.2f * max, 0.6f * max, realMax);
            shook = px <= 0.5f || (sHi > px * 0.3f && sLo < -px * 0.3f && sHi <= px + eps && sLo >= -px - eps);
            ghostOk = want.y - want.x <= 0.002f || L.MpShortNeedColor.a <= 0.01f
                      || (gMax > L.MpShortNeedColor.a * 0.5f && Mathf.Abs(gFrom - want.x) < eps && Mathf.Abs(gTo - want.y) < eps);
            red = rMax > 0.5f;
            bool ok = rule && hookOk && shook && ghostOk && red && settled;
            results.Add($"UI_MPSHORT rule={rule} {hook} shake={shook}({sLo:0.0}..{sHi:0.0}) ghost={ghostOk}({gFrom:0.00}..{gTo:0.00} a{gMax:0.00}) red={red} settled={settled} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
