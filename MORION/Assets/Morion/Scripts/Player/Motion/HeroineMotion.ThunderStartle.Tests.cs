using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class ThunderStartleTests
    {
        // HMOTION_THUNDERSTARTLE: rules (the sky is looked at only after the delay, for its length, after a clap near
        // enough, never with the profile off); live on her: a far clap leaves her calm, a near one starts her (the
        // Startle pose) and, with monsters ignored, her eyes go to a point above her eyes for a moment, then let go;
        // the thunder's own rumble reaches her. Guarding (no start by design) is not judged.
        [AddonSelfTest]
        static IEnumerator ThunderStartleTest(List<string> results)
        {
            bool rule = HeroineMotion.SkyLookable(true, 1f, 0.2f, 0.5f, 0.2f, 1f)
                        && !HeroineMotion.SkyLookable(true, 1f, 0.2f, 0.1f, 0.2f, 1f)
                        && !HeroineMotion.SkyLookable(true, 1f, 0.2f, 1.3f, 0.2f, 1f)
                        && !HeroineMotion.SkyLookable(true, 0.1f, 0.2f, 0.5f, 0.2f, 1f)
                        && !HeroineMotion.SkyLookable(false, 1f, 0.2f, 0.5f, 0.2f, 1f);

            string live = "no heroine (not judged)"; bool liveOk = true;
            var hm = Object.FindFirstObjectByType<HeroineMotion>();
            if (hm != null && hm.isActiveAndEnabled && hm.BonesFound && hm.Profile != null && hm.Profile.Enabled
                && hm.Profile.ThunderStartleEnabled && hm.Profile.StartleEnabled && Time.timeScale >= 0.05f)
            {
                var P = hm.Profile;
                bool ignore = hm.LookIgnoreMonstersForTest;
                try
                {
                    hm.LookIgnoreMonstersForTest = true;
                    hm.StartleCooldownClearForTest();
                    hm.SkyClearForTest();
                    int t0 = hm.ThunderStartles;
                    hm.ThunderNoteForTest(Mathf.Max(0f, P.ThunderStartleMinNear - 0.1f));
                    yield return null; yield return null;
                    bool farCalm = hm.ThunderStartles == t0;
                    hm.SkyClearForTest();
                    hm.StartleCooldownClearForTest();

                    int s0 = hm.ThunderStartles, k0 = hm.SkyLooks;
                    LookDirector.RumbleForTest(1f);
                    float peakStartle = 0f; bool sawSky = false, skyAbove = false, letGo = false;
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup, total = P.ThunderLookDelay + P.ThunderLookSeconds;
                    while (Time.time - g0 < total + 1.2f && Time.realtimeSinceStartup - r0 < total + 6f)
                    {
                        yield return null;
                        peakStartle = Mathf.Max(peakStartle, hm.StartleAmount);
                        if (hm.WatchingSky) { sawSky = true; skyAbove |= hm.SkyProbePos.y > hm.transform.position.y + 1f; }
                        else if (sawSky && Time.time - g0 > total) letGo = true;
                    }
                    bool started = hm.ThunderStartles == s0 + 1;
                    bool guarded = !started && hm.SkyLooks > k0;   // on guard: no start by design
                    liveOk = guarded || (farCalm && started && peakStartle > 0.5f && (!P.LookEnabled || (sawSky && skyAbove && letGo)));
                    live = (guarded ? "on guard (start not judged) " : "") + $"farCalm={farCalm} started={started} startle={peakStartle:F2} sky={sawSky} above={skyAbove} letGo={letGo}";
                }
                finally
                {
                    hm.SkyClearForTest();
                    hm.LookIgnoreMonstersForTest = ignore;
                }
            }
            bool ok = rule && liveOk;
            results.Add($"HMOTION_THUNDERSTARTLE rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
