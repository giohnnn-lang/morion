using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterShadowReelTests
    {
        // MMOTION_SHADOWREEL: rules (alive, light, not held: reels). Live, on one real light creature: the shadow strike's
        // landing (through her SkillCaster) sets it spinning and staggered; after the spin's time it has turned the
        // whole reel angle and stopped; then its facing and stagger are put back.
        [AddonSelfTest]
        static IEnumerator MonsterShadowReelTest(List<string> results)
        {
            bool rule = MonsterAI.ShadowReelDue(true, true, false, false) && !MonsterAI.ShadowReelDue(false, true, false, false)
                        && !MonsterAI.ShadowReelDue(true, false, false, false) && !MonsterAI.ShadowReelDue(true, true, true, false)
                        && !MonsterAI.ShadowReelDue(true, true, false, true);

            string live = "no creature (not judged)"; bool liveOk = true;
            float w0 = Time.realtimeSinceStartup;
            while ((Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) && Time.realtimeSinceStartup - w0 < 3f) yield return null;
            var caster = Object.FindAnyObjectByType<Morion.SkillCaster>();
            if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else
            {
                MonsterAI pick = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    if (!ai.RunsForTest || ai.Heavy || ai.FrozenNow || ai.FreezeBusy || ai.Launching || ai.KnockedDown || ai.JustSpinning
                        || ai.Motion == null || !ai.Motion.ShadowReelEnabled || Mathf.Abs(ai.Motion.ShadowReelDeg) < 90f
                        || ai.Motion.ShadowReelSeconds <= 0.05f || ai.GetComponent<BossPulse>() != null) continue;
                    pick = ai; break;
                }
                if (pick != null)
                {
                    var M = pick.Motion;
                    Quaternion rot = pick.transform.rotation;
                    int r0 = pick.ShadowReels, s0 = pick.JustSpins, c0 = caster != null ? caster.ShadowReelsCaused : 0;
                    try
                    {
                        MonsterAI.ShadowReelLiveForTest = true;
                        var body = pick.GetComponent<Combatant>();
                        if (caster != null) caster.DashReelForTest(body); else pick.ShadowReel();
                        bool started = pick.ShadowReels == r0 + 1 && pick.JustSpins == s0 + 1 && pick.JustSpinning && pick.Staggered
                                       && (caster == null || caster.ShadowReelsCaused == c0 + 1);
                        float g0 = Time.time, rt0 = Time.realtimeSinceStartup;
                        while (pick.JustSpinning && Time.time - g0 < M.ShadowReelSeconds + 0.3f && Time.realtimeSinceStartup - rt0 < M.ShadowReelSeconds + 3f) yield return null;
                        float turned = pick.SpinTurnedForTest;
                        bool whole = !pick.JustSpinning && Mathf.Abs(turned - M.ShadowReelDeg) < 1f;
                        bool interrupted = !pick.RunsForTest || pick.FrozenNow;
                        if (interrupted) live = $"started={started} interrupted (not judged)";
                        else
                        {
                            liveOk = started && whole;
                            live = $"started={started} whole={whole}({turned:0}/{M.ShadowReelDeg:0}) caster={(caster != null)}";
                        }
                    }
                    finally
                    {
                        MonsterAI.ShadowReelLiveForTest = false;
                        pick.JustSpinStopForTest();
                        pick.StaggerClearForTest();
                        pick.transform.rotation = rot;
                    }
                }
            }
            bool ok = rule && liveOk;
            results.Add($"MMOTION_SHADOWREEL rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
