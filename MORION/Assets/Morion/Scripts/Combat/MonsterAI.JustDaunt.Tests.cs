using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterJustDauntTests
    {
        // MMOTION_JUSTDAUNT: rules (only alive, not attacking, not heavy, in reach). Live: two real light creatures, the
        // second set beside the first by the test; a just parry's daunt from the first makes the second flinch and holds
        // its next bite back; then both go back where they were.
        [AddonSelfTest]
        static IEnumerator MonsterJustDauntTest(List<string> results)
        {
            bool rule = MonsterAI.JustDauntDue(true, true, false, false, 3f, 5f) && !MonsterAI.JustDauntDue(true, true, true, false, 3f, 5f)
                        && !MonsterAI.JustDauntDue(true, true, false, true, 3f, 5f) && !MonsterAI.JustDauntDue(true, true, false, false, 6f, 5f)
                        && !MonsterAI.JustDauntDue(false, true, false, false, 1f, 5f) && !MonsterAI.JustDauntDue(true, false, false, false, 1f, 5f);

            string live = "need two creatures (not judged)"; bool liveOk = true;
            if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else
            {
                MonsterAI a = null, b = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    if (!ai.RunsForTest || ai.Heavy || ai.Attacking || ai.FrozenNow || ai.FreezeBusy || ai.Launching || ai.Motion == null) continue;
                    if (a == null) { if (ai.Motion.JustDauntRadius >= 2.5f) a = ai; }
                    else if (ai.Motion.JustDauntEnabled) { b = ai; break; }
                }
                if (a != null && b != null)
                {
                    Vector3 homeB = b.transform.position; Quaternion rotB = b.transform.rotation; bool awareB = b.AwareForTest;
                    float cd0 = b.AttackCdForTest;
                    int d0 = b.JustDaunts, f0 = b.FallenFlinches;
                    try
                    {
                        Vector3 side = a.transform.right; side.y = 0f;
                        if (side.sqrMagnitude < 1e-4f) side = Vector3.right;
                        b.ResetForTest(a.transform.position + side.normalized * 2f, awareB);
                        b.AttackCdSetForTest(0f);
                        a.JustDauntForTest();
                        bool daunted = b.JustDaunts == d0 + 1 && b.FallenFlinches == f0 + 1 && b.FallenFlinching && a.JustDauntsCaused >= 1;
                        bool held = b.AttackCdForTest >= b.Motion.JustDauntDelay - 0.05f;
                        liveOk = daunted && held;
                        live = $"daunted={daunted} held={held}({b.AttackCdForTest:0.00}) caused={a.JustDauntsCaused}";
                    }
                    finally
                    {
                        b.FallenStopForTest();
                        b.AttackCdSetForTest(cd0);
                        b.ResetForTest(homeB, awareB);
                        b.transform.rotation = rotB;
                    }
                }
            }
            bool ok = rule && liveOk;
            results.Add($"MMOTION_JUSTDAUNT rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
            yield break;
        }
    }
}
