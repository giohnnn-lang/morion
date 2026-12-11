using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public partial class HeroineMotion
    {
        // HMOTION_WEARY: the weariness curve (0 above WearyHpFraction, 1 at no HP); held at 5% HP she settles
        // into it: laboured wind at least the floor, a visible forward sag; back at full HP it eases away.
        [AddonSelfTest]
        static IEnumerator WearyTest(List<string> results)
        {
            bool math = WearyTarget(0.5f, 0.3f) == 0f && Mathf.Abs(WearyTarget(0.15f, 0.3f) - 0.5f) < 1e-4f
                && WearyTarget(0f, 0.3f) == 1f && WearyTarget(0.1f, 0f) == 0f;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.WearyEnabled)
            {
                results.Add($"HMOTION_WEARY skipped (no motion/weary off) math={math} {(math ? "PASS" : "FAIL")}");
                yield break;
            }
            if (Time.timeScale < 0.05f) { results.Add($"HMOTION_WEARY time paused, not judged math={math} {(math ? "PASS" : "FAIL")}"); yield break; }
            var P = m.Profile;
            float want = WearyTarget(0.05f, P.WearyHpFraction);
            m.WearyHpOverride = 0.05f;
            float t0 = Time.realtimeSinceStartup;
            while (m.Weary < want - 0.02f && Time.realtimeSinceStartup - t0 < 4f) yield return null;
            yield return null;
            float weary = m.Weary, wind = m.Wind, slump = m.WearySlumpNow;

            m.WearyHpOverride = 1f;
            t0 = Time.realtimeSinceStartup;
            while (m.Weary > 0f && Time.realtimeSinceStartup - t0 < 4f) yield return null;
            yield return null;
            float after = m.Weary, slumpAfter = m.WearySlumpNow;
            m.WearyHpOverride = null;

            bool settled = weary >= want - 0.03f;
            bool winded = wind >= P.WearyWindFloor * weary - 0.02f;
            bool sags = P.WearySlumpDeg <= 0f || slump > P.WearySlumpDeg * want * 0.9f;
            bool eased = after <= 1e-3f && slumpAfter == 0f;
            bool ok = math && settled && winded && sags && eased;
            results.Add($"HMOTION_WEARY math={math} weary={weary:F2}/{want:F2} wind={wind:F2} slump={slump:F1}deg -> {after:F2}/{slumpAfter:F1} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
