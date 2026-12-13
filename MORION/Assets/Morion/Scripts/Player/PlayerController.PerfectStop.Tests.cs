using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion.Player
{
    public static class PerfectStopTests
    {
        // COMBAT_PERFECTSTOP: rule (only a perfect release that struck something). Live on her: a perfect release
        // that hit nothing, or a plain one that hit, does nothing; a perfect one that hit freezes the moment (the
        // hit-stop runs past now) once. Time is let run again before the next test.
        [AddonSelfTest]
        static IEnumerator PerfectStopTest(List<string> results)
        {
            bool rule = PlayerController.PerfectStopDue(true, 1, true) && !PlayerController.PerfectStopDue(true, 0, true)
                        && !PlayerController.PerfectStopDue(false, 2, true) && !PlayerController.PerfectStopDue(true, 2, false);

            string live = "(not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var P = ctl != null ? ctl.ChargeProfileForTest : null;
            var hf = HitFeedback.Instance;
            if (ctl != null && P != null && P.PerfectStopEnabled && hf != null && Time.timeScale >= 0.05f && !Morion.PauseMenu.IsOpen)
            {
                int s0 = ctl.PerfectStops;
                ctl.ChargeAfterHitForTest(0, true);
                ctl.ChargeAfterHitForTest(2, false);
                bool quiet = ctl.PerfectStops == s0;
                float now = Time.realtimeSinceStartup;
                ctl.ChargeAfterHitForTest(1, true);
                bool once = ctl.PerfectStops == s0 + 1;
                bool froze = P.PerfectStopSeconds <= 0f || hf.HitStopEndRealtime > now;
                float r0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - r0 < P.PerfectStopSeconds + 0.3f) yield return null;   // let time run again
                liveOk = quiet && once && froze;
                live = $"quiet={quiet} once={once} froze={froze}";
            }
            bool ok = rule && liveOk;
            results.Add($"COMBAT_PERFECTSTOP rule={rule} live[{live}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
