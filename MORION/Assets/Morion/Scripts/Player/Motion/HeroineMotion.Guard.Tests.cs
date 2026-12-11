using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class GuardTests
    {
        // HMOTION_GUARD: the stance is full only when engaged and standing, a share while moving or swinging,
        // none in the air, mid-roll or with no monster after her; live: engaged while standing she sinks into it
        // (pelvis lower, feet still planted by the IK) and eases out once it ends.
        [AddonSelfTest]
        static IEnumerator GuardTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<HeroineMotionProfile>();
            bool rule = HeroineMotion.GuardTarget(true, true, false, false, 0f, P) == 1f
                && Mathf.Approximately(HeroineMotion.GuardTarget(true, true, false, false, 3f, P), P.GuardWhileMoving)
                && Mathf.Approximately(HeroineMotion.GuardTarget(true, true, false, true, 0f, P), P.GuardInAttack)
                && HeroineMotion.GuardTarget(false, true, false, false, 0f, P) == 0f
                && HeroineMotion.GuardTarget(true, false, false, false, 0f, P) == 0f
                && HeroineMotion.GuardTarget(true, true, true, false, 0f, P) == 0f;
            Object.Destroy(P);

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.GuardEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_GUARD no heroine/guard off or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            m.GuardEngagedForTest = true;
            float r0 = Time.realtimeSinceStartup, peakW = 0f, peakDrop = 0f, maxErr = 0f;
            bool moved = false;
            while (Time.realtimeSinceStartup - r0 < 1.2f)
            {
                yield return null;
                if (m.PlanarSpeed > m.Profile.GuardStandSpeed || ctl.IsDodging) moved = true;
                peakW = Mathf.Max(peakW, m.GuardWeight);
                peakDrop = Mathf.Max(peakDrop, m.GuardDrop);
                if (m.GuardWeight > 0.5f && m.FootIKWeight > 0.99f) maxErr = Mathf.Max(maxErr, m.LastFootIKError);
            }
            m.GuardEngagedForTest = false;
            float r1 = Time.realtimeSinceStartup;
            while (m.GuardEngaged && Time.realtimeSinceStartup - r1 < 4f) yield return null;   // the linger
            float r2 = Time.realtimeSinceStartup;
            while (m.GuardWeight > 0.01f && Time.realtimeSinceStartup - r2 < 3f) yield return null;
            bool easedOut = m.GuardWeight <= 0.01f;
            if (moved || m.FootIKWeight < 0.99f)
            {
                results.Add($"HMOTION_GUARD she moved or was off the ground (live not judged) peakW={peakW:0.00} rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            bool live = peakW > 0.95f && peakDrop > m.Profile.GuardPelvisDrop * 0.8f && maxErr < 0.03f && easedOut;
            bool ok = rule && live;
            results.Add($"HMOTION_GUARD peakW={peakW:0.00} drop={peakDrop * 100f:0.0}cm footErr={maxErr * 100f:0.0}cm easedOut={easedOut} rule={rule} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
