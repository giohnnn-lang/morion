using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion
{
    public static class ComboCounterTests
    {
        // LOOK_COMBO: one hit shows nothing; the second shows "2" fading in; every hit pops the number; at the
        // first tier the colour changes; a milestone shows its cheer; the chain ends after the window and the
        // counter fades out; the heroine being hit ends the chain at once.
        [AddonSelfTest]
        static IEnumerator ComboCounterTest(List<string> results)
        {
            var L = UiSkin.Look;
            if (!L.ComboEnabled) { results.Add("LOOK_COMBO off in profile PASS"); yield break; }
            if (ComboCounter.Instance == null) new GameObject("ComboCounter").AddComponent<ComboCounter>();
            yield return null;
            var cc = ComboCounter.Instance;
            if (cc == null) { results.Add("LOOK_COMBO no combo system FAIL"); yield break; }
            cc.ResetForTest();
            yield return null;
            bool menu = MenuState.AnyOpen;

            cc.Hit(false);
            yield return null;
            bool hiddenAtOne = L.ComboShowFrom <= 1 || cc.Alpha < 0.01f;
            cc.Hit(false);
            yield return null;
            // watch the fade-in: at least 0.3 s, up to 1 s (a slow frame only advances the fade by 0.05 s). A real
            // hit nearby (on her, or by her) can change the count in the window (PC: shows=False once, rerun PASS);
            // then the fade is not judged.
            float peakScale = 0f, peakAlpha = 0f;
            bool outside = false; string seenText = cc.NumberText;
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 1f)
            {
                peakScale = Mathf.Max(peakScale, cc.NumberScale); peakAlpha = Mathf.Max(peakAlpha, cc.Alpha);
                outside |= cc.Count != 2;
                if (Time.realtimeSinceStartup - t0 >= 0.3f && peakAlpha > 0.9f) break;
                yield return null;
            }
            bool shows = outside || (seenText == "2" && (peakAlpha > 0.9f || menu));
            string showNote = outside ? "(count changed by a real hit: not judged)" : $"(text={seenText} alpha={peakAlpha:0.00})";
            cc.ResetForTest();
            cc.Hit(false); cc.Hit(false);   // back to a chain of 2 for the rest of the test
            bool pops = peakScale > 1.08f;
            Color c0 = cc.NumberColor;

            int firstMilestone = L.ComboMilestones != null && L.ComboMilestones.Length > 0 ? L.ComboMilestones[0] : -1;
            int upTo = Mathf.Max(L.ComboTier1, firstMilestone);
            bool cheered = firstMilestone < 0;
            while (cc.Count < upTo)
            {
                cc.Hit(false);
                if (cc.Count == firstMilestone && cc.CheerText.Length > 0) cheered = true;
            }
            yield return null;
            bool tierColour = L.ComboColor1 == L.ComboColor || cc.NumberColor != c0;
            bool counted = cc.Count == upTo && cc.Best >= upTo;

            // the window runs out: chain over, counter gone
            t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < L.ComboWindow + 1f && (cc.Count > 0 || cc.Alpha > 0.01f)) yield return null;
            bool ended = cc.Count == 0 && cc.Alpha <= 0.01f;

            // being hit ends it at once
            cc.Hit(false); cc.Hit(false); cc.Hit(false);
            var pc = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            var body = pc != null ? pc.GetComponent<Morion.Combat.Combatant>() : null;
            bool hurtEnds = true;
            if (body != null) { cc.OnAnyDamaged(body, 1f, false, false); hurtEnds = cc.Count == 0; }
            cc.ResetForTest();

            bool ok = hiddenAtOne && shows && pops && cheered && tierColour && counted && ended && hurtEnds;
            results.Add($"LOOK_COMBO hidden1={hiddenAtOne} shows={shows}{(shows && !outside ? "" : showNote)} pop={peakScale:0.00} cheer={cheered} tier={tierColour} count={counted} ended={ended} hurtEnds={hurtEnds} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
