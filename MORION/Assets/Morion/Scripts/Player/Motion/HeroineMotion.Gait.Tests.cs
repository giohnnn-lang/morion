using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public partial class HeroineMotion
    {
        // HMOTION_GAIT: the walk/run filter has hysteresis (1.45 stays walk, 1.5 runs, 1.36 keeps running,
        // 1.3 walks again), never sends Idle straight to Run, and stops with a Speed above 0; an acceleration
        // kick leans the upper body forward.
        [AddonSelfTest]
        static IEnumerator GaitTest(List<string> results)
        {
            var P = Data.HeroineMotionProfile.LoadOrDefault();
            bool mv = true, run = false;
            bool a = GaitFilter(1.45f, ref mv, ref run, false, P) < 1.4f;
            bool b = GaitFilter(1.50f, ref mv, ref run, false, P) > 1.4f;
            bool c = GaitFilter(1.36f, ref mv, ref run, false, P) > 1.4f;
            bool d = GaitFilter(1.30f, ref mv, ref run, false, P) < 1.4f;
            bool e = GaitFilter(1.60f, ref mv, ref run, true, P) < 1.4f;          // Idle goes through Walk first
            bool f = GaitFilter(0f, ref mv, ref run, false, P) is float s0 && s0 > 0f && s0 < 0.1f;
            bool hyst = a && b && c && d && e && f;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            bool lean = true;
            if (m != null && P.GaitLeanEnabled)
            {
                m._accelLean.Kick(40f);
                float peak = 0f, t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 0.4f) { peak = Mathf.Max(peak, m.AccelLeanDeg); yield return null; }
                lean = peak > 1f || m.FramesApplied == 0;
            }
            bool ok = hyst && lean;
            results.Add($"HMOTION_GAIT hysteresis={a}/{b}/{c}/{d} idleViaWalk={e} stopAbove0={f} lean={lean} {(ok ? "PASS" : "FAIL")}");
            yield break;
        }
    }
}
