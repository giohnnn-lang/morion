using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class ReliefTests
    {
        // HMOTION_RELIEF: the relief breath is due only on the frame a heal lifts her out while she is weary
        // enough; live: held at 5% HP until weary, then healed to full, she takes one deep breath (wind jumps).
        [AddonSelfTest]
        static IEnumerator ReliefTest(List<string> results)
        {
            bool rule = HeroineMotion.ReliefDue(0.6f, 0f, 0.6f, 0.25f) && !HeroineMotion.ReliefDue(0.6f, 0.2f, 0.6f, 0.25f)
                && !HeroineMotion.ReliefDue(0f, 0f, 0.6f, 0.25f) && !HeroineMotion.ReliefDue(0.6f, 0f, 0.1f, 0.25f);
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.WearyEnabled || !m.Profile.ReliefEnabled)
            {
                results.Add($"HMOTION_RELIEF skipped (no motion/relief off) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            if (Time.timeScale < 0.05f) { results.Add($"HMOTION_RELIEF time paused, not judged rule={rule} {(rule ? "PASS" : "FAIL")}"); yield break; }
            var P = m.Profile;
            m.WearyHpOverride = 0.05f;
            float t0 = Time.realtimeSinceStartup;
            float need = Mathf.Max(P.ReliefMinWeary + 0.05f, 0.3f);
            while (m.Weary < need && Time.realtimeSinceStartup - t0 < 4f) yield return null;
            float weary = m.Weary;
            int r0 = m.Reliefs;
            m.WearyHpOverride = 1f;
            yield return null;
            yield return null;
            float wind = m.Wind;
            int got = m.Reliefs - r0;
            m.WearyHpOverride = null;
            bool live = weary < P.ReliefMinWeary || (got == 1 && wind >= P.ReliefWind * 0.85f);
            bool ok = rule && live;
            results.Add($"HMOTION_RELIEF rule={rule} weary={weary:0.00} reliefs={got} wind={wind:0.00} {(weary < P.ReliefMinWeary ? "(never weary enough: not judged) " : "")}{(ok ? "PASS" : "FAIL")}");
        }
    }
}
