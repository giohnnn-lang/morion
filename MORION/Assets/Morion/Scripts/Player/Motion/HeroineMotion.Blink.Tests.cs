using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class BlinkTests
    {
        // HMOTION_BLINK: eyelid shapes are found by name and the blink curve closes fast, holds, opens and ends
        // at 0; live (only if her face has eyelid shapes): a blink shuts the eyes and opens them again.
        [AddonSelfTest]
        static IEnumerator BlinkTest(List<string> results)
        {
            var keys = new[] { "blink", "eyeclose" };
            bool names = HeroineMotion.BlinkShapeMatches("EyeBlink_L", keys) && HeroineMotion.BlinkShapeMatches("Face.EyeClose", keys)
                && !HeroineMotion.BlinkShapeMatches("MouthSmile", keys) && !HeroineMotion.BlinkShapeMatches(null, keys);
            float c = 0.06f, h = 0.04f, o = 0.12f;
            bool curve = HeroineMotion.BlinkCurve(0f, c, h, o) == 0f && HeroineMotion.BlinkCurve(c + 0.01f, c, h, o) == 1f
                && HeroineMotion.BlinkCurve(c * 0.5f, c, h, o) > 0.2f && HeroineMotion.BlinkCurve(c + h + o * 0.5f, c, h, o) is float mid && mid > 0.2f && mid < 0.8f
                && HeroineMotion.BlinkCurve(c + h + o + 0.01f, c, h, o) == 0f;
            bool rule = names && curve;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.BlinkEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_BLINK no heroine/blink off or time paused (live skipped) names={names} curve={curve} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            yield return null; yield return null;   // let the shapes be scanned
            if (m.BlinkShapes == 0)
            {
                results.Add($"HMOTION_BLINK shapes=0 (her face has no eyelid shapes, live not judged) names={names} curve={curve} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            int b0 = m.Blinks;
            m.BlinkNowForTest();
            float peak = 0f, r0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - r0 < 0.6f) { peak = Mathf.Max(peak, m.BlinkWeight01); yield return null; }
            float r1 = Time.realtimeSinceStartup;
            while (m.BlinkWeight01 > 0f && Time.realtimeSinceStartup - r1 < 1f) yield return null;
            int got = m.Blinks - b0;
            bool live = got >= 1 && peak > 0.9f && m.BlinkWeight01 == 0f;
            bool ok = rule && live;
            results.Add($"HMOTION_BLINK shapes={m.BlinkShapes} blinks={got} peak={peak:0.00} openAfter={m.BlinkWeight01 == 0f} names={names} curve={curve} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
