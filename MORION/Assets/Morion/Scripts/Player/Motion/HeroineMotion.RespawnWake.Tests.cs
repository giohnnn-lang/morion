using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class RespawnWakeTests
    {
        // HMOTION_RESPAWNWAKE: rules (fully slumped from the start through the hold, straightening after, 0 once
        // straight; the shake swings both ways inside its window and is 0 outside; moving plays it faster; the length
        // covers both). Hook: her own controller's respawn starts a wake, a null one does not. Live, standing: she
        // starts slumped near the full amounts, shakes her head both ways, and is over by its length; running: the
        // same wake is over by about its length divided by the haste. No heroine / wake off / time paused / she is
        // down: that part is reported, not judged.
        [AddonSelfTest]
        static IEnumerator RespawnWakeTest(List<string> results)
        {
            const float eps = 1e-3f;
            bool rule = Mathf.Abs(HeroineMotion.RespawnWakeSlump(0f, 0.35f, 1.1f) - 1f) < eps
                        && Mathf.Abs(HeroineMotion.RespawnWakeSlump(0.3f, 0.35f, 1.1f) - 1f) < eps
                        && HeroineMotion.RespawnWakeSlump(-0.1f, 0.35f, 1.1f) < eps
                        && HeroineMotion.RespawnWakeSlump(1.5f, 0.35f, 1.1f) < eps
                        && HeroineMotion.RespawnWakeSlump(0.9f, 0.35f, 1.1f) > 0.05f && HeroineMotion.RespawnWakeSlump(0.9f, 0.35f, 1.1f) < 0.95f
                        && HeroineMotion.RespawnWakeSlump(0.6f, 0.35f, 1.1f) > HeroineMotion.RespawnWakeSlump(1.2f, 0.35f, 1.1f)
                        && Mathf.Abs(HeroineMotion.RespawnWakeShake(0.7f, 0.8f, 0.55f, 11f, 3.2f)) < eps
                        && Mathf.Abs(HeroineMotion.RespawnWakeShake(1.4f, 0.8f, 0.55f, 11f, 3.2f)) < eps
                        && Mathf.Abs(HeroineMotion.RespawnWakeRate(0f, 0.6f, 3f) - 1f) < eps
                        && Mathf.Abs(HeroineMotion.RespawnWakeRate(4f, 0.6f, 3f) - 3f) < eps
                        && Mathf.Abs(HeroineMotion.RespawnWakeLength(0.35f, 1.1f, 0.8f, 0.55f) - 1.45f) < eps
                        && Mathf.Abs(HeroineMotion.RespawnWakeLength(0.35f, 1.1f, 1.2f, 0.55f) - 1.75f) < eps;
            float shHi = 0f, shLo = 0f;
            for (int i = 0; i < 60; i++)
            {
                float v = HeroineMotion.RespawnWakeShake(0.8f + i * 0.01f, 0.8f, 0.55f, 11f, 3.2f);
                shHi = Mathf.Max(shHi, v); shLo = Mathf.Min(shLo, v);
            }
            rule &= shHi > 3f && shLo < -3f && shHi <= 11f + eps && shLo >= -11f - eps;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            var body = ctl != null ? ctl.GetComponent<Combatant>() : null;
            if (m == null || !m.BonesFound || m.Profile == null || !m.Profile.Enabled || !m.Profile.RespawnWakeEnabled
                || Time.timeScale < 0.05f || (body != null && body.IsDead))
            {
                results.Add($"HMOTION_RESPAWNWAKE no heroine/wake off/she is down or time paused (hook and live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }

            // hook
            bool hookOwn = false, hookNull = false;
            try
            {
                m.RespawnWakeClearForTest();
                int w0 = m.RespawnWakes;
                m.RespawnWakeHookForTest(null);
                hookNull = m.RespawnWakes == w0;
                m.RespawnWakeHookForTest(m.RespawnWakeCtlForTest);
                hookOwn = m.RespawnWakeCtlForTest == null || m.RespawnWakes == w0 + 1;
            }
            finally { m.RespawnWakeClearForTest(); }
            bool hookOk = hookOwn && hookNull;

            var P = m.Profile;
            float len = HeroineMotion.RespawnWakeLength(P.RespawnWakeHold, P.RespawnWakeRise, P.RespawnWakeShakeAt, P.RespawnWakeShakeSeconds);
            float haste = HeroineMotion.RespawnWakeRate(99f, P.RespawnWakeMoveSpeed, P.RespawnWakeMoveHaste);

            // live, standing
            bool started = false, over = false;
            float slMax = 0f, hdMax = 0f, shMaxL = 0f, shMinL = 0f, took = -1f;
            try
            {
                m.RespawnWakeClearForTest();
                m.RespawnWakeSpeedOverride = 0f;
                started = m.RespawnWakeForTest();
                float g = Time.time, r = Time.realtimeSinceStartup;
                while (m != null && m.RespawnWaking && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f)
                {
                    yield return null;
                    if (m == null) break;
                    slMax = Mathf.Max(slMax, m.RespawnWakeSlumpNow); hdMax = Mathf.Max(hdMax, m.RespawnWakeHeadNow);
                    shMaxL = Mathf.Max(shMaxL, m.RespawnWakeShakeNow); shMinL = Mathf.Min(shMinL, m.RespawnWakeShakeNow);
                }
                took = Time.time - g;
                over = m != null && !m.RespawnWaking && took <= len + 0.2f;
            }
            finally { if (m != null) m.RespawnWakeClearForTest(); }
            if (m == null) { results.Add($"HMOTION_RESPAWNWAKE heroine gone mid-test (live not judged) rule={rule} hook={hookOk} {(rule && hookOk ? "PASS" : "FAIL")}"); yield break; }

            // live, running: the same wake ends sooner
            bool fast = true; float tookRun = -1f;
            if (haste > 1.2f)
            {
                try
                {
                    m.RespawnWakeClearForTest();
                    m.RespawnWakeSpeedOverride = 99f;
                    m.RespawnWakeForTest();
                    float g = Time.time, r = Time.realtimeSinceStartup;
                    while (m != null && m.RespawnWaking && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f) yield return null;
                    tookRun = Time.time - g;
                    fast = m != null && !m.RespawnWaking && tookRun <= len / haste + 0.2f;
                }
                finally { if (m != null) m.RespawnWakeClearForTest(); }
            }

            bool slump = P.RespawnWakeSlumpDeg <= 0.5f || (slMax > P.RespawnWakeSlumpDeg * 0.8f && slMax <= P.RespawnWakeSlumpDeg + eps);
            bool head = P.RespawnWakeHeadDeg <= 0.5f || (hdMax > P.RespawnWakeHeadDeg * 0.8f && hdMax <= P.RespawnWakeHeadDeg + eps);
            float sd = P.RespawnWakeShakeDeg;
            bool shake = sd <= 0.5f || P.RespawnWakeShakeSeconds < 0.1f || (shMaxL > sd * 0.3f && shMinL < -sd * 0.3f && shMaxL <= sd + eps && shMinL >= -sd - eps);
            bool liveOk = started && slump && head && shake && over && fast;
            bool ok = rule && hookOk && liveOk;
            results.Add($"HMOTION_RESPAWNWAKE rule={rule} hook={hookOk}(own={hookOwn} null={hookNull}) started={started} slump={slump}({slMax:0.0}) head={head}({hdMax:0.0}) "
                        + $"shake={shake}({shMinL:0.0}..{shMaxL:0.0}) over={over}({took:0.00}s/{len:0.00}) fast={fast}({tookRun:0.00}s) {(ok ? "PASS" : "FAIL")}");
        }
    }
}
