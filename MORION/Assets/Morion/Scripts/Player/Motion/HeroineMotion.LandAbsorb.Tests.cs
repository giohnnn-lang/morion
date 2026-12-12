using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class LandAbsorbTests
    {
        // HMOTION_LANDABSORB: short air or a slow fall gives no dip, a full fall gives a full one; the dip rises fast,
        // peaks at the rise time and is gone at its length; live: on a kicked full dip
        // the chest and the head (a beat later) follow the dip's shape every frame, and both are back to zero afterwards.
        [AddonSelfTest]
        static IEnumerator LandAbsorbTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<HeroineMotionProfile>();
            bool rule = HeroineMotion.LandAbsorbStrength(P, P.LandAbsorbMinAir * 0.5f, -P.LandAbsorbFullFall) == 0f
                && HeroineMotion.LandAbsorbStrength(P, 1f, -P.LandAbsorbMinFall * 0.5f) == 0f
                && Mathf.Approximately(HeroineMotion.LandAbsorbStrength(P, 1f, -2f * P.LandAbsorbFullFall), 1f)
                && HeroineMotion.LandAbsorbPulse(0f, 0.06f, 0.38f) == 0f
                && Mathf.Approximately(HeroineMotion.LandAbsorbPulse(0.06f, 0.06f, 0.38f), 1f)
                && HeroineMotion.LandAbsorbPulse(0.38f, 0.06f, 0.38f) == 0f
                && HeroineMotion.LandAbsorbPulse(0.03f, 0.06f, 0.38f) > 0f && HeroineMotion.LandAbsorbPulse(0.3f, 0.06f, 0.38f) > 0f;
            P.LandAbsorbEnabled = false;
            rule &= HeroineMotion.LandAbsorbStrength(P, 1f, -2f * P.LandAbsorbFullFall) == 0f;
            Object.DestroyImmediate(P);

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            var body = ctl != null ? ctl.GetComponent<Morion.Combat.Combatant>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.LandAbsorbEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_LANDABSORB no heroine/dip off or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var Q = m.Profile;
            int n0 = m.LandAbsorbs;
            m.LandAbsorbKick(1f);
            float chestPeak = 0f, headPeak = 0f, worst = 0f, r0 = Time.realtimeSinceStartup;
            float total = Mathf.Max(0.05f, Q.LandAbsorbTime), lag = Mathf.Max(0f, Q.LandAbsorbHeadLag);
            int frames = 0; bool dead = false;
            while (m.LandAbsorbTimeNow >= 0f && Time.realtimeSinceStartup - r0 < 3f)
            {
                yield return null;
                dead |= body != null && body.IsDead;
                float at = m.LandAbsorbTimeNow;
                if (at < 0f) break;
                frames++;
                float wantChest = Q.LandAbsorbChestDeg * HeroineMotion.LandAbsorbPulse(at, Q.LandAbsorbRise, total);
                float wantHead = Q.LandAbsorbHeadDeg * HeroineMotion.LandAbsorbPulse(at - lag, Q.LandAbsorbRise, total);
                worst = Mathf.Max(worst, Mathf.Abs(m.LandAbsorbChestNow - wantChest), Mathf.Abs(m.LandAbsorbHeadNow - wantHead));
                chestPeak = Mathf.Max(chestPeak, m.LandAbsorbChestNow); headPeak = Mathf.Max(headPeak, m.LandAbsorbHeadNow);
            }
            yield return null;
            bool clean = m.LandAbsorbs == n0 + 1;   // a real landing during the test would kick it again
            bool settled = m.LandAbsorbChestNow == 0f && m.LandAbsorbHeadNow == 0f;
            if (!clean || dead)
            {
                results.Add($"HMOTION_LANDABSORB {(dead ? "she was down" : "she landed for real")} during the test (live not judged) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            // frame times decide how close to the peak a sample lands, so the shape is checked against the formula
            bool live = frames > 0 && worst < 0.05f && chestPeak > 0f && headPeak > 0f && settled;
            bool all = rule && live;
            results.Add($"HMOTION_LANDABSORB rule={rule} frames={frames} chest {chestPeak:0.0}/{Q.LandAbsorbChestDeg:0.0} head {headPeak:0.0}/{Q.LandAbsorbHeadDeg:0.0} off={worst:0.000} settled={settled} {(all ? "PASS" : "FAIL")}");
        }
    }
}
