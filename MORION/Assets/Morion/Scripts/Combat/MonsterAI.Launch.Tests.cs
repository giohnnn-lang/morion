using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterLaunchTests
    {
        // MMOTION_LAUNCH: rules (the arc peaks at the height halfway and is 0 at both ends; the flip runs to the full
        // spin; the length adds air, landing and daze). On a real creature: it takes off once (not twice), rises near
        // the peak, flips over, lands with dust, ends and goes back to normal; the cooldown stops another at once.
        [AddonSelfTest]
        static IEnumerator MonsterLaunchTest(List<string> results)
        {
            var M0 = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            bool arc = Mathf.Abs(MonsterAI.LaunchHeightAt(0.5f, 0.9f) - 0.9f) < 1e-4f && MonsterAI.LaunchHeightAt(0f, 0.9f) == 0f && MonsterAI.LaunchHeightAt(1f, 0.9f) == 0f;
            bool flip = MonsterAI.LaunchFlipAt(0f, 360f) == 0f && Mathf.Abs(MonsterAI.LaunchFlipAt(1f, 360f) + 360f) < 1e-3f
                        && MonsterAI.LaunchFlipAt(0.5f, 360f) < 0f && MonsterAI.LaunchFlipAt(0.5f, 360f) > -360f;
            bool len = Mathf.Abs(MonsterAI.LaunchSeconds(M0) - (M0.LaunchAirSeconds + M0.LaunchLandSeconds + M0.LaunchDazeSeconds)) < 1e-4f;
            bool rules = arc && flip && len && M0.LaunchEnabled;
            string ruleText = $"arc={arc} flip={flip} len={len}";
            Object.Destroy(M0);

            string live = "no creature (not judged)"; bool liveOk = true;
            // a hit stop or the ultimate's slow-down left by the test before can still hold time: wait it out (up to 3 s)
            float wait0 = Time.realtimeSinceStartup;
            while ((Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) && Time.realtimeSinceStartup - wait0 < 3f) yield return null;
            if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else
            {
                MonsterAI pick = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    if (!ai.RunsForTest || ai.Heavy || ai.FreezeBusy || ai.FrozenNow || ai.Launching || ai.Motion == null) continue;
                    pick = ai; break;
                }
                if (pick != null)
                {
                    Vector3 home = pick.transform.position; bool aware = pick.AwareForTest;
                    var M = pick.Motion;
                    var mb = pick.GetComponent<MonsterBounce>();
                    int l0 = mb != null ? mb.LaunchLandings : 0, d0 = pick.LaunchesDone;
                    try
                    {
                        pick.ClearLaunchForTest();
                        bool off = pick.TryLaunch() && pick.Launching && !pick.TryLaunch();
                        float top = 0f, most = 0f;
                        float r0 = Time.realtimeSinceStartup, limit = MonsterAI.LaunchSeconds(M) + 1.5f;
                        while (pick.Launching && Time.realtimeSinceStartup - r0 < limit + 2f)
                        {
                            top = Mathf.Max(top, pick.PoseOffset.y);
                            most = Mathf.Max(most, Mathf.Abs(pick.PoseTilt));
                            yield return null;
                            if (!pick.RunsForTest) break;
                        }
                        if (!pick.RunsForTest) live = "interrupted (not judged)";
                        else
                        {
                            bool rose = top > M.LaunchHeight * 0.6f;
                            bool flipped = M.LaunchSpinDeg < 200f || most > 150f;
                            bool ended = !pick.Launching && pick.LaunchesDone == d0 + 1;
                            bool dust = mb == null || mb.LaunchLandings == l0 + 1;
                            bool cooled = M.LaunchCooldown <= 0f || !pick.TryLaunch();
                            liveOk = off && rose && flipped && ended && dust && cooled;
                            live = $"off={off} rose={rose}({top:0.##}) flipped={flipped}({most:0}) ended={ended} dust={dust} cooled={cooled}";
                        }
                    }
                    finally
                    {
                        pick.ClearLaunchForTest();
                        pick.ResetForTest(home, aware);
                    }
                }
            }
            bool ok = rules && liveOk;
            results.Add($"MMOTION_LAUNCH {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
