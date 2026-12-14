using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion.Player
{
    public static class BreathFogTests
    {
        // HMOTION_BREATHFOG: rules (no mist by day even in rain; full at midnight; none before the start; rain brings
        // the start earlier; the breath turning out is caught once, also across the wrap; puff size grows with being
        // out of breath, at least one bit when there is any mist). Live: at a pretended midnight a puff leaves her
        // mouth (bits really emitted), by day none; and left to breathe at midnight she puffs on her own within a breath.
        [AddonSelfTest]
        static IEnumerator BreathFogTest(List<string> results)
        {
            bool strength = HeroineMotion.BreathFogStrength(0f, 1f, 0.4f, 0.35f) == 0f
                            && Mathf.Abs(HeroineMotion.BreathFogStrength(1f, 0f, 0.4f, 0.35f) - 1f) < 1e-4f
                            && HeroineMotion.BreathFogStrength(0.3f, 0f, 0.4f, 0.35f) == 0f
                            && HeroineMotion.BreathFogStrength(0.5f, 1f, 0.4f, 0.35f) > HeroineMotion.BreathFogStrength(0.5f, 0f, 0.4f, 0.35f) + 0.05f;
            bool exhaled = HeroineMotion.BreathFogExhaled(0.3f, 0.45f, 0.42f) && !HeroineMotion.BreathFogExhaled(0.45f, 0.5f, 0.42f)
                           && !HeroineMotion.BreathFogExhaled(0.1f, 0.2f, 0.42f) && !HeroineMotion.BreathFogExhaled(0.95f, 0.05f, 0.42f)
                           && HeroineMotion.BreathFogExhaled(0.3f, 0.05f, 0.42f) && !HeroineMotion.BreathFogExhaled(-1f, 0.5f, 0.42f);
            bool count = HeroineMotion.BreathFogCountFor(6, 1f, 0f, 1.6f) == 6 && HeroineMotion.BreathFogCountFor(6, 1f, 1f, 1.6f) == 10
                         && HeroineMotion.BreathFogCountFor(6, 0f, 1f, 1.6f) == 0 && HeroineMotion.BreathFogCountFor(6, 0.1f, 0f, 1.6f) == 1;
            bool rules = strength && exhaled && count;
            string ruleText = $"strength={strength} exhaled={exhaled} count={count}";

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            var hm = HitMatter.Instance;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.BreathFogEnabled || !m.Profile.BreathEnabled || hm == null || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_BREATHFOG {ruleText} no heroine/mist off/no bits or time paused (live not judged) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }
            string live; bool liveOk;
            try
            {
                m.BreathFogNightForTest = 1f; m.BreathFogWetForTest = 0f;
                int p0 = m.BreathFogPuffs, b0 = hm.BreathFogBits;
                bool puffed = m.BreathFogPuffForTest() && m.BreathFogPuffs == p0 + 1 && m.BreathFogLastCount > 0 && hm.BreathFogBits == b0 + m.BreathFogLastCount;
                m.BreathFogNightForTest = 0f;
                int p1 = m.BreathFogPuffs;
                bool dayNone = !m.BreathFogPuffForTest() && m.BreathFogPuffs == p1 && m.BreathFogLastCount == 0;

                m.BreathFogNightForTest = 1f;
                int p2 = m.BreathFogPuffs;
                float wait = 1f / Mathf.Max(0.05f, m.Profile.BreathRate) + 0.6f;
                float g = Time.time, r = Time.realtimeSinceStartup;
                while (m.BreathFogPuffs == p2 && Time.time - g < wait && Time.realtimeSinceStartup - r < wait + 5f) yield return null;
                bool own = m.BreathFogPuffs > p2;
                liveOk = puffed && dayNone && own;
                live = $"puffed={puffed} dayNone={dayNone} own={own}";
            }
            finally { m.BreathFogClearForTest(); }
            bool ok = rules && liveOk;
            results.Add($"HMOTION_BREATHFOG {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
