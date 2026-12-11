using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class WadeTests
    {
        // HMOTION_WADE: the shake is due only on stepping out after long enough in the water; the shake curve twists
        // both ways and is 0 at both ends; live: she is told she is in water until the posture is full, then told she
        // stepped out, and she shakes once and the posture fades.
        [AddonSelfTest]
        static IEnumerator WadeTest(List<string> results)
        {
            bool due = HeroineMotion.WadeShakeDue(true, true, false, 1.5f, 1f) && !HeroineMotion.WadeShakeDue(false, true, false, 1.5f, 1f)
                && !HeroineMotion.WadeShakeDue(true, true, true, 1.5f, 1f) && !HeroineMotion.WadeShakeDue(true, true, false, 0.4f, 1f)
                && !HeroineMotion.WadeShakeDue(true, false, false, 1.5f, 1f);
            var P = ScriptableObject.CreateInstance<HeroineMotionProfile>();
            float hi = 0f, lo = 0f;
            for (int i = 1; i < 200; i++) { float c = HeroineMotion.WadeShakeCurve(i / 200f, P.WadeShakeHz, P.WadeShakeSeconds); hi = Mathf.Max(hi, c); lo = Mathf.Min(lo, c); }
            bool curve = HeroineMotion.WadeShakeCurve(0f, P.WadeShakeHz, P.WadeShakeSeconds) == 0f && HeroineMotion.WadeShakeCurve(1f, P.WadeShakeHz, P.WadeShakeSeconds) == 0f
                && hi > 0.6f && lo < -0.6f;
            Object.Destroy(P);
            bool rule = due && curve;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.WadeEnabled || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_WADE no heroine/wade off or time paused (live skipped) due={due} curve={curve} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var body = ctl.GetComponent<Morion.Combat.Combatant>();
            int s0 = m.WadeShakes, c0 = m.WadeShakeCuts, f0 = m.FramesApplied;
            float wIn = 0f, peak = 0f, wOut = 1f;
            try
            {
                m.WadeInWaterOverride = true;
                float r1 = Time.realtimeSinceStartup, g1 = Time.time;
                while (Time.time - g1 < m.Profile.WadeShakeMinSeconds + 0.3f && Time.realtimeSinceStartup - r1 < 4f) yield return null;
                wIn = m.WadeWeight;
                m.WadeInWaterOverride = false;
                float r2 = Time.realtimeSinceStartup, g2 = Time.time;
                while (Time.time - g2 < Mathf.Max(m.Profile.WadeShakeSeconds, 1f / Mathf.Max(0.1f, m.Profile.WadeEaseRate)) + 0.2f && Time.realtimeSinceStartup - r2 < 4f)
                {
                    yield return null;
                    peak = Mathf.Max(peak, Mathf.Abs(m.WadeShakeNow));
                }
                wOut = m.WadeWeight;
            }
            finally { m.WadeInWaterOverride = null; }

            int got = m.WadeShakes - s0, cuts = m.WadeShakeCuts - c0, frames = m.FramesApplied - f0;
            string vals = $"shakes={got} weightIn={wIn:0.00} twist={peak:0.0}deg weightOut={wOut:0.00}";
            if (frames < 10 || cuts > 0 || (body != null && body.IsDead))
            {
                results.Add($"HMOTION_WADE shake was cut (off the ground, rolling, down or paused: live not judged) frames={frames} cuts={cuts} {vals} due={due} curve={curve} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            bool live = got == 1 && wIn > 0.9f && peak > m.Profile.WadeShakeDeg * 0.5f && wOut < 0.05f && !m.WadeShaking;
            bool ok = rule && live;
            results.Add($"HMOTION_WADE {vals} due={due} curve={curve} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
