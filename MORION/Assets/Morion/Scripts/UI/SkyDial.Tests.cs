using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion
{
    public static class SkyDialTests
    {
        // UI_SKYDIAL: the sun starts at the window's left edge at sunrise, is at the top at noon and on the right at
        // sunset, with the moon half a turn behind; the part-of-day word follows the latest start round midnight;
        // stars show only in the dark; the dial sits centred under a minimap; and the live dial puts the sun up at
        // noon and the moon up with stars at midnight, shows the cloud in rain and pops the word when the part changes.
        [AddonSelfTest]
        static IEnumerator SkyDialTest(List<string> results)
        {
            var L = UiSkin.Look;
            const float eps = 0.05f;
            float r = 40f;

            // wheel
            var rise = SkyDial.SkyDialPos(0f, false, r);
            var noon = SkyDial.SkyDialPos(0.25f, false, r);
            var set = SkyDial.SkyDialPos(0.5f, false, r);
            var moonMid = SkyDial.SkyDialPos(0.75f, true, r);
            var moonNoon = SkyDial.SkyDialPos(0.25f, true, r);
            bool wheel = Mathf.Abs(rise.x + r) < eps && Mathf.Abs(rise.y) < eps
                && Mathf.Abs(noon.x) < eps && Mathf.Abs(noon.y - r) < eps
                && Mathf.Abs(set.x - r) < eps && Mathf.Abs(set.y) < eps
                && Mathf.Abs(moonMid.y - r) < eps && moonNoon.y < -r + eps
                && SkyDial.SkyDialPos(0.1f, false, r).x < 0f && SkyDial.SkyDialPos(0.4f, false, r).x > 0f;

            // parts of the day (default starts: dawn .93, morning .03, day .12, evening .40, night .55)
            float[] starts = { 0.93f, 0.03f, 0.12f, 0.4f, 0.55f };
            bool phase = SkyDial.SkyDialPhase(0.25f, starts) == 2 && SkyDial.SkyDialPhase(0.7f, starts) == 4
                && SkyDial.SkyDialPhase(0.97f, starts) == 0 && SkyDial.SkyDialPhase(0.01f, starts) == 0
                && SkyDial.SkyDialPhase(0.06f, starts) == 1 && SkyDial.SkyDialPhase(0.45f, starts) == 3
                && SkyDial.SkyDialPhase(0.5f, null) == -1;

            // stars and pop
            bool stars = SkyDial.SkyDialStars(1f, 0.45f) < 1e-3f && SkyDial.SkyDialStars(0f, 0.45f) > 0.999f
                && SkyDial.SkyDialStars(0.2f, 0.45f) > 0.3f && SkyDial.SkyDialStars(0.2f, 0.45f) < 0.7f;
            bool pop = Mathf.Abs(SkyDial.SkyDialPop(-1f, 0.45f, 1.3f) - 1f) < 1e-3f
                && SkyDial.SkyDialPop(0.2f, 0.45f, 1.3f) > 1.1f
                && Mathf.Abs(SkyDial.SkyDialPop(0.5f, 0.45f, 1.3f) - 1f) < 1e-3f;

            // placement under a 176 px minimap 14 px from the top-right of a 1920x1080 screen (scale 1)
            var at = SkyDial.SkyDialUnder(new Vector2(1730f, 890f), new Vector2(1906f, 1066f), new Vector2(1920f, 1080f), 1f, 8f);
            var at2 = SkyDial.SkyDialUnder(new Vector2(3460f, 1780f), new Vector2(3812f, 2132f), new Vector2(3840f, 2160f), 2f, 8f);
            bool under = Mathf.Abs(at.x + 102f) < eps && Mathf.Abs(at.y + 198f) < eps && Mathf.Abs(at2.x - at.x) < eps && Mathf.Abs(at2.y - at.y) < eps;

            // sky: night top darker than noon top
            SkyDial.SkyDialSky(L, 0.25f, 0f, out var dayTop, out _);
            SkyDial.SkyDialSky(L, 0.75f, 0f, out var nightTop, out _);
            bool sky = dayTop.grayscale > nightTop.grayscale + 0.1f;

            bool rules = wheel && phase && stars && pop && under && sky;
            string rtxt = $"wheel={wheel} phase={phase} stars={stars} pop={pop} under={under} sky={sky}";
            if (!L.SkyDialEnabled)
            {
                results.Add($"UI_SKYDIAL off in profile {rtxt} {(rules ? "PASS" : "FAIL")}");
                yield break;
            }

            if (SkyDial.Instance == null) new GameObject("SkyDial").AddComponent<SkyDial>();
            yield return null;
            var d = SkyDial.Instance;
            if (d == null) { results.Add($"UI_SKYDIAL no dial {rtxt} FAIL"); yield break; }
            bool liveNoon = false, liveNight = false, liveRain = false, livePop = false;
            string ltxt = "";
            try
            {
                d.TestWet = 0f;
                d.TestTime = 0.25f;
                yield return null; yield return null;
                liveNoon = d.SunAt.y > 1f && d.MoonAt.y < -1f && d.Phase == Name(L, 0.25f) && d.StarAlpha < 0.05f && d.CloudAlpha < 1e-3f;
                int changes0 = d.PhaseChanges;
                d.TestTime = 0.75f;
                yield return null; yield return null;
                liveNight = d.MoonAt.y > 1f && d.SunAt.y < -1f && d.Phase == Name(L, 0.75f) && d.StarAlpha > 0.5f;
                livePop = d.PhaseChanges > changes0 || Name(L, 0.25f) == Name(L, 0.75f);
                d.TestWet = 1f;
                yield return null;
                liveRain = d.CloudAlpha > 0.9f && d.StarAlpha < 0.5f;
                ltxt = $"noon={liveNoon} night={liveNight} rain={liveRain} pop={livePop} phase='{d.Phase}' sun=({d.SunAt.x:F0},{d.SunAt.y:F0}) stars={d.StarAlpha:F2}";
            }
            finally { if (d != null) d.ResetForTest(); }

            bool ok = rules && liveNoon && liveNight && liveRain && livePop;
            results.Add($"UI_SKYDIAL {rtxt} {ltxt} {(ok ? "PASS" : "FAIL")}");
        }

        static string Name(Morion.Data.LookProfile L, float t01)
        {
            int i = SkyDial.SkyDialPhase(t01, L.SkyDialPhaseStarts);
            return L.SkyDialPhaseNames != null && i >= 0 && i < L.SkyDialPhaseNames.Length ? L.SkyDialPhaseNames[i] : "";
        }
    }
}
