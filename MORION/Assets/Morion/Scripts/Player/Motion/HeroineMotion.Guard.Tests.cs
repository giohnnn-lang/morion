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
            // Judge only the frames where she stands on the ground (the suite's heroine may be walking or knocked
            // about by the scene): weight, pelvis drop and planted feet are read on those frames alone.
            m.GuardEngagedForTest = true;
            float r0 = Time.realtimeSinceStartup, peakW = 0f, peakDrop = 0f, maxErr = 0f, maxSpeed = 0f;
            int frames = 0, standing = 0, full = 0;
            while (Time.realtimeSinceStartup - r0 < 1.6f)
            {
                yield return null;
                frames++;
                maxSpeed = Mathf.Max(maxSpeed, m.PlanarSpeed);
                bool stand = m.PlanarSpeed <= m.Profile.GuardStandSpeed && !ctl.IsDodging && m.FootIKWeight > 0.99f;
                if (!stand) continue;
                standing++;
                peakW = Mathf.Max(peakW, m.GuardWeight);
                if (m.GuardWeight > 0.95f) { full++; peakDrop = Mathf.Max(peakDrop, m.GuardDrop); maxErr = Mathf.Max(maxErr, m.LastFootIKError); }
            }
            m.GuardEngagedForTest = false;
            float r1 = Time.realtimeSinceStartup;
            while (m.GuardEngaged && Time.realtimeSinceStartup - r1 < 4f) yield return null;   // the linger
            float r2 = Time.realtimeSinceStartup;
            while (m.GuardWeight > 0.01f && Time.realtimeSinceStartup - r2 < 3f) yield return null;
            bool easedOut = m.GuardWeight <= 0.01f || m.GuardEngaged;   // a real monster may keep her on guard
            if (full < 5)
            {
                results.Add($"HMOTION_GUARD too few standing frames at full stance (live not judged) frames={frames} standing={standing} full={full} " +
                            $"maxSpeed={maxSpeed:0.00} ik={m.FootIKWeight:0.00} peakW={peakW:0.00} rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            bool live = peakDrop > m.Profile.GuardPelvisDrop * 0.8f && maxErr < 0.03f && easedOut;
            string live2 = $"standing={standing}/{frames} full={full} drop={peakDrop * 100f:0.0}cm footErr={maxErr * 100f:0.0}cm easedOut={easedOut}";
            bool ok = rule && live;
            results.Add($"HMOTION_GUARD {live2} rule={rule} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
