using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion
{
    public static class MonsterBarsPinPipTests
    {
        // UI_PINPIP: rule (the pinned bit joins the mask). Live: one real light creature pinned by the test shows the
        // pinned pip on its bar, and the pip goes once the pin is cleared; then the bar and the creature are put back.
        [AddonSelfTest]
        static IEnumerator PinPipTest(List<string> results)
        {
            bool rule = MonsterBars.StatusMaskFor(false, false, false, true) == MonsterBars.StatusPinned
                        && MonsterBars.StatusMaskFor(true, false, false, true) == (MonsterBars.StatusBurn | MonsterBars.StatusPinned)
                        && MonsterBars.StatusMaskFor(true, false, false, false) == MonsterBars.StatusBurn;

            string live = "no bars or creature (not judged)"; bool liveOk = true;
            var bars = Object.FindAnyObjectByType<MonsterBars>();
            var L = UiSkin.Look;
            if (Time.timeScale < 0.05f || PauseMenu.IsOpen) live = "paused (not judged)";
            else if (bars != null && L != null && L.StatusPipsEnabled && L.StatusPinEnabled)
            {
                MonsterAI pick = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    if (!ai.RunsForTest || ai.Heavy || ai.FrozenNow || ai.FreezeBusy || ai.Launching || ai.KnockedDown || ai.Pinned
                        || ai.Motion == null || !ai.Motion.VolleyPinEnabled || ai.Motion.VolleyPinHits < 1 || ai.Motion.VolleyPinHits > 8
                        || ai.Motion.VolleyPinSeconds < 0.4f || ai.GetComponent<BossPulse>() != null) continue;
                    pick = ai; break;
                }
                if (pick != null)
                {
                    var body = pick.GetComponent<Combatant>();
                    Vector3 home = pick.transform.position; Quaternion rot = pick.transform.rotation; bool aware = pick.AwareForTest;
                    try
                    {
                        MonsterAI.VolleyPinLiveForTest = true;
                        pick.VolleyClearForTest();
                        bars.ShowForTest(body);
                        for (int i = 0; i < pick.Motion.VolleyPinHits; i++) pick.VolleyHit(-pick.transform.forward);
                        yield return null; yield return null;
                        bool shown = pick.Pinned && (bars.StatusOf(body, out _) & MonsterBars.StatusPinned) != 0;
                        pick.VolleyClearForTest();
                        yield return null; yield return null;
                        bool gone = (bars.StatusOf(body, out _) & MonsterBars.StatusPinned) == 0;
                        liveOk = shown && gone;
                        live = $"shown={shown} gone={gone}";
                    }
                    finally
                    {
                        MonsterAI.VolleyPinLiveForTest = false;
                        pick.VolleyClearForTest();
                        bars.HideForTest(body);
                        pick.ResetForTest(home, aware);
                        pick.transform.rotation = rot;
                    }
                }
            }
            bool ok = rule && liveOk;
            results.Add($"UI_PINPIP rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
