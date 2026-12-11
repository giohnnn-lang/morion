using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public partial class HeroineMotion
    {
        // HMOTION_REACH: the reach math sinks a hip exactly by a straight leg's shortfall (1 m hip, 0.9 m leg,
        // foot right under it -> 0.10), not at all when the foot is in reach or too far sideways to fix by
        // sinking; on the live heroine the settle never goes past FootReachDropMax, and the feet then reach
        // their targets (error under 3 cm) while she stands.
        [AddonSelfTest]
        static IEnumerator ReachTest(List<string> results)
        {
            float under = ReachDrop(new Vector3(0, 1, 0), Vector3.zero, 0.9f);
            float inReach = ReachDrop(new Vector3(0, 1, 0), new Vector3(0, 0.2f, 0), 0.9f);
            float aside = ReachDrop(new Vector3(0, 1, 0), new Vector3(2f, 0, 0), 0.9f);
            float slant = ReachDrop(new Vector3(0, 1, 0), new Vector3(0.3f, 0, 0), 0.9f);   // sqrt(.81-.09)=.8485 -> .1515
            bool math = Mathf.Abs(under - 0.1f) < 1e-4f && inReach == 0f && aside == 0f && Mathf.Abs(slant - (1f - Mathf.Sqrt(0.72f))) < 1e-4f;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.Profile.FootIKEnabled) { results.Add($"HMOTION_REACH math={math} live skipped {(math ? "PASS" : "FAIL")}"); yield break; }
            float deadline = Time.realtimeSinceStartup + 6f;
            while (Time.realtimeSinceStartup < deadline && m.FootIKWeight < 0.99f) yield return null;
            if (m.FootIKWeight < 0.99f) { results.Add($"HMOTION_REACH math={math} live not judged (not standing) {(math ? "PASS" : "FAIL")}"); yield break; }
            float maxDrop = 0f, maxErr = 0f;
            for (int i = 0; i < 90; i++)   // ~1.5 s: covers part of a weight-shift cycle
            {
                yield return null;
                if (m.FootIKWeight < 0.99f) continue;
                maxDrop = Mathf.Max(maxDrop, m.LastReachDrop);
                maxErr = Mathf.Max(maxErr, m.LastFootIKError);
            }
            bool capped = maxDrop <= m.Profile.FootReachDropMax + 1e-4f;
            bool ok = math && capped && maxErr < 0.03f;
            results.Add($"HMOTION_REACH math={math} drop max={maxDrop * 100f:F2}cm cap={m.Profile.FootReachDropMax * 100f:F0}cm feetErr={maxErr * 100f:F1}cm {(ok ? "PASS" : "FAIL")}");
        }
    }
}
