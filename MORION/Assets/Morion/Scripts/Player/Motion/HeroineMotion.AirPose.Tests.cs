using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class AirPoseTests
    {
        // HMOTION_AIRPOSE: rising tips the head up and the chest back, falling tips both forward, still air does
        // nothing; the weight waits out the delay, then comes in at its rate, and goes on the ground; live: she is
        // told she is falling, then rising, then landed, and the applied head pitch follows each.
        [AddonSelfTest]
        static IEnumerator AirPoseTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<HeroineMotionProfile>();
            HeroineMotion.AirPitch(P, P.AirPoseRefSpeed, out float rh, out float rc);
            HeroineMotion.AirPitch(P, -2f * P.AirPoseRefSpeed, out float fh, out float fc);
            HeroineMotion.AirPitch(P, 0f, out float zh, out float zc);
            bool rule = Mathf.Approximately(rh, -P.AirRiseHeadDeg) && Mathf.Approximately(rc, -P.AirRiseChestDeg)
                && Mathf.Approximately(fh, P.AirFallHeadDeg) && Mathf.Approximately(fc, P.AirFallChestDeg) && zh == 0f && zc == 0f
                && HeroineMotion.AirWeightStep(0f, true, P.AirPoseDelay * 0.5f, P.AirPoseDelay, 6f, 0.1f) == 0f
                && Mathf.Approximately(HeroineMotion.AirWeightStep(0f, true, P.AirPoseDelay + 0.01f, P.AirPoseDelay, 6f, 0.1f), 0.6f)
                && HeroineMotion.AirWeightStep(1f, false, 1f, P.AirPoseDelay, 6f, 0.1f) < 1f
                && Mathf.Approximately(HeroineMotion.AirWeightStep(1f, true, 0f, P.AirPoseDelay, 6f, 0.1f), 0.4f);
            Object.DestroyImmediate(P);

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            var body = ctl != null ? ctl.GetComponent<Morion.Combat.Combatant>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.AirPoseEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_AIRPOSE no heroine/pose off or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var Q = m.Profile;
            float settle = Q.AirPoseDelay + 1f / Mathf.Max(0.1f, Q.AirPoseRate) + 0.3f;
            float fallHead = 0f, riseHead = 0f, fallW = 0f, landW = 1f, landHead = 1f; bool dead = false;
            try
            {
                m.AirborneOverride = true;
                foreach (float vy in new[] { -Q.AirPoseRefSpeed, Q.AirPoseRefSpeed })
                {
                    m.AirVyOverride = vy;
                    float g = Time.time, r = Time.realtimeSinceStartup;
                    while (Time.time - g < settle && Time.realtimeSinceStartup - r < settle + 5f) { yield return null; dead |= body != null && body.IsDead; }
                    if (vy < 0f) { fallHead = m.AirHeadNow; fallW = m.AirWeightNow; } else riseHead = m.AirHeadNow;
                }
                m.AirborneOverride = false;
                float g2 = Time.time, r2 = Time.realtimeSinceStartup;
                while (Time.time - g2 < settle && Time.realtimeSinceStartup - r2 < settle + 5f) { yield return null; dead |= body != null && body.IsDead; }
                landW = m.AirWeightNow; landHead = m.AirHeadNow;
            }
            finally { m.AirborneOverride = null; m.AirVyOverride = null; }
            string vals = $"fall={fallHead:0.00}/{Q.AirFallHeadDeg:0.00} w={fallW:0.00} rise={riseHead:0.00}/{-Q.AirRiseHeadDeg:0.00} land={landW:0.00}/{landHead:0.00}";
            if (dead)
            {
                results.Add($"HMOTION_AIRPOSE she fell meanwhile (live not judged) {vals} rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            bool live = fallW > 0.99f && Mathf.Abs(fallHead - Q.AirFallHeadDeg) < 0.05f && Mathf.Abs(riseHead + Q.AirRiseHeadDeg) < 0.05f
                && landW == 0f && landHead == 0f;
            bool ok = rule && live;
            results.Add($"HMOTION_AIRPOSE {vals} rule={rule} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
