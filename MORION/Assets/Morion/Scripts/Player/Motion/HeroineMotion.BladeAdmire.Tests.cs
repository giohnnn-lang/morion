using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class BladeAdmireTests
    {
        // HMOTION_BLADEADMIRE: the glance's shape is 0 at both ends and held full in the middle; live: pretending the
        // blade climbs from cold to full heat starts one glance that turns her head close to its full turn and is over
        // by its length; staying at full heat starts no second one; letting it cool and climbing again starts another.
        [AddonSelfTest]
        static IEnumerator BladeAdmireTest(List<string> results)
        {
            bool rule = HeroineMotion.BladeAdmireShape(0f) == 0f && HeroineMotion.BladeAdmireShape(1f) == 0f && HeroineMotion.BladeAdmireShape(0.4f) == 1f
                        && HeroineMotion.BladeAdmireShape(0.1f) > 0f && HeroineMotion.BladeAdmireShape(0.1f) < 1f && HeroineMotion.BladeAdmireShape(0.8f) < 1f;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.BladeAdmireEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_BLADEADMIRE no heroine/admire off or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = m.Profile;
            float yaw = 0f; bool started = false, once = true, over = false, again = false;
            try
            {
                m.AdmireHeatForTest = 0f;
                yield return null;
                m.BladeAdmireClearForTest();
                int n0 = m.BladeAdmires;
                m.AdmireHeatForTest = 1f;
                yield return null;
                started = m.BladeAdmires == n0 + 1;
                float len = Mathf.Max(0.1f, P.BladeAdmireSeconds), g = Time.time, r = Time.realtimeSinceStartup;
                while (m.BladeAdmiring && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f)
                {
                    yield return null;
                    yaw = Mathf.Max(yaw, m.BladeAdmireYawNow);
                }
                over = !m.BladeAdmiring && Time.time - g <= len + 0.2f;
                yield return null;
                once = m.BladeAdmires == n0 + 1;
                m.AdmireHeatForTest = 0.3f;
                yield return null;
                m.AdmireHeatForTest = 1f;
                yield return null;
                again = m.BladeAdmires == n0 + 2;
            }
            finally { if (m != null) { m.AdmireHeatForTest = null; m.BladeAdmireClearForTest(); } }
            bool turned = P.BladeAdmireYawDeg <= 0f || (yaw > P.BladeAdmireYawDeg * 0.8f && yaw <= P.BladeAdmireYawDeg + 1e-3f);
            bool ok = rule && started && turned && over && once && again;
            results.Add($"HMOTION_BLADEADMIRE started={started} yaw={yaw:0.0} over={over} once={once} again={again} rule={rule} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
