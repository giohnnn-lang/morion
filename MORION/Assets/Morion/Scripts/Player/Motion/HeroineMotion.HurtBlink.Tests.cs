using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class HurtBlinkTests
    {
        // HMOTION_HURTBLINK: a hit starts a blink from the start, or holds one already under way where it shuts;
        // live (only if her face has eyelid shapes): a hit's blink stays fully shut about BlinkHold + HurtBlinkHold
        // (longer than an ordinary blink), then opens and clears the extra hold.
        [AddonSelfTest]
        static IEnumerator HurtBlinkTest(List<string> results)
        {
            bool rule = HeroineMotion.HurtBlinkStart(-1f, 0.06f) == 0f && Mathf.Approximately(HeroineMotion.HurtBlinkStart(0.03f, 0.06f), 0.03f)
                && Mathf.Approximately(HeroineMotion.HurtBlinkStart(0.15f, 0.06f), 0.06f);

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.BlinkEnabled || !m.Profile.HurtBlinkEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_HURTBLINK no heroine/blink off or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            yield return null; yield return null;   // let the shapes be scanned
            if (m.BlinkShapes == 0)
            {
                results.Add($"HMOTION_HURTBLINK shapes=0 (no eyelid shapes, live not judged) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            // wait for any blink under way to finish, so this one starts clean
            float r0 = Time.realtimeSinceStartup;
            while (m.BlinkWeight01 > 0f && Time.realtimeSinceStartup - r0 < 1f) yield return null;
            var P = m.Profile;
            int h0 = m.HurtBlinks;
            m.HurtBlinkNowForTest(false);
            float extra = m.BlinkExtraHold, shut = 0f, r1 = Time.realtimeSinceStartup, g1 = Time.time;
            float total = P.BlinkClose + P.BlinkHold + extra + P.BlinkOpen;
            int hits = 0;
            while (Time.time - g1 < total + 0.3f && Time.realtimeSinceStartup - r1 < 3f)
            {
                yield return null;
                hits = m.HurtBlinks - h0 - 1;   // a real hit meanwhile
                if (m.BlinkWeight01 >= 0.999f) shut += Time.deltaTime;
            }
            bool open = m.BlinkWeight01 == 0f && m.BlinkExtraHold == 0f;
            string vals = $"shut={shut:0.000}s want={P.BlinkHold + extra:0.000}s extra={extra:0.00} open={open}";
            if (hits > 0)
            {
                results.Add($"HMOTION_HURTBLINK hit meanwhile (live not judged) {vals} rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            // shut time is counted in whole frames: allow two frames either side
            float slack = 2f * Mathf.Max(1f / 60f, Time.smoothDeltaTime);
            bool live = Mathf.Abs(extra - P.HurtBlinkHold) < 1e-4f && Mathf.Abs(shut - (P.BlinkHold + extra)) <= slack
                && shut > P.BlinkHold && open;
            bool ok = rule && live;
            results.Add($"HMOTION_HURTBLINK {vals} rule={rule} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
