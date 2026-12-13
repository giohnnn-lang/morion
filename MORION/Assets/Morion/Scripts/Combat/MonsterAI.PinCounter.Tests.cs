using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterPinCounterTests
    {
        // COMBAT_PINCOUNTER: on one real light creature pinned by the test, it is open to a counter (DizzyExposed); the
        // counter's bookkeeping closes the opening while the pin itself goes on; then the creature is put back.
        [AddonSelfTest]
        static IEnumerator MonsterPinCounterTest(List<string> results)
        {
            string live = "no creature (not judged)"; bool ok = true;
            if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else
            {
                MonsterAI pick = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    if (!ai.RunsForTest || ai.Heavy || ai.FrozenNow || ai.FreezeBusy || ai.Launching || ai.KnockedDown || ai.Pinned || ai.DizzyExposed
                        || ai.Motion == null || !ai.Motion.VolleyPinEnabled || !ai.Motion.VolleyPinCounter || ai.Motion.VolleyPinHits < 1
                        || ai.Motion.VolleyPinHits > 8 || ai.GetComponent<BossPulse>() != null) continue;
                    pick = ai; break;
                }
                if (pick != null)
                {
                    Vector3 home = pick.transform.position; Quaternion rot = pick.transform.rotation; bool aware = pick.AwareForTest;
                    int c0 = pick.PinCounters;
                    try
                    {
                        MonsterAI.VolleyPinLiveForTest = true;
                        pick.VolleyClearForTest();
                        for (int i = 0; i < pick.Motion.VolleyPinHits; i++) pick.VolleyHit(-pick.transform.forward);
                        bool open = pick.Pinned && pick.PinExposed && pick.DizzyExposed;
                        pick.CounterTaken();
                        bool closed = pick.Pinned && !pick.PinExposed && !pick.DizzyExposed && pick.PinCounters == c0 + 1;
                        ok = open && closed;
                        live = $"open={open} closed={closed}";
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
            results.Add($"COMBAT_PINCOUNTER {live} {(ok ? "PASS" : "FAIL")}");
            yield break;
        }
    }
}
