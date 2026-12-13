using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion
{
    public static class MultiKillBannerTests
    {
        // UI_MULTIKILL: rules (no word below 2; 2, 3, 4 have their own words and past them the counted line; the
        // colour follows the count and holds at the last; kills within the window add up, a later one starts over;
        // the banner pops in large, holds, then fades). Live: three kills close together show the 3-word banner,
        // big at first and settling; a kill after the window starts a new run and shows nothing; the banner fades.
        [AddonSelfTest]
        static IEnumerator MultiKillTest(List<string> results)
        {
            var L = UiSkin.Look;
            bool words = MultiKillBanner.Title(L, 1) == "" && MultiKillBanner.Title(L, 2) == L.MultiKillWords[0]
                      && MultiKillBanner.Title(L, 3) == L.MultiKillWords[1] && MultiKillBanner.Title(L, 7) == string.Format(L.MultiKillMore, 7);
            bool colors = MultiKillBanner.ColorFor(L, 2) == L.MultiKillColors[0] && MultiKillBanner.ColorFor(L, 99) == L.MultiKillColors[L.MultiKillColors.Length - 1];
            bool run = MultiKillBanner.NextRun(2, 10f, 10.5f, 1f) == 3 && MultiKillBanner.NextRun(2, 10f, 12f, 1f) == 1;
            bool fade = MultiKillBanner.AlphaAt(0.5f, 1f, 0.5f) == 1f && Mathf.Abs(MultiKillBanner.AlphaAt(1.25f, 1f, 0.5f) - 0.5f) < 1e-4f
                     && MultiKillBanner.AlphaAt(2f, 1f, 0.5f) == 0f && MultiKillBanner.ScaleAt(0f, 1.6f) > 1.5f && Mathf.Abs(MultiKillBanner.ScaleAt(1f, 1.6f) - 1f) < 1e-4f;
            bool rules = words && colors && run && fade;

            var mk = MultiKillBanner.EnsureForTest();
            float hold = L.MultiKillHold, fadeS = L.MultiKillFade;
            bool shows = false, big = false, settles = false, restart = false, gone = false;
            try
            {
                L.MultiKillHold = 0.3f; L.MultiKillFade = 0.2f;
                mk.ResetForTest();
                float now = Time.unscaledTime;
                int b0 = mk.Banners;
                mk.KillForTest(now - 0.4f); mk.KillForTest(now - 0.2f); mk.KillForTest(now);
                yield return null;
                shows = mk.Banners == b0 + 2 && mk.LastCount == 3 && mk.LastText == MultiKillBanner.Title(L, 3) && mk.Alpha > 0.9f
                     && mk.LastColor == MultiKillBanner.ColorFor(L, 3);
                big = mk.Scale > 1.05f;
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 0.25f) yield return null;
                settles = mk.Scale < 1.08f;
                int b1 = mk.Banners;
                mk.KillForTest(Time.unscaledTime + 5f);   // long after the window
                restart = mk.Run == 1 && mk.Banners == b1;
                t0 = Time.realtimeSinceStartup;
                while (mk.Alpha > 0.01f && Time.realtimeSinceStartup - t0 < 2f) yield return null;
                gone = mk.Alpha <= 0.01f;
            }
            finally
            {
                L.MultiKillHold = hold; L.MultiKillFade = fadeS;
                mk.ResetForTest();
            }
            bool ok = rules && shows && big && settles && restart && gone;
            results.Add($"UI_MULTIKILL words={words} colors={colors} run={run} fade={fade} shows={shows} big={big} settles={settles} restart={restart} gone={gone} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
