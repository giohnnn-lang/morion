using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class ParryCueTests
    {
        // UI_PARRYCUE: rule (the glint shows `lead` before the bite lands, never before the attack starts). Live, on
        // a real creature set beside her: at the cue time it glints once; the same bite does not glint twice; with
        // her parry cooling down it holds back. The creature and her parry are put back after.
        [AddonSelfTest]
        static IEnumerator ParryCueTest(List<string> results)
        {
            bool rule = Mathf.Abs(MonsterAI.ParryCueAt(0.4f, 0.2f, 0.16f) - 0.34f) < 1e-4f && MonsterAI.ParryCueAt(0.05f, 0.1f, 0.5f) == 0f
                        && Mathf.Abs(MonsterAI.ParryCueAt(0.4f, 0.2f, -1f) - 0.5f) < 1e-4f;

            string live = "no creature (not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else if (ctl != null)
            {
                MonsterAI pick = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    if (!ai.RunsForTest || ai.Motion == null || !ai.Motion.ParryCueEnabled || ai.TargetForTest == null || ai.TargetForTest.GetComponent<Morion.Player.PlayerController>() != ctl) continue;
                    pick = ai; break;
                }
                if (pick != null)
                {
                    var M = pick.Motion;
                    Vector3 home = pick.transform.position; bool aware = pick.AwareForTest;
                    try
                    {
                        float reach = Mathf.Max(0.3f, pick.Data.AttackRange * 0.5f);
                        pick.ResetForTest(ctl.transform.position + ctl.transform.right * reach, aware);
                        float at = MonsterAI.ParryCueAt(Mathf.Max(0.01f, M.AttackWindup), Mathf.Max(0.01f, M.AttackPounce), M.ParryCueLead) + 0.001f;
                        ctl.ParryResetForTest();
                        pick.ParryCueResetForTest();
                        int c0 = pick.ParryCues, h0 = pick.ParryCuesHeld;
                        pick.ParryCueStepForTest(at);
                        bool glinted = pick.ParryCues == c0 + 1;
                        pick.ParryCueStepForTest(at + 0.01f);
                        bool once = pick.ParryCues == c0 + 1 && pick.ParryCuesHeld == h0;
                        pick.ParryCueResetForTest();
                        ctl.ParryPressForTest();   // parry used: cooling down
                        bool cooling = ctl.ParryCooldownLeft > 0f;
                        pick.ParryCueStepForTest(at);
                        bool held = !cooling || (pick.ParryCues == c0 + 1 && pick.ParryCuesHeld == h0 + 1);
                        liveOk = glinted && once && held;
                        live = $"live {pick.name} glinted={glinted} once={once} held={held}";
                    }
                    finally
                    {
                        ctl.ParryResetForTest();
                        pick.ParryCueResetForTest();
                        pick.ResetForTest(home, aware);
                    }
                }
            }
            bool ok = rule && liveOk;
            results.Add($"UI_PARRYCUE rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
            yield break;
        }
    }
}
