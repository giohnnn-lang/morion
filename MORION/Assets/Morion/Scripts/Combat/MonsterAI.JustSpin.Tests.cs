using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterJustSpinTests
    {
        // MMOTION_JUSTSPIN: rules (eases out to the full turn, done at the end). Live, on a real light creature reeling
        // from a just parry set by the test: it turns most of the way round within the spin and stops spinning; its
        // facing, reel and spin go back after.
        [AddonSelfTest]
        static IEnumerator MonsterJustSpinTest(List<string> results)
        {
            bool rule = MonsterAI.JustSpinAngle(0f, 0.5f, 300f) == 0f && MonsterAI.JustSpinAngle(0.5f, 0.5f, 300f) == 300f
                        && MonsterAI.JustSpinAngle(0.25f, 0.5f, 300f) > 150f && MonsterAI.JustSpinAngle(0.25f, 0.5f, 300f) < 300f
                        && MonsterAI.JustSpinAngle(0.1f, 0f, 300f) == 300f;

            string live = "no creature (not judged)"; bool liveOk = true;
            float wait0 = Time.realtimeSinceStartup;
            while ((Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) && Time.realtimeSinceStartup - wait0 < 3f) yield return null;
            if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else
            {
                MonsterAI pick = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    if (!ai.RunsForTest || ai.Heavy || ai.FrozenNow || ai.FreezeBusy || ai.Launching || ai.Motion == null || !ai.Motion.JustSpinEnabled
                        || Mathf.Abs(ai.Motion.JustSpinDeg) < 90f || ai.Motion.JustSpinSeconds <= 0.05f) continue;
                    pick = ai; break;
                }
                if (pick != null)
                {
                    var M = pick.Motion;
                    Quaternion rot = pick.transform.rotation;
                    int s0 = pick.JustSpins;
                    try
                    {
                        float yaw0 = pick.transform.eulerAngles.y, turned = 0f, last = yaw0;
                        pick.JustSpinForTest();
                        bool began = pick.JustSpins == s0 + 1 && pick.JustSpinning;
                        float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                        while (pick.JustSpinning && Time.time - g0 < M.JustSpinSeconds + 0.3f && Time.realtimeSinceStartup - r0 < M.JustSpinSeconds + 3f && pick.RunsForTest)
                        {
                            yield return null;
                            float y = pick.transform.eulerAngles.y;
                            turned += Mathf.Abs(Mathf.DeltaAngle(last, y));
                            last = y;
                        }
                        if (!pick.RunsForTest) live = "interrupted (not judged)";
                        else
                        {
                            bool spun = turned > Mathf.Abs(M.JustSpinDeg) * 0.6f;
                            bool stopped = !pick.JustSpinning;
                            liveOk = began && spun && stopped;
                            live = $"began={began} spun={spun}({turned:0}/{Mathf.Abs(M.JustSpinDeg):0}deg) stopped={stopped}";
                        }
                    }
                    finally
                    {
                        pick.JustSpinStopForTest();
                        pick.ParryClearForTest();
                        pick.transform.rotation = rot;
                    }
                }
            }
            bool ok = rule && liveOk;
            results.Add($"MMOTION_JUSTSPIN rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
