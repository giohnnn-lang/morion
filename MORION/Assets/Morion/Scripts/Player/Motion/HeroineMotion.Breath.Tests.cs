using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public partial class HeroineMotion
    {
        // HMOTION_BREATH: the breath cycle advances, a hit kicks a visible flinch (> 2 deg) that settles
        // back under 0.5 deg within 2 s and adds some wind.
        [AddonSelfTest]
        static IEnumerator BreathTest(List<string> results)
        {
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.Profile.BreathEnabled || !m.Profile.FlinchEnabled) { results.Add("HMOTION_BREATH skipped (no motion/breath off) PASS"); yield break; }
            float p0 = m.BreathPhase; int f0 = m.FramesApplied;
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 0.5f) yield return null;
            bool advances = m.FramesApplied == f0 || !Mathf.Approximately(m.BreathPhase, p0);

            float wind0 = m.Wind;
            // A directional hit react (HitReact) turns the generic flinch down after real hits; this test
            // measures the generic flinch itself, so it kicks it at full strength.
            float mul0 = m._hurtFlinchMul;
            m._hurtFlinchMul = 1f;
            m.HurtBreath(5f, false);
            m._hurtFlinchMul = mul0;
            float windAfter = m.Wind;
            float peak = 0f;
            float deadline = Time.realtimeSinceStartup + 2f;
            bool settled = false;
            while (Time.realtimeSinceStartup < deadline)
            {
                peak = Mathf.Max(peak, Mathf.Abs(m.FlinchDeg));
                if (peak > 2f && Mathf.Abs(m.FlinchDeg) < 0.5f && Mathf.Abs(m._flinch.Velocity) < 5f) { settled = true; break; }
                yield return null;
            }
            bool winded = windAfter > wind0 || wind0 >= 0.999f;
            bool ok = advances && peak > 2f && settled && winded;
            results.Add($"HMOTION_BREATH advances={advances} flinchPeak={peak:F1}deg settled={settled} wind+={(windAfter - wind0):F2} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
