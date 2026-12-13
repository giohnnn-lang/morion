using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterPinShakeTests
    {
        // MMOTION_PINSHAKE: rules (only as a pin ends, alive, not mid-shake). Live: one real light creature pinned by the
        // test gives its shake as the pin is lifted; then it is put back.
        [AddonSelfTest]
        static IEnumerator MonsterPinShakeTest(List<string> results)
        {
            bool rule = MonsterBounce.PinShakeDue(true, true, false, true, false) && !MonsterBounce.PinShakeDue(true, true, true, true, false)
                        && !MonsterBounce.PinShakeDue(true, false, false, true, false) && !MonsterBounce.PinShakeDue(true, true, false, false, false)
                        && !MonsterBounce.PinShakeDue(true, true, false, true, true) && !MonsterBounce.PinShakeDue(false, true, false, true, false);

            string live = "no creature (not judged)"; bool liveOk = true;
            if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else
            {
                MonsterAI pick = null; MonsterBounce mb = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    if (!ai.RunsForTest || ai.Heavy || ai.FrozenNow || ai.FreezeBusy || ai.Launching || ai.KnockedDown || ai.Pinned
                        || ai.Motion == null || !ai.Motion.VolleyPinEnabled || ai.Motion.VolleyPinHits < 1 || ai.Motion.VolleyPinHits > 8
                        || ai.GetComponent<BossPulse>() != null) continue;
                    var b = ai.GetComponent<MonsterBounce>();
                    if (b == null || b.Profile == null || !b.Profile.PinShakeEnabled || !b.Profile.ShakeOffEnabled || b.ShakingOff) continue;
                    pick = ai; mb = b; break;
                }
                if (pick != null)
                {
                    Vector3 home = pick.transform.position; Quaternion rot = pick.transform.rotation; bool aware = pick.AwareForTest;
                    int s0 = mb.PinShakes;
                    try
                    {
                        MonsterAI.VolleyPinLiveForTest = true;
                        pick.VolleyClearForTest();
                        for (int i = 0; i < pick.Motion.VolleyPinHits; i++) pick.VolleyHit(-pick.transform.forward);
                        yield return null; yield return null;
                        bool quiet = pick.Pinned && mb.PinShakes == s0;
                        pick.VolleyClearForTest();
                        float r0 = Time.realtimeSinceStartup;
                        while (mb.PinShakes == s0 && Time.realtimeSinceStartup - r0 < 1f) yield return null;
                        bool shook = mb.PinShakes == s0 + 1 && mb.ShakingOff;
                        liveOk = quiet && shook;
                        live = $"quiet={quiet} shook={shook}";
                    }
                    finally
                    {
                        MonsterAI.VolleyPinLiveForTest = false;
                        pick.VolleyClearForTest();
                        pick.ResetForTest(home, aware);
                        pick.transform.rotation = rot;
                    }
                }
            }
            bool ok = rule && liveOk;
            results.Add($"MMOTION_PINSHAKE rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
