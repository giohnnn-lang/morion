using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class HeroineUltPoseTests
    {
        // HMOTION_ULTPOSE: rules (the fold eases 0..1 over the gather; the arch is 0 at both ends of the bloom and 1 at
        // its peak). Live on the heroine: held as if fully gathered she is fully folded; on release the fold lets go
        // and the bloom's arch rises near full and is over after UltBloomSeconds (real time).
        [AddonSelfTest]
        static IEnumerator HeroineUltPoseTest(List<string> results)
        {
            bool gather = HeroineMotion.UltGatherAmount(0f) == 0f && HeroineMotion.UltGatherAmount(1f) == 1f
                          && Mathf.Abs(HeroineMotion.UltGatherAmount(0.5f) - 0.5f) < 1e-4f && HeroineMotion.UltGatherAmount(2f) == 1f;
            bool bloom = HeroineMotion.UltBloomCurve(0f, 0.2f) == 0f && HeroineMotion.UltBloomCurve(1f, 0.2f) == 0f
                         && Mathf.Abs(HeroineMotion.UltBloomCurve(0.2f, 0.2f) - 1f) < 1e-4f
                         && HeroineMotion.UltBloomCurve(0.6f, 0.2f) > 0f && HeroineMotion.UltBloomCurve(0.6f, 0.2f) < 1f;
            bool rules = gather && bloom;
            string ruleText = $"gather={gather} bloom={bloom}";

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            var ult = UltimateStrike.Instance;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.UltPoseEnabled || Morion.PauseMenu.IsOpen
                || (ult != null && ult.Now != UltimateStrike.Phase.Ready))
            {
                results.Add($"HMOTION_ULTPOSE {ruleText} no heroine/pose off, paused or ultimate running (live skipped) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }
            string live; bool liveOk;
            try
            {
                int b0 = m.UltBlooms;
                m.UltGatherForTest = 1f;
                float r0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - r0 < 0.15f) yield return null;
                float folded = m.UltGatherNow;
                m.UltGatherForTest = null;
                m.UltBloomForTest();
                float peak = 0f, secs = Mathf.Max(0.05f, m.Profile.UltBloomSeconds);
                r0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - r0 < secs + 0.3f) { peak = Mathf.Max(peak, m.UltBloomNow); yield return null; }
                yield return null;
                bool over = m.UltBloomNow == 0f && m.UltGatherNow == 0f;
                bool started = m.UltBlooms == b0 + 1;
                bool frozen = Time.timeScale < 0.05f;   // the motion runs in Update; with time stopped it may not step
                liveOk = frozen || (folded > 0.99f && started && peak > 0.8f && over);
                live = frozen ? "time stopped (not judged)" : $"folded={folded:0.##} started={started} peak={peak:0.##} over={over}";
            }
            finally { m.UltGatherForTest = null; }
            bool ok = rules && liveOk;
            results.Add($"HMOTION_ULTPOSE {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
