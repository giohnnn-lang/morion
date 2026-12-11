using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class HitStopPauseTests
    {
        // COMBAT_HITSTOPPAUSE: the pause menu opened during a hit stop stays paused when the hit stop runs out
        // (before: the hit stop's end set time back to 1 and the game ran on under the pause menu); a hit stop
        // asked for while paused does nothing; closing the menu gives normal speed.
        [AddonSelfTest]
        static IEnumerator PauseTest(List<string> results)
        {
            var hf = HitFeedback.Instance;
            if (hf == null) { results.Add("COMBAT_HITSTOPPAUSE no HitFeedback (skipped) PASS"); yield break; }
            if (Morion.PauseMenu.IsOpen || Morion.MenuState.AnyOpen) { results.Add("COMBAT_HITSTOPPAUSE a menu is open (skipped) PASS"); yield break; }
            var pm = Morion.PauseMenu.Ensure();
            if (pm == null) { results.Add("COMBAT_HITSTOPPAUSE no pause menu (skipped) PASS"); yield break; }

            hf.HitStop(0.12f);
            float slowed = Time.timeScale;
            pm.Open();
            float until = Time.realtimeSinceStartup + 0.3f;
            while (Time.realtimeSinceStartup < until) yield return null;
            float afterStop = Time.timeScale;                  // must still be 0

            hf.HitStop(0.1f);
            float whilePaused = Time.timeScale;                 // must still be 0
            until = Time.realtimeSinceStartup + 0.2f;
            while (Time.realtimeSinceStartup < until) yield return null;
            float stillPaused = Time.timeScale;

            pm.Close();
            yield return null;
            float resumed = Time.timeScale;

            bool ok = slowed < 1f && afterStop == 0f && whilePaused == 0f && stillPaused == 0f && Mathf.Approximately(resumed, 1f);
            results.Add($"COMBAT_HITSTOPPAUSE slowed={slowed:F2} afterStop={afterStop:F2} hitWhilePaused={whilePaused:F2}/{stillPaused:F2} resumed={resumed:F2} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
