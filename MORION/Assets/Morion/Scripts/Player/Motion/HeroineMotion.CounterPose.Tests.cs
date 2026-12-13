using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class CounterPoseTests
    {
        // HMOTION_COUNTERPOSE: rule (nothing at the start, full at the end of the rise, eased away, gone by its
        // length, nothing when the length is 0). Live on her: a counter (started by the test) drives her once and
        // the drive settles back to nothing within its length.
        [AddonSelfTest]
        static IEnumerator CounterPoseTest(List<string> results)
        {
            bool rule = HeroineMotion.CounterDriveAt(0f, 0.4f, 0.25f) == 0f
                        && Mathf.Abs(HeroineMotion.CounterDriveAt(0.1f, 0.4f, 0.25f) - 1f) < 1e-4f
                        && Mathf.Abs(HeroineMotion.CounterDriveAt(0.25f, 0.4f, 0.25f) - 0.25f) < 1e-4f
                        && HeroineMotion.CounterDriveAt(0.4f, 0.4f, 0.25f) == 0f && HeroineMotion.CounterDriveAt(0.1f, 0f, 0.25f) == 0f;

            string live = "(not judged)"; bool liveOk = true;
            var hm = Object.FindAnyObjectByType<HeroineMotion>();
            var P = hm != null ? hm.Profile : null;
            if (hm != null && hm.BonesFound && P != null && P.Enabled && P.CounterPoseEnabled && P.CounterPoseSeconds > 0.05f && Time.timeScale >= 0.05f && !Morion.PauseMenu.IsOpen)
            {
                int d0 = hm.CounterDrives;
                hm.CounterDriveForTest();
                float peak = 0f;
                float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                while (Time.time - g0 < P.CounterPoseSeconds * 0.6f && Time.realtimeSinceStartup - r0 < 3f) { peak = Mathf.Max(peak, hm.CounterDriveNow); yield return null; }
                bool drove = hm.CounterDrives == d0 + 1 && peak > 0.3f;
                g0 = Time.time; r0 = Time.realtimeSinceStartup;
                while (hm.CounterDriveNow > 0.001f && Time.time - g0 < P.CounterPoseSeconds + 0.3f && Time.realtimeSinceStartup - r0 < 4f) yield return null;
                bool settled = hm.CounterDriveNow <= 0.001f;
                liveOk = drove && settled;
                live = $"drove={drove}({peak:0.00}) settled={settled}";
            }
            bool ok = rule && liveOk;
            results.Add($"HMOTION_COUNTERPOSE rule={rule} live[{live}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
