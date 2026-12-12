using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class HeroineJustGlanceTests
    {
        // HMOTION_JUSTGLANCE: rules (the turn is signed toward the attacker and clamped to JustGlanceMaxDeg; nothing for
        // a creature straight ahead). Live on the heroine: a glance at a point to her right turns her head to the right,
        // peaks near full and is over after JustGlanceSeconds (real time).
        [AddonSelfTest]
        static IEnumerator HeroineJustGlanceTest(List<string> results)
        {
            float max = 60f;
            bool yaw = HeroineMotion.JustYawTo(Vector3.forward, Vector3.right, max) > 0f
                       && HeroineMotion.JustYawTo(Vector3.forward, Vector3.left, max) < 0f
                       && Mathf.Abs(HeroineMotion.JustYawTo(Vector3.forward, Vector3.right, max) - max) < 1e-3f
                       && Mathf.Abs(HeroineMotion.JustYawTo(Vector3.forward, new Vector3(0.5f, 0f, 1f), max) - Mathf.Atan2(0.5f, 1f) * Mathf.Rad2Deg) < 0.1f
                       && Mathf.Abs(HeroineMotion.JustYawTo(Vector3.forward, Vector3.forward * 3f, max)) < 1e-3f;
            bool curve = HeroineMotion.StartleCurve(0.2f) > 0.99f && HeroineMotion.StartleCurve(1f) == 0f;
            bool rules = yaw && curve;
            string ruleText = $"yaw={yaw} curve={curve}";

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.JustGlanceEnabled || Morion.PauseMenu.IsOpen)
            {
                results.Add($"HMOTION_JUSTGLANCE {ruleText} no heroine/glance off or paused (live skipped) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }
            int g0 = m.JustGlances;
            Vector3 right = Vector3.Cross(Vector3.up, ctl.transform.forward);
            m.JustGlanceForTest(ctl.transform.position + right * 3f);
            float peak = 0f, yawPeak = 0f, r0 = Time.realtimeSinceStartup;
            float secs = Mathf.Max(0.05f, m.Profile.JustGlanceSeconds);
            while (Time.realtimeSinceStartup - r0 < secs + 0.3f)
            {
                peak = Mathf.Max(peak, m.JustGlanceAmount);
                yawPeak = Mathf.Max(yawPeak, m.JustHeadYawNow);
                yield return null;
            }
            yield return null;
            bool over = m.JustGlanceAmount == 0f && m.JustHeadYawNow == 0f;
            bool started = m.JustGlances == g0 + 1;
            bool frozen = Time.timeScale < 0.05f;   // the motion runs in Update; with time stopped it may not step
            bool liveOk = frozen || (started && peak > 0.8f && yawPeak > 0.8f * Mathf.Min(m.Profile.JustGlanceMaxDeg, 90f) && over);
            string live = frozen ? "time stopped (not judged)" : $"started={started} peak={peak:0.##} yaw={yawPeak:0.#} over={over}";
            bool ok = rules && liveOk;
            results.Add($"HMOTION_JUSTGLANCE {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
